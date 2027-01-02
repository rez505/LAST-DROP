using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(PlayerController))]
public class EndScreen : MonoBehaviour
{
    [Header("Hình (dùng lại bộ hình menu tạm dừng)")]
    public Texture2D panelImage;
    public Texture2D titleImage;
    public Texture2D restartImage, quitImage;

    [Header("Âm thanh")]
    public AudioClip winSound;
    public AudioClip loseSound;

    public string mainMenuScene = "MainMenu";
    public float autoReturnTime = 10f; // tự về menu sau ngần này giây, 0 = tắt

    public float delay = 2.5f; // đợi animation xong mới hiện bảng

    [Header("Camera khi thắng")]
    public float zoomDistance = 2.5f;
    public float zoomTime = 1.5f;
    public float faceHeight = 0.9f;

    Transform cam;
    Vector3 startOffset, startLook;
    float winTime;

    PlayerController player;
    bool ended, won, shown;
    float showTime, appearedAt, playTime;

    void Start() => player = GetComponent<PlayerController>();

    void Update()
    {
        if (!ended)
        {
            playTime += Time.deltaTime;
            if (player.Health <= 0) End(false);
            else if (BossDefeated()) End(true);
        }
        else if (!shown)
        {
            if (Time.unscaledTime >= showTime) Show();
        }
        else if (autoReturnTime > 0f && Time.unscaledTime - appearedAt >= autoReturnTime)
            ToMainMenu();
    }

    bool BossDefeated()
    {
        foreach (BossAI boss in FindObjectsByType<BossAI>())
        {
            EnemyAI enemy = boss.GetComponent<EnemyAI>();
            if (enemy.didStart && enemy.IsDead) return true;
        }
        return false;
    }

    void End(bool win)
    {
        ended = true;
        won = win;
        showTime = Time.unscaledTime + delay;

        // Không cho bảng lên cấp hay menu tạm dừng chen vào
        if (TryGetComponent(out LevelSystem levels)) levels.enabled = false;
        if (TryGetComponent(out PauseMenu pause)) pause.enabled = false;
        if (win)
        {
            player.Win();
            HideGameUI();
            StartZoom();
        }
    }

    // Ẩn thanh máu, nút kỹ năng và các UI trong trận
    void HideGameUI()
    {
        if (TryGetComponent(out PlayerHUD hud)) hud.enabled = false;
        if (TryGetComponent(out SkillUI skills)) skills.enabled = false;
        if (TryGetComponent(out HealSystem heal)) heal.enabled = false;

        // Quái còn sót, mini boss và dòng "Quái còn lại"
        foreach (EnemyAI enemy in FindObjectsByType<EnemyAI>()) enemy.enabled = false;
        foreach (MiniBoss mini in FindObjectsByType<MiniBoss>()) mini.enabled = false;
        foreach (BattleArena arena in FindObjectsByType<BattleArena>()) arena.enabled = false;
    }

    void StartZoom()
    {
        if (Camera.main == null) return;
        cam = Camera.main.transform;

        CameraController controller = cam.GetComponent<CameraController>();
        if (controller != null) controller.enabled = false;

        Vector3 head = player.transform.position + Vector3.up * faceHeight;
        startOffset = cam.position - head;
        startLook = cam.position + cam.forward * startOffset.magnitude;
        winTime = Time.unscaledTime;
    }

    // Xoay vòng ra trước mặt rồi zoom vào
    void LateUpdate()
    {
        if (!won || cam == null) return;
        float k = Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - winTime) / zoomTime);

        Transform body = player.transform;
        Vector3 head = body.position + Vector3.up * faceHeight;
        Vector3 front = body.forward * zoomDistance + Vector3.up * 0.3f;
        cam.position = head + Vector3.Slerp(startOffset, front, k);

        // Nhìn hơi lệch để nhân vật nằm bên trái, chừa chỗ cho bảng
        Vector3 look = head - body.right * 0.6f;
        cam.rotation = Quaternion.LookRotation(Vector3.Lerp(startLook, look, k) - cam.position);
    }

    void Show()
    {
        shown = true;
        appearedAt = Time.unscaledTime;
        Time.timeScale = 0f;
        player.enabled = false;
        if (TryGetComponent(out HealSystem heal)) heal.enabled = false;

        CameraController cameraController = FindAnyObjectByType<CameraController>();
        if (cameraController != null) cameraController.enabled = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        AudioClip clip = won ? winSound : loseSound;
        if (clip != null)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.PlayOneShot(clip);
        }
    }

    void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    void ToMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuScene);
    }

    void OnGUI()
    {
        if (!shown) return;
        GUI.depth = -30;
        float s = Screen.height / 1080f;
        float k = Mathf.Clamp01((Time.unscaledTime - appearedAt) * 2.5f); // hiện dần

        Color accent = won ? new Color(1f, 0.82f, 0.25f) : new Color(1f, 0.3f, 0.3f);
        Fill(new Rect(0, 0, Screen.width, Screen.height),
            won ? new Color(0.1f, 0.07f, 0f, 0.2f * k) : new Color(0.12f, 0f, 0f, 0.75f * k));

        float top = (200f + (1f - k) * 80f) * s; // bảng trượt lên
        float center = won ? Screen.width * 0.74f : Screen.width / 2f; // thắng thì bảng nằm bên phải
        Rect panel = new Rect(center - 280 * s, top, 560 * s, 660 * s);
        if (panelImage != null) GUI.DrawTexture(panel, panelImage);
        else Fill(panel, new Color(0.11f, 0.1f, 0.2f));

        Rect ribbon = new Rect(center - 240 * s, top - 30 * s, 480 * s, 110 * s);
        if (titleImage != null) GUI.DrawTexture(ribbon, titleImage);

        Label(ribbon, won ? "CHIẾN THẮNG" : "THẤT BẠI", 56 * s, Color.white);
        Label(new Rect(panel.x, top + 110 * s, panel.width, 100 * s), won ? "★ ★ ★" : "☠", 80 * s, accent);
        Label(new Rect(panel.x, top + 220 * s, panel.width, 50 * s),
            won ? "Bạn đã hạ được trùm quái!" : "Bạn đã gục ngã...", 32 * s, Color.white);

        string time = Mathf.FloorToInt(playTime / 60f) + ":" + Mathf.FloorToInt(playTime % 60f).ToString("00");
        string info = "Thời gian " + time;
        if (TryGetComponent(out LevelSystem levels)) info += "   •   Cấp " + levels.level;
        Label(new Rect(panel.x, top + 280 * s, panel.width, 50 * s), info, 30 * s, accent);

        if (Button(panel, 370, "CHƠI LẠI", restartImage, s)) Restart();
        if (Button(panel, 480, "MENU CHÍNH", quitImage, s)) ToMainMenu();

        if (autoReturnTime > 0f)
        {
            int left = Mathf.CeilToInt(autoReturnTime - (Time.unscaledTime - appearedAt));
            Label(new Rect(panel.x, top + 580 * s, panel.width, 40 * s),
                "Tự về menu sau " + Mathf.Max(left, 0) + " giây", 24 * s, Color.gray);
        }
    }

    bool Button(Rect panel, float y, string text, Texture2D image, float s)
    {
        Rect rect = new Rect(panel.x + 90 * s, panel.y + y * s, panel.width - 180 * s, 86 * s);
        Rect drawn = rect;
        if (rect.Contains(Event.current.mousePosition))
            drawn = new Rect(rect.x - 10 * s, rect.y - 4 * s, rect.width + 20 * s, rect.height + 8 * s);

        if (image != null) GUI.DrawTexture(drawn, image);
        else Fill(drawn, new Color(0.3f, 0.3f, 0.5f));
        Label(drawn, text, 36 * s, Color.white);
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