using UnityEngine;

// Hiệu ứng lốc lửa của mini boss. MiniBoss tự gắn, không cần gắn tay.
public class TornadoEffect : MonoBehaviour
{
    const int Bands = 9;       // số dải gió
    const int Points = 24;

    enum Phase { Off, Charge, Spin }

    Phase phase;
    float radius, strength, emitTimer;
    CharacterController body;
    Material material;
    LineRenderer[] bands;
    ParticleSystem particles;
    Light glow;

    void Awake()
    {
        body = GetComponent<CharacterController>();
        material = new Material(Shader.Find("Sprites/Default"));

        bands = new LineRenderer[Bands];
        for (int i = 0; i < Bands; i++)
        {
            var line = new GameObject("TornadoBand").AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.sharedMaterial = material;
            line.positionCount = Points;
            line.widthCurve = new AnimationCurve(
                new Keyframe(0f, 0f), new Keyframe(0.75f, 1f), new Keyframe(1f, 0f));
            line.enabled = false;
            bands[i] = line;
        }

        var go = new GameObject("TornadoParticles");
        go.transform.SetParent(transform, false);
        particles = go.AddComponent<ParticleSystem>();
        particles.Stop();
        var main = particles.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 600;
        var emission = particles.emission;
        emission.enabled = false;
        var size = particles.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
        go.GetComponent<ParticleSystemRenderer>().material = material;

        glow = go.AddComponent<Light>();
        glow.type = LightType.Point;
        glow.color = new Color(1f, 0.5f, 0.1f);
        glow.intensity = 0f;
    }

    public void Charge(float size) { phase = Phase.Charge; radius = size; }

    public void Spin(float size)
    {
        if (phase != Phase.Spin) Burst(40, 7f);
        phase = Phase.Spin;
        radius = size;
    }

    public void Stop()
    {
        if (phase == Phase.Spin)
        {
            Burst(90, 11f);
            CameraController.Shake(0.25f);
        }
        phase = Phase.Off;
    }

    void LateUpdate()
    {
        float target = phase == Phase.Spin ? 1f : phase == Phase.Charge ? 0.25f : 0f;
        strength = Mathf.MoveTowards(strength, target, Time.deltaTime * 3f);

        Vector3 feet = new Vector3(body.bounds.center.x, body.bounds.min.y + 0.1f, body.bounds.center.z);
        float height = body.bounds.size.y * 1.3f;

        for (int i = 0; i < Bands; i++)
        {
            LineRenderer line = bands[i];
            line.enabled = strength > 0.01f;
            if (!line.enabled) continue;

            // Dưới hẹp, trên rộng như cơn lốc
            float k = i / (Bands - 1f);
            float r = radius * Mathf.Lerp(0.35f, 1.05f, k);
            float start = Time.time * (14f - k * 5f) + i * 2.4f;
            for (int p = 0; p < Points; p++)
            {
                float t = p / (Points - 1f);
                float a = start + t * 4.2f;
                float wobble = 1f + 0.08f * Mathf.Sin(a * 3f + i);
                line.SetPosition(p, feet + new Vector3(Mathf.Cos(a) * r * wobble,
                    k * height + t * 0.35f, Mathf.Sin(a) * r * wobble));
            }

            Color c = i % 3 == 0 ? new Color(1f, 0.95f, 0.6f) : Color.Lerp(new Color(1f, 0.25f, 0f),
                new Color(1f, 0.7f, 0.1f), k);
            c.a = strength * 0.85f;
            line.startColor = line.endColor = c;
            line.widthMultiplier = Mathf.Lerp(0.2f, 0.45f, k) * strength;
        }

        glow.transform.position = feet + Vector3.up * height * 0.5f;
        glow.range = radius * 3f;
        glow.intensity = strength * (8f + Mathf.Sin(Time.time * 30f) * 2f);

        if (phase == Phase.Off) return;
        emitTimer += Time.deltaTime;
        while (emitTimer >= 0.02f)
        {
            emitTimer -= 0.02f;
            if (phase == Phase.Charge) Gather(feet);
            else Swirl(feet, height);
        }
    }

    // Lúc gồng: tàn lửa bị hút vào người
    void Gather(Vector3 feet)
    {
        Vector2 c = Random.insideUnitCircle.normalized * radius;
        Vector3 from = feet + new Vector3(c.x, Random.Range(0f, 1.5f), c.y);
        Emit(from, (feet + Vector3.up - from) * 2.2f, new Color(1f, 0.6f, 0.1f), 0.18f, 0.45f);
    }

    // Lúc xoay: lửa cuộn lên và cát bụi văng ra
    void Swirl(Vector3 feet, float height)
    {
        float a = Random.value * Mathf.PI * 2f;
        Vector3 out1 = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
        Vector3 side = new Vector3(-out1.z, 0, out1.x);

        Emit(feet + out1 * radius * 0.7f + Vector3.up * Random.value * height,
            side * 7f + Vector3.up * 2.5f,
            Color.Lerp(Color.yellow, new Color(1f, 0.15f, 0f), Random.value), Random.Range(0.12f, 0.3f), 0.35f);
        Emit(feet + out1 * radius, side * 3f + out1 * 2f + Vector3.up,
            new Color(0.85f, 0.65f, 0.4f, 0.7f), Random.Range(0.3f, 0.6f), 0.5f);
    }

    void Burst(int count, float speed)
    {
        Vector3 center = body.bounds.center;
        for (int i = 0; i < count; i++)
        {
            Vector3 way = Random.onUnitSphere;
            way.y = Mathf.Abs(way.y) * 0.5f;
            Emit(center, way * Random.Range(speed * 0.5f, speed),
                Color.Lerp(Color.white, new Color(1f, 0.35f, 0f), Random.value), Random.Range(0.12f, 0.35f), 0.45f);
        }
    }

    void Emit(Vector3 position, Vector3 velocity, Color color, float size, float life)
    {
        var p = new ParticleSystem.EmitParams();
        p.position = position;
        p.velocity = velocity;
        p.startColor = color;
        p.startSize = size;
        p.startLifetime = life;
        particles.Emit(p, 1);
    }
}
