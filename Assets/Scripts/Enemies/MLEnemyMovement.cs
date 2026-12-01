using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class MLEnemyMovement : MonoBehaviour
{
    [SerializeField] private LayerMask terrain = 1984;
    [SerializeField, Min(0.01f)] private float edgeProbe = 0.25f;
    private Rigidbody2D body;
    private BoxCollider2D shape;
    private void Awake() { body = GetComponent<Rigidbody2D>(); shape = GetComponent<BoxCollider2D>(); }
    public bool IsGrounded => body != null && body.velocity.y <= 0.05f &&
        SolidRay(new Vector2(shape.bounds.center.x, shape.bounds.min.y + 0.05f), Vector2.down, 0.15f);
    public void StopHorizontal() { if (body != null) body.velocity = new Vector2(0f, body.velocity.y); }
    public void FaceTarget(Transform target)
    {
        float delta = target.position.x - transform.position.x;
        if (Mathf.Abs(delta) < 0.01f) return;
        Vector3 scale = transform.localScale; scale.x = Mathf.Abs(scale.x) * Mathf.Sign(delta); transform.localScale = scale;
    }
    public bool TryJumpAt(Transform target, float verticalSpeed, float maxHorizontalSpeed)
    {
        if (!IsGrounded || target == null) return false;
        Bounds b = shape.bounds;
        var targetCollider = target.GetComponent<Collider2D>();
        Vector2 aim = targetCollider != null ? targetCollider.bounds.center : target.position;
        RaycastHit2D floor = default;
        foreach (var hit in Physics2D.RaycastAll(aim, Vector2.down, 20f, terrain))
            if (!hit.collider.isTrigger && !hit.transform.IsChildOf(transform) && hit.normal.y > 0.65f)
            { floor = hit; break; }
        if (floor.collider == null) return false;
        float gravity = -Physics2D.gravity.y * body.gravityScale;
        if (gravity <= 0f) return false;
        float deltaY = floor.point.y - b.min.y;
        float discriminant = verticalSpeed * verticalSpeed - 2f * gravity * deltaY;
        if (discriminant <= 0f) return false;
        float flight = (verticalSpeed + Mathf.Sqrt(discriminant)) / gravity;
        float horizontal = (aim.x - b.center.x) / flight;
        if (Mathf.Abs(horizontal) > maxHorizontalSpeed) return false;
        // Sweep the body along the predicted arc, allowing only the final floor contact.
        Vector2 previous = b.center;
        for (int i = 1; i <= 24; i++)
        {
            float t = flight * i / 24f;
            Vector2 next = (Vector2)b.center + new Vector2(horizontal * t, verticalSpeed * t - gravity * t * t / 2f);
            Vector2 step = next - previous;
            foreach (var hit in Physics2D.BoxCastAll(previous, (Vector2)b.size * 0.95f, 0f, step.normalized, step.magnitude, terrain))
                if (!hit.collider.isTrigger && !hit.transform.IsChildOf(transform) &&
                    !(i == 24 && hit.collider == floor.collider && hit.normal.y > 0.65f)) return false;
            previous = next;
        }
        body.velocity = new Vector2(horizontal, verticalSpeed);
        if (Mathf.Abs(horizontal) > 0.01f)
        {
            Vector3 scale = transform.localScale; scale.x = Mathf.Abs(scale.x) * Mathf.Sign(horizontal); transform.localScale = scale;
        }
        return true;
    }
    private bool SolidRay(Vector2 origin, Vector2 direction, float distance)
    {
        foreach (var hit in Physics2D.RaycastAll(origin, direction, distance, terrain))
            if (!hit.collider.isTrigger && !hit.transform.IsChildOf(transform)) return true;
        return false;
    }
    public bool Move(float direction, float speed)
    {
        direction = Mathf.Abs(direction) < 0.01f ? 0f : Mathf.Sign(direction);
        Bounds b = shape.bounds;
        float look = edgeProbe + speed * Time.fixedDeltaTime;
        bool blocked = direction != 0f && (
            SolidRay(b.center, Vector2.right * direction, b.extents.x + look) ||
            !SolidRay(new Vector2(b.center.x + direction * (b.extents.x + look), b.min.y + 0.1f), Vector2.down, 0.1f + edgeProbe));
        body.velocity = new Vector2(blocked ? 0f : direction * speed, body.velocity.y);
        if (direction != 0f)
        {
            Vector3 scale = transform.localScale; scale.x = Mathf.Abs(scale.x) * direction; transform.localScale = scale;
        }
        return !blocked;
    }
    private void OnDisable() { if (body != null) body.velocity = Vector2.zero; }
}
