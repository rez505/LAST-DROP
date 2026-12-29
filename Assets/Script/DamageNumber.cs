using UnityEngine;

// Số sát thương bay lên. Không cần gắn vào object nào.
public class DamageNumber : MonoBehaviour
{
    const float Lifetime = 0.8f;

    int damage;
    float age;
    Vector3 drift;

    public static void Show(Vector3 position, int damage)
    {
        var number = new GameObject("DamageNumber").AddComponent<DamageNumber>();
        number.damage = damage;
        number.transform.position = position;
        // Lệch ngẫu nhiên để các số không chồng lên nhau
        number.drift = new Vector3(Random.Range(-0.5f, 0.5f), 1.2f, Random.Range(-0.5f, 0.5f));
    }

    void Update()
    {
        age += Time.deltaTime;
        transform.position += drift * Time.deltaTime;
        if (age >= Lifetime) Destroy(gameObject);
    }

    void OnGUI()
    {
        if (Camera.main == null) return;
        Vector3 screen = Camera.main.WorldToScreenPoint(transform.position);
        if (screen.z <= 0) return;

        float s = Screen.height / 1080f;
        float t = age / Lifetime;
        float pop = 1f + 0.5f * Mathf.Clamp01(1f - age / 0.15f); // nảy to lúc mới hiện

        var style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            fontSize = Mathf.RoundToInt(44 * s * pop)
        };
        Rect r = new Rect(screen.x - 100 * s, Screen.height - screen.y - 40 * s, 200 * s, 80 * s);
        float alpha = 1f - t * t;

        // Viền đen rồi tới chữ vàng
        style.normal.textColor = new Color(0f, 0f, 0f, alpha);
        GUI.Label(new Rect(r.x + 3 * s, r.y + 3 * s, r.width, r.height), damage.ToString(), style);
        style.normal.textColor = new Color(1f, 0.85f, 0.2f, alpha);
        GUI.Label(r, damage.ToString(), style);
    }
}
