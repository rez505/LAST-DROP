using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(PlayerController))]
public class PauseMenu : MonoBehaviour
{
    [Header("Hình menu (để trống thì dùng giao diện đơn giản)")]
    public Texture2D panelImage;
    public Texture2D titleImage;
    public Texture2D resumeImage, restartImage, quitImage;

    PlayerController player;
    HealSystem heal;
    CameraController cameraController;
    bool paused;

    void Start()
    {
        player = GetComponent<PlayerController>();
        heal = GetComponent<HealSystem>();
        cameraController = FindAnyObjectByType<CameraController>();
    }

    void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape)) return;

        if (paused) StartCoroutine(Resume());
        // Không mở khi đang chọn buff hoặc đang quay chậm
        else if (Time.timeScale >= 1f) Pause();
    }

    void Pause()
    {
        paused = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        SetControls(false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    IEnumerator Resume()
    {
        paused = false;
        yield return null; // đợi hết khung hình để camera không nhận lại phím Esc
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SetControls(true);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void SetControls(bool on)
    {
        player.enabled = on;
        if (heal != null) heal.enabled = on;
        if (cameraController != null) cameraController.enabled = on;
    }

    void Restart()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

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
        if (!paused) return;
        GUI.depth = -20; // vẽ đè lên mọi UI khác
        float s = Screen.height / 1080f;

        Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0f, 0f, 0.05f, 0.7f));
        Rect panel = new Rect(Screen.width / 2f - 280 * s, 200 * s, 560 * s, 660 * s);
        if (panelImage != null) GUI.DrawTexture(panel, panelImage);
        else Fill(panel, new Color(0.11f, 0.1f, 0.2f));

        Rect ribbon = new Rect(Screen.width / 2f - 240 * s, 170 * s, 480 * s, 110 * s);
        if (titleImage != null) GUI.DrawTexture(ribbon, titleImage);

        var title = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            fontSize = Mathf.RoundToInt(60 * s)
        };
        title.normal.textColor = new Color(1f, 0.93f, 0.65f);
        GUI.Label(ribbon, "TẠM DỪNG", title);

        if (Button(panel, 160, "TIẾP TỤC", resumeImage, s)) StartCoroutine(Resume());
        if (Button(panel, 270, "CHƠI LẠI", restartImage, s)) Restart();
        if (Button(panel, 380, "THOÁT", quitImage, s)) Quit();

        // Thanh chỉnh âm lượng chung
        title.fontSize = Mathf.RoundToInt(28 * s);
        title.normal.textColor = Color.white;
        GUI.Label(new Rect(panel.x, panel.y + 490 * s, panel.width, 44 * s),
            "Âm lượng: " + Mathf.RoundToInt(AudioListener.volume * 100) + "%", title);
        AudioListener.volume = GUI.HorizontalSlider(
            new Rect(panel.x + 90 * s, panel.y + 560 * s, panel.width - 180 * s, 30 * s),
            AudioListener.volume, 0f, 1f);
    }

    bool Button(Rect panel, float y, string text, Texture2D image, float s)
    {
        Rect rect = new Rect(panel.x + 90 * s, panel.y + y * s, panel.width - 180 * s, 86 * s);
        var style = new GUIStyle(image != null ? GUI.skin.label : GUI.skin.button)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            fontSize = Mathf.RoundToInt(36 * s)
        };
        if (image == null) return GUI.Button(rect, text, style);

        // Rê chuột vào thì nút phóng to
        Rect shown = rect;
        if (rect.Contains(Event.current.mousePosition))
            shown = new Rect(rect.x - 10 * s, rect.y - 4 * s, rect.width + 20 * s, rect.height + 8 * s);

        GUI.DrawTexture(shown, image);
        style.normal.textColor = style.hover.textColor = Color.white;
        GUI.Label(new Rect(shown.x + 30 * s, shown.y, shown.width - 30 * s, shown.height), text, style);
        return GUI.Button(rect, GUIContent.none, GUIStyle.none);
    }

    void Fill(Rect rect, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
}