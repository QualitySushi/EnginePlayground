using UnityEngine;

/// <summary>
/// Tick-based grid AI with smooth 1-tile-per-tick movement.
/// - When NOT in combat: randomly wanders within a radius around its spawn,
///   but never outside the ground collider bounds.
/// - When in combat (EnemyCombat.IsEngaged):
///     * If target is within chaseStopRangeTiles → hold position and attack.
///     * If target is farther → move 1 tile toward target,
///       respecting collision (no walking into player, nodes, structures).
/// Uses GameTickManager.Instance.TickProgress for interpolation.
/// </summary>
[RequireComponent(typeof(Health))]
[RequireComponent(typeof(EnemyCombat))]
public class SimpleEnemyGridAI : MonoBehaviour
{
    [Header("Movement")]
    public bool allowDiagonal = true;

    [Tooltip("Tiles away from the target at which we stop chasing (Chebyshev distance).")]
    public int chaseStopRangeTiles = 1;

    [Header("Wander Settings")]
    [Tooltip("Max distance in tiles from spawn this NPC will wander when idle.")]
    public float wanderRadiusTiles = 10f;

    [Range(0f, 1f)]
    [Tooltip("Chance per tick to take a random 1-tile step while idle.")]
    public float wanderChancePerTick = 0.3f;

    [Header("Leash Settings")]
    [Tooltip("Max distance in tiles from spawn this NPC will chase the player.")]
    public float chaseLeashRadiusTiles = 12f;

    [Header("Ground Bounds")]
    [Tooltip("Collider that defines the allowed walkable area (e.g. your Ground).")]
    public Collider groundCollider;

    [Header("Collision")]
    [Tooltip("Layers this NPC cannot move into (Player, Resource, Structure, etc).")]
    public LayerMask solidMask;

    public Vector2Int CurrentGrid { get; private set; }
    public Vector2Int SpawnGrid { get; private set; }

    private Vector2Int _minGrid;
    private Vector2Int _maxGrid;

    private float _baseY;

    private Vector3 _stepStart;
    private Vector3 _stepEnd;
    private Vector3 _stepDir;

    private EnemyCombat _combat;

    private void OnEnable()
    {
        GameTickManager.OnTick += HandleTick;
    }

    private void OnDisable()
    {
        GameTickManager.OnTick -= HandleTick;
    }

    private void Start()
    {
        _combat = GetComponent<EnemyCombat>();

        _baseY = transform.position.y;
        CurrentGrid = GridSettings.WorldToGrid(transform.position);
        SpawnGrid = CurrentGrid;

        // Compute grid bounds from ground collider if assigned
        if (groundCollider != null)
        {
            Bounds b = groundCollider.bounds;

            _minGrid = GridSettings.WorldToGrid(new Vector3(b.min.x, _baseY, b.min.z));
            _maxGrid = GridSettings.WorldToGrid(new Vector3(b.max.x, _baseY, b.max.z));
        }
        else
        {
            // Fallback: simple box around spawn if no collider provided
            int r = Mathf.RoundToInt(wanderRadiusTiles);
            _minGrid = SpawnGrid - new Vector2Int(r, r);
            _maxGrid = SpawnGrid + new Vector2Int(r, r);
        }

        Vector3 world = GridSettings.GridToWorld(CurrentGrid, _baseY);

        _stepStart = world;
        _stepEnd   = world;
        _stepDir   = Vector3.forward;

        transform.position = world;
    }

    private void Update()
    {
        if (GameTickManager.Instance == null)
            return;

        float t = GameTickManager.Instance.TickProgress;

        // Interpolate position for this tick
        Vector3 pos = Vector3.Lerp(_stepStart, _stepEnd, t);
        transform.position = pos;

        if (_stepDir.sqrMagnitude > 0.0001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(_stepDir, Vector3.up);
            transform.rotation = targetRot;
        }
    }

    private void HandleTick(int tickCount)
    {
        bool hasCombatTarget = _combat != null && _combat.IsEngaged && _combat.CurrentTarget != null;

        if (hasCombatTarget)
        {
            HandleChaseTick();
        }
        else
        {
            HandleWanderTick();
        }
    }

    // ------------------------
    // COMBAT / CHASE BEHAVIOR
    // ------------------------
    private void HandleChaseTick()
    {
        Transform target = _combat.CurrentTarget;
        if (target == null)
        {
            StayOnCurrentTile();
            return;
        }

        Vector2Int targetGrid = GridSettings.WorldToGrid(target.position);
        Vector2Int delta      = targetGrid - CurrentGrid;

        int chebyshev = Mathf.Max(Mathf.Abs(delta.x), Mathf.Abs(delta.y));
        int stopRange = Mathf.Max(1, chaseStopRangeTiles);

        // Respect leash from spawn
        float leashRadiusSqr = chaseLeashRadiusTiles * chaseLeashRadiusTiles;
        Vector2Int fromSpawn = CurrentGrid - SpawnGrid;
        if (fromSpawn.sqrMagnitude > leashRadiusSqr)
        {
            // Too far from spawn, step back toward spawn instead
            Vector2Int backStep = GetStep(SpawnGrid - CurrentGrid);
            TryCommitStep(backStep);
            return;
        }

        if (chebyshev <= stopRange)
        {
            // Close enough: hold position, let EnemyCombat handle attacking.
            StayOnCurrentTile();
            return;
        }

        // Need to move closer 1 tile this tick
        Vector2Int step = GetStep(delta);
        TryCommitStep(step);
    }

    private void TryCommitStep(Vector2Int step)
    {
        if (step == Vector2Int.zero)
        {
            StayOnCurrentTile();
            return;
        }

        Vector2Int newGrid = CurrentGrid + step;

        // Inside region & leash?
        if (!IsInsideBounds(newGrid))
        {
            StayOnCurrentTile();
            return;
        }

        float maxRadius = Mathf.Max(wanderRadiusTiles, chaseLeashRadiusTiles);
        float maxRadiusSqr = maxRadius * maxRadius;
        Vector2Int offset = newGrid - SpawnGrid;
        if (offset.sqrMagnitude > maxRadiusSqr)
        {
            StayOnCurrentTile();
            return;
        }

        // NEW: check collision vs Player / resources / structures / etc.
        if (IsBlocked(newGrid))
        {
            StayOnCurrentTile();
            return;
        }

        CommitStep(newGrid);
    }

    // ------------------------
    // IDLE / WANDER BEHAVIOR
    // ------------------------
    private void HandleWanderTick()
    {
        // Decide whether to move at all this tick
        if (Random.value > wanderChancePerTick)
        {
            StayOnCurrentTile();
            return;
        }

        Vector2Int[] dirs4 = new[]
        {
            new Vector2Int( 1,  0),
            new Vector2Int(-1,  0),
            new Vector2Int( 0,  1),
            new Vector2Int( 0, -1)
        };

        Vector2Int[] dirs8 = new[]
        {
            new Vector2Int( 1,  0),
            new Vector2Int(-1,  0),
            new Vector2Int( 0,  1),
            new Vector2Int( 0, -1),
            new Vector2Int( 1,  1),
            new Vector2Int( 1, -1),
            new Vector2Int(-1,  1),
            new Vector2Int(-1, -1)
        };

        Vector2Int[] dirs = allowDiagonal ? dirs8 : dirs4;

        Vector2Int chosenStep = Vector2Int.zero;

        const int maxTries = 8;
        float maxRadiusSqr = wanderRadiusTiles * wanderRadiusTiles;

        for (int i = 0; i < maxTries; i++)
        {
            Vector2Int candidateStep = dirs[Random.Range(0, dirs.Length)];
            Vector2Int newGrid = CurrentGrid + candidateStep;
            Vector2Int offset  = newGrid - SpawnGrid;

            if (offset.sqrMagnitude > maxRadiusSqr)
                continue;

            if (!IsInsideBounds(newGrid))
                continue;

            if (IsBlocked(newGrid))
                continue;

            chosenStep = candidateStep;
            break;
        }

        if (chosenStep == Vector2Int.zero)
        {
            StayOnCurrentTile();
            return;
        }

        CommitStep(CurrentGrid + chosenStep);
    }

    private void StayOnCurrentTile()
    {
        Vector3 world = GridSettings.GridToWorld(CurrentGrid, _baseY);
        _stepStart = world;
        _stepEnd   = world;
        _stepDir   = Vector3.zero;
    }

    private void CommitStep(Vector2Int newGrid)
    {
        Vector2Int previous = CurrentGrid;
        CurrentGrid = newGrid;

        Vector3 startWorld = GridSettings.GridToWorld(previous, _baseY);
        Vector3 endWorld   = GridSettings.GridToWorld(CurrentGrid, _baseY);

        _stepStart = startWorld;
        _stepEnd   = endWorld;

        Vector3 dir = endWorld - startWorld;
        dir.y = 0f;
        _stepDir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.zero;
    }

    private bool IsInsideBounds(Vector2Int grid)
    {
        return grid.x >= _minGrid.x && grid.x <= _maxGrid.x &&
               grid.y >= _minGrid.y && grid.y <= _maxGrid.y;
    }

    private Vector2Int GetStep(Vector2Int delta)
    {
        int sx = Mathf.Clamp(delta.x, -1, 1);
        int sz = Mathf.Clamp(delta.y, -1, 1);

        if (!allowDiagonal)
        {
            if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                sz = 0;
            else
                sx = 0;
        }

        return new Vector2Int(sx, sz);
    }

    /// <summary>
    /// Checks if the given grid tile is occupied by any solid collider
    /// (Player, resources, structures, etc.). Ignores this NPC's own colliders.
    /// </summary>
    private bool IsBlocked(Vector2Int grid)
    {
        if (solidMask.value == 0)
            return false;

        Vector3 center = GridSettings.GridToWorld(grid, _baseY);
        Vector3 halfExtents = new Vector3(0.45f, 1f, 0.45f);

        Collider[] hits = Physics.OverlapBox(center, halfExtents, Quaternion.identity, solidMask);

        if (hits == null || hits.Length == 0)
            return false;

        Transform root = transform.root;

        foreach (var h in hits)
        {
            if (h == null) continue;
            // Ignore our own colliders
            if (h.transform.root == root)
                continue;

            // Anything else in solidMask blocks movement
            return true;
        }

        return false;
    }
}
