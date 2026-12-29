using UnityEngine;

// Khu chiến đấu tự gắn script này vào quái được chọn làm mini boss
public class MiniBoss : MonoBehaviour
{
    [Header("Chiêu Cuồng Phong")]
    public float cooldown = 8f;
    public float windup = 1f;        // thời gian báo trước
    public float spinTime = 2f;
    public float radius = 2.8f;
    public float chaseSpeed = 3f;
    public int damage = 10;          // mỗi 0.6 giây
    public float dizzyTime = 1.5f;   // chóng mặt sau khi xoay

    EnemyAI enemy;
    CharacterController body;
    PlayerController player;
    LineRenderer ring;
    TornadoEffect tornado;
    bool rewarded, spinning;
    float timer, nextSpin, nextHit, dizzyUntil;

    public void Setup(float scale, float healthBoost, float damageBoost, Color color)
    {
        enemy = GetComponent<EnemyAI>();
        body = GetComponent<CharacterController>();
        player = FindAnyObjectByType<PlayerController>();
        nextSpin = Time.time + 3f;
        ring = CreateLine("SpinWarning", 40, 360f, new Color(1f, 0.15f, 0f, 0.7f), 0.15f);
        tornado = gameObject.AddComponent<TornadoEffect>();
        transform.localScale *= scale;
        enemy.maxHealth = Mathf.RoundToInt(enemy.maxHealth * healthBoost);
        enemy.attackDamage = Mathf.RoundToInt(enemy.attackDamage * damageBoost);
        enemy.chargeDamage = Mathf.RoundToInt(enemy.chargeDamage * damageBoost);
        enemy.attackRange *= scale;

        foreach (var part in GetComponentsInChildren<SkinnedMeshRenderer>())
            foreach (var material in part.materials)
                material.color = color;
    }

    void Update()
    {
        UpdateSkill();

        if (rewarded || !enemy.didStart || !enemy.IsDead) return;
        rewarded = true;

        // Phần thưởng: chắc chắn rơi 2 cầu máu
        HealSystem.Drop(transform.position + Vector3.left * 0.5f, true);
        HealSystem.Drop(transform.position + Vector3.right * 0.5f, true);
    }

    void UpdateSkill()
    {
        if (enemy == null || !enemy.didStart) return;

        // Chết, player chết hoặc bị đỡ hoàn hảo thì ngắt chiêu
        if (spinning && (enemy.IsDead || enemy.IsActing || player.Health <= 0)) EndSpin(false);
        if (enemy.IsDead || player == null || player.Health <= 0) return;

        Vector3 toPlayer = player.transform.position - transform.position;
        toPlayer.y = 0;

        if (!spinning)
        {
            if (Time.time >= nextSpin && !enemy.IsActing && enemy.detectRange > 0f && toPlayer.magnitude <= 7f)
            {
                spinning = true;
                timer = 0f;
                nextHit = 0f;
                enemy.Busy = true;
                enemy.Play(enemy.idleState);
            }
            return;
        }

        timer += Time.deltaTime;
        DrawLine(ring, radius, 0.15f, 0f);
        if (timer < windup)
        {
            tornado.Charge(radius);
            return;
        }
        tornado.Spin(radius);

        transform.Rotate(0f, 900f * Time.deltaTime, 0f);
        body.SimpleMove(toPlayer.magnitude > 1.5f ? toPlayer.normalized * chaseSpeed : Vector3.zero);

        if (Time.time >= nextHit)
        {
            nextHit = Time.time + 0.6f;
            enemy.Play(enemy.attackStates[0], true);
            if (toPlayer.magnitude <= radius) player.TakeHit(damage, transform);
        }

        if (timer >= windup + spinTime) EndSpin(true);
    }

    void EndSpin(bool getDizzy)
    {
        spinning = false;
        ring.enabled = false;
        tornado.Stop();
        nextSpin = Time.time + cooldown;
        enemy.Busy = false;

        if (getDizzy && !enemy.IsDead)
        {
            enemy.Stun(dizzyTime);
            dizzyUntil = Time.time + dizzyTime;
        }
    }

    LineRenderer CreateLine(string lineName, int points, float degrees, Color color, float width)
    {
        var line = new GameObject(lineName).AddComponent<LineRenderer>();
        line.transform.SetParent(transform, false);
        line.material = new Material(Shader.Find("Sprites/Default"));
        line.startColor = line.endColor = color;
        line.widthMultiplier = width;
        line.positionCount = points;
        line.loop = degrees >= 360f;
        line.enabled = false;
        return line;
    }

    void DrawLine(LineRenderer line, float size, float height, float angle)
    {
        line.enabled = true;
        float degrees = line.loop ? 360f : 280f;
        Vector3 center = new Vector3(transform.position.x, body.bounds.min.y + 0.15f + height, transform.position.z);
        for (int i = 0; i < line.positionCount; i++)
        {
            float a = (angle + degrees * i / (line.positionCount - 1)) * Mathf.Deg2Rad;
            line.SetPosition(i, center + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * size);
        }
    }

    void OnGUI()
    {
        if (enemy == null || !enemy.didStart || enemy.IsDead || Camera.main == null) return;
        var body = GetComponent<CharacterController>();
        Vector3 top = new Vector3(body.bounds.center.x, body.bounds.max.y + 0.6f, body.bounds.center.z);
        Vector3 screen = Camera.main.WorldToScreenPoint(top);
        if (screen.z <= 0 || screen.z > 25f) return;

        float s = Screen.height / 1080f;
        var style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            fontSize = Mathf.RoundToInt(22 * s)
        };
        style.normal.textColor = Color.yellow;
        GUI.Label(new Rect(screen.x - 100 * s, Screen.height - screen.y - 20 * s, 200 * s, 40 * s),
            Time.time < dizzyUntil ? "CHÓNG MẶT!" : "★ MINI BOSS ★", style);
    }
}