using UnityEngine;

public class CameraController : MonoBehaviour
{
    public Transform player;

    [Header("Góc nhìn")]
    public float distance = 6.5f;
    public float minDistance = 4f;
    public float maxDistance = 10f;
    public float lookHeight = 1f;
    public float fieldOfView = 55f;

    [Header("Điều khiển")]
    public float mouseSensitivity = 1.5f;
    public float followSmoothTime = 0.12f;
    public LayerMask obstacles = ~0;

    static float shake;
    public static void Shake(float strength) => shake = Mathf.Max(shake, strength);

    float yaw;
    float pitch = 28f;
    float currentDistance;
    Vector3 target;
    Vector3 followVelocity;

    void Start()
    {
        if (player == null)
        {
            Debug.LogError("Chưa kéo nhân vật vào ô Player của CameraController");
            enabled = false;
            return;
        }
        yaw = player.eulerAngles.y;
        currentDistance = distance;
        target = player.position + Vector3.up * lookHeight;
        GetComponent<Camera>().fieldOfView = fieldOfView;
        LockCursor(true);
    }

    void LateUpdate()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) LockCursor(false);
        if (Input.GetMouseButtonDown(0)) LockCursor(true);

        if (Cursor.lockState == CursorLockMode.Locked)
        {
            yaw += Input.GetAxis("Mouse X") * mouseSensitivity;
            pitch -= Input.GetAxis("Mouse Y") * mouseSensitivity;
        }
        pitch = Mathf.Clamp(pitch, 15f, 55f);

        // Lăn chuột để zoom
        distance = Mathf.Clamp(distance - Input.mouseScrollDelta.y * 0.5f, minDistance, maxDistance);

        // Lúc lướt thì camera bám sát ngay để nhân vật không lao vào màn hình
        PlayerController controller = player.GetComponent<PlayerController>();
        bool dodging = controller != null && controller.IsDodging;
        target = Vector3.SmoothDamp(target, player.position + Vector3.up * lookHeight,
            ref followVelocity, dodging ? 0.02f : followSmoothTime);

        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0);
        Vector3 back = rotation * Vector3.back;

        float wanted = distance;
        foreach (RaycastHit hit in Physics.SphereCastAll(target, 0.2f, back, distance,
                obstacles, QueryTriggerInteraction.Ignore))
        {
            // Bỏ qua người chơi và quái, chỉ tính vật cản của cảnh
            if (hit.collider is CharacterController) continue;
            if (hit.distance > 0f) wanted = Mathf.Min(wanted, hit.distance);
        }

        // Gặp vật cản thì vào ngay, hết cản thì lùi ra từ từ
        currentDistance = wanted < currentDistance
            ? wanted
            : Mathf.Lerp(currentDistance, wanted, 5f * Time.deltaTime);

        transform.SetPositionAndRotation(target + back * currentDistance, rotation);

        // Rung màn hình rồi tắt dần
        if (shake > 0f)
        {
            transform.position += Random.insideUnitSphere * shake;
            shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * 1.5f);
        }
    }

    void LockCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}