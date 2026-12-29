using UnityEngine;

[RequireComponent(typeof(PlayerController))]
public class ShieldEffect : MonoBehaviour
{
    public Material shieldMaterial;
    public Color color = new Color(0.3f, 0.7f, 1f, 0.7f);
    public float size = 1f;
    public float height = 0.7f;
    public float forward = 0.6f;

    PlayerController player;
    Transform shield;
    MeshRenderer shieldRenderer;
    MaterialPropertyBlock block;

    void Start()
    {
        player = GetComponent<PlayerController>();
        if (shieldMaterial == null) { enabled = false; return; }

        GameObject go = new GameObject("ShieldEffect");
        shield = go.transform;
        shield.SetParent(transform, false);
        go.AddComponent<MeshFilter>().mesh = CreateShield();
        shieldRenderer = go.AddComponent<MeshRenderer>();
        shieldRenderer.sharedMaterial = shieldMaterial;
        shieldRenderer.enabled = false;
        block = new MaterialPropertyBlock();
    }

    void LateUpdate()
    {
        shieldRenderer.enabled = player.IsBlocking;
        if (!player.IsBlocking) return;

        // Chớp sáng và phồng nhẹ khi vừa đỡ trúng
        float flash = Mathf.Clamp01(1f - (Time.time - player.LastBlockHitTime) / 0.25f);
        shield.localPosition = new Vector3(0, height, forward);
        shield.localScale = Vector3.one * size * (1f + 0.25f * flash);
        block.SetColor("_BaseColor", Color.Lerp(color, Color.white, flash));
        shieldRenderer.SetPropertyBlock(block);
    }

    // Vẽ hình khiên: viền sáng, bên trong mờ
    Mesh CreateShield()
    {
        Vector2[] outline = {
            new(-0.5f, 0.55f), new(0f, 0.65f), new(0.5f, 0.55f), new(0.48f, 0f),
            new(0.3f, -0.4f), new(0f, -0.65f), new(-0.3f, -0.4f), new(-0.48f, 0f) };
        int n = outline.Length;
        var vertices = new Vector3[n * 2 + 1];
        var colors = new Color[n * 2 + 1];
        var triangles = new System.Collections.Generic.List<int>();
        int center = n * 2;
        colors[center] = new Color(1, 1, 1, 0.15f);

        for (int i = 0; i < n; i++)
        {
            vertices[i] = outline[i];
            vertices[n + i] = outline[i] * 0.85f;
            colors[i] = Color.white;
            colors[n + i] = new Color(1, 1, 1, 0.35f);

            int j = (i + 1) % n;
            AddBothSides(triangles, i, j, n + j);
            AddBothSides(triangles, i, n + j, n + i);
            AddBothSides(triangles, n + i, n + j, center);
        }

        var mesh = new Mesh { vertices = vertices, colors = colors };
        mesh.SetTriangles(triangles, 0);
        return mesh;
    }

    void AddBothSides(System.Collections.Generic.List<int> list, int a, int b, int c)
    {
        list.AddRange(new[] { a, b, c, a, c, b });
    }
}
