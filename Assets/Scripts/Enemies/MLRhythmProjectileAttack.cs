using UnityEngine;

[RequireComponent(typeof(ProjectilShooter))]
public class MLRhythmProjectileAttack : MonoBehaviour
{
    [SerializeField] private RhythmPlatformController rhythm;
    [SerializeField] private Transform target;
    [Header("Fire on activation (shots move on the opposite channel)")]
    [SerializeField] private bool fireOnA = true;
    [SerializeField] private bool fireOnB;
    [Header("Colors by movement channel")]
    [SerializeField] private Color movesOnAColor = new Color(1f, 0.65f, 0.12f, 1f);
    [SerializeField] private Color movesOnBColor = new Color(0.25f, 0.75f, 1f, 1f);
    private ProjectilShooter shooter;
    private MLHealth health;
    private bool subscribed;
    private void Awake() { shooter = GetComponent<ProjectilShooter>(); health = GetComponent<MLHealth>(); }
    private void OnEnable() { Subscribe(); }
    private void Start() { Subscribe(); }
    private void Subscribe()
    {
        if (subscribed) return;
        if (rhythm == null) rhythm = RhythmPlatformController.Instance;
        if (rhythm == null) return;
        rhythm.OnPlatformsAActivated.AddListener(FireA);
        rhythm.OnPlatformsBActivated.AddListener(FireB);
        subscribed = true;
    }
    private void FireA() { if (fireOnA) Fire(true, movesOnBColor); }
    private void FireB() { if (fireOnB) Fire(false, movesOnAColor); }
    private void Fire(bool moveOnB, Color shotColor)
    {
        if (isActiveAndEnabled && (health == null || !health.IsDead))
            shooter.FireOnce(target, moveOnB, shotColor, rhythm);
    }
    private void OnDisable()
    {
        if (subscribed && rhythm != null)
        {
            rhythm.OnPlatformsAActivated.RemoveListener(FireA);
            rhythm.OnPlatformsBActivated.RemoveListener(FireB);
        }
        subscribed = false;
        if (shooter != null) shooter.Deactivate();
    }
}
