using UnityEngine;

/// <summary>
/// Handles resource extraction from ResourceNode targets,
/// similar to auto-attack from PlayerCombat.
///
/// Flow:
/// - PlayerInput sets CurrentResourceTarget + DestinationGrid when you click a node.
/// - PlayerGridMovement moves the player to DestinationGrid (adjacent tile).
/// - When in range, this script calls ResourceNode.Extract() every few ticks.
/// </summary>
[RequireComponent(typeof(PlayerInput))]
public class PlayerGathering : MonoBehaviour
{
    [Header("Extraction Settings")]
    [Tooltip("How many 'charges' to extract per action.")]
    public int extractionAmountPerTick = 1;

    [Tooltip("Ticks between each extraction action.")]
    public int extractionIntervalTicks = 3;

    [Tooltip("How close in tiles you must be to extract (1 = adjacent, including diagonals).")]
    public int extractionRangeTiles = 1;

    [Header("Debug")]
    public bool debugLogs = true;

    private PlayerInput _input;
    private ResourceNode _currentNode;
    private Transform _nodeTransform;

    private int _nextExtractTick = 0;

    private void Awake()
    {
        _input = GetComponent<PlayerInput>();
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
        // 1) Sync with PlayerInput target
        if (_input.CurrentResourceTarget != _nodeTransform)
        {
            _nodeTransform = _input.CurrentResourceTarget;
            _currentNode = null;

            if (_nodeTransform != null)
            {
                _currentNode = _nodeTransform.GetComponentInParent<ResourceNode>();
                if (debugLogs)
                    Debug.Log($"[Gather] New node target: {_currentNode?.resourceName ?? "null"}");
            }
            else
            {
                if (debugLogs)
                    Debug.Log("[Gather] Resource target cleared.");
            }

            // reset cooldown on retarget
            _nextExtractTick = tick + Mathf.Max(1, extractionIntervalTicks);
        }

        // 2) No active target? do nothing
        if (_nodeTransform == null || _currentNode == null)
            return;

        // 3) Node depleted? stop and clear
        if (_currentNode.IsDepleted)
        {
            if (debugLogs)
                Debug.Log("[Gather] Node is depleted; stopping extraction.");

            ClearResourceTarget();
            return;
        }

        // 4) Check range (Chebyshev distance like melee)
        Vector2Int myGrid   = GridSettings.WorldToGrid(transform.position);
        Vector2Int nodeGrid = GridSettings.WorldToGrid(_nodeTransform.position);
        Vector2Int delta    = nodeGrid - myGrid;

        int range     = Mathf.Max(1, extractionRangeTiles);
        int chebyshev = Mathf.Max(Mathf.Abs(delta.x), Mathf.Abs(delta.y));

        if (chebyshev > range)
        {
            // Out of range; wait until PlayerGridMovement gets us there.
            if (debugLogs)
                Debug.Log($"[Gather] Out of range. Dist={chebyshev}, need <= {range}");
            return;
        }

        // 5) Tick cooldown
        if (tick < _nextExtractTick)
            return;

        // 6) Try to extract
        int gained = _currentNode.Extract(extractionAmountPerTick, tick);

        if (gained > 0)
        {
            if (debugLogs)
                Debug.Log($"[Gather] Gathered {gained}x {_currentNode.resourceName} at tick {tick}");

            // Add to inventory
            if (PlayerInventory.Instance != null)
            {
                PlayerInventory.Instance.AddItem(_currentNode.resourceName, gained);
            }

            // 🔹 NEW: grant Mining XP
            if (PlayerSkills.Instance != null)
            {
                // Tune this per-resource later. For now: 5 XP per ore.
                float xpPerUnit = 5f;
                PlayerSkills.Instance.AddXp(PlayerSkills.SkillId.Mining, gained * xpPerUnit);
            }
        }

        else
        {
            if (debugLogs)
                Debug.Log("[Gather] Extract returned 0 (probably depleted).");
        }

        _nextExtractTick = tick + Mathf.Max(1, extractionIntervalTicks);

        if (_currentNode.IsDepleted)
        {
            if (debugLogs)
                Debug.Log("[Gather] Node became depleted after extraction; clearing target.");
            ClearResourceTarget();
        }
    }

    private void ClearResourceTarget()
    {
        _currentNode = null;
        _nodeTransform = null;
        _input.ClearResourceTarget();
    }
}
