using UnityEngine;

[RequireComponent(typeof(MLHealth))]
public class MLEnemyDeath : MonoBehaviour
{
    private MLHealth health;
    private void Awake() { health = GetComponent<MLHealth>(); }
    private void OnEnable() { health.OnDied.AddListener(Die); }
    private void OnDisable() { health.OnDied.RemoveListener(Die); }
    private void Die() { gameObject.SetActive(false); }
}
