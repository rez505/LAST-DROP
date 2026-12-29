using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(PlayerController))]
public class HealSystem : MonoBehaviour
{
    [Header("Bình máu (phím F)")]
    public int potions = 3;
    public int maxPotions = 5;
    public int potionHeal = 40;
    public float potionCooldown = 3f;
    public AudioClip healSound;

    [Header("Cầu máu rơi từ quái")]
    [Range(0f, 1f)] public float dropChance = 0.4f;
    public int orbHeal = 25;
    public int storedOrbs = 0;      // cầu đang tích trong người
    public int maxStoredOrbs = 5;

    static HealSystem instance;
    readonly List<Transform> orbs = new List<Transform>();
    PlayerController player;
    Material material;
    float nextPotionTime, healFlash;
    AudioSource audioSource;

    void Start()
    {
        instance = this;
        player = GetComponent<PlayerController>();
        material = new Material(Shader.Find("Sprites/Default"));
        material.color = new Color(0.3f, 1f, 0.4f, 0.9f);
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
    }

    // EnemyAI gọi khi quái chết
    public static void Drop(Vector3 position, bool guaranteed = false)
    {
        if (instance == null || (!guaranteed && Random.value > instance.dropChance)) return;

        var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(orb.GetComponent<Collider>());
        orb.name = "HealOrb";
        orb.transform.position = position + Vector3.up * 0.6f;
        orb.transform.localScale = Vector3.one * 0.4f;
        orb.GetComponent<MeshRenderer>().sharedMaterial = instance.material;

        var light = orb.AddComponent<Light>();
        light.color = Color.green;
        light.range = 3f;
        light.intensity = 4f;
        instance.orbs.Add(orb.transform);
    }

    void Update()
    {
        healFlash = Mathf.MoveTowards(healFlash, 0f, Time.deltaTime * 2f);
        if (player.Health <= 0) return;

        bool hurt = player.Health < player.maxHealth;
        if (Input.GetKeyDown(KeyCode.F) && hurt && potions > 0 && Time.time >= nextPotionTime)
        {
            potions--;
            nextPotionTime = Time.time + potionCooldown;
            Apply(potionHeal);
        }

        // Bấm G dùng 1 cầu máu đã tích
        if (Input.GetKeyDown(KeyCode.G) && hurt && storedOrbs > 0)
        {
            storedOrbs--;
            Apply(orbHeal);
        }

        for (int i = orbs.Count - 1; i >= 0; i--)
        {
            Transform orb = orbs[i];
            orb.localScale = Vector3.one * (0.4f + Mathf.Sin(Time.time * 5f) * 0.05f);

            Vector3 toPlayer = transform.position + Vector3.up * 0.6f - orb.position;
            float distance = toPlayer.magnitude;

            // Lại gần thì cầu bị hút về (đầy máu mà kho cũng đầy thì để đó)
            bool canPick = hurt || storedOrbs < maxStoredOrbs;
            if (!canPick || distance > 3f) continue;
            orb.position = Vector3.MoveTowards(orb.position, orb.position + toPlayer, 8f * Time.deltaTime);
            if (distance < 0.6f)
            {
                if (player.Health < player.maxHealth) Apply(orbHeal);
                else
                {
                    storedOrbs++;
                    if (healSound != null) audioSource.PlayOneShot(healSound);
                }
                orbs.RemoveAt(i);
                Destroy(orb.gameObject);
            }
        }
    }

    void Apply(int amount)
    {
        player.Heal(amount);
        healFlash = 1f;
        if (healSound != null) audioSource.PlayOneShot(healSound);
    }

    void OnGUI()
    {
        float s = Screen.height / 1080f;

        // Ô bình máu, nằm dưới thanh máu
        Rect box = new Rect(30 * s, 80 * s, 260 * s, 44 * s);
        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.DrawTexture(box, Texture2D.whiteTexture);
        GUI.color = Color.white;

        var style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            fontSize = Mathf.RoundToInt(24 * s)
        };
        style.normal.textColor = potions > 0 ? Color.white : Color.gray;
        float left = nextPotionTime - Time.time;
        string status = left > 0f ? "  (" + left.ToString("0.0") + "s)" : "";
        GUI.Label(box, "[F] Bình máu x" + potions + status, style);

        // Ô cầu máu đã tích
        Rect orbBox = new Rect(30 * s, 130 * s, 260 * s, 44 * s);
        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.DrawTexture(orbBox, Texture2D.whiteTexture);
        GUI.color = Color.white;
        style.normal.textColor = storedOrbs > 0 ? Color.green : Color.gray;
        GUI.Label(orbBox, "[G] Cầu máu " + storedOrbs + "/" + maxStoredOrbs, style);

        if (healFlash > 0f)
        {
            GUI.color = new Color(0.2f, 1f, 0.3f, 0.18f * healFlash);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
    }
}