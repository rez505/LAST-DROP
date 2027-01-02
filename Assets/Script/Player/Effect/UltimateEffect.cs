using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(PlayerController))]
public class UltimateEffect : MonoBehaviour
{
    public string skillName = "NGŨ LIÊN TRẢM";
    public Color mainColor = new Color(1f, 0.75f, 0.15f, 1f);
    public Color secondColor = new Color(1f, 0.25f, 0.05f, 1f);
    public float power = 1f;       // to nhỏ của hiệu ứng
    public float shake = 1f;       // 0 = không rung
    public bool slowMotion = true;

    [Header("Tiếng nổ nhát cuối")]
    public AudioClip explosionSound;
    [Range(0f, 1f)] public float explosionVolume = 0.9f;
    AudioSource audioSource;

    PlayerController player;
    Material material;
    Camera cam;
    float baseFov, fovKick, darkness, whiteFlash, titleTime = 10f, nextGhost;
    int lastHit = -1;
    bool slowed;

    void Start()
    {
        player = GetComponent<PlayerController>();
        material = new Material(Shader.Find("Sprites/Default"));
        cam = Camera.main;
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        if (cam != null) baseFov = cam.fieldOfView;
    }

    void LateUpdate()
    {
        int hit = player.SkillHit;

        if (hit != lastHit)
        {
            if (lastHit == -1 && hit >= 0) Cast();
            if (hit >= 1 && hit < 5) Strike(hit);
            if (hit == 5) Finisher();
            lastHit = hit;
        }

        if (hit == 0 && Time.time >= nextGhost)
        {
            nextGhost = Time.time + 0.03f;
            Ghost();
        }

        // Tối màn hình, chớp trắng, phóng to thu nhỏ camera
        darkness = Mathf.MoveTowards(darkness, titleTime < 0.3f ? 0.2f : 0f, Time.unscaledDeltaTime * 2f);
        whiteFlash = Mathf.MoveTowards(whiteFlash, 0f, Time.unscaledDeltaTime * 3f);
        fovKick = Mathf.Lerp(fovKick, 0f, Time.unscaledDeltaTime * 6f);
        titleTime += Time.unscaledDeltaTime;
        if (cam != null) cam.fieldOfView = baseFov + fovKick;
    }

    // Tụ lực: vòng phép dưới chân và cột sáng
    void Cast()
    {
        titleTime = 0f;
        fovKick = 12f;
        Vector3 feet = transform.position + Vector3.up * 0.1f;
        StartCoroutine(MagicCircle(feet, 2.5f * power, 1.2f));
        StartCoroutine(Pillar(feet, 1.2f * power, 0.5f));
        for (int i = 0; i < 30; i++)
        {
            Vector2 c = Random.insideUnitCircle * 1.5f;
            Spark(feet + new Vector3(c.x, 0, c.y), Vector3.up * Random.Range(2f, 6f), 0.6f);
        }
    }

    void Strike(int hit)
    {
        Vector3 center = transform.position + Vector3.up * 0.8f;
        float[] tilt = { -35f, 40f, -80f, 10f };
        Color color = hit % 2 == 0 ? secondColor : mainColor;
        Quaternion rotation = transform.rotation * Quaternion.Euler(0, 0, tilt[hit - 1]);
        float side = hit % 2 == 0 ? -1f : 1f;

        StartCoroutine(Sweep(center, rotation, 120f * side, -120f * side, 2.6f * power, 1.6f * power,
            new Color(color.r, color.g, color.b, 0.5f), 0.35f));
        StartCoroutine(Sweep(center, rotation, 120f * side, -120f * side, 2.3f * power, 0.9f * power, color, 0.28f));
        StartCoroutine(Sweep(center, rotation, 120f * side, -120f * side, 2.35f * power, 0.3f * power,
            Color.white, 0.22f));

        Vector3 impact = center + transform.forward * 1.5f;
        for (int i = 0; i < 12; i++)
            Spark(impact, Random.onUnitSphere * Random.Range(4f, 9f), 0.3f);
        StartCoroutine(Glow(impact, color, 6f, 0.15f));
        CameraController.Shake(0.08f * shake);
        fovKick = -5f;
    }

    // Nhát cuối: chém chữ thập, nổ lớn, sóng và cột sáng
    void Finisher()
    {
        Vector3 center = transform.position + Vector3.up * 0.8f;
        Vector3 impact = transform.position + transform.forward * 1.8f;

        foreach (float tilt in new[] { 40f, -40f })
        {
            Quaternion rotation = transform.rotation * Quaternion.Euler(0, 0, tilt);
            StartCoroutine(Sweep(center, rotation, 130f, -130f, 3.1f * power, 1.3f * power, mainColor, 0.4f));
            StartCoroutine(Sweep(center, rotation, 130f, -130f, 3.15f * power, 0.35f * power, Color.white, 0.3f));
        }

        Vector3 ground = impact + Vector3.up * 0.15f;
        StartCoroutine(Ring(ground, 6f * power, 0.4f, mainColor, 0.45f));
        StartCoroutine(Ring(ground, 4f * power, 0.2f, Color.white, 0.3f));
        StartCoroutine(MagicCircle(ground, 2.5f * power, 0.6f));
        StartCoroutine(Pillar(impact, 1.2f * power, 0.4f));
        StartCoroutine(Glow(impact + Vector3.up, mainColor, 10f, 0.4f));

        for (int i = 0; i < 35; i++)
        {
            Vector3 way = Random.onUnitSphere;
            way.y = Mathf.Abs(way.y);
            Spark(impact + Vector3.up * 0.4f, way * Random.Range(5f, 14f), 0.6f);
        }

        whiteFlash = 0.2f;
        fovKick = 7f;
        CameraController.Shake(0.35f * shake);
        if (explosionSound != null) audioSource.PlayOneShot(explosionSound, explosionVolume);
        if (slowMotion) StartCoroutine(SlowMotion());
    }

    IEnumerator SlowMotion()
    {
        slowed = true;
        Time.timeScale = 0.35f;
        yield return new WaitForSecondsRealtime(0.18f);
        Time.timeScale = 1f;
        slowed = false;
    }

    void OnDisable()
    {
        if (slowed) Time.timeScale = 1f;
    }

    // Tàn ảnh vàng khi lao tới
    void Ghost()
    {
        foreach (var skin in GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var mesh = new Mesh();
            skin.BakeMesh(mesh, true);
            var go = MeshObject("UltGhost", mesh, skin.transform.position, skin.transform.rotation,
                out MeshRenderer renderer);
            var materials = new Material[mesh.subMeshCount];
            for (int i = 0; i < materials.Length; i++) materials[i] = material;
            renderer.sharedMaterials = materials;
            StartCoroutine(FadeGhost(go, renderer, mesh));
        }
    }

    IEnumerator FadeGhost(GameObject go, MeshRenderer renderer, Mesh mesh)
    {
        var block = new MaterialPropertyBlock();
        for (float t = 0; t < 0.35f; t += Time.deltaTime)
        {
            Color c = mainColor;
            c.a = 0.6f * (1f - t / 0.35f);
            block.SetColor("_Color", c);
            renderer.SetPropertyBlock(block);
            yield return null;
        }
        Destroy(go);
        Destroy(mesh);
    }

    IEnumerator Sweep(Vector3 position, Quaternion rotation, float from, float to,
        float radius, float width, Color color, float life)
    {
        var mesh = new Mesh();
        var go = MeshObject("UltSlash", mesh, position, rotation, out _);
        for (float t = 0; t < life; t += Time.deltaTime)
        {
            float k = t / life;
            float head = Mathf.Clamp01(k * 2.5f + 0.1f);
            float tail = Mathf.Clamp01(k * 1.8f - 0.7f);
            Color c = color;
            c.a *= 1f - k * k;
            BuildArc(mesh, Mathf.Lerp(from, to, tail), Mathf.Lerp(from, to, head), radius, width, c);
            yield return null;
        }
        Destroy(go);
        Destroy(mesh);
    }

    void BuildArc(Mesh mesh, float from, float to, float radius, float width, Color color)
    {
        var vertices = new List<Vector3>();
        var colors = new List<Color>();
        var triangles = new List<int>();
        for (int i = 0; i <= 32; i++)
        {
            float k = i / 32f;
            float a = Mathf.Lerp(from, to, k) * Mathf.Deg2Rad;
            var direction = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
            vertices.Add(direction * radius);
            vertices.Add(direction * (radius - width * Mathf.Sin(k * Mathf.PI)));
            colors.Add(color);
            colors.Add(new Color(color.r, color.g, color.b, 0f));
            if (i < 32)
            {
                int v = i * 2;
                triangles.AddRange(new[] { v, v + 2, v + 1, v + 1, v + 2, v + 3 });
            }
        }
        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles, 0);
    }

    // Vòng phép: 2 vòng tròn và ngôi sao 5 cánh, xoay dần
    IEnumerator MagicCircle(Vector3 center, float radius, float life)
    {
        var root = new GameObject("MagicCircle");
        root.transform.position = center;
        var lines = new[]
        {
            Line(root.transform, 40, radius, 1, 0.1f),
            Line(root.transform, 40, radius * 0.75f, 1, 0.05f),
            Line(root.transform, 5, radius * 0.75f, 2, 0.08f)
        };
        for (float t = 0; t < life; t += Time.deltaTime)
        {
            float k = t / life;
            root.transform.rotation = Quaternion.Euler(0, t * 180f, 0);
            root.transform.localScale = Vector3.one * Mathf.Clamp01(k * 5f);
            Color c = mainColor;
            c.a = Mathf.Clamp01((1f - k) * 3f);
            foreach (var line in lines) line.startColor = line.endColor = c;
            yield return null;
        }
        Destroy(root);
    }

    LineRenderer Line(Transform parent, int points, float radius, int step, float width)
    {
        var line = new GameObject("Line").AddComponent<LineRenderer>();
        line.transform.SetParent(parent, false);
        line.useWorldSpace = false;
        line.sharedMaterial = material;
        line.loop = true;
        line.widthMultiplier = width;
        line.positionCount = points;
        for (int i = 0; i < points; i++)
        {
            float a = i * step * Mathf.PI * 2f / points; // step = 2 thì vẽ thành ngôi sao
            line.SetPosition(i, new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * radius);
        }
        return line;
    }

    IEnumerator Ring(Vector3 center, float radius, float width, Color color, float life)
    {
        var root = new GameObject("UltRing");
        root.transform.position = center;
        var line = Line(root.transform, 48, 1f, 1, width);
        for (float t = 0; t < life; t += Time.deltaTime)
        {
            float k = t / life;
            root.transform.localScale = Vector3.one * radius * Mathf.Sqrt(k);
            line.widthMultiplier = width * (1f - k);
            Color c = color;
            c.a = 1f - k;
            line.startColor = line.endColor = c;
            yield return null;
        }
        Destroy(root);
    }

    IEnumerator Pillar(Vector3 position, float width, float life)
    {
        var line = new GameObject("Pillar").AddComponent<LineRenderer>();
        line.sharedMaterial = material;
        line.positionCount = 2;
        line.SetPosition(0, position);
        line.SetPosition(1, position + Vector3.up * 12f);
        for (float t = 0; t < life; t += Time.deltaTime)
        {
            float k = t / life;
            line.widthMultiplier = width * (1f - k);
            line.startColor = new Color(mainColor.r, mainColor.g, mainColor.b, 0.8f * (1f - k));
            line.endColor = new Color(1f, 1f, 1f, 0f);
            yield return null;
        }
        Destroy(line.gameObject);
    }

    IEnumerator Glow(Vector3 position, Color color, float intensity, float life)
    {
        var light = new GameObject("UltLight").AddComponent<Light>();
        light.transform.position = position;
        light.type = LightType.Point;
        light.color = color;
        light.range = 12f;
        for (float t = 0; t < life; t += Time.deltaTime)
        {
            light.intensity = intensity * (1f - t / life);
            yield return null;
        }
        Destroy(light.gameObject);
    }

    void Spark(Vector3 position, Vector3 velocity, float life)
    {
        var spark = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(spark.GetComponent<Collider>());
        spark.transform.position = position;
        // Kéo dài theo hướng bay thành tia sáng
        spark.transform.rotation = Quaternion.LookRotation(velocity);
        spark.transform.localScale = new Vector3(0.05f, 0.05f, Random.Range(0.2f, 0.5f));
        var renderer = spark.GetComponent<MeshRenderer>();
        renderer.material = material;
        renderer.material.color = Color.Lerp(secondColor, Color.white, Random.value);
        var body = spark.AddComponent<Rigidbody>();
        body.useGravity = false;
        body.linearVelocity = velocity;
        float time = life * Random.Range(0.5f, 1f);
        Destroy(renderer.material, time);
        Destroy(spark, time);
    }

    GameObject MeshObject(string objectName, Mesh mesh, Vector3 position, Quaternion rotation,
        out MeshRenderer renderer)
    {
        var go = new GameObject(objectName);
        go.transform.SetPositionAndRotation(position, rotation);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        return go;
    }

    void OnGUI()
    {
        float w = Screen.width, h = Screen.height, s = h / 1080f;
        Fill(new Rect(0, 0, w, h), new Color(0f, 0f, 0.05f, darkness));
        Fill(new Rect(0, 0, w, h), new Color(1f, 0.95f, 0.8f, whiteFlash));

        if (titleTime > 1f) return;

        // Tên chiêu trượt vào từ bên trái
        float alpha = Mathf.Clamp01((1f - titleTime) * 4f);
        float x = Mathf.Lerp(-500f, 80f, Mathf.Clamp01(titleTime * 6f)) * s;
        Fill(new Rect(0, h * 0.62f, x + 560 * s, 100 * s), new Color(0f, 0f, 0f, 0.6f * alpha));
        Fill(new Rect(0, h * 0.62f + 100 * s, x + 560 * s, 6 * s),
            new Color(mainColor.r, mainColor.g, mainColor.b, alpha));

        var style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontStyle = FontStyle.BoldAndItalic,
            fontSize = Mathf.RoundToInt(56 * s)
        };
        style.normal.textColor = new Color(mainColor.r, mainColor.g, mainColor.b, alpha);
        GUI.Label(new Rect(x, h * 0.62f, 700 * s, 100 * s), skillName, style);
    }

    void Fill(Rect rect, Color color)
    {
        if (color.a <= 0f) return;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
}