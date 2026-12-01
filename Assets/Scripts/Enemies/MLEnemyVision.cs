using UnityEngine;

public class MLEnemyVision : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField, Min(0f)] private float distance = 8f;
    [SerializeField, Range(0f, 360f)] private float angle = 120f;
    [SerializeField] private LayerMask blockers = 1984;
    public Transform Target => target;
    public bool CanSeeTarget()
    {
        if (target == null || !target.gameObject.activeInHierarchy) return false;
        var health = target.GetComponent<MLHealth>();
        if (health != null && health.IsDead) return false;
        var own = GetComponent<Collider2D>();
        var other = target.GetComponent<Collider2D>();
        Vector2 origin = own != null ? own.bounds.center : transform.position;
        Vector2 end = other != null ? other.bounds.center : target.position;
        Vector2 delta = end - origin;
        if (delta.magnitude > distance || Vector2.Angle(Vector2.right * Mathf.Sign(transform.localScale.x), delta) > angle * 0.5f) return false;
        foreach (var hit in Physics2D.RaycastAll(origin, delta.normalized, delta.magnitude, blockers))
            if (!hit.collider.isTrigger && !hit.transform.IsChildOf(transform) && !hit.transform.IsChildOf(target)) return false;
        return true;
    }
    private void OnDrawGizmosSelected()
    {
        var col = GetComponent<Collider2D>();
        Vector3 origin = col != null ? col.bounds.center : transform.position;
        Vector3 facing = Vector3.right * Mathf.Sign(transform.localScale.x);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(origin, distance);
        Gizmos.DrawRay(origin, Quaternion.Euler(0, 0, angle / 2) * facing * distance);
        Gizmos.DrawRay(origin, Quaternion.Euler(0, 0, -angle / 2) * facing * distance);
    }
}
