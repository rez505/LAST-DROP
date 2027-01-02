using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    public string gameScene = "GamePlay";

    [Header("Hình menu")]
    public Texture2D backgroundImage;
    public Texture2D logoImage;
    public Texture2D panelImage;
    public Texture2D playImage, guideImage, quitImage, backImage;

    [Header("Camera lượn nhẹ (để trống thì đứng yên)")]
    public Transform focus;          // điểm camera nhìn quanh
    public float orbitSpeed = 4f;    // độ mỗi giây

    bool guide;
    float openedAt;

    void Start()
    {
        // Trả game về trạng thái bình thường khi quay lại từ trận đấu
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        openedAt = Time.unscaledTime;
    }

    void Update()
    {
        if (focus != null && Camera.main != null)
            Camera.main.transform.RotateAround(focus.position, Vector3.up, orbitSpeed * Time.deltaTime);
    }

    void Play() => SceneManager.LoadScene(gameScene);

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void OnGUI()
    {
        if (backgroundImage != null)
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), backgroundImage, ScaleMode.ScaleAndCrop);

        float s = Screen.height / 1080f;
        float k = Mathf.Clamp01((Time.unscaledTime - openedAt) * 2f);

        Fill(new Rect(0, 0, 760 * s, Screen.height), new Color(0.03f, 0.03f, 0.1f, 0.55f));
        float x = (30f - (1f - k) * 500f) * s; // trượt vào từ bên trái

        float bob = Mathf.Sin(Time.unscaledTime * 2f) * 6f * s; // logo bồng bềnh
        if (logoImage != null) GUI.DrawTexture(new Rect(x, 60 * s + bob, 700 * s, 320 * s), logoImage);
        else Label(new Rect(x, 150 * s, 700 * s, 150 * s), "LAST DROP", 100 * s, new Color(1f, 0.7f, 0.2f));

        if (guide)
        {
            DrawGuide(x, s);
            return;
        }

        if (Button(x + 160 * s, 450 * s, "BẮT ĐẦU", playImage, s)) Play();
        if (Button(x + 160 * s, 570 * s, "HƯỚNG DẪN", guideImage, s)) guide = true;
        if (Button(x + 160 * s, 690 * s, "THOÁT", quitImage, s)) Quit();
    }

    void DrawGuide(float x, float s)
    {
        Rect panel = new Rect(x + 70 * s, 390 * s, 560 * s, 660 * s);
        if (panelImage != null) GUI.DrawTexture(panel, panelImage);
        else Fill(panel, new Color(0.11f, 0.1f, 0.2f));

        string[,] keys = {
            { "WASD", "Di chuyển" }, { "Space", "Nhảy" }, { "Chuột trái", "Đánh (giữ để xoay)" },
            { "E", "Giơ khiên" }, { "Shift / Chuột phải", "Né và chạy nhanh" },
            { "Q", "Tuyệt kỹ" }, { "F", "Uống bình máu" }, { "Esc", "Tạm dừng" } };

        for (int i = 0; i < keys.GetLength(0); i++)
        {
            float y = panel.y + (50 + i * 56) * s;
            Label(new Rect(panel.x + 50 * s, y, 230 * s, 50 * s), keys[i, 0], 26 * s, new Color(1f, 0.82f, 0.3f));
            Label(new Rect(panel.x + 270 * s, y, 250 * s, 50 * s), keys[i, 1], 26 * s, Color.white);
        }

        if (Button(panel.x + 90 * s, panel.y + 530 * s, "QUAY LẠI", backImage, s)) guide = false;
    }

    bool Button(float x, float y, string text, Texture2D image, float s)
    {
        Rect rect = new Rect(x, y, 380 * s, 86 * s);
        Rect drawn = rect;
        if (rect.Contains(Event.current.mousePosition))
            drawn = new Rect(rect.x - 12 * s, rect.y - 5 * s, rect.width + 24 * s, rect.height + 10 * s);

        if (image != null) GUI.DrawTexture(drawn, image);
        else Fill(drawn, new Color(0.3f, 0.3f, 0.5f));
        Label(new Rect(drawn.x + 30 * s, drawn.y, drawn.width - 30 * s, drawn.height), text, 34 * s, Color.white);
        return GUI.Button(rect, GUIContent.none, GUIStyle.none);
    }

    void Label(Rect rect, string text, float size, Color color)
    {
        var style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            fontSize = Mathf.RoundToInt(size)
        };
        style.normal.textColor = style.hover.textColor = color;
        GUI.Label(rect, text, style);
    }

    void Fill(Rect rect, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
}