using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Máu")]
    public int maxHealth = 100;
    public int Health { get; private set; }

    [Header("Di chuyển")]
    public float walkSpeed = 3f;
    public float sprintSpeed = 6f;
    public float jumpHeight = 1.2f;
    public float gravity = -20f;
    public float turnSpeed = 720f;

    [Header("Lướt né (Shift hoặc chuột phải)")]
    public float dodgeSpeed = 14f;
    public float dodgeDuration = 0.25f;
    public float dodgeCooldown = 1f;

    [Header("Tên state (chép đúng y như trong Animator)")]
    public string idle = "Idle_Battle_SwordAndShield";
    public string run = "MoveFWD_Battle_InPlace_SwordAndShield";
    public string sprint = "SprintFWD_Battle_InPlace_SwordAndShield";
    public string jump = "JumpFull_Normal_RM_SwordAndShield";
    public string[] attacks = {
        "Attack01_SwordAndShield", "Attack02_SwordAndShield",
        "Attack03_SwordAndShield", "Attack04_SwordAndShield" };
    public string getHit = "GetHit01_SwordAndShield";
    public string die = "Die01_SwordAndShield";
    public string victory = "Victory_Battle_SwordAndShield";

    [Header("Đỡ đòn (giữ E)")]
    public string block = "Defend_SwordAndShield";
    public string blockHit = "DefendHit_SwordAndShield";
    public AudioClip blockSound;
    public float blockCooldown = 5f;     // thời gian chờ khi vỡ khiên
    public float shieldMax = 50f;        // độ bền khiên
    public float shieldRegen = 8f;       // hồi mỗi giây
    public float shieldRegenDelay = 2f;  // không bị đánh bao lâu thì hồi
    public float perfectWindow = 0.25f;  // cửa sổ đỡ hoàn hảo
    public float perfectStun = 1f;       // quái bị choáng khi bạn đỡ hoàn hảo
    public float blockAngle = 90f;       // chỉ đỡ phía trước
    [Range(0f, 1f)] public float bossPierce = 0.3f; // phần đòn mạnh của boss xuyên khiên
    public float LastPerfectTime { get; private set; } = -100f;
    float shield, brokenUntil, blockStartTime, lastBlockEndTime = -100f;
    bool wasBlocking;
    public float blockMoveSpeed = 1.5f;

    [Header("Skill đặc biệt (phím Q)")]
    public float skillCooldown = 8f;
    public float skillRange = 10f;
    public float skillDashSpeed = 18f;
    public float skillHitTime = 0.25f;
    public float skillAnimSpeed = 2.5f;
    public float explosionRadius = 6f;   // vụ nổ ở nhát cuối
    public int explosionDamage = 40;

    [Header("Tự quay mặt về quái khi đánh")]
    public float aimRange = 4f;
    Transform aimTarget;

    [Header("Sát thương")]
    public int attackDamage = 15;
    public int skillDamage = 12;
    public float hitRange = 2.2f;
    public float lungeSpeed = 4f;        // tốc độ bước tới khi chém
    public float lungeDuration = 0.18f;
    float lungeEndTime;
    bool hitDone;

    [Header("Bị hất văng và choáng")]
    public float knockbackSpeed = 12f;
    public float stunDuration = 1.5f;
    public int hitsToStun = 2;           // dính mấy đòn mạnh thì choáng
    public float stunHitWindow = 8f;     // quá thời gian này thì đếm lại
    int heavyHits;
    float lastHeavyHitTime = -100f;
    bool dizzy;
    Vector3 knockVelocity;
    float stunEndTime;

    [Header("Xoay kiếm (giữ chuột trái)")]
    public float spinHoldTime = 0.35f;   // giữ bao lâu thì bắt đầu xoay
    public float spinDuration = 2.5f;    // xoay tối đa
    public float spinCooldown = 3f;
    public float spinSpeed = 1080f;      // độ mỗi giây
    public float spinMoveSpeed = 2.5f;
    public float spinRadius = 2.5f;
    public int spinDamage = 8;           // mỗi 0.25 giây
    float holdTime, spinEndTime, nextSpinTime, nextSpinHit;
    LineRenderer spinRing;

    [Header("Âm thanh (kéo file vào, để trống cũng được)")]
    public AudioClip[] footstepSounds;
    public AudioClip[] swordSounds;
    public AudioClip jumpSound, dodgeSound, hitSound, dieSound, victorySound;
    [Range(0f, 1f)] public float volume = 0.8f;
    public float walkStepTime = 0.38f;
    public float sprintStepTime = 0.26f;

    AudioSource audioSource;
    float nextStepTime;

    enum Mode { Move, Jump, Attack, Hit, Dodge, Block, Skill, Stun, Spin, Locked }

    public bool IsDodging => mode == Mode.Dodge || (mode == Mode.Skill && skillHit == 0);
    public bool IsUsingSkill => mode == Mode.Skill;
    public int SkillHit => mode == Mode.Skill ? skillHit : -1; // 0 = lao tới, 1-5 = nhát chém
    public float SkillCooldownLeft => Mathf.Max(0f, nextSkillTime - Time.time);

    Transform skillTarget;
    int skillHit; // 0 = đang lao tới, 1-5 = nhát chém
    float skillTimer, nextSkillTime;
    public bool IsBlocking => mode == Mode.Block;
    public bool IsAttacking => mode == Mode.Attack;
    public float BlockCooldownLeft => Mathf.Max(0f, brokenUntil - Time.time);
    public float DodgeCooldownLeft => Mathf.Max(0f, nextDodgeTime - Time.time);
    public float LastBlockHitTime { get; private set; } = -100f;
    bool BlockReady => Time.time >= brokenUntil && shield > 0f;

    CharacterController body;
    Animator animator;
    Mode mode = Mode.Move;
    string current;
    float verticalSpeed;
    int combo;
    bool nextAttackQueued;
    bool sprinting;
    Vector3 dodgeDirection;
    float dodgeEndTime;
    float nextDodgeTime;

    void Start()
    {
        Health = maxHealth;
        shield = shieldMax;
        body = GetComponent<CharacterController>();
        animator = GetComponentInChildren<Animator>();
        animator.applyRootMotion = false;
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        Play(idle);
    }

    void Update()
    {
        if (body.isGrounded && verticalSpeed < 0) verticalSpeed = -2f;

        Vector3 input = new Vector3(Input.GetAxisRaw("Horizontal"), 0, Input.GetAxisRaw("Vertical"));
        input = Vector3.ClampMagnitude(input, 1f);
        if (Camera.main != null)
            input = Quaternion.Euler(0, Camera.main.transform.eulerAngles.y, 0) * input;

        bool dodgePressed = Input.GetKeyDown(KeyCode.LeftShift) || Input.GetMouseButtonDown(1);

        // Bấm Shift hoặc chuột phải 1 lần là chạy nhanh, đứng lại thì đi bình thường
        if (dodgePressed && mode != Mode.Block) sprinting = true;
        else if (input == Vector3.zero && mode != Mode.Dodge) sprinting = false;
        Vector3 move = Vector3.zero;

        if (mode == Mode.Move || mode == Mode.Jump)
        {
            move = input * (sprinting ? sprintSpeed : walkSpeed);
            if (input != Vector3.zero)
                transform.rotation = Quaternion.RotateTowards(transform.rotation,
                    Quaternion.LookRotation(input), turnSpeed * Time.deltaTime);
        }

        // Lướt được khi đang đi, chạy hoặc đang đánh
        if (dodgePressed && (mode == Mode.Move || mode == Mode.Attack || mode == Mode.Spin)
            && body.isGrounded && Time.time >= nextDodgeTime)
        {
            // Lướt theo hướng đang bấm, không bấm gì thì lướt tới trước
            dodgeDirection = input != Vector3.zero ? input.normalized : transform.forward;
            transform.rotation = Quaternion.LookRotation(dodgeDirection);
            dodgeEndTime = Time.time + dodgeDuration;
            nextDodgeTime = Time.time + dodgeCooldown;
            mode = Mode.Dodge;
            Play(sprint, true);
            PlaySound(dodgeSound);
        }

        // Giữ E để đỡ
        if (Input.GetKey(KeyCode.E) && (mode == Mode.Move || mode == Mode.Attack) && body.isGrounded
            && BlockReady)
        {
            mode = Mode.Block;
            blockStartTime = Time.time;
            move = Vector3.zero;
            Play(block);
        }

        if (Input.GetKeyDown(KeyCode.Q) && (mode == Mode.Move || mode == Mode.Attack)
            && body.isGrounded && Time.time >= nextSkillTime)
            StartSkill();

        if (mode != Mode.Spin && mode != Mode.Skill) animator.speed = 1f;

        holdTime = Input.GetMouseButton(0) ? holdTime + Time.deltaTime : 0f;
        if (holdTime >= spinHoldTime && (mode == Mode.Move || mode == Mode.Attack)
            && body.isGrounded && Time.time >= nextSpinTime)
            StartSpin();

        if (mode == Mode.Spin)
        {
            move = UpdateSpin(input);
        }
        else if (mode == Mode.Stun)
        {
            // Văng ra rồi chậm dần
            move = knockVelocity;
            knockVelocity = Vector3.MoveTowards(knockVelocity, Vector3.zero,
                knockbackSpeed * 2.5f * Time.deltaTime);
            if (Time.time >= stunEndTime) mode = Mode.Move;
        }
        else if (mode == Mode.Skill)
        {
            move = UpdateSkill();
        }
        else if (mode == Mode.Block)
        {
            // Thả E hoặc vỡ khiên thì hạ khiên
            if (!Input.GetKey(KeyCode.E) || (!BlockReady && Time.time - LastBlockHitTime >= 0.3f))
                mode = Mode.Move;
            else
            {
                // Vừa đỡ vừa đi chậm
                move = input * blockMoveSpeed;
                if (input != Vector3.zero && body.isGrounded && Time.time >= nextStepTime)
                {
                    PlayRandom(footstepSounds);
                    nextStepTime = Time.time + walkStepTime * 1.5f;
                }
                // Có quái gần thì quay mặt về quái, không thì quay theo hướng đi
                aimTarget = FindNearestEnemy(aimRange);
                if (aimTarget != null) FaceTarget();
                else if (input != Vector3.zero)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation,
                        Quaternion.LookRotation(input), turnSpeed * Time.deltaTime);

                // Đi thì chạy animation di chuyển, đứng yên thì giữ dáng đỡ
                if (BlockReady && Time.time - LastBlockHitTime > 0.25f) Play(input == Vector3.zero ? block : run);
            }
        }
        else if (mode == Mode.Dodge)
        {
            move = dodgeDirection * dodgeSpeed;
            if (Time.time >= dodgeEndTime) mode = Mode.Move;
        }
        else if (mode == Mode.Move)
        {
            if (Input.GetButtonDown("Jump") && body.isGrounded)
            {
                verticalSpeed = Mathf.Sqrt(jumpHeight * -2f * gravity);
                mode = Mode.Jump;
                Play(jump);
                PlaySound(jumpSound);
            }
            else if (Input.GetMouseButtonDown(0))
            {
                combo = 0;
                StartAttack();
            }
            else
            {
                Play(input == Vector3.zero ? idle : sprinting ? sprint : run);

                if (input != Vector3.zero && body.isGrounded && Time.time >= nextStepTime)
                {
                    PlayRandom(footstepSounds);
                    nextStepTime = Time.time + (sprinting ? sprintStepTime : walkStepTime);
                }
            }
        }
        else if (mode == Mode.Jump)
        {
            if (body.isGrounded && verticalSpeed < 0) mode = Mode.Move;
        }
        else if (mode == Mode.Attack)
        {
            FaceTarget();

            // Bước tới một chút, đã sát quái thì không bước nữa
            bool tooClose = aimTarget != null
                && Vector3.Distance(transform.position, aimTarget.position) < 1.4f;
            if (Time.time < lungeEndTime && !tooClose)
                move = transform.forward * lungeSpeed;

            // Gây sát thương đúng 1 lần mỗi nhát
            if (!hitDone && Finished(0.4f))
            {
                hitDone = true;
                HitEnemies(attackDamage);
            }

            if (Input.GetMouseButtonDown(0)) nextAttackQueued = true;

            if (nextAttackQueued && combo < attacks.Length - 1 && Finished(0.8f))
            {
                combo++;
                StartAttack();
            }
            else if (Finished(0.95f)) mode = Mode.Move;
        }
        else if (mode == Mode.Hit && Finished(0.95f)) mode = Mode.Move;

        // Phím thử nghiệm
        if (mode != Mode.Locked)
        {
            if (Input.GetKeyDown(KeyCode.H)) TakeHit();
            if (Input.GetKeyDown(KeyCode.K)) Die();
            if (Input.GetKeyDown(KeyCode.V)) Win();
        }

        if (spinRing != null) spinRing.enabled = mode == Mode.Spin;
        UpdateShield();

        verticalSpeed += gravity * Time.deltaTime;
        body.Move((move + Vector3.up * verticalSpeed) * Time.deltaTime);
    }

    public void TakeHit(int damage = 10, Transform attacker = null)
    {
        // Đang lướt thì né được đòn
        if (mode == Mode.Locked || mode == Mode.Dodge || mode == Mode.Skill) return;

        if (mode == Mode.Block && BlockReady && InFront(attacker))
        {
            damage = BlockHit(damage, attacker);
            if (damage <= 0) return;

            // Đòn mạnh của boss xuyên một phần qua khiên
            Health = Mathf.Max(Health - damage, 0);
            if (Health == 0) Die();
            return;
        }

        Health = Mathf.Max(Health - damage, 0);
        if (Health == 0)
        {
            Die();
            return;
        }

        sprinting = false; // trúng đòn thì hết chạy nhanh
        // Đang choáng thì vẫn mất máu nhưng không thoát choáng
        if (mode == Mode.Stun) { PlaySound(hitSound); return; }

        mode = Mode.Hit;
        Play(getHit, true);
        PlaySound(hitSound);
    }

    bool InFront(Transform attacker)
    {
        if (attacker == null) return true;
        Vector3 direction = attacker.position - transform.position;
        direction.y = 0;
        return Vector3.Angle(transform.forward, direction) <= blockAngle;
    }

    // Trả về phần sát thương vẫn xuyên qua khiên
    int BlockHit(int damage, Transform attacker)
    {
        Play(blockHit, true);
        PlaySound(blockSound);
        LastBlockHitTime = Time.time;

        // Đỡ hoàn hảo: vừa giơ khiên là trúng (bấm liên tục thì không tính)
        if (Time.time - blockStartTime <= perfectWindow && blockStartTime - lastBlockEndTime >= 0.5f)
        {
            LastPerfectTime = Time.time;
            if (attacker != null && attacker.TryGetComponent(out EnemyAI enemy)) enemy.Stun(perfectStun);
            return 0;
        }

        shield = Mathf.Max(shield - damage, 0f);
        if (shield <= 0f) brokenUntil = Time.time + blockCooldown; // vỡ khiên

        bool heavyBoss = attacker != null && damage >= 20 && attacker.TryGetComponent(out BossAI _);
        return heavyBoss ? Mathf.RoundToInt(damage * bossPierce) : 0;
    }

    void UpdateShield()
    {
        bool blocking = mode == Mode.Block;
        if (wasBlocking && !blocking) lastBlockEndTime = Time.time;
        wasBlocking = blocking;

        if (Time.time < brokenUntil) return;
        if (brokenUntil > 0f) { shield = shieldMax; brokenUntil = 0f; } // hồi đầy sau khi vỡ
        else if (Time.time - LastBlockHitTime >= shieldRegenDelay)
            shield = Mathf.Min(shield + shieldRegen * Time.deltaTime, shieldMax);
    }

    // Thanh độ bền khiên
    void DrawShieldBar()
    {
        float s = Screen.height / 1080f;
        Rect frame = new Rect(30 * s, 180 * s, 260 * s, 20 * s);
        GUI.color = new Color(0f, 0f, 0f, 0.7f);
        GUI.DrawTexture(frame, Texture2D.whiteTexture);
        bool broken = Time.time < brokenUntil;
        GUI.color = broken ? Color.gray : new Color(0.3f, 0.7f, 1f);
        float percent = broken ? 1f - BlockCooldownLeft / blockCooldown : shield / shieldMax;
        frame.width *= Mathf.Clamp01(percent);
        GUI.DrawTexture(frame, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    public void Knockback(Vector3 direction)
    {
        if (mode == Mode.Locked) return;
        direction.y = 0;
        knockVelocity = direction.normalized * knockbackSpeed;

        // Chưa đủ số đòn thì chỉ bị đẩy ra, không choáng
        if (Time.time - lastHeavyHitTime > stunHitWindow) heavyHits = 0;
        lastHeavyHitTime = Time.time;
        heavyHits++;
        dizzy = heavyHits >= hitsToStun;
        if (dizzy) heavyHits = 0;
        stunEndTime = Time.time + (dizzy ? stunDuration : 0.25f);
        mode = Mode.Stun;
        sprinting = false;
        Play(getHit, true);
    }

    public void Heal(int amount)
    {
        if (mode != Mode.Locked) Health = Mathf.Min(Health + amount, maxHealth);
    }

    public void Die() { animator.speed = 1f; Health = 0; mode = Mode.Locked; Play(die); PlaySound(dieSound); }

    public void Win() { mode = Mode.Locked; Play(victory); PlaySound(victorySound); }

    Transform FindNearestEnemy(float range)
    {
        Transform nearest = null;
        float best = range;
        foreach (EnemyAI enemy in FindObjectsByType<EnemyAI>())
        {
            if (enemy.IsDead) continue;
            float d = Vector3.Distance(transform.position, enemy.transform.position);
            if (d <= best) { best = d; nearest = enemy.transform; }
        }
        return nearest;
    }

    // Trúng mọi con quái trong tầm ở phía trước
    void HitEnemies(int damage)
    {
        foreach (EnemyAI enemy in FindObjectsByType<EnemyAI>())
        {
            Vector3 direction = enemy.transform.position - transform.position;
            direction.y = 0;
            CharacterController shape = enemy.GetComponent<CharacterController>();
            float distance = direction.magnitude - shape.radius * enemy.transform.lossyScale.x;

            if (distance <= hitRange && Vector3.Angle(transform.forward, direction) <= 80f)
                enemy.TakeDamage(damage);
        }
    }

    // Vụ nổ gây sát thương mọi quái xung quanh, kể cả phía sau
    void Explode()
    {
        Vector3 center = transform.position + transform.forward * 1.8f;
        foreach (EnemyAI enemy in FindObjectsByType<EnemyAI>())
        {
            Vector3 direction = enemy.transform.position - center;
            direction.y = 0;
            CharacterController shape = enemy.GetComponent<CharacterController>();
            float distance = direction.magnitude - shape.radius * enemy.transform.lossyScale.x;

            if (distance <= explosionRadius) enemy.TakeDamage(explosionDamage);
        }
    }

    void FaceTarget()
    {
        if (aimTarget == null) return;
        Vector3 direction = aimTarget.position - transform.position;
        direction.y = 0; // chỉ xoay ngang, không ngả người
        if (direction.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.LookRotation(direction);
    }

    // Ngôi sao quay trên đầu khi choáng
    void DrawStunStars()
    {
        if (mode != Mode.Stun || !dizzy || Camera.main == null) return;
        Vector3 head = new Vector3(body.bounds.center.x, body.bounds.max.y + 0.3f, body.bounds.center.z);
        float s = Screen.height / 1080f;
        var style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = Mathf.RoundToInt(40 * s)
        };
        style.normal.textColor = Color.yellow;

        for (int i = 0; i < 3; i++)
        {
            float angle = Time.time * 5f + i * Mathf.PI * 2f / 3f;
            Vector3 p = Camera.main.WorldToScreenPoint(
                head + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * 0.4f);
            if (p.z > 0)
                GUI.Label(new Rect(p.x - 30 * s, Screen.height - p.y - 30 * s, 60 * s, 60 * s), "★", style);
        }
    }

    void StartSpin()
    {
        mode = Mode.Spin;
        spinEndTime = Time.time + spinDuration;
        nextSpinTime = spinEndTime + spinCooldown;
        nextSpinHit = Time.time;

        // Giữ dáng vung kiếm ở giữa nhát chém
        current = attacks[0];
        animator.Play(current, 0, 0.45f);
        animator.speed = 0f;

        if (spinRing == null) CreateSpinRing();
    }

    Vector3 UpdateSpin(Vector3 input)
    {
        if (!Input.GetMouseButton(0) || Time.time >= spinEndTime)
        {
            mode = Mode.Move;
            animator.speed = 1f;
            nextSpinTime = Time.time + spinCooldown;
            return Vector3.zero;
        }

        transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f);

        if (Time.time >= nextSpinHit)
        {
            nextSpinHit = Time.time + 0.25f;
            PlayRandom(swordSounds);
            foreach (EnemyAI enemy in FindObjectsByType<EnemyAI>())
            {
                Vector3 direction = enemy.transform.position - transform.position;
                direction.y = 0;
                CharacterController shape = enemy.GetComponent<CharacterController>();
                if (direction.magnitude - shape.radius * enemy.transform.lossyScale.x <= spinRadius)
                    enemy.TakeDamage(spinDamage);
            }
        }
        return input * spinMoveSpeed;
    }

    // Vệt gió xoay quanh người (quay theo nhân vật)
    void CreateSpinRing()
    {
        spinRing = new GameObject("SpinRing").AddComponent<LineRenderer>();
        spinRing.transform.SetParent(transform, false);
        spinRing.useWorldSpace = false;
        spinRing.material = new Material(Shader.Find("Sprites/Default"));
        spinRing.widthCurve = AnimationCurve.Linear(0f, 0f, 1f, 0.5f);
        spinRing.startColor = new Color(0.4f, 0.8f, 1f, 0f);
        spinRing.endColor = new Color(1f, 1f, 1f, 0.8f);
        spinRing.positionCount = 30;
        for (int i = 0; i < 30; i++)
        {
            float a = i / 29f * 300f * Mathf.Deg2Rad;
            spinRing.SetPosition(i, new Vector3(Mathf.Sin(a) * 1.5f, 0.7f, Mathf.Cos(a) * 1.5f));
        }
    }

    void StartSkill()
    {
        mode = Mode.Skill;
        skillHit = 0;
        nextSkillTime = Time.time + skillCooldown;

        skillTarget = FindNearestEnemy(skillRange);

        skillTimer = Time.time + (skillTarget != null ? 0.6f : 0.25f);
        Play(sprint, true);
        PlaySound(dodgeSound);
    }

    Vector3 UpdateSkill()
    {
        Vector3 toTarget = transform.forward;
        float distance = float.MaxValue;
        if (skillTarget != null)
        {
            toTarget = skillTarget.position - transform.position;
            toTarget.y = 0;
            distance = toTarget.magnitude;
            if (distance > 0.01f) transform.rotation = Quaternion.LookRotation(toTarget);
        }

        bool dashing = skillHit == 0;
        if (dashing && distance > 1.6f && Time.time < skillTimer)
            return transform.forward * skillDashSpeed;

        if (dashing || Time.time >= skillTimer)
        {
            if (skillHit == 5)
            {
                animator.speed = 1f;
                mode = Mode.Move;
                return Vector3.zero;
            }

            skillHit++;
            skillTimer = Time.time + skillHitTime;
            animator.speed = skillAnimSpeed;
            Play(attacks[(skillHit - 1) % attacks.Length], true);
            PlayRandom(swordSounds);
            HitEnemies(skillDamage);
            if (skillHit == 5) Explode();
        }
        return Vector3.zero;
    }

    // Vẽ thanh máu ở góc trên bên trái
    void OnGUI()
    {
        DrawStunStars();
        DrawShieldBar();
        float scale = Screen.height / 1080f;
        Rect frame = new Rect(30 * scale, 30 * scale, 400 * scale, 36 * scale);
        float percent = (float)Health / maxHealth;

        GUI.color = new Color(0f, 0f, 0f, 0.7f);
        GUI.DrawTexture(frame, Texture2D.whiteTexture);
        GUI.color = Color.Lerp(Color.red, Color.green, percent);
        GUI.DrawTexture(new Rect(frame.x, frame.y, frame.width * percent, frame.height), Texture2D.whiteTexture);

        GUI.color = Color.white;
        var style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = Mathf.RoundToInt(24 * scale),
            fontStyle = FontStyle.Bold
        };
        GUI.Label(frame, Health + " / " + maxHealth, style);
    }

    void StartAttack()
    {
        mode = Mode.Attack;
        nextAttackQueued = false;
        hitDone = false;
        lungeEndTime = Time.time + lungeDuration;
        aimTarget = FindNearestEnemy(aimRange);
        FaceTarget();
        Play(attacks[combo], true);
        PlayRandom(swordSounds);
    }

    void PlaySound(AudioClip clip)
    {
        if (clip != null) audioSource.PlayOneShot(clip, volume);
    }

    void PlayRandom(AudioClip[] clips)
    {
        if (clips != null && clips.Length > 0)
            PlaySound(clips[Random.Range(0, clips.Length)]);
    }

    void Play(string state, bool restart = false)
    {
        if (current == state && !restart) return;
        current = state;

        if (!animator.HasState(0, Animator.StringToHash(state)))
        {
            Debug.LogWarning("Không tìm thấy state: " + state);
            return;
        }
        animator.CrossFadeInFixedTime(state, 0.1f, 0, 0f);
    }

    bool Finished(float point)
    {
        var info = animator.IsInTransition(0)
            ? animator.GetNextAnimatorStateInfo(0)
            : animator.GetCurrentAnimatorStateInfo(0);
        return info.shortNameHash == Animator.StringToHash(current) && info.normalizedTime >= point;
    }
}