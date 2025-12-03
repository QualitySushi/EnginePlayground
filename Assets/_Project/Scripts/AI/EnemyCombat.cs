using UnityEngine;

/// <summary>
/// Enemy combat logic:
/// - Does NOTHING until Engage(attacker) is called (e.g. when the player hits it).
/// - Once engaged, it auto-attacks its target on a tick-based interval,
///   while in melee range.
/// - Disengages if the target disappears or dies.
/// - On death, awards Combat XP to the player and can drop an item pickup.
/// </summary>
[RequireComponent(typeof(Health))]
public class EnemyCombat : MonoBehaviour
{
    [Header("Attack Settings")]
    [Tooltip("Damage dealt per successful hit on the player.")]
    public int damagePerHit = 4;

    [Tooltip("How many ticks between attacks.")]
    public int attackIntervalTicks = 3;

    [Tooltip("Melee range in tiles (Chebyshev distance).")]
    public int meleeRangeTiles = 1;

    [Header("XP Reward")]
    [Tooltip("Combat XP granted to the killer (for now: the player singleton).")]
    public int xpReward = 25;

    [Header("Drop (Demo)")]
    [Tooltip("Pickup prefab to spawn on death (must have ItemPickup).")]
    public GameObject dropPrefab;

    [Tooltip("Name of the item to assign to the pickup. If empty, uses the prefab's default.")]
    public string dropItemName = "Training Sword";

    [Tooltip("Quantity to assign on the pickup.")]
    public int dropQuantity = 1;

    [Range(0f, 1f)]
    [Tooltip("Chance to drop this item on death (1 = always).")]
    public float dropChance = 1f;

    // Exposed so AI can decide whether to chase or idle.
    public bool IsEngaged { get; private set; } = false;
    public Transform CurrentTarget { get; private set; }

    private Health _myHealth;
    private Health _targetHealth;

    private int _nextAttackTick = 0;

    private void Awake()
    {
        _myHealth = GetComponent<Health>();

        // Award XP & drop on death
        if (_myHealth != null)
        {
            _myHealth.onDeath.AddListener(HandleDeath);
        }
    }

    private void OnEnable()
    {
        GameTickManager.OnTick += HandleTick;
    }

    private void OnDisable()
    {
        GameTickManager.OnTick -= HandleTick;

        if (_myHealth != null)
        {
            _myHealth.onDeath.RemoveListener(HandleDeath);
        }
    }

    /// <summary>
    /// Called when this enemy is attacked.
    /// Puts the enemy into combat and sets its target.
    /// </summary>
    public void Engage(Transform attacker)
    {
        if (attacker == null)
            return;

        IsEngaged = true;
        CurrentTarget = attacker;
        _targetHealth = attacker.GetComponent<Health>();

        // Next attack can happen immediately on next valid tick.
        _nextAttackTick = 0;
    }

    public void Disengage()
    {
        IsEngaged = false;
        CurrentTarget = null;
        _targetHealth = null;
    }

    private void HandleTick(int tick)
    {
        if (!IsEngaged || CurrentTarget == null || _targetHealth == null)
            return;

        // Unity "fake null" safety checks
        if (_targetHealth == null || _targetHealth.Equals(null) ||
            CurrentTarget == null || CurrentTarget.Equals(null))
        {
            Disengage();
            return;
        }

        // Check melee range (Chebyshev distance in tile space)
        Vector2Int myGrid     = GridSettings.WorldToGrid(transform.position);
        Vector2Int targetGrid = GridSettings.WorldToGrid(CurrentTarget.position);
        Vector2Int delta      = targetGrid - myGrid;

        int range      = Mathf.Max(1, meleeRangeTiles);
        int chebyshev  = Mathf.Max(Mathf.Abs(delta.x), Mathf.Abs(delta.y));

        if (chebyshev > range)
        {
            // Out of melee range – movement AI will handle closing the gap.
            return;
        }

        // Tick-based cooldown
        if (tick < _nextAttackTick)
            return;

        // Deal damage to the target (VFX handled by target's Health)
        _targetHealth.TakeDamage(damagePerHit);

        // Schedule next swing
        _nextAttackTick = tick + Mathf.Max(1, attackIntervalTicks);
    }

    private void HandleDeath()
    {
        // 1) Give Combat XP
        if (PlayerSkills.Instance != null && xpReward > 0)
        {
            PlayerSkills.Instance.AddXp(PlayerSkills.SkillId.Combat, xpReward);
        }

        // 2) Drop item (for demo)
        TryDropItem();

        Debug.Log($"[Combat] Enemy died, granted {xpReward} Combat XP.");
    }

    private void TryDropItem()
    {
        if (dropPrefab == null)
            return;

        if (Random.value > dropChance)
            return;

        var pickupObj = Instantiate(dropPrefab, transform.position, Quaternion.identity);
        var pickup = pickupObj.GetComponent<ItemPickup>();

        if (pickup != null)
        {
            if (!string.IsNullOrEmpty(dropItemName))
                pickup.itemName = dropItemName;

            pickup.quantity = Mathf.Max(1, dropQuantity);
        }
    }
}
