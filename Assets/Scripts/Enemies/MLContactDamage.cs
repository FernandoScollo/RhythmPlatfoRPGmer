using UnityEngine;

public class MLContactDamage : MonoBehaviour
{
    [SerializeField, Min(0f)] private float damage = 1f;
    private void Hit(Collider2D other)
    {
        if (!isActiveAndEnabled) return;
        var player = other.GetComponentInParent<MLPlayerMovement>();
        if (player != null) player.GetComponent<MLHealth>()?.TakeDamage(damage);
    }
    private void OnCollisionEnter2D(Collision2D collision) { Hit(collision.collider); }
    private void OnCollisionStay2D(Collision2D collision) { Hit(collision.collider); }
    private void OnTriggerEnter2D(Collider2D other) { Hit(other); }
    private void OnTriggerStay2D(Collider2D other) { Hit(other); }
}
