using UnityEngine;

[RequireComponent(typeof(PlayerController))]
public class SkillUI : MonoBehaviour
{
    [Header("Icon (để trống cũng được)")]
    public Texture2D attackIcon;
    public Texture2D blockIcon;
    public Texture2D dodgeIcon;
    public Texture2D skillIcon;

    PlayerController player;

    void Start() => player = GetComponent<PlayerController>();

    void OnGUI()
    {
        float s = Screen.height / 1080f;
        float size = 120 * s, gap = 20 * s;
        float x = Screen.width - (size * 4 + gap * 3) - 40 * s;
        float y = Screen.height - size - 70 * s;

        DrawSkill(new Rect(x, y, size, size), attackIcon, "ĐÁNH", "Chuột trái",
            0f, 1f, player.IsAttacking, s);
        DrawSkill(new Rect(x + size + gap, y, size, size), blockIcon, "KHIÊN", "E",
            player.BlockCooldownLeft, player.blockCooldown, player.IsBlocking, s);
        DrawSkill(new Rect(x + (size + gap) * 2, y, size, size), dodgeIcon, "NÉ", "Shift/Chuột P",
            player.DodgeCooldownLeft, player.dodgeCooldown, player.IsDodging && !player.IsUsingSkill, s);
        DrawSkill(new Rect(x + (size + gap) * 3, y, size, size), skillIcon, "5 HIT", "Q",
            player.SkillCooldownLeft, player.skillCooldown, player.IsUsingSkill, s);
    }

    void DrawSkill(Rect r, Texture2D icon, string title, string key,
        float left, float total, bool active, float s)
    {
        // Nền: sáng lên khi đang dùng
        Fill(r, active ? new Color(1f, 0.75f, 0.2f, 0.9f) : new Color(0.1f, 0.15f, 0.25f, 0.85f));

        var style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            fontSize = Mathf.RoundToInt(28 * s)
        };
        style.normal.textColor = Color.white;

        if (icon != null) // chừa viền để thấy nút sáng vàng khi đang dùng
            GUI.DrawTexture(new Rect(r.x + 5 * s, r.y + 5 * s, r.width - 10 * s, r.height - 10 * s), icon);
        else GUI.Label(r, title, style);

        // Lớp tối rút dần và số giây còn lại
        if (left > 0f && total > 0f)
        {
            float h = r.height * Mathf.Clamp01(left / total);
            Fill(new Rect(r.x, r.yMax - h, r.width, h), new Color(0f, 0f, 0f, 0.7f));
            style.fontSize = Mathf.RoundToInt(44 * s);
            GUI.Label(r, left.ToString("0.0"), style);
        }

        style.fontSize = Mathf.RoundToInt(22 * s);
        GUI.Label(new Rect(r.x - 30 * s, r.yMax, r.width + 60 * s, 34 * s), key, style);
    }

    void Fill(Rect r, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
}