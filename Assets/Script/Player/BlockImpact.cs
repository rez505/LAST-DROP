using UnityEngine;

[RequireComponent(typeof(PlayerController))]
public class BlockImpact : MonoBehaviour
{
    public Color color = new Color(0.4f, 0.8f, 1f, 1f);
    public float height = 0.8f;
    public float forward = 0.7f;
    public float shake = 0.3f;

    PlayerController player;
    ParticleSystem sparks;
    LineRenderer ring;
    Light flash;
    float lastHit;
    float age = 10f;

    void Start()
    {
        player = GetComponent<PlayerController>();
        lastHit = player.LastBlockHitTime;
        Material material = new Material(Shader.Find("Sprites/Default"));

        var go = new GameObject("BlockSparks");
        sparks = go.AddComponent<ParticleSystem>();
        sparks.Stop();
        var main = sparks.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = 0.8f;
        var emission = sparks.emission;
        emission.enabled = false;
        var particleRenderer = go.GetComponent<ParticleSystemRenderer>();
        particleRenderer.material = material;
        // Kéo dài hạt theo hướng bay thành tia lửa
        particleRenderer.renderMode = ParticleSystemRenderMode.Stretch;
        particleRenderer.velocityScale = 0.08f;

        ring = new GameObject("BlockRing").AddComponent<LineRenderer>();
        ring.material = material;
        ring.loop = true;
        ring.positionCount = 32;
        ring.enabled = false;

        flash = new GameObject("BlockFlash").AddComponent<Light>();
        flash.type = LightType.Point;
        flash.range = 6f;
        flash.intensity = 0f;
    }

    void LateUpdate()
    {
        Vector3 point = transform.position + Vector3.up * height + transform.forward * forward;

        // Khiên vừa đỡ trúng (đòn thường, lao húc, dậm đất, cầu lửa...)
        if (player.LastBlockHitTime > lastHit)
        {
            lastHit = player.LastBlockHitTime;
            age = 0f;
            Burst(point);
            CameraController.Shake(shake);
        }

        age += Time.deltaTime;
        float k = age / 0.3f;
        ring.enabled = k < 1f;
        flash.color = color;
        flash.transform.position = point;
        flash.intensity = k < 1f ? 12f * (1f - k) : 0f;
        if (k >= 1f) return;

        // Vòng sóng lan ra trên mặt khiên
        Color c = Color.Lerp(Color.white, color, k);
        c.a = 1f - k;
        ring.startColor = ring.endColor = c;
        ring.widthMultiplier = 0.18f * (1f - k);
        float radius = Mathf.Lerp(0.3f, 1.8f, k);
        for (int i = 0; i < 32; i++)
        {
            float a = i * Mathf.PI * 2f / 32f;
            ring.SetPosition(i, point + (transform.right * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a)) * radius);
        }
    }

    void Burst(Vector3 point)
    {
        for (int i = 0; i < 40; i++)
        {
            Vector2 spread = Random.insideUnitCircle;
            var p = new ParticleSystem.EmitParams();
            p.position = point;
            p.velocity = (transform.right * spread.x + Vector3.up * spread.y + transform.forward * 0.6f)
                * Random.Range(4f, 9f);
            p.startColor = Color.Lerp(color, new Color(1f, 0.9f, 0.4f), Random.value);
            p.startSize = Random.Range(0.05f, 0.14f);
            p.startLifetime = Random.Range(0.2f, 0.45f);
            sparks.Emit(p, 1);
        }
    }

    // Chữ "ĐỠ!" nảy lên
    void OnGUI()
    {
        if (age > 0.6f || Camera.main == null) return;
        Vector3 screen = Camera.main.WorldToScreenPoint(transform.position + Vector3.up * (1.6f + age));
        if (screen.z <= 0) return;

        float s = Screen.height / 1080f;
        var style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            fontSize = Mathf.RoundToInt(48 * s)
        };
        style.normal.textColor = new Color(color.r, color.g, color.b, 1f - age / 0.6f);
        GUI.Label(new Rect(screen.x - 200 * s, Screen.height - screen.y - 40 * s, 400 * s, 80 * s), Time.time - player.LastPerfectTime < 0.7f ? "HOÀN HẢO!" : "ĐỠ!", style);
    }
}