using UnityEngine;

// Gắn chung với EnemyAI để biến quái thành boss
[RequireComponent(typeof(EnemyAI))]
public class BossAI : MonoBehaviour
{
    public string bossName = "TRÙM QUÁI";
    public int bossHealth = 600;
    public float bossScale = 2.5f;
    public Color bossColor = new Color(0.7f, 0.4f, 1f);

    [Header("Dậm đất")]
    public float slamRadius = 5f;
    public float slamWindup = 1.5f;
    public float slamCooldown = 8f;
    public int slamDamage = 30;

    [Header("Gọi đàn (khi còn 66% và 33% máu)")]
    public EnemyAI minionPrefab;
    public int minionCount = 2;

    [Header("Animation riêng của boss (để trống nếu không có)")]
    public string spawnState = "";
    public string screamState = "";
    public string slamState = "";
    public string throwState = "";
    public float introTime = 2f;

    [Header("Ném đạn (chỉ khi có Throw State)")]
    public float throwCooldown = 7f;
    public float throwRelease = 0.8f;   // thời điểm đạn rời tay
    public float projectileSpeed = 12f;
    public int projectileDamage = 15;

    [Header("Nhảy vồ (thay cho lao húc)")]
    public string leapState = "root|jump";
    public float leapRange = 14f;
    public float leapWindup = 0.8f;    // thời gian báo trước
    public float leapDuration = 0.7f;  // thời gian bay
    public float leapHeight = 4f;
    public float leapRadius = 3f;      // vùng trúng đòn khi đáp
    public float leapCooldown = 7f;
    public int leapDamage = 25;

    Vector3 leapStart, leapTarget;
    float leapTime, nextLeapTime;
    bool airborne;

    enum Action { None, Pose, Slam, Throw, Leap }

    Action action;
    float actionEnd, nextThrowTime;
    bool thrown;
    GameObject projectile;
    Vector3 projectileVelocity;
    float projectileLife;

    [Header("Âm thanh riêng của boss")]
    public AudioClip spawnSound;
    public AudioClip screamSound, slamSound, throwSound;

    EnemyAI enemy;
    CharacterController body;
    PlayerController player;
    LineRenderer outer, inner;
    float slamTime, nextSlamTime;
    int summons;
    bool engaged;

    void Awake()
    {
        enemy = GetComponent<EnemyAI>();
        enemy.maxHealth = bossHealth;
        transform.localScale *= bossScale;
    }

    void Start()
    {
        body = GetComponent<CharacterController>();
        player = FindAnyObjectByType<PlayerController>();
        enemy.attackRange = body.radius * transform.lossyScale.x + 1.3f;
        nextSlamTime = Time.time + 4f;
        enemy.chargeRange = 0f; // boss không lao húc

        foreach (var part in GetComponentsInChildren<SkinnedMeshRenderer>())
            foreach (var material in part.materials)
                material.color = bossColor;

        outer = CreateRing("SlamArea", 0.15f);
        inner = CreateRing("SlamFill", 0.5f);
    }

    void Update()
    {
        UpdateProjectile();

        if (player == null || enemy.IsDead || player.Health <= 0)
        {
            engaged = false;
            EndAction();
            return;
        }

        float distance = Vector3.Distance(transform.position, player.transform.position);
        if (!engaged)
        {
            if (enemy.detectRange <= 0f || distance > enemy.detectRange) return;
            engaged = true;
            nextThrowTime = Time.time + 5f;
            nextLeapTime = Time.time + 3f;
            Pose(spawnState, introTime); // xuất hiện
            PlaySound(spawnSound);
        }

        if (action == Action.Slam) UpdateSlam(distance);
        else if (action == Action.Throw) UpdateThrow();
        else if (action == Action.Leap) UpdateLeap();
        else if (action == Action.Pose)
        {
            if (Time.time >= actionEnd) EndAction();
        }
        else if (!enemy.IsActing)
        {
            if (summons < 2 && enemy.Health <= enemy.maxHealth * (2 - summons) / 3)
            {
                summons++;
                Summon();
                Pose(screamState, 1.5f); // gầm gọi đàn
                PlaySound(screamSound);
            }
            else if (distance <= slamRadius && Time.time >= nextSlamTime)
            {
                Begin(Action.Slam);
                slamTime = 0f;
                Show(slamState);
            }
            else if (distance > slamRadius && distance <= leapRange && Time.time >= nextLeapTime)
            {
                StartLeap();
            }
            else if (throwState != "" && distance > slamRadius && Time.time >= nextThrowTime)
            {
                Begin(Action.Throw);
                thrown = false;
                actionEnd = Time.time + throwRelease + 0.7f;
                Show(throwState);
            }
        }
    }

    void PlaySound(AudioClip clip)
    {
        // Phát tại chỗ boss, to hơn khi ở gần camera
        if (clip != null && Camera.main != null)
            AudioSource.PlayClipAtPoint(clip,
                Vector3.Lerp(transform.position, Camera.main.transform.position, 0.6f));
    }

    void Begin(Action next)
    {
        action = next;
        enemy.Busy = true;
    }

    void Pose(string state, float duration)
    {
        if (state == "") return;
        Begin(Action.Pose);
        actionEnd = Time.time + duration;
        Show(state);
    }

    void Show(string state)
    {
        enemy.Play(state != "" ? state : enemy.idleState, true);
    }

    void EndAction()
    {
        if (action == Action.None) return;
        if (action == Action.Slam)
        {
            outer.enabled = inner.enabled = false;
            nextSlamTime = Time.time + slamCooldown;
        }
        if (action == Action.Throw) nextThrowTime = Time.time + throwCooldown;
        if (action == Action.Leap)
        {
            outer.enabled = inner.enabled = false;
            nextLeapTime = Time.time + leapCooldown;
            // Bị hạ giữa không trung thì rơi xuống đất
            if (enemy.IsDead && airborne)
                transform.position = new Vector3(transform.position.x, leapTarget.y, transform.position.z);
            airborne = false;
        }
        action = Action.None;
        enemy.Busy = false;
    }

    void UpdateSlam(float distance)
    {
        slamTime += Time.deltaTime;

        // Vòng trong lan ra, chạm vòng ngoài là nổ
        DrawRing(outer, slamRadius);
        DrawRing(inner, slamRadius * Mathf.Clamp01(slamTime / slamWindup));

        if (slamTime < slamWindup) return;
        PlaySound(slamSound);
        BossEffects effects = GetComponent<BossEffects>();
        if (effects != null)
            effects.Shockwave(new Vector3(transform.position.x, body.bounds.min.y + 0.2f,
                transform.position.z), slamRadius);

        if (distance <= slamRadius)
        {
            int before = player.Health;
            player.TakeHit(slamDamage, transform);
            if (player.Health < before && !player.IsBlocking)
                player.Knockback(player.transform.position - transform.position);
        }
        EndAction();
    }

    void StartLeap()
    {
        Begin(Action.Leap);
        leapTime = 0f;
        airborne = false;
        Show("");
        PlaySound(screamSound);

        // Khóa điểm đáp tại chỗ người chơi đang đứng
        leapStart = transform.position;
        IgnoreOtherCharacters();
        Vector3 direction = player.transform.position - leapStart;
        direction.y = 0;
        transform.rotation = Quaternion.LookRotation(direction);
        leapTarget = player.transform.position - direction.normalized;
        // Độ cao điểm đáp tính theo mặt đất, không theo đầu ai cả
        float feetOffset = body.bounds.min.y - transform.position.y;
        leapTarget.y = GroundHeight(leapTarget, body.bounds.min.y) - feetOffset;
    }

    void UpdateLeap()
    {
        leapTime += Time.deltaTime;
        float k = Mathf.Clamp01((leapTime - leapWindup) / leapDuration);

        // Vòng đỏ báo chỗ sẽ đáp
        float ground = leapStart.y + body.center.y * transform.lossyScale.y - body.bounds.extents.y;
        Vector3 mark = new Vector3(leapTarget.x, leapTarget.y - leapStart.y + ground + 0.15f, leapTarget.z);
        DrawRing(outer, mark, leapRadius);
        DrawRing(inner, mark, leapRadius * Mathf.Clamp01(leapTime / (leapWindup + leapDuration)));

        if (leapTime < leapWindup) return;
        if (!airborne)
        {
            airborne = true;
            Show(leapState);
        }

        // Bay theo đường vòng cung (vẫn bị tường chặn)
        Vector3 next = Vector3.Lerp(leapStart, leapTarget, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * leapHeight;
        body.Move(next - transform.position);

        if (k >= 1f) Land();
    }

    // Cho boss đi xuyên qua quái và người chơi để không đứng trên đầu họ
    void IgnoreOtherCharacters()
    {
        foreach (CharacterController other in FindObjectsByType<CharacterController>())
            if (other != body && other.enabled && body.enabled)
                Physics.IgnoreCollision(body, other);
    }

    float GroundHeight(Vector3 position, float fallback)
    {
        float best = float.MinValue;
        // Bắn tia từ trên xuống, bỏ qua nhân vật và hàng rào (layer 2)
        foreach (RaycastHit hit in Physics.RaycastAll(position + Vector3.up * 3f, Vector3.down, 30f,
                     ~(1 << 2), QueryTriggerInteraction.Ignore))
            if (!(hit.collider is CharacterController) && hit.point.y > best)
                best = hit.point.y;
        return best == float.MinValue ? fallback : best;
    }

    void Land()
    {
        // Kéo boss xuống đúng mặt đất
        float feetOffset = body.bounds.min.y - transform.position.y;
        float y = GroundHeight(transform.position, body.bounds.min.y) - feetOffset + body.skinWidth;
        body.enabled = false;
        transform.position = new Vector3(transform.position.x, y, transform.position.z);
        body.enabled = true;
        IgnoreOtherCharacters(); // tắt/bật controller làm mất thiết lập bỏ qua va chạm

        PlaySound(slamSound);
        Vector3 ground = new Vector3(transform.position.x, body.bounds.min.y + 0.2f, transform.position.z);
        if (TryGetComponent(out BossEffects effects)) effects.Shockwave(ground, leapRadius);

        Vector3 away = player.transform.position - transform.position;
        away.y = 0;
        if (away.magnitude <= leapRadius)
        {
            int before = player.Health;
            player.TakeHit(leapDamage, transform);
            if (player.Health < before && !player.IsBlocking) player.Knockback(away);
        }
        airborne = false;
        EndAction();
    }

    void UpdateThrow()
    {
        Vector3 look = player.transform.position - transform.position;
        look.y = 0;
        if (!thrown) transform.rotation = Quaternion.LookRotation(look);

        if (!thrown && Time.time >= actionEnd - 0.7f)
        {
            thrown = true;
            PlaySound(throwSound);
            projectile = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(projectile.GetComponent<Collider>());
            projectile.transform.localScale = Vector3.one * 0.6f;
            projectile.GetComponent<MeshRenderer>().material.color = new Color(0.4f, 1f, 0.3f);
            projectile.transform.position = body.bounds.center + transform.forward;
            Vector3 aim = player.transform.position + Vector3.up * 0.6f;
            projectileVelocity = (aim - projectile.transform.position).normalized * projectileSpeed;
            projectileLife = 3f;
            if (TryGetComponent(out BossEffects trail)) trail.AddTrail(projectile);
        }

        if (Time.time >= actionEnd) EndAction();
    }

    void UpdateProjectile()
    {
        if (projectile == null) return;
        projectile.transform.position += projectileVelocity * Time.deltaTime;
        projectileLife -= Time.deltaTime;

        bool hit = player != null && Vector3.Distance(projectile.transform.position,
            player.transform.position + Vector3.up * 0.6f) < 0.8f;
        if (hit) player.TakeHit(projectileDamage, projectile.transform);
        if (hit || projectileLife <= 0f) Destroy(projectile);
    }

    void OnDestroy()
    {
        if (projectile != null) Destroy(projectile);
    }

    void Summon()
    {
        if (minionPrefab == null) return;
        for (int i = 0; i < minionCount; i++)
        {
            float side = i % 2 == 0 ? 1f : -1f;
            Vector3 position = transform.position + transform.right * side * (3f + i / 2) + Vector3.up * 0.5f;
            EnemyAI minion = Instantiate(minionPrefab, position, Quaternion.identity);
            minion.detectRange = 100f;

            // Báo cho khu chiến đấu để tường chưa mở khi còn đàn em
            foreach (BattleArena arena in FindObjectsByType<BattleArena>())
                if (arena.enemies.Contains(enemy)) arena.enemies.Add(minion);
        }
    }

    LineRenderer CreateRing(string ringName, float width)
    {
        var line = new GameObject(ringName).AddComponent<LineRenderer>();
        line.transform.SetParent(transform, false);
        line.material = new Material(Shader.Find("Sprites/Default"));
        line.startColor = line.endColor = new Color(1f, 0.1f, 0f, 0.6f);
        line.widthMultiplier = width;
        line.loop = true;
        line.positionCount = 40;
        line.enabled = false;
        return line;
    }

    void DrawRing(LineRenderer line, float radius)
    {
        DrawRing(line, new Vector3(transform.position.x, body.bounds.min.y + 0.15f, transform.position.z), radius);
    }

    void DrawRing(LineRenderer line, Vector3 center, float radius)
    {
        line.enabled = true;
        for (int i = 0; i < 40; i++)
        {
            float a = i * Mathf.PI * 2f / 40f;
            line.SetPosition(i, center + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * radius);
        }
    }

    // Thanh máu lớn của boss
    void OnGUI()
    {
        if (!engaged) return;
        float s = Screen.height / 1080f;
        Rect frame = new Rect(Screen.width / 2f - 400 * s, 140 * s, 800 * s, 30 * s);

        GUI.color = new Color(0f, 0f, 0f, 0.7f);
        GUI.DrawTexture(frame, Texture2D.whiteTexture);
        GUI.color = new Color(0.6f, 0.1f, 0.8f);
        GUI.DrawTexture(new Rect(frame.x, frame.y, frame.width * enemy.Health / enemy.maxHealth, frame.height),
            Texture2D.whiteTexture);
        GUI.color = Color.white;

        var style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            fontSize = Mathf.RoundToInt(24 * s)
        };
        style.normal.textColor = Color.white;
        GUI.Label(frame, bossName + "  " + enemy.Health + " / " + enemy.maxHealth, style);
    }
}