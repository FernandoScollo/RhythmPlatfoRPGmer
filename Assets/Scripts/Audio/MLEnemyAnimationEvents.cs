using UnityEngine;

public class MLEnemyAnimationEvents : MonoBehaviour
{
    private MLCharacterSFX audioOwner;
    private void Awake() { audioOwner = GetComponentInParent<MLCharacterSFX>(); }
    public void Footstep() { if (audioOwner != null) audioOwner.Footstep(); }
}
