using UnityEngine;

// Hiệu ứng lao húc. Không cần gắn vào object nào.
public static class ChargeEffect
{
    static ParticleSystem particles;

    static ParticleSystem Particles
    {
        get
        {
            if (particles != null) return particles; // tạo lại nếu đổi scene

            var go = new GameObject("ChargeParticles");
            particles = go.AddComponent<ParticleSystem>();
            particles.Stop();
            var main = particles.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 500;
            var emission = particles.emission;
            emission.enabled = false;
            var size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));
            go.GetComponent<ParticleSystemRenderer>().material = new Material(Shader.Find("Sprites/Default"));
            return particles;
        }
    }

    // Bụi cát và vệt lửa phía sau khi đang lao
    public static void Dash(Vector3 feet, Vector3 forward)
    {
        for (int i = 0; i < 3; i++)
        {
            Emit(feet + Random.insideUnitSphere * 0.4f, -forward * 2f + Vector3.up * Random.Range(0.5f, 1.5f),
                new Color(0.85f, 0.65f, 0.4f, 0.8f), Random.Range(0.25f, 0.55f), 0.5f);
        }
        Emit(feet + Vector3.up * Random.Range(0.4f, 1.2f), -forward * 4f,
            new Color(1f, 0.3f, 0.1f, 0.9f), 0.25f, 0.25f);
    }

    // Nổ tóe khi húc trúng
    public static void Impact(Vector3 position)
    {
        for (int i = 0; i < 35; i++)
        {
            Emit(position, Random.onUnitSphere * Random.Range(3f, 8f),
                Color.Lerp(Color.white, new Color(1f, 0.45f, 0f), Random.value),
                Random.Range(0.1f, 0.3f), Random.Range(0.2f, 0.45f));
        }
        CameraController.Shake(0.3f);
    }

    static void Emit(Vector3 position, Vector3 velocity, Color color, float size, float life)
    {
        var p = new ParticleSystem.EmitParams();
        p.position = position;
        p.velocity = velocity;
        p.startColor = color;
        p.startSize = size;
        p.startLifetime = life;
        Particles.Emit(p, 1);
    }
}
