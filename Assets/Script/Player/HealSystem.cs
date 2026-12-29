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
    Texture2D potionIcon;

    [Header("Cầu máu rơi từ quái (đang tắt)")]
    public bool enableOrbs = false;
    [Range(0f, 1f)] public float dropChance = 0.4f;
    public int orbHeal = 25;

    static HealSystem instance;
    readonly List<Transform> orbs = new List<Transform>();
    PlayerController player;
    Material material;
    float nextPotionTime, healFlash;
    AudioSource audioSource;

    void Start()
    {
        instance = this;
        potionIcon = Resources.Load<Texture2D>("potion");
        player = GetComponent<PlayerController>();
        material = new Material(Shader.Find("Sprites/Default"));
        material.color = new Color(0.3f, 1f, 0.4f, 0.9f);
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
    }

    // EnemyAI gọi khi quái chết
    public static void Drop(Vector3 position, bool guaranteed = false)
    {
        if (instance == null || !instance.enableOrbs || (!guaranteed && Random.value > instance.dropChance)) return;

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

        for (int i = orbs.Count - 1; i >= 0; i--)
        {
            Transform orb = orbs[i];
            orb.localScale = Vector3.one * (0.4f + Mathf.Sin(Time.time * 5f) * 0.05f);

            Vector3 toPlayer = transform.position + Vector3.up * 0.6f - orb.position;
            float distance = toPlayer.magnitude;

            // Lại gần thì cầu bị hút về (đầy máu thì để đó)
            if (!hurt || distance > 3f) continue;
            orb.position = Vector3.MoveTowards(orb.position, orb.position + toPlayer, 8f * Time.deltaTime);
            if (distance < 0.6f)
            {
                Apply(orbHeal);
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

        // Ô bình máu nằm bên trái các nút kỹ năng
        float size = 120 * s;
        Rect box = new Rect(Screen.width - (size * 4 + 60 * s) - 40 * s - size - 40 * s,
            Screen.height - size - 70 * s, size, size);

        GUI.color = new Color(0.25f, 0.05f, 0.1f, 0.85f);
        GUI.DrawTexture(box, Texture2D.whiteTexture);
        GUI.color = potions > 0 ? Color.white : new Color(0.35f, 0.35f, 0.35f);
        if (potionIcon != null) GUI.DrawTexture(box, potionIcon);
        GUI.color = Color.white;

        var style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            fontSize = Mathf.RoundToInt(44 * s)
        };
        style.normal.textColor = Color.white;

        float left = nextPotionTime - Time.time;
        if (left > 0f) // lớp tối rút dần khi đang hồi
        {
            float h = size * left / potionCooldown;
            GUI.color = new Color(0f, 0f, 0f, 0.7f);
            GUI.DrawTexture(new Rect(box.x, box.yMax - h, size, h), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(box, left.ToString("0.0"), style);
        }

        style.fontSize = Mathf.RoundToInt(36 * s);
        GUI.Label(new Rect(box.xMax - 60 * s, box.yMax - 48 * s, 60 * s, 48 * s), "x" + potions, style);
        style.fontSize = Mathf.RoundToInt(22 * s);
        GUI.Label(new Rect(box.x, box.yMax, size, 34 * s), "F", style);

        if (healFlash > 0f)
        {
            GUI.color = new Color(0.2f, 1f, 0.3f, 0.18f * healFlash);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
    }
}