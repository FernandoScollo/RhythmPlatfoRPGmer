using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(MLRhythmAttackGate), typeof(MLEnemyMovement), typeof(MLHealth))]
public class MLEnemyMeleeAttack : MonoBehaviour
{
    public enum AttackState { Idle, PrepareCharge, WaitCharge, Charge, PrepareJump, WaitJump, Jump, Recovery }
    [SerializeField, Min(0f)] private float attackRange = 5f;
    [SerializeField, Min(0f)] private float preparationTime = 0.25f;
    [SerializeField, Min(0.1f)] private float chargeSpeed = 7f;
    [SerializeField, Min(0.01f)] private float chargeDuration = 0.6f;
    [SerializeField, Min(0.1f)] private float jumpSpeed = 12f;
    [SerializeField, Min(0.1f)] private float maxJumpHorizontalSpeed = 7f;
    [SerializeField, Min(0f)] private float recoveryTime = 0.7f;
    [SerializeField, Min(0f)] private float comboCooldown = 1.5f;
    [SerializeField, Min(0.1f)] private float airborneTimeout = 4f;
    [SerializeField] private AttackState state;
    public UnityEvent OnChargeStarted = new UnityEvent();
    public UnityEvent OnJumpStarted = new UnityEvent();
    public UnityEvent OnLanded = new UnityEvent();
    public bool IsBusy => isActiveAndEnabled && state != AttackState.Idle;
    private MLRhythmAttackGate gate;
    private MLEnemyMovement movement;
    private MLEnemyVision vision;
    private MLHealth health;
    private Transform target;
    private float timer, readyAt, chargeDirection;
    private bool leftGround;
    private void Awake()
    {
        gate = GetComponent<MLRhythmAttackGate>(); movement = GetComponent<MLEnemyMovement>();
        vision = GetComponent<MLEnemyVision>(); health = GetComponent<MLHealth>();
    }
    public bool TryPrepare(Transform candidate)
    {
        if (!isActiveAndEnabled || IsBusy || Time.time < readyAt || !gate.HasSelectedChannels) return false;
        target = candidate;
        if (!ValidTarget() || !movement.IsGrounded) return false;
        Enter(AttackState.PrepareCharge); return true;
    }
    private bool ValidTarget()
    {
        if (target == null || !target.gameObject.activeInHierarchy || health.IsDead) return false;
        var targetHealth = target.GetComponent<MLHealth>();
        return targetHealth != null && !targetHealth.IsDead &&
            Vector2.Distance(transform.position, target.position) <= attackRange &&
            vision != null && vision.CanSeeTarget();
    }
    // Called by AI after rhythm transitions: one component owns movement at a time.
    public void Tick()
    {
        if (!IsBusy) return;
        if (health.IsDead || target == null || !target.gameObject.activeInHierarchy || target.GetComponent<MLHealth>().IsDead)
        { Cancel(); return; }
        timer += Time.fixedDeltaTime;
        switch (state)
        {
            case AttackState.PrepareCharge:
            case AttackState.PrepareJump:
                movement.Move(0f, 0f);
                movement.FaceTarget(target);
                if (timer >= preparationTime)
                {
                    bool jump = state == AttackState.PrepareJump;
                    gate.Arm(); Enter(jump ? AttackState.WaitJump : AttackState.WaitCharge);
                }
                break;
            case AttackState.WaitCharge:
            case AttackState.WaitJump:
                movement.Move(0f, 0f);
                if (!gate.HasSelectedChannels || !ValidTarget()) { Cancel(); break; }
                if (!gate.Consume()) break;
                if (!movement.IsGrounded) { Cancel(); break; }
                if (state == AttackState.WaitCharge)
                {
                    chargeDirection = Mathf.Sign(target.position.x - transform.position.x);
                    Enter(AttackState.Charge); OnChargeStarted.Invoke();
                    if (!movement.Move(chargeDirection, chargeSpeed)) Enter(AttackState.PrepareJump);
                }
                else if (movement.TryJumpAt(target, jumpSpeed, maxJumpHorizontalSpeed))
                { leftGround = false; Enter(AttackState.Jump); OnJumpStarted.Invoke(); }
                else Cancel();
                break;
            case AttackState.Charge:
                if (!movement.Move(chargeDirection, chargeSpeed) || timer >= chargeDuration)
                { movement.Move(0f, 0f); Enter(AttackState.PrepareJump); }
                break;
            case AttackState.Jump:
                if (!movement.IsGrounded) leftGround = true;
                if ((leftGround && movement.IsGrounded) || timer >= airborneTimeout)
                {
                    movement.Move(0f, 0f);
                    if (movement.IsGrounded) OnLanded.Invoke();
                    Enter(AttackState.Recovery);
                }
                break;
            case AttackState.Recovery:
                movement.Move(0f, 0f);
                if (timer >= recoveryTime) Cancel();
                break;
        }
    }
    private void Enter(AttackState next) { state = next; timer = 0f; }
    private void Cancel()
    {
        gate.Disarm(); movement.Move(0f, 0f);
        readyAt = Time.time + comboCooldown; target = null; Enter(AttackState.Idle);
    }
    private void OnDisable()
    {
        if (gate != null) gate.Disarm();
        if (movement != null) movement.StopHorizontal();
        target = null; state = AttackState.Idle;
    }
}
