using UnityEngine;

/// <summary>
/// Auto-attack system for the player.
/// - Left-click an enemy once to select & engage.
/// - Player auto-attacks at a tick-based interval while in melee range.
/// - Clicking ground cancels the target.
/// Also spawns hit effects (flash, damage numbers, impact puff).
/// Damage is based on baseDamage + equipment + Combat level.
/// </summary>
[RequireComponent(typeof(PlayerInput))]
public class PlayerCombat : MonoBehaviour
{
    [Header("Attack Settings")]
    [Tooltip("Base damage dealt per successful hit (before equipment & skills).")]
    public int baseDamage = 4;

    [Tooltip("How many ticks between attacks (2 = 1 hit every 2 ticks).")]
    public int attackIntervalTicks = 2;

    [Tooltip("Tiles away from a clicked enemy we stop (1 = melee range).")]
    public int meleeRangeTiles = 1;

    [Header("Scaling")]
    [Tooltip("How much each point of equipment attack bonus adds to damage.")]
    public float equipmentAttackScale = 0.5f;

    [Tooltip("Optional: how much each Combat level contributes to damage.")]
    public float combatLevelScale = 0.2f;

    [Header("Visual Effects")]
    [Tooltip("Floating damage number prefab (world-space canvas with DamageNumber script).")]
    public DamageNumber damageNumberPrefab;

    [Tooltip("Simple impact puff prefab (quad with ImpactPuff script).")]
    public ImpactPuff impactPuffPrefab;

    private PlayerInput _input;
    private PlayerEquipment _equipment;
    private PlayerSkills _skills;

    // Current target
    private Transform _currentTarget;
    private Health _currentTargetHealth;

    private int _nextAttackTick = 0;

    private void Awake()
    {
        _input = GetComponent<PlayerInput>();
        _equipment = GetComponent<PlayerEquipment>();
        _skills = GetComponent<PlayerSkills>();
    }

    private void OnEnable()
    {
        GameTickManager.OnTick += HandleTick;
    }

    private void OnDisable()
    {
        GameTickManager.OnTick -= HandleTick;
    }

    private void HandleTick(int tick)
    {
        // 1) Handle new target selection / retarget
        if (_input.AttackPressed && _input.CurrentAttackTarget != null)
        {
            _currentTarget = _input.CurrentAttackTarget;
            _currentTargetHealth = _currentTarget.GetComponent<Health>();

            // Let the enemy know we engaged it
            var enemyCombat = _currentTarget.GetComponent<EnemyCombat>();
            if (enemyCombat != null)
            {
                enemyCombat.Engage(transform);
            }
        }

        // Clicking ground (AttackPressed true but no CurrentAttackTarget) cancels
        if (_input.AttackPressed && _input.CurrentAttackTarget == null)
        {
            ClearTarget();
        }

        // 2) No active target → nothing to do
        if (_currentTarget == null || _currentTargetHealth == null)
            return;

        // Target object destroyed?
        if (_currentTargetHealth == null || _currentTargetHealth.Equals(null) ||
            _currentTarget == null || _currentTarget.Equals(null))
        {
            ClearTarget();
            return;
        }

        // 3) Check melee range in tiles
        Vector2Int myGrid = GridSettings.WorldToGrid(transform.position);
        Vector2Int targetGrid = GridSettings.WorldToGrid(_currentTarget.position);
        Vector2Int delta = targetGrid - myGrid;

        int range = Mathf.Max(1, meleeRangeTiles);
        int chebyshev = Mathf.Max(Mathf.Abs(delta.x), Mathf.Abs(delta.y));
        if (chebyshev > range)
        {
            // Out of range; movement logic will move us closer
            return;
        }

        // 4) Tick-based attack cooldown
        if (tick < _nextAttackTick)
            return;

        // 5) Compute damage and perform the hit
        int dmg = ComputeDamage();
        if (dmg < 1) dmg = 1;

        _currentTargetHealth.TakeDamage(dmg);

        // Visual hit effects
        PlayHitEffects(dmg);

        // Schedule next swing
        _nextAttackTick = tick + Mathf.Max(1, attackIntervalTicks);
    }

    private int ComputeDamage()
    {
        int dmg = baseDamage;

        // Equipment contribution
        if (_equipment != null)
        {
            float equipAttack = _equipment.TotalAttackBonus;
            dmg += Mathf.RoundToInt(equipAttack * equipmentAttackScale);
        }

        // Combat level contribution
        if (_skills != null)
        {
            var combatSkill = _skills.GetSkill(PlayerSkills.SkillId.Combat);
            if (combatSkill != null)
            {
                dmg += Mathf.RoundToInt(combatSkill.level * combatLevelScale);
            }
        }

        return dmg;
    }

    private void PlayHitEffects(int damage)
    {
        if (_currentTarget == null)
            return;

        Vector3 hitPos = _currentTarget.position;

        // Flash on target (if it has HitFlash)
        var flash = _currentTarget.GetComponent<HitFlash>();
        if (flash != null)
        {
            flash.PlayFlash();
        }

        // Damage number
        if (damageNumberPrefab != null)
        {
            var dn = Instantiate(
                damageNumberPrefab,
                hitPos + Vector3.up * 1.0f,    // float above enemy
                Quaternion.identity
            );
            dn.Initialize(damage);
        }

        // Impact puff
        if (impactPuffPrefab != null)
        {
            Instantiate(
                impactPuffPrefab,
                hitPos + Vector3.up * 0.2f,    // slightly off ground
                Quaternion.Euler(90f, 0f, 0f)  // face upward
            );
        }
    }

    private void ClearTarget()
    {
        _currentTarget = null;
        _currentTargetHealth = null;
    }
}
