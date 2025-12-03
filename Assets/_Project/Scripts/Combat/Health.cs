using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Generic health component for anything that can take damage (player or enemy).
/// Also handles hit VFX (flash, damage numbers, impact puff) when damage is taken.
/// </summary>
public class Health : MonoBehaviour, IDamageable
{
    [Header("Health")]
    public int maxHealth = 10;
    public UnityEvent onDeath;

    [Header("Hit VFX")]
    [Tooltip("Whether this object should show hit VFX when damaged.")]
    public bool enableHitVFX = true;

    [Tooltip("Floating damage number prefab (world-space canvas with DamageNumber script).")]
    public DamageNumber damageNumberPrefab;

    [Tooltip("Simple impact puff prefab (quad with ImpactPuff script).")]
    public ImpactPuff impactPuffPrefab;

    [Tooltip("Vertical offset for damage numbers above this object.")]
    public float damageNumberHeight = 1.0f;

    [Tooltip("Vertical offset for impact puff below this object.")]
    public float impactPuffHeight = 0.2f;

    private int _current;

    private void Awake()
    {
        _current = maxHealth;
    }

    public void TakeDamage(int amount)
    {
        if (_current <= 0) return;

        _current -= amount;

        if (enableHitVFX)
        {
            PlayHitVFX(amount);
        }

        if (_current <= 0)
        {
            _current = 0;
            onDeath?.Invoke();
            Destroy(gameObject);
        }
    }

    private void PlayHitVFX(int amount)
    {
        Vector3 pos = transform.position;

        // Flash if this object has a HitFlash component.
        var flash = GetComponent<HitFlash>();
        if (flash != null)
        {
            flash.PlayFlash();
        }

        // Damage number (shows the amount taken).
        if (damageNumberPrefab != null)
        {
            var dn = Instantiate(
                damageNumberPrefab,
                pos + Vector3.up * damageNumberHeight,
                Quaternion.identity
            );
            dn.Initialize(amount);
        }

        // Impact puff on the ground.
        if (impactPuffPrefab != null)
        {
            Instantiate(
                impactPuffPrefab,
                pos + Vector3.up * impactPuffHeight,
                Quaternion.Euler(90f, 0f, 0f)
            );
        }
    }
}
