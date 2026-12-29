using UnityEngine;

[RequireComponent(typeof(PlayerController))]
public class PlayerHUD : MonoBehaviour
{
    public Texture2D portrait;
    public Texture2D frameImage;   // hp_frame.png
    public Texture2D heartImage;   // heart.png
    public int level = 1;
    public Color healthColor = new Color(0.86f, 0.25f, 0.36f);
    public Color shieldColor = new Color(0.35f, 0.7f, 1f);

    PlayerController player;
    float shown = 1f;   // thanh máu hiển thị
    float trail = 1f;   // vệt trắng tụt chậm khi mất máu

    void Start() => player = GetComponent<PlayerController>();

    void Update()
    {
        float percent = (float)player.Health / player.maxHealth;
        shown = Mathf.MoveTowards(shown, percent, Time.deltaTime * 2f);
        trail = shown > trail ? shown : Mathf.MoveTowards(trail, shown, Time.deltaTime * 0.35f);
    }

    void OnGUI()
    {
        float s = Screen.height / 1080f;
        Rect R(float x, float y, float w, float h) => new Rect(x * s, y * s, w * s, h * s);

        bool art = frameImage != null;
        if (art)
        {
            GUI.DrawTexture(R(20, 20, 540, 130), frameImage);
            // Chân dung nằm trong vòng tròn
            if (portrait != null)
                GUI.DrawTexture(R(28, 28, 122, 114), portrait, ScaleMode.ScaleAndCrop, true, 0f,
                    Color.white, 0f, 57 * s);
        }
        else
        {
            Box(R(20, 20, 540, 130), new Color(0.55f, 0.65f, 0.85f, 0.45f), 14 * s);
            if (portrait != null)
                GUI.DrawTexture(R(20, 20, 150, 130), portrait, ScaleMode.ScaleAndCrop, true);
            Box(R(166, 30, 120, 38), new Color(0.12f, 0.14f, 0.2f, 0.85f), 8 * s);
        }
        Text(R(166, 30, 120, 38), "Lv. " + level, 28 * s);

        // Thanh máu: viền, nền, vệt trắng, máu
        if (!art) Box(R(160, 74, 386, 46), new Color(1f, 1f, 1f, 0.9f), 10 * s);
        Rect bar = R(210, 78, 332, 38);
        Box(bar, new Color(0.2f, 0.08f, 0.12f, 0.95f), 6 * s);
        Fill(bar, trail, new Color(1f, 0.9f, 0.85f), 6 * s);
        Fill(bar, shown, healthColor, 6 * s);
        Fill(new Rect(bar.x, bar.y, bar.width, bar.height * 0.4f), shown,
            new Color(1f, 1f, 1f, 0.18f), 4 * s); // vệt bóng
        Text(bar, player.Health + " / " + player.maxHealth, 26 * s);

        // Trái tim
        if (heartImage != null) GUI.DrawTexture(R(164, 75, 46, 46), heartImage);
        else Text(R(160, 72, 50, 46), "♥", 40 * s, healthColor);

        // Thanh độ bền khiên
        Rect shield = R(210, 126, 280, 12);
        Box(shield, new Color(0f, 0f, 0f, 0.6f), 5 * s);
        Fill(shield, player.ShieldPercent,
            player.ShieldBroken ? Color.gray : shieldColor, 5 * s);
    }

    void Box(Rect rect, Color color, float radius)
    {
        GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, radius);
    }

    void Fill(Rect rect, float percent, Color color, float radius)
    {
        rect.width *= Mathf.Clamp01(percent);
        if (rect.width >= 1f) Box(rect, color, radius);
    }

    void Text(Rect rect, string text, float size, Color? color = null)
    {
        var style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            fontSize = Mathf.RoundToInt(size)
        };
        style.normal.textColor = new Color(0f, 0f, 0f, 0.6f);
        GUI.Label(new Rect(rect.x + 2, rect.y + 2, rect.width, rect.height), text, style);
        style.normal.textColor = color ?? Color.white;
        GUI.Label(rect, text, style);
    }
}
