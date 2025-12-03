using UnityEngine;

/// <summary>
/// Tick-based, grid-aligned movement for the player.
/// - Reads DestinationGrid / HasDestination from PlayerInput.
/// - Moves 1 tile per tick toward destination, with smooth interpolation.
/// - Respects "solid" collision (resources, structures, NPCs)
/// - Can optionally ignore NPCs on this path (for Shift-click force walk).
/// </summary>
[RequireComponent(typeof(PlayerInput))]
public class PlayerGridMovement : MonoBehaviour
{
    [Header("Movement")]
    public bool allowDiagonal = true;

    [Header("Collision")]
    [Tooltip("Layers that block movement (resources, structures, NPCs, etc).")]
    public LayerMask solidMask;

    [Tooltip("Layer(s) used by enemies/NPCs. These can be ignored on Shift-walk.")]
    public LayerMask enemyLayerMask;

    public Vector2Int CurrentGrid { get; private set; }

    private PlayerInput _input;

    private float _baseY;

    private Vector3 _stepStart;
    private Vector3 _stepEnd;
    private Vector3 _stepDir;

    // If true, we ignore NPCs in collision mask for this path only
    private bool _ignoreEnemiesOnThisPath = false;

    private void Awake()
    {
        _input = GetComponent<PlayerInput>();

        _baseY = transform.position.y;
        CurrentGrid = GridSettings.WorldToGrid(transform.position);

        Vector3 world = GridSettings.GridToWorld(CurrentGrid, _baseY);
        _stepStart = world;
        _stepEnd = world;
        _stepDir = Vector3.zero;

        transform.position = world;
    }

    private void OnEnable()
    {
        GameTickManager.OnTick += HandleTick;
    }

    private void OnDisable()
    {
        GameTickManager.OnTick -= HandleTick;
    }

    private void Update()
    {
        if (GameTickManager.Instance == null)
            return;

        float t = GameTickManager.Instance.TickProgress;
        Vector3 pos = Vector3.Lerp(_stepStart, _stepEnd, t);
        transform.position = pos;

        if (_stepDir.sqrMagnitude > 0.0001f)
        {
            Quaternion rot = Quaternion.LookRotation(_stepDir, Vector3.up);
            transform.rotation = rot;
        }
    }

    /// <summary>
    /// Called by PlayerInput when starting a new path.
    /// If true, enemy layers are ignored in collision checks
    /// (so you can walk through them).
    /// </summary>
    public void SetIgnoreDynamicBlockers(bool ignoreEnemies)
    {
        _ignoreEnemiesOnThisPath = ignoreEnemies;
    }

    private void HandleTick(int tick)
    {
        if (!_input.HasDestination)
        {
            SnapToCurrentGrid();
            return;
        }

        Vector2Int dest = _input.DestinationGrid;

        if (dest == CurrentGrid)
        {
            _input.ClearDestination();
            SnapToCurrentGrid();
            return;
        }

        Vector2Int delta = dest - CurrentGrid;

        int stepX = Mathf.Clamp(delta.x, -1, 1);
        int stepY = Mathf.Clamp(delta.y, -1, 1);

        if (!allowDiagonal)
        {
            if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                stepY = 0;
            else
                stepX = 0;
        }

        Vector2Int step = new Vector2Int(stepX, stepY);
        if (step == Vector2Int.zero)
        {
            _input.ClearDestination();
            SnapToCurrentGrid();
            return;
        }

        Vector2Int candidate = CurrentGrid + step;

        // Blocked by something solid? Stop path.
        if (IsBlocked(candidate))
        {
            _input.ClearDestination();
            SnapToCurrentGrid();
            return;
        }

        CommitStep(candidate);
    }

    private void SnapToCurrentGrid()
    {
        Vector3 world = GridSettings.GridToWorld(CurrentGrid, _baseY);
        _stepStart = world;
        _stepEnd = world;
        _stepDir = Vector3.zero;
        transform.position = world;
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

    private bool IsBlocked(Vector2Int grid)
    {
        Vector3 center = GridSettings.GridToWorld(grid, _baseY);
        // Slightly smaller than tile size; assumes 1×1 world units per tile.
        Vector3 halfExtents = new Vector3(0.45f, 1f, 0.45f);

        // Build effective mask: optionally strip enemy layer(s)
        LayerMask mask = solidMask;
        if (_ignoreEnemiesOnThisPath && enemyLayerMask.value != 0)
        {
            mask = solidMask & ~enemyLayerMask;
        }

        Collider[] hits = Physics.OverlapBox(center, halfExtents, Quaternion.identity, mask);
        return hits != null && hits.Length > 0;
    }
}
