using UnityEngine;

[DefaultExecutionOrder(60)]
[RequireComponent(typeof(MLEnemyVision), typeof(MLEnemyMovement), typeof(MLHealth))]
public class MLEnemyAI : MonoBehaviour
{
    [SerializeField, Min(0f)] private float patrolDistance = 3f;
    [SerializeField, Min(0f)] private float patrolSpeed = 1.5f;
    [SerializeField, Min(0f)] private float chaseSpeed = 2.5f;
    [SerializeField, Min(0f)] private float loseSightDelay = 0.75f;
    private MLEnemyVision vision;
    private MLEnemyMovement movement;
    private MLHealth health;
    private MLEnemyMeleeAttack melee;
    public UnityEngine.Events.UnityEvent OnAlerted = new UnityEngine.Events.UnityEvent();
    private bool alerted;
    private float alertSeenAt = float.NegativeInfinity;
    private float homeX, direction = 1f, lastSeen = float.NegativeInfinity, lastSeenX;
    private void Awake()
    {
        vision = GetComponent<MLEnemyVision>(); movement = GetComponent<MLEnemyMovement>();
        health = GetComponent<MLHealth>(); homeX = transform.position.x;
        melee = GetComponent<MLEnemyMeleeAttack>();
    }
    private void FixedUpdate()
    {
        if (health.IsDead) { movement.Move(0f, 0f); return; }
        bool seesPlayer = vision.CanSeeTarget();
        if (seesPlayer)
        {
            alertSeenAt = Time.time;
            if (!alerted) { alerted = true; OnAlerted.Invoke(); }
        }
        else if ((melee == null || !melee.IsBusy) && Time.time - alertSeenAt > Mathf.Max(1.5f, loseSightDelay)) alerted = false;
        if (melee != null && melee.IsBusy) { melee.Tick(); return; }
        if (vision.CanSeeTarget() && melee != null && melee.TryPrepare(vision.Target))
        { melee.Tick(); return; }
        if (vision.CanSeeTarget()) { lastSeen = Time.time; lastSeenX = vision.Target.position.x; }
        if (Time.time - lastSeen <= loseSightDelay)
        {
            float delta = lastSeenX - transform.position.x;
            movement.Move(Mathf.Abs(delta) < 0.2f ? 0f : delta, chaseSpeed);
            return;
        }
        if (transform.position.x >= homeX + patrolDistance) direction = -1f;
        else if (transform.position.x <= homeX - patrolDistance) direction = 1f;
        if (!movement.Move(direction, patrolSpeed)) direction *= -1f;
    }
}
