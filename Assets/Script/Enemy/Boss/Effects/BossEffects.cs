using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(EnemyAI))]
public class BossEffects : MonoBehaviour
{
    public Color slashColor = new Color(0.4f, 1f, 0.5f, 0.9f);
    public Color shockColor = new Color(1f, 0.5f, 0.1f, 0.9f);
    [Header("Vụ nổ")]
    public float explosionPower = 1f;   // tăng để nổ to hơn
    public float shakeStrength = 0.4f;

    public float slashRadius = 2.5f;
    public float slashHeight = 1.2f;
    [Range(0f, 1f)] public float slashMoment = 0.4f; // lúc hiện vệt chém

    EnemyAI enemy;
    Animator animator;
    Material material;
    bool slashed;

    void Awake()
    {
        enemy = GetComponent<EnemyAI>();
        animator = GetComponentInChildren<Animator>();
        material = new Material(Shader.Find("Sprites/Default"));
    }

    void LateUpdate()
    {
        if (enemy.IsDead) return;
        AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);

        int attack = -1;
        for (int i = 0; i < enemy.attackStates.Length; i++)
            if (info.IsName(enemy.attackStates[i])) attack = i;

        if (attack < 0 || info.normalizedTime < slashMoment) slashed = false;
        else if (!slashed)
        {
            slashed = true;
            string attackName = enemy.attackStates[attack].ToLower();
            if (attackName.Contains("stab")) Stab();
            else Slash(attack % 2 == 0);
        }
    }

    // Vệt chém quét ngang, nhát chẵn từ phải sang, nhát lẻ từ trái sang
    void Slash(bool fromRight)
    {
        Vector3 position = transform.position + Vector3.up * slashHeight;
        Quaternion rotation = transform.rotation * Quaternion.Euler(0, 0, fromRight ? -25f : 25f);
        float from = fromRight ? 100f : -100f;
        float to = -from;

        // 3 lớp: quầng ngoài, lưỡi chính, lõi trắng
        Color halo = new Color(slashColor.r * 0.3f, slashColor.g * 0.7f, slashColor.b, 0.45f);
        StartCoroutine(Sweep(position, rotation, from, to, slashRadius * 1.25f, slashRadius * 0.8f, halo, 0.38f));
        StartCoroutine(Sweep(position, rotation, from, to, slashRadius * 1.1f, slashRadius * 0.55f, slashColor, 0.3f));
        StartCoroutine(Sweep(position, rotation, from, to, slashRadius * 1.12f, slashRadius * 0.2f, Color.white, 0.24f));

        // Tia sáng văng dọc theo đường chém
        for (int i = 0; i < 18; i++)
        {
            float a = Mathf.Lerp(from, to, i / 17f) * Mathf.Deg2Rad;
            Vector3 direction = rotation * new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
            Spark(position + direction * slashRadius, direction * Random.Range(2f, 6f));
        }
        Flash(position + transform.forward * slashRadius * 0.6f);
        CameraController.Shake(0.08f);
    }

    // Nhát đâm: 3 mũi nhọn phóng thẳng tới
    void Stab()
    {
        Vector3 start = transform.position + Vector3.up * slashHeight;
        for (int i = -1; i <= 1; i++)
        {
            Vector3 from = start + transform.right * i * 0.25f + Vector3.up * (i == 0 ? 0.1f : -0.1f);
            float length = slashRadius * (i == 0 ? 1.6f : 1.1f);
            StartCoroutine(Lance(from, transform.forward, length, i == 0 ? 0.45f : 0.22f,
                i == 0 ? Color.white : slashColor));
        }

        Vector3 tip = start + transform.forward * slashRadius * 1.4f;
        for (int i = 0; i < 16; i++)
            Spark(tip, (transform.forward * 2f + Random.insideUnitSphere) * Random.Range(2f, 4f));
        Flash(tip);
        CameraController.Shake(0.1f);
    }

    IEnumerator Sweep(Vector3 position, Quaternion rotation, float from, float to,
        float radius, float width, Color color, float life)
    {
        var effect = new GameObject("Slash");
        effect.transform.SetPositionAndRotation(position, rotation);
        var filter = effect.AddComponent<MeshFilter>();
        effect.AddComponent<MeshRenderer>().sharedMaterial = material;

        for (float t = 0; t < life; t += Time.deltaTime)
        {
            float k = t / life;
            float head = Mathf.Clamp01(k * 2.2f + 0.1f); // đầu lưỡi chạy nhanh
            float tail = Mathf.Clamp01(k * 1.8f - 0.7f); // đuôi đuổi theo

            Color c = color;
            c.a *= 1f - k * k;
            Destroy(filter.sharedMesh);
            filter.sharedMesh = Arc(Mathf.Lerp(from, to, tail), Mathf.Lerp(from, to, head), radius, width, c);
            yield return null;
        }
        Destroy(filter.sharedMesh);
        Destroy(effect);
    }

    IEnumerator Lance(Vector3 start, Vector3 direction, float length, float width, Color color)
    {
        var line = new GameObject("Stab").AddComponent<LineRenderer>();
        line.material = material;
        line.widthCurve = new AnimationCurve(
            new Keyframe(0f, 0f), new Keyframe(0.75f, 1f), new Keyframe(1f, 0f));
        line.positionCount = 5;

        const float life = 0.25f;
        for (float t = 0; t < life; t += Time.deltaTime)
        {
            float k = t / life;
            Vector3 head = start + direction * length * Mathf.Clamp01(k * 3f);
            Vector3 tail = start + direction * length * Mathf.Clamp01(k * 1.5f - 0.5f);
            for (int i = 0; i < 5; i++) line.SetPosition(i, Vector3.Lerp(tail, head, i / 4f));
            line.widthMultiplier = width * (1f - k);
            line.startColor = line.endColor = color;
            yield return null;
        }
        Destroy(line.material);
        Destroy(line.gameObject);
    }

    void Spark(Vector3 position, Vector3 velocity)
    {
        var spark = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(spark.GetComponent<Collider>());
        spark.transform.SetPositionAndRotation(position, Random.rotation);
        spark.transform.localScale = Vector3.one * Random.Range(0.05f, 0.13f);

        var renderer = spark.GetComponent<MeshRenderer>();
        renderer.material = material;
        renderer.material.color = Color.Lerp(slashColor, Color.white, Random.value);

        var push = spark.AddComponent<Rigidbody>();
        push.useGravity = false;
        push.linearVelocity = velocity;

        float life = Random.Range(0.15f, 0.35f);
        Destroy(renderer.material, life);
        Destroy(spark, life);
    }

    void Flash(Vector3 position)
    {
        var light = new GameObject("SlashFlash").AddComponent<Light>();
        light.transform.position = position;
        light.type = LightType.Point;
        light.color = slashColor;
        light.range = slashRadius * 3f;
        light.intensity = 8f;
        Destroy(light.gameObject, 0.12f);
    }

    // Sóng chấn động khi dậm đất
    public void Shockwave(Vector3 center, float radius)
    {
        Spawn(Arc(0f, 360f, 1f, 0.3f, shockColor), center, Quaternion.identity,
            radius * 0.2f, radius * 1.15f, 0.45f);

        CameraController.Shake(shakeStrength * explosionPower);
        StartCoroutine(Explosion(center, radius * 0.7f * explosionPower));

        // Thêm 2 vòng sóng nữa cho dày
        Spawn(Arc(0f, 360f, 1f, 0.6f, Color.yellow), center + Vector3.up * 0.1f, Quaternion.identity,
            radius * 0.1f, radius * 0.8f, 0.3f);
        Spawn(Arc(0f, 360f, 1f, 0.15f, Color.white), center + Vector3.up * 0.3f, Quaternion.identity,
            radius * 0.3f, radius * 1.6f, 0.6f);

        // Tia lửa bắn tung
        for (int i = 0; i < 30; i++)
        {
            var spark = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(spark.GetComponent<Collider>());
            spark.transform.position = center + Vector3.up * 0.3f;
            spark.transform.localScale = Vector3.one * Random.Range(0.08f, 0.2f) * explosionPower;
            var sparkRenderer = spark.GetComponent<MeshRenderer>();
            sparkRenderer.material = material;
            sparkRenderer.material.color = Color.Lerp(Color.red, Color.yellow, Random.value);
            var push = spark.AddComponent<Rigidbody>();
            Vector3 way = Random.onUnitSphere;
            way.y = Mathf.Abs(way.y) + 0.3f;
            push.linearVelocity = way * Random.Range(5f, 11f) * explosionPower;
            Destroy(sparkRenderer.material, 0.8f);
            Destroy(spark, Random.Range(0.4f, 0.8f));
        }

        for (int i = 0; i < 16; i++)
        {
            float a = i * Mathf.PI * 2f / 16f;
            Vector3 direction = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            var rock = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(rock.GetComponent<Collider>());
            rock.transform.position = center + direction * radius * Random.Range(0.3f, 0.9f);
            rock.transform.rotation = Random.rotation;
            rock.transform.localScale = Vector3.one * Random.Range(0.15f, 0.35f);
            rock.GetComponent<MeshRenderer>().material.color = new Color(0.45f, 0.3f, 0.2f);
            var body = rock.AddComponent<Rigidbody>();
            body.linearVelocity = direction * 2f + Vector3.up * Random.Range(3f, 6f);
            Destroy(rock, 1f);
        }
    }

    // Cầu lửa phình ra kèm ánh sáng chớp
    IEnumerator Explosion(Vector3 center, float size)
    {
        var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(ball.GetComponent<Collider>());
        ball.transform.position = center;
        var ballRenderer = ball.GetComponent<MeshRenderer>();
        ballRenderer.material = material;

        var flash = ball.AddComponent<Light>();
        flash.type = LightType.Point;
        flash.color = shockColor;
        flash.range = size * 4f;

        const float life = 0.35f;
        for (float t = 0; t < life; t += Time.deltaTime)
        {
            float k = t / life;
            ball.transform.localScale = Vector3.one * size * 2f * Mathf.Sqrt(k);
            Color c = Color.Lerp(Color.yellow, shockColor, k);
            c.a = 0.8f * (1f - k);
            ballRenderer.material.color = c;
            flash.intensity = 15f * (1f - k);
            yield return null;
        }
        Destroy(ballRenderer.material);
        Destroy(ball);
    }

    // Biến viên đạn thành cầu lửa
    public void AddTrail(GameObject target)
    {
        // Lõi vàng sáng
        var core = target.GetComponent<MeshRenderer>();
        core.material = material;
        core.material.color = new Color(1f, 0.9f, 0.3f, 1f);

        // Lớp lửa cam bao ngoài
        var glow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(glow.GetComponent<Collider>());
        glow.transform.SetParent(target.transform, false);
        glow.transform.localScale = Vector3.one * 1.5f;
        var glowRenderer = glow.GetComponent<MeshRenderer>();
        glowRenderer.material = material;
        glowRenderer.material.color = new Color(1f, 0.35f, 0f, 0.5f);

        var light = target.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.5f, 0.1f);
        light.range = 6f;
        light.intensity = 6f;

        AddFlames(target.transform);

        var trail = target.AddComponent<TrailRenderer>();
        trail.material = material;
        trail.time = 0.25f;
        trail.startWidth = 0.7f;
        trail.endWidth = 0f;
        trail.startColor = new Color(1f, 0.6f, 0f, 0.9f);
        trail.endColor = new Color(1f, 0f, 0f, 0f);
    }

    // Ngọn lửa bập bùng phía sau cầu
    void AddFlames(Transform parent)
    {
        var go = new GameObject("Flames");
        go.transform.SetParent(parent, false);
        var flames = go.AddComponent<ParticleSystem>();

        var main = flames.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.4f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 1.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
        main.startColor = new ParticleSystem.MinMaxGradient(Color.yellow, new Color(1f, 0.25f, 0f));

        var emission = flames.emission;
        emission.rateOverTime = 70f;
        var shape = flames.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.25f;

        var size = flames.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        go.GetComponent<ParticleSystemRenderer>().material = material;
    }

    // Dải cong nằm ngang, đậm ở mép ngoài
    Mesh Arc(float from, float to, float radius, float width, Color color)
    {
        const int steps = 32;
        var vertices = new List<Vector3>();
        var colors = new List<Color>();
        var triangles = new List<int>();

        for (int i = 0; i <= steps; i++)
        {
            float k = (float)i / steps;
            float a = Mathf.Lerp(from, to, k) * Mathf.Deg2Rad;
            Vector3 direction = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
            float w = to - from >= 360f ? width : width * Mathf.Sin(k * Mathf.PI); // nhọn hai đầu
            vertices.Add(direction * radius);
            vertices.Add(direction * (radius - w));
            colors.Add(color);
            colors.Add(new Color(color.r, color.g, color.b, 0f));

            if (i == steps) break;
            int v = i * 2;
            triangles.AddRange(new[] { v, v + 2, v + 1, v + 1, v + 2, v + 3 });
        }

        var mesh = new Mesh();
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles, 0);
        return mesh;
    }

    void Spawn(Mesh mesh, Vector3 position, Quaternion rotation, float fromScale, float toScale, float life)
    {
        var effect = new GameObject("BossEffect");
        effect.transform.SetPositionAndRotation(position, rotation);
        effect.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = effect.AddComponent<MeshRenderer>();
        renderer.material = material;
        StartCoroutine(Animate(effect, renderer, mesh, fromScale, toScale, life));
    }

    IEnumerator Animate(GameObject effect, MeshRenderer renderer, Mesh mesh,
        float fromScale, float toScale, float life)
    {
        for (float t = 0; t < life; t += Time.deltaTime)
        {
            float k = t / life;
            effect.transform.localScale = Vector3.one * Mathf.Lerp(fromScale, toScale, k);
            renderer.material.color = new Color(1f, 1f, 1f, 1f - k);
            yield return null;
        }
        Destroy(renderer.material);
        Destroy(effect);
        Destroy(mesh);
    }
}