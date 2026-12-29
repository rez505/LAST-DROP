using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(PlayerController))]
public class LevelSystem : MonoBehaviour
{
    public int level = 1;
    public int maxLevel = 10;
    public int firstLevelXp = 60;   // kinh nghiệm cho cấp đầu
    public int xpGrowth = 30;       // mỗi cấp cần thêm
    [Header("Âm thanh (kéo file vào)")]
    public AudioClip levelUpSound;
    public AudioClip pickSound;
    [Range(0f, 1f)] public float volume = 0.8f;

    AudioSource audioSource;

    class Buff
    {
        public string name, description;
        public Texture2D icon;
        public int max, taken;
        public Action apply;
    }

    static LevelSystem instance;
    PlayerController player;
    HealSystem heal;
    PlayerHUD hud;
    CameraController cameraController;
    readonly List<Buff> buffs = new List<Buff>();
    readonly List<Buff> choices = new List<Buff>();
    int xp, pending;
    float readyTime;
    bool choosing;

    int XpNeeded => firstLevelXp + (level - 1) * xpGrowth;

    void Start()
    {
        instance = this;
        // Ô nào để trống thì thử tìm trong thư mục Resources
        if (levelUpSound == null) levelUpSound = Resources.Load<AudioClip>("levelup");
        if (pickSound == null) pickSound = Resources.Load<AudioClip>("buff_pick");
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        if (levelUpSound == null || pickSound == null)
            Debug.LogWarning("LevelSystem: chưa gán Level Up Sound hoặc Pick Sound");
        player = GetComponent<PlayerController>();
        heal = GetComponent<HealSystem>();
        hud = GetComponent<PlayerHUD>();
        cameraController = FindAnyObjectByType<CameraController>();

        // Tên, mô tả, số lần tối đa, tác dụng
        Add("Thể lực", "+15 máu tối đa và hồi 15 máu", 4, () => { player.maxHealth += 15; player.Heal(15); });
        Add("Mài kiếm", "+2 sát thương đánh thường", 5, () => player.attackDamage += 2);
        Add("Khiên dày", "+10 độ bền khiên", 3, () => player.shieldMax += 10);
        Add("Chân nhanh", "+5% tốc độ di chuyển", 3, () => { player.walkSpeed *= 1.05f; player.sprintSpeed *= 1.05f; });
        Add("Thân pháp", "Né hồi nhanh hơn 0.1 giây", 3, () => player.dodgeCooldown -= 0.1f);
        Add("Tập trung", "Chiêu Q hồi nhanh hơn 0.7 giây", 3, () => player.skillCooldown -= 0.7f);
        Add("Lốc kiếm", "Xoay kiếm hồi nhanh hơn 0.4 giây", 3, () => player.spinCooldown -= 0.4f);
        Add("Dư chấn", "+8 sát thương vụ nổ chiêu Q", 3, () => player.explosionDamage += 8);
        if (heal != null)
        {
            Add("Túi thuốc", "+1 bình máu", 3, () => heal.potions++);
            Add("Thuốc đặc", "Bình máu hồi thêm 8", 3, () => heal.potionHeal += 8);
        }
    }

    void Add(string name, string description, int max, Action apply)
    {
        // Hình nằm trong thư mục Resources, tự nạp theo tên
        string[] names = { "Thể lực", "Mài kiếm", "Khiên dày", "Chân nhanh", "Thân pháp",
            "Tập trung", "Lốc kiếm", "Dư chấn", "Túi thuốc", "Thuốc đặc" };
        string[] files = { "buff_hp", "buff_sword", "buff_shield", "buff_speed", "buff_dodge",
            "buff_skill", "buff_spin", "buff_boom", "buff_potion", "buff_heal" };
        int index = System.Array.IndexOf(names, name);
        Texture2D icon = index >= 0 ? Resources.Load<Texture2D>(files[index]) : null;

        buffs.Add(new Buff { name = name, description = description, max = max, apply = apply, icon = icon });
    }

    // EnemyAI gọi khi quái chết
    public static void Gain(int amount)
    {
        if (instance != null) instance.GainXp(amount);
    }

    void GainXp(int amount)
    {
        if (level >= maxLevel) return;
        xp += amount;
        while (level < maxLevel && xp >= XpNeeded)
        {
            xp -= XpNeeded;
            level++;
            pending++;
            readyTime = Time.unscaledTime + 0.6f;
        }
    }

    void Update()
    {
        if (hud != null) hud.level = level;

        if (!choosing)
        {
            // Đợi chiêu Q và quay chậm kết thúc rồi mới mở bảng
            if (pending > 0 && Time.unscaledTime >= readyTime && player.Health > 0
                && !player.IsUsingSkill && Time.timeScale >= 1f)
                Open();
            return;
        }

        for (int i = 0; i < choices.Count; i++)
            if (Input.GetKeyDown(KeyCode.Alpha1 + i)) { Pick(choices[i]); return; }
    }

    void Open()
    {
        // Lấy ngẫu nhiên 3 buff chưa đạt tối đa
        List<Buff> pool = buffs.FindAll(b => b.taken < b.max);
        choices.Clear();
        while (choices.Count < 3 && pool.Count > 0)
        {
            int i = UnityEngine.Random.Range(0, pool.Count);
            choices.Add(pool[i]);
            pool.RemoveAt(i);
        }
        if (choices.Count == 0) { pending = 0; return; }

        choosing = true;
        SetPaused(true);
        if (levelUpSound != null) audioSource.PlayOneShot(levelUpSound, volume);
    }

    void Pick(Buff buff)
    {
        buff.taken++;
        buff.apply();
        if (pickSound != null) audioSource.PlayOneShot(pickSound, volume);
        pending--;
        choosing = false;
        readyTime = Time.unscaledTime + 0.3f;
        SetPaused(false);
    }

    void SetPaused(bool paused)
    {
        Time.timeScale = paused ? 0f : 1f;
        // Tắt điều khiển để bấm chuột không thành đánh
        player.enabled = !paused;
        if (heal != null) heal.enabled = !paused;
        if (cameraController != null) cameraController.enabled = !paused;
        Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = paused;
    }

    void OnDestroy()
    {
        if (choosing) Time.timeScale = 1f;
    }

    void OnGUI()
    {
        float s = Screen.height / 1080f;

        // Thanh kinh nghiệm dưới khung máu
        Rect bar = new Rect(30 * s, 152 * s, 520 * s, 8 * s);
        Fill(bar, new Color(0f, 0f, 0f, 0.6f));
        bar.width *= level >= maxLevel ? 1f : (float)xp / XpNeeded;
        Fill(bar, new Color(1f, 0.82f, 0.25f));

        if (!choosing) return;
        GUI.depth = -10; // vẽ đè lên UI khác
        Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0f, 0f, 0.05f, 0.75f));

        var style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            wordWrap = true
        };
        Label(new Rect(0, 200 * s, Screen.width, 90 * s), "LÊN CẤP " + level + "!", 64 * s,
            new Color(1f, 0.82f, 0.25f), style);

        float w = 380 * s, gap = 40 * s;
        float x = (Screen.width - (w * choices.Count + gap * (choices.Count - 1))) / 2f;
        for (int i = 0; i < choices.Count; i++)
        {
            Buff buff = choices[i];
            Rect card = new Rect(x + i * (w + gap), 320 * s, w, 440 * s);
            bool hover = card.Contains(Event.current.mousePosition);
            if (hover) // ô đang chọn phóng to và sáng viền
            {
                card = new Rect(card.x - 14 * s, card.y - 20 * s, card.width + 28 * s, card.height + 40 * s);
                Fill(new Rect(card.x - 6 * s, card.y - 6 * s, card.width + 12 * s, card.height + 12 * s),
                    new Color(1f, 0.85f, 0.3f, 0.6f));
            }

            Texture2D frame = Resources.Load<Texture2D>("card");
            if (frame != null) GUI.DrawTexture(card, frame);
            else Fill(card, new Color(0.1f, 0.11f, 0.2f));

            float cx = card.center.x, top = card.y;
            if (buff.icon != null) GUI.DrawTexture(new Rect(cx - 80 * s, top + 40 * s, 160 * s, 160 * s), buff.icon);

            Label(new Rect(card.x, top + 210 * s, card.width, 60 * s), buff.name, 42 * s, Color.white, style);
            Label(new Rect(card.x + 35 * s, top + 272 * s, card.width - 70 * s, 90 * s), buff.description, 28 * s,
                new Color(0.7f, 0.95f, 0.7f), style);

            // Chấm vàng: số lần đã chọn
            float dot = 18 * s, start = cx - (buff.max * dot * 1.6f) / 2f;
            for (int d = 0; d < buff.max; d++)
                Fill(new Rect(start + d * dot * 1.6f, top + card.height - 82 * s, dot, dot),
                    d < buff.taken ? new Color(1f, 0.82f, 0.25f) : new Color(1f, 1f, 1f, 0.2f));

            Label(new Rect(card.x, top + card.height - 56 * s, card.width, 40 * s), "Phím " + (i + 1), 24 * s,
                Color.gray, style);

            if (GUI.Button(card, GUIContent.none, GUIStyle.none))
            {
                Pick(buff);
                return;
            }
        }
    }

    void Label(Rect rect, string text, float size, Color color, GUIStyle style)
    {
        style.fontSize = Mathf.RoundToInt(size);
        style.normal.textColor = color;
        GUI.Label(rect, text, style);
    }

    void Fill(Rect rect, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
}