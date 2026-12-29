using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class DustEffect : MonoBehaviour
{
    public Material dustMaterial;
    public Color color = new Color(0.85f, 0.7f, 0.5f, 0.6f);
    public float size = 0.35f;
    public float dustPerMeter = 4f;

    CharacterController body;
    ParticleSystem dust;
    Vector3 lastPosition;
    float amount;

    void Start()
    {
        body = GetComponent<CharacterController>();
        lastPosition = transform.position;
        if (dustMaterial == null) { enabled = false; return; }

        GameObject go = new GameObject("Dust");
        go.transform.SetParent(transform, false);
        dust = go.AddComponent<ParticleSystem>();
        dust.Stop();

        var main = dust.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 200;
        var emission = dust.emission;
        emission.enabled = false;

        // Hạt bụi mờ dần
        var fade = dust.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
            new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
        fade.color = gradient;

        // Vẽ hình tròn mờ để hạt không bị vuông
        var texture = new Texture2D(32, 32);
        texture.wrapMode = TextureWrapMode.Clamp;
        for (int x = 0; x < 32; x++)
            for (int y = 0; y < 32; y++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(15.5f, 15.5f)) / 15.5f;
                texture.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(1 - d)));
            }
        texture.Apply();

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.material = dustMaterial;
        renderer.material.mainTexture = texture;
    }

    void LateUpdate()
    {
        Vector3 delta = transform.position - lastPosition;
        lastPosition = transform.position;
        delta.y = 0;

        if (!body.isGrounded) return;
        amount += delta.magnitude * dustPerMeter;

        while (amount >= 1f)
        {
            amount -= 1f;
            Vector3 feet = body.bounds.center + Vector3.down * body.bounds.extents.y;
            var p = new ParticleSystem.EmitParams();
            p.position = feet + new Vector3(Random.Range(-0.2f, 0.2f), 0.1f, Random.Range(-0.2f, 0.2f));
            p.velocity = new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0.2f, 0.6f), Random.Range(-0.3f, 0.3f));
            p.startSize = size * Random.Range(0.7f, 1.3f);
            p.startLifetime = Random.Range(0.3f, 0.6f);
            p.startColor = color;
            dust.Emit(p, 1);
        }
    }
}
