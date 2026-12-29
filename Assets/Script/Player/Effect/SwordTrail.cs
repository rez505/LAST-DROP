using UnityEngine;

public class SwordTrail : MonoBehaviour
{
    public TrailRenderer trail;

    [Header("Khoảng vung kiếm trong clip (0 đến 1)")]
    [Range(0f, 1f)] public float startAt = 0.15f;
    [Range(0f, 1f)] public float endAt = 0.6f;

    Animator animator;

    void Start()
    {
        animator = GetComponentInChildren<Animator>();
        trail.emitting = false;
    }

    void LateUpdate()
    {
        AnimatorStateInfo info = animator.IsInTransition(0)
            ? animator.GetNextAnimatorStateInfo(0)
            : animator.GetCurrentAnimatorStateInfo(0);

        // Chỉ bật khi state có Tag "Attack" và đang ở đoạn vung kiếm
        trail.emitting = info.IsTag("Attack")
            && info.normalizedTime >= startAt && info.normalizedTime <= endAt;
    }
}
