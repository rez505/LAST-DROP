using System.Collections.Generic;
using UnityEngine;

public class BattleArena : MonoBehaviour
{
    public Vector3 size = new Vector3(15f, 5f, 15f);
    public Material wallMaterial;
    public Color fenceColor = new Color(1f, 0.35f, 0.1f);
    public float fenceHeight = 2f;
    public float postSpacing = 1.2f;

    [Header("Tự sinh quái")]
    public EnemyAI enemyPrefab;
    public int enemyCount = 6;      // tổng số quái phải diệt
    public int maxAtOnce = 3;       // số quái tối đa cùng lúc
    public float spawnInterval = 1.5f;

    [Header("Mini boss")]
    [Range(0f, 1f)] public float miniBossChance = 0.15f;
    public int maxMiniBoss = 1;          // tối đa mỗi khu
    public float miniBossScale = 1.6f;
    public float miniBossHealth = 3f;    // nhân máu
    public float miniBossDamage = 1.5f;  // nhân sát thương
    public Color miniBossColor = new Color(1f, 0.75f, 0.2f);

    [Header("Boss của khu này (để trống nếu không có)")]
    public EnemyAI bossPrefab;
    public Transform bossPoint;             // chỗ boss xuất hiện, trống = giữa khu
    public bool bossAfterMinions = true;    // diệt hết quái nhỏ boss mới ra
    bool bossSpawned;

    int miniBossCount;
    int spawned;
    float nextSpawnTime;

    [Header("Quái trong khu (để trống sẽ tự tìm quái nằm trong khung)")]
    public List<EnemyAI> enemies = new List<EnemyAI>();

    enum State { Waiting, Fighting, Cleared }

    State state = State.Waiting;
    Transform player;
    GameObject walls;
    int alive;

    void Start()
    {
        PlayerController controller = FindAnyObjectByType<PlayerController>();
        if (controller != null) player = controller.transform;

        if (enemies.Count == 0)
            foreach (EnemyAI enemy in FindObjectsByType<EnemyAI>())
                if (Inside(enemy.transform.position, 0f)) enemies.Add(enemy);

        // Quái đứng chờ cho tới khi người chơi vào khu
        foreach (EnemyAI enemy in enemies) enemy.detectRange = 0f;

        BuildWalls();
    }

    void Update()
    {
        if (player == null || state == State.Cleared) return;

        if (state == State.Waiting)
        {
            // Phải vào hẳn bên trong mới đóng tường, tránh kẹt người
            if ((enemies.Count > 0 || enemyPrefab != null || bossPrefab != null) && Inside(player.position, 1.5f))
            {
                state = State.Fighting;
                walls.SetActive(true);
                foreach (EnemyAI enemy in enemies)
                    if (enemy != null) enemy.detectRange = 100f;
            }
            return;
        }

        int active = 0;
        foreach (EnemyAI enemy in enemies)
            if (enemy != null && (!enemy.didStart || !enemy.IsDead)) active++;

        int waiting = enemyPrefab != null ? Mathf.Max(enemyCount - spawned, 0) : 0;

        if (waiting > 0 && active < Mathf.Max(maxAtOnce, 1) && Time.time >= nextSpawnTime)
        {
            Spawn();
            nextSpawnTime = Time.time + spawnInterval;
            active++;
            waiting--;
        }

        if (bossPrefab != null && !bossSpawned)
        {
            if (!bossAfterMinions || (active == 0 && waiting == 0))
            {
                SpawnBoss();
                active++;
            }
            else waiting++; // boss chưa ra vẫn tính là còn lại
        }

        alive = active + waiting;
        if (alive == 0)
        {
            state = State.Cleared;
            walls.SetActive(false);
        }
    }

    void SpawnBoss()
    {
        Vector3 position = bossPoint != null ? bossPoint.position : transform.position;
        if (Physics.Raycast(position + Vector3.up * size.y, Vector3.down, out RaycastHit hit,
                size.y * 2f, ~(1 << 2), QueryTriggerInteraction.Ignore))
            position = hit.point + Vector3.up * 0.2f;

        // Quay mặt về phía người chơi
        Vector3 look = player.position - position;
        look.y = 0;
        Quaternion rotation = look != Vector3.zero ? Quaternion.LookRotation(look) : Quaternion.identity;

        EnemyAI boss = Instantiate(bossPrefab, position, rotation);
        boss.detectRange = 100f;
        enemies.Add(boss);
        bossSpawned = true;
    }

    void Spawn()
    {
        // Chọn chỗ ngẫu nhiên trong khu, cách người chơi ít nhất 4 đơn vị
        Vector3 position = transform.position;
        for (int i = 0; i < 20; i++)
        {
            Vector3 local = new Vector3(
                Random.Range(-0.5f, 0.5f) * (size.x - 3f), 0,
                Random.Range(-0.5f, 0.5f) * (size.z - 3f));
            position = transform.TransformPoint(local);
            if (Vector3.Distance(position, player.position) >= 4f) break;
        }

        // Đặt quái lên mặt đất
        if (Physics.Raycast(position + Vector3.up * size.y, Vector3.down, out RaycastHit hit,
                size.y * 2f, ~(1 << 2), QueryTriggerInteraction.Ignore))
            position = hit.point + Vector3.up * 0.2f;
        else
            position += Vector3.up * 0.5f;

        EnemyAI enemy = Instantiate(enemyPrefab, position, Quaternion.identity);
        enemy.detectRange = 100f;

        if (miniBossCount < maxMiniBoss && Random.value < miniBossChance)
        {
            miniBossCount++;
            enemy.gameObject.AddComponent<MiniBoss>()
                .Setup(miniBossScale, miniBossHealth, miniBossDamage, miniBossColor);
        }
        enemies.Add(enemy);
        spawned++;
    }

    bool Inside(Vector3 position, float margin)
    {
        Vector3 local = transform.InverseTransformPoint(position);
        return Mathf.Abs(local.x) < size.x / 2f - margin
            && Mathf.Abs(local.z) < size.z / 2f - margin
            && Mathf.Abs(local.y) < size.y;
    }

    void BuildWalls()
    {
        walls = new GameObject("Walls");
        walls.transform.SetParent(transform, false);

        float x = size.x / 2f, z = size.z / 2f;
        AddWall(new Vector3(0, 0, z), new Vector3(size.x, size.y, 0.5f));
        AddWall(new Vector3(0, 0, -z), new Vector3(size.x, size.y, 0.5f));
        AddWall(new Vector3(x, 0, 0), new Vector3(0.5f, size.y, size.z));
        AddWall(new Vector3(-x, 0, 0), new Vector3(0.5f, size.y, size.z));
        walls.SetActive(false);
    }

    void AddWall(Vector3 position, Vector3 scale)
    {
        // Phần chặn đường: tàng hình, cao hết khu
        GameObject wall = new GameObject("Wall");
        wall.layer = 2; // Ignore Raycast
        wall.transform.SetParent(walls.transform, false);
        wall.transform.localPosition = position + Vector3.up * (size.y / 2f - 1f);
        wall.AddComponent<BoxCollider>().size = scale;

        // Phần nhìn thấy: hàng rào song thưa
        bool alongX = scale.x > scale.z;
        float length = alongX ? scale.x : scale.z;
        Vector3 direction = alongX ? Vector3.right : Vector3.forward;

        int posts = Mathf.Max(Mathf.CeilToInt(length / postSpacing), 1);
        for (int i = 0; i <= posts; i++)
        {
            Vector3 offset = direction * (length * i / posts - length / 2f);
            AddBar(position + offset + Vector3.up * fenceHeight / 2f,
                new Vector3(0.12f, fenceHeight, 0.12f));
        }

        // Hai thanh ngang
        Vector3 rail = direction * length + new Vector3(alongX ? 0 : 0.08f, 0.08f, alongX ? 0.08f : 0);
        AddBar(position + Vector3.up * fenceHeight * 0.5f, rail);
        AddBar(position + Vector3.up * fenceHeight * 0.95f, rail);
    }

    void AddBar(Vector3 position, Vector3 scale)
    {
        GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(bar.GetComponent<Collider>());
        bar.transform.SetParent(walls.transform, false);
        bar.transform.localPosition = position;
        bar.transform.localScale = scale;

        var renderer = bar.GetComponent<MeshRenderer>();
        if (wallMaterial != null) renderer.sharedMaterial = wallMaterial;
        else renderer.material.color = fenceColor;
    }

    void OnGUI()
    {
        if (state != State.Fighting) return;
        float s = Screen.height / 1080f;
        var style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            fontSize = Mathf.RoundToInt(36 * s)
        };
        style.normal.textColor = Color.white;
        GUI.Label(new Rect(0, 40 * s, Screen.width, 60 * s), "Quái còn lại: " + alive, style);
    }

    // Vẽ khung khu vực trong Scene để dễ đặt
    void OnDrawGizmos()
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(Vector3.up * (size.y / 2f - 1f), size);
    }
}