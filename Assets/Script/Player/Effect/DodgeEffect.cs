using System.Collections;
using UnityEngine;

[RequireComponent(typeof(PlayerController))]
public class DodgeEffect : MonoBehaviour
{
    public Material ghostMaterial;
    public Color color = new Color(0.3f, 0.7f, 1f, 0.6f);
    public float spawnInterval = 0.05f;
    public float fadeTime = 0.3f;

    PlayerController player;
    float nextSpawn;

    void Start() => player = GetComponent<PlayerController>();

    void LateUpdate()
    {
        if (ghostMaterial == null || !player.IsDodging || player.IsUsingSkill || Time.time < nextSpawn) return;
        nextSpawn = Time.time + spawnInterval;

        // Chụp lại dáng hiện tại của thân người
        foreach (var skin in GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            Mesh mesh = new Mesh();
            skin.BakeMesh(mesh, true);
            Spawn(mesh, skin.transform, Vector3.one, true);
        }

        // Kiếm, khiên và các phần không có xương
        foreach (var part in GetComponentsInChildren<MeshFilter>())
        {
            var r = part.GetComponent<MeshRenderer>();
            if (r != null && r.enabled && part.sharedMesh != null)
                Spawn(part.sharedMesh, part.transform, part.transform.lossyScale, false);
        }
    }

    void Spawn(Mesh mesh, Transform source, Vector3 scale, bool destroyMesh)
    {
        GameObject ghost = new GameObject("Ghost");
        ghost.transform.SetPositionAndRotation(source.position, source.rotation);
        ghost.transform.localScale = scale;
        ghost.AddComponent<MeshFilter>().sharedMesh = mesh;

        MeshRenderer renderer = ghost.AddComponent<MeshRenderer>();
        var materials = new Material[mesh.subMeshCount];
        for (int i = 0; i < materials.Length; i++) materials[i] = ghostMaterial;
        renderer.sharedMaterials = materials;

        StartCoroutine(Fade(ghost, renderer, destroyMesh ? mesh : null));
    }

    IEnumerator Fade(GameObject ghost, MeshRenderer renderer, Mesh mesh)
    {
        var block = new MaterialPropertyBlock();
        for (float t = 0; t < fadeTime; t += Time.deltaTime)
        {
            Color c = color;
            c.a *= 1f - t / fadeTime;
            block.SetColor("_BaseColor", c);
            renderer.SetPropertyBlock(block);
            yield return null;
        }
        Destroy(ghost);
        if (mesh != null) Destroy(mesh);
    }
}