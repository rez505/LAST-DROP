using UnityEngine;

[RequireComponent(typeof(PlayerController))]
public class BloodEffect : MonoBehaviour
{
    public Material bloodMaterial;
    public Color color = new Color(0.7f, 0f, 0f, 1f);
    public int amount = 20;
    public float size = 0.12f;
    public float height = 0.7f;
    public bool screenFlash = true;

    PlayerController player;
    ParticleSystem blood;
    int lastHealth;
    float flash;

    void Start()
    {
        player = GetComponent<PlayerController>();
        lastHealth = player.Health;
        if (bloodMaterial == null) return;

        GameObject go = new GameObject("Blood");
        go.transform.SetParent(transform, false);
        blood = go.AddComponent<ParticleSystem>();
        blood.Stop();

        var main = blood.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = 1.5f;
        var emission = blood.emission;
        emission.enabled = false;
        go.GetComponent<ParticleSystemRenderer>().material = bloodMaterial;
    }

    void LateUpdate()
    {
        flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 2.5f);

        // Chỉ chạy khi máu giảm (đỡ hoặc né được thì không)
        if (player.Health < lastHealth)
        {
            flash = 1f;
            if (blood != null) Splash();
        }
        lastHealth = player.Health;
    }

    void Splash()
    {
        for (int i = 0; i < amount; i++)
        {
            var p = new ParticleSystem.EmitParams();
            p.position = transform.position + Vector3.up * height;
            p.velocity = Random.insideUnitSphere * 2.5f + Vector3.up * 1.5f;
            p.startSize = size * Random.Range(0.5f, 1.3f);
            p.startLifetime = Random.Range(0.25f, 0.55f);
            p.startColor = color;
            blood.Emit(p, 1);
        }
    }

    // Viền đỏ quanh màn hình
    void OnGUI()
    {
        if (!screenFlash || flash <= 0f) return;
        float w = Screen.width, h = Screen.height, edge = h * 0.06f;

        GUI.color = new Color(color.r, color.g, color.b, 0.5f * flash);
        GUI.DrawTexture(new Rect(0, 0, w, edge), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(0, h - edge, w, edge), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(0, edge, edge, h - edge * 2), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(w - edge, edge, edge, h - edge * 2), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
}
