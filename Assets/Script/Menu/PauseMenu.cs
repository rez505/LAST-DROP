using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(PlayerController))]
public class PauseMenu : MonoBehaviour
{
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
        Fill(panel, new Color(0.94f, 0.76f, 0.35f));
        Fill(new Rect(panel.x + 6 * s, panel.y + 6 * s, panel.width - 12 * s, panel.height - 12 * s),
            new Color(0.11f, 0.1f, 0.2f));

        var title = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            fontSize = Mathf.RoundToInt(60 * s)
        };
        title.normal.textColor = new Color(1f, 0.82f, 0.3f);
        GUI.Label(new Rect(panel.x, panel.y + 30 * s, panel.width, 90 * s), "TẠM DỪNG", title);

        if (Button(panel, 160, "TIẾP TỤC", s)) StartCoroutine(Resume());
        if (Button(panel, 270, "CHƠI LẠI", s)) Restart();
        if (Button(panel, 380, "THOÁT", s)) Quit();

        // Thanh chỉnh âm lượng chung
        title.fontSize = Mathf.RoundToInt(28 * s);
        title.normal.textColor = Color.white;
        GUI.Label(new Rect(panel.x, panel.y + 490 * s, panel.width, 44 * s),
            "Âm lượng: " + Mathf.RoundToInt(AudioListener.volume * 100) + "%", title);
        AudioListener.volume = GUI.HorizontalSlider(
            new Rect(panel.x + 90 * s, panel.y + 560 * s, panel.width - 180 * s, 30 * s),
            AudioListener.volume, 0f, 1f);
    }

    bool Button(Rect panel, float y, string text, float s)
    {
        var style = new GUIStyle(GUI.skin.button)
        {
            fontStyle = FontStyle.Bold,
            fontSize = Mathf.RoundToInt(36 * s)
        };
        return GUI.Button(new Rect(panel.x + 90 * s, panel.y + y * s, panel.width - 180 * s, 86 * s), text, style);
    }

    void Fill(Rect rect, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
}
