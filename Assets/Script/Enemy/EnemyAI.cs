using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class EnemyAI : MonoBehaviour
{
    public Transform player;

    [Header("Tên state trong Animator")]
    public string idleState = "idle";
    public string runState = "Run";
    public string[] attackStates = { "Attack" };
    public string deathState = ""; // để trống thì ngã bằng code

    [Header("Khoảng cách")]
    public float detectRange = 10f;
    public float attackRange = 1.8f;

    [Header("Chỉ số")]
    public float runSpeed = 2.5f;
    public float turnSpeed = 540f;
    public float attackCooldown = 2f;
    public int attackDamage = 10;
    [Range(0f, 1f)] public float hitMoment = 0.5f;

    [Header("Máu")]
    public int maxHealth = 100;
    public int Health { get; private set; }
    public bool IsDead => Health <= 0;
    public AudioClip hurtSound, dieSound;

    [Header("Skill lao húc")]
    public float chargeRange = 9f;
    public float chargeWindup = 1f;     // thời gian gồng
    public float chargeSpeed = 12f;
    public float chargeDuration = 0.6f;
    public float chargeCooldown = 6f;
    public int chargeDamage = 20;

    [Header("Nổi điên")]
    [Range(0f, 1f)] public float rageAt = 0.3f;
    public float rageBoost = 1.5f;
    public Color rageColor = new Color(1f, 0.3f, 0.3f);

    bool charging, chargeHit, enraged;
    public bool Busy { get; set; }                  // boss đang tung chiêu
    public bool IsActing => attacking || charging || Time.time < stunnedUntil;
    float stunnedUntil;

    // Bị người chơi đỡ hoàn hảo
    public void Stun(float duration) => stunnedUntil = Time.time + duration;
    float chargeTime, nextChargeTime;
    LineRenderer warning;

    [Header("Âm thanh")]
    public AudioClip[] growlSounds;
    public AudioClip attackSound;
    public AudioClip[] footstepSounds;
    [Range(0f, 1f)] public float volume = 0.8f;
    public float stepTime = 0.35f;

    AudioSource audioSource;
    float nextStepTime;
    float nextGrowlTime;

    CharacterController body;
    Animator animator;
    string current;
    float nextAttackTime;
    bool attacking;
    bool hasHit;

    void Start()
    {
        Health = maxHealth;
        nextChargeTime = Time.time + 2f;
        body = GetComponent<CharacterController>();
        animator = GetComponentInChildren<Animator>();
        animator.applyRootMotion = false;

        // Âm thanh 3D: càng xa càng nhỏ
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 1f;
        audioSource.minDistance = 7f;
        audioSource.maxDistance = 30f;

        if (player == null)
        {
            PlayerController found = FindAnyObjectByType<PlayerController>();
            if (found != null) player = found.transform;
        }
        Play(idleState);
    }

    void Update()
    {
        if (IsDead || Busy) return;

        if (Time.time < stunnedUntil)
        {
            attacking = false;
            if (charging) EndCharge();
            Play(idleState);
            body.SimpleMove(Vector3.zero);
            return;
        }

        Vector3 move = Vector3.zero;

        if (!enraged && Health <= maxHealth * rageAt) Enrage();

        // Player chết thì quái đứng yên
        PlayerController controller = player != null ? player.GetComponent<PlayerController>() : null;
        if (controller != null && controller.Health <= 0)
        {
            attacking = false;
            if (charging) EndCharge();
            Play(idleState);
        }
        else if (player != null)
        {
            Vector3 toPlayer = player.position - transform.position;
            toPlayer.y = 0;
            float distance = toPlayer.magnitude;

            if (charging)
            {
                move = UpdateCharge(toPlayer, distance);
            }
            else if (!attacking && distance > 3f && distance <= Mathf.Min(chargeRange, detectRange)
                     && Time.time >= nextChargeTime)
            {
                StartCharge();
            }
            else if (attacking)
            {
                Face(toPlayer); // vừa đánh vừa quay theo người chơi
                UpdateAttack(distance);
            }
            else if (distance <= attackRange)
            {
                Face(toPlayer);
                if (Time.time >= nextAttackTime)
                {
                    attacking = true;
                    hasHit = false;
                    nextAttackTime = Time.time + attackCooldown;
                    Play(attackStates[Random.Range(0, attackStates.Length)], true);
                    PlaySound(attackSound);
                }
                else Play(idleState);
            }
            else if (distance <= detectRange)
            {
                Face(toPlayer);
                move = toPlayer.normalized * runSpeed;
                Play(runState);

                // Đuổi theo thì gầm và có tiếng bước chân
                if (Time.time >= nextGrowlTime)
                {
                    PlayRandom(growlSounds);
                    nextGrowlTime = Time.time + Random.Range(3f, 6f);
                }
                if (Time.time >= nextStepTime)
                {
                    PlayRandom(footstepSounds);
                    nextStepTime = Time.time + stepTime;
                }
            }
            else Play(idleState);
        }

        body.SimpleMove(move); // tự áp dụng trọng lực
    }

    void UpdateAttack(float distance)
    {
        if (animator.IsInTransition(0)) return;

        AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
        if (!info.IsName(current)) return;

        // Gây đòn đúng một lần, nếu người chơi còn trong tầm
        if (!hasHit && info.normalizedTime >= hitMoment)
        {
            hasHit = true;
            PlayerController target = player.GetComponent<PlayerController>();
            if (target != null && distance <= attackRange + 0.3f) target.TakeHit(attackDamage, transform);
        }

        if (info.normalizedTime >= 0.95f) attacking = false;
    }

    public void TakeDamage(int damage)
    {
        if (IsDead) return;
        Health = Mathf.Max(Health - damage, 0);
        DamageNumber.Show(body.bounds.center + Vector3.up * body.bounds.extents.y * 0.6f, damage);

        if (IsDead)
        {
            PlaySound(dieSound);
            HealSystem.Drop(transform.position);
            LevelSystem.Gain(maxHealth / 5); // quái càng trâu càng nhiều kinh nghiệm
            StartCoroutine(Die());
        }
        else PlaySound(hurtSound);
    }

    // Chưa có clip chết nên cho quái đứng hình rồi ngã ngửa
    System.Collections.IEnumerator Die()
    {
        if (warning != null) warning.enabled = false;
        body.enabled = false;

        if (deathState != "")
        {
            animator.speed = 1f;
            Play(deathState, true);
            yield return new WaitForSeconds(3.5f);
            Destroy(gameObject);
            yield break;
        }
        animator.speed = 0f;

        Quaternion start = transform.rotation;
        Quaternion end = start * Quaternion.Euler(-90f, 0f, 0f);
        for (float t = 0; t < 1f; t += Time.deltaTime * 2f)
        {
            transform.rotation = Quaternion.Slerp(start, end, t * t);
            yield return null;
        }
        transform.rotation = end;

        yield return new WaitForSeconds(1.5f);
        Destroy(gameObject);
    }

    // Thanh máu trên đầu quái
    void OnGUI()
    {
        if (IsDead || Camera.main == null) return;
        Vector3 top = new Vector3(body.bounds.center.x, body.bounds.max.y + 0.3f, body.bounds.center.z);
        Vector3 screen = Camera.main.WorldToScreenPoint(top);
        if (screen.z <= 0 || screen.z > 25f) return;

        float s = Screen.height / 1080f;
        Rect frame = new Rect(screen.x - 60 * s, Screen.height - screen.y, 120 * s, 14 * s);
        GUI.color = new Color(0f, 0f, 0f, 0.7f);
        GUI.DrawTexture(frame, Texture2D.whiteTexture);
        GUI.color = Color.red;
        frame.width *= (float)Health / maxHealth;
        GUI.DrawTexture(frame, Texture2D.whiteTexture);
        GUI.color = Color.white;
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

    void StartCharge()
    {
        charging = true;
        chargeHit = false;
        chargeTime = 0f;
        Play(idleState);
        PlayRandom(growlSounds);

        if (warning == null)
        {
            // Vệt đỏ báo trước hướng húc
            var line = new GameObject("ChargeWarning");
            line.transform.SetParent(transform, false);
            line.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            warning = line.AddComponent<LineRenderer>();
            warning.alignment = LineAlignment.TransformZ;
            warning.material = new Material(Shader.Find("Sprites/Default"));
            warning.startColor = warning.endColor = new Color(1f, 0f, 0f, 0.45f);
            warning.widthMultiplier = 1.2f;
        }
        warning.enabled = true;
    }

    Vector3 UpdateCharge(Vector3 toPlayer, float distance)
    {
        chargeTime += Time.deltaTime;

        // 1. Gồng: ngắm theo người chơi, khóa hướng ở 0.3 giây cuối
        if (chargeTime < chargeWindup)
        {
            if (chargeTime < chargeWindup - 0.3f) Face(toPlayer);

            Vector3 start = new Vector3(transform.position.x, body.bounds.min.y + 0.1f, transform.position.z);
            warning.SetPosition(0, start);
            warning.SetPosition(1, start + transform.forward * chargeSpeed * chargeDuration);
            return Vector3.zero;
        }

        // 2. Húc thẳng, trúng tối đa 1 lần
        warning.enabled = false;
        Play(runState);
        animator.speed = 2f;
        ChargeEffect.Dash(new Vector3(transform.position.x, body.bounds.min.y + 0.1f, transform.position.z),
            transform.forward);

        if (!chargeHit && distance <= body.radius * transform.lossyScale.x + 1f)
        {
            chargeHit = true;
            PlayerController target = player.GetComponent<PlayerController>();
            int before = target.Health;
            target.TakeHit(chargeDamage, transform);
            if (!target.IsDodging) ChargeEffect.Impact(player.position + Vector3.up * 0.7f);

            // Chỉ hất văng khi thật sự trúng (không né, không đỡ)
            if (target.Health < before && !target.IsBlocking)
            {
                target.Knockback(transform.forward);
                EndCharge();
            }
        }

        if (chargeTime >= chargeWindup + chargeDuration) EndCharge();
        return transform.forward * chargeSpeed;
    }

    void EndCharge()
    {
        charging = false;
        warning.enabled = false;
        animator.speed = enraged ? 1.3f : 1f;
        nextChargeTime = Time.time + chargeCooldown;
        nextAttackTime = Time.time + 1f; // nghỉ 1 giây, cơ hội để phản đòn
    }

    void Enrage()
    {
        enraged = true;
        runSpeed *= rageBoost;
        attackCooldown /= rageBoost;
        chargeCooldown /= rageBoost;
        animator.speed = 1.3f;
        PlayRandom(growlSounds);

        // Nhuộm đỏ cả con quái
        foreach (var part in GetComponentsInChildren<SkinnedMeshRenderer>())
            foreach (var material in part.materials)
                material.color = rageColor;
    }

    void Face(Vector3 direction)
    {
        if (direction == Vector3.zero) return;
        transform.rotation = Quaternion.RotateTowards(transform.rotation,
            Quaternion.LookRotation(direction), turnSpeed * Time.deltaTime);
    }

    public void Play(string state, bool restart = false)
    {
        if (current == state && !restart) return;
        current = state;

        if (!animator.HasState(0, Animator.StringToHash(state)))
        {
            Debug.LogWarning(name + ": không tìm thấy state " + state);
            return;
        }
        animator.CrossFadeInFixedTime(state, 0.15f, 0, 0f);
    }

    // Vẽ tầm phát hiện (vàng) và tầm đánh (đỏ) trong Scene
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}