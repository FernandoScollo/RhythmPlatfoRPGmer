using UnityEngine;

// Pulses are accepted only while armed; never queue beats during an attack.
public class MLRhythmAttackGate : MonoBehaviour
{
    [SerializeField] private RhythmPlatformController rhythm;
    [SerializeField] private bool attackOnA;
    [SerializeField] private bool attackOnB = true;
    public bool HasSelectedChannels => attackOnA || attackOnB;
    private bool armed, pulse, subscribed;
    private float armedAt;
    private void OnEnable() { Subscribe(); }
    private void Start() { Subscribe(); }
    private void Subscribe()
    {
        if (subscribed) return;
        if (rhythm == null) rhythm = RhythmPlatformController.Instance;
        if (rhythm == null) return;
        rhythm.OnPlatformsAActivated.AddListener(OnA);
        rhythm.OnPlatformsBActivated.AddListener(OnB);
        subscribed = true;
    }
    public void Arm() { armed = true; pulse = false; armedAt = Time.fixedTime; }
    public void Disarm() { armed = pulse = false; }
    public bool Consume()
    {
        if (!HasSelectedChannels || !pulse) return false;
        Disarm(); return true;
    }
    private void OnA() { Accept(attackOnA); }
    private void OnB() { Accept(attackOnB); }
    private void Accept(bool selected)
    {
        if (selected && armed && Time.fixedTime > armedAt) pulse = true;
    }
    private void OnDisable()
    {
        if (subscribed && rhythm != null)
        {
            rhythm.OnPlatformsAActivated.RemoveListener(OnA);
            rhythm.OnPlatformsBActivated.RemoveListener(OnB);
        }
        subscribed = false; Disarm();
    }
}
