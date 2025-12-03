using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Context-sensitive left-click input on a grid:
/// - Left-click Enemy layer    => attack that enemy, move toward its tile (adjacent) [normal click]
/// - Left-click Resource layer => gather that node, move toward an adjacent tile
/// - Left-click Ground layer   => move to that tile
///
/// Shift-click:
/// - Shift + click Enemy or Ground => "force walk":
///     * no attack
///     * move target tile, ignoring NPC collision (but still respecting resources/structures)
///
/// Produces:
/// - DestinationGrid + HasDestination for PlayerGridMovement
/// - CurrentAttackTarget for PlayerCombat
/// - CurrentResourceTarget for PlayerGathering
/// - One-frame AttackPressed flag (only when an enemy is clicked normally)
/// </summary>
[RequireComponent(typeof(PlayerGridMovement))]
public class PlayerInput : MonoBehaviour
{
    [Header("Layers")]
    public LayerMask groundMask;
    public LayerMask enemyMask;
    public LayerMask resourceMask;   // for ore/trees/etc.
    public LayerMask structureMask;  // for buildings, workbenches, etc.
    public LayerMask npcMask;        // for NPCs (used in movement collision)
    public LayerMask itemMask; // for items on the ground

    // Movement state (grid coordinates)
    public Vector2Int DestinationGrid { get; private set; }
    public bool HasDestination { get; private set; }

    // Combat state
    public bool AttackPressed { get; private set; }
    public Transform CurrentAttackTarget { get; private set; }

    // Gathering state
    public Transform CurrentResourceTarget { get; private set; }

    private Camera _cam;
    private PlayerGridMovement _movement;

    private void Start()
    {
        _cam = Camera.main;
        _movement = GetComponent<PlayerGridMovement>();
    }

    private void Update()
    {
        // AttackPressed is a one-frame flag
        AttackPressed = false;

        if (Input.GetMouseButtonDown(0))
        {
            // Ignore UI clicks
            if (EventSystem.current != null &&
                EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            HandleLeftClick();
        }
    }

    private void HandleLeftClick()
    {
        if (_cam == null)
        {
            _cam = Camera.main;
            if (_cam == null) return;
        }

        bool forceWalk = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

        Ray ray = _cam.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        // -------------------------------------------------
        // 0) Item click → pick up immediately
        // -------------------------------------------------
        if (Physics.Raycast(ray, out hit, 200f, itemMask))
        {
            var pickup = hit.collider.GetComponent<ItemPickup>();
            if (pickup != null)
            {
                pickup.Collect();
            }
            return;
        }

        // -------------------------------------------------
        // 1) Enemy click
        // -------------------------------------------------
        if (Physics.Raycast(ray, out hit, 200f, enemyMask))
        {
            if (forceWalk)
            {
                // Force-walk through NPCs: treat as ground move,
                // ignoring enemy collision on this path.
                CurrentAttackTarget = null;
                CurrentResourceTarget = null;

                _movement.SetIgnoreDynamicBlockers(true);

                // Try to walk to the tile under the enemy (or nearest ground)
                Vector2Int targetGrid = GridSettings.WorldToGrid(hit.point);
                DestinationGrid = targetGrid;
                HasDestination = true;
            }
            else
            {
                // Normal click: attack/engage, enemy is solid
                _movement.SetIgnoreDynamicBlockers(false);

                CurrentAttackTarget = hit.collider.transform;
                CurrentResourceTarget = null;

                // Move to an adjacent tile near the enemy, not inside it
                Vector2Int enemyGrid  = GridSettings.WorldToGrid(CurrentAttackTarget.position);
                Vector2Int playerGrid = GridSettings.WorldToGrid(transform.position);

                Vector2Int bestAdj = FindBestAdjacentTile(enemyGrid, playerGrid);

                DestinationGrid = bestAdj;
                HasDestination = true;

                // Queue an attack this input frame
                AttackPressed = true;
            }
            return;
        }

        // -------------------------------------------------
        // 2) Resource click → gathering target (always solid)
        // -------------------------------------------------
        if (Physics.Raycast(ray, out hit, 200f, resourceMask))
        {
            _movement.SetIgnoreDynamicBlockers(false);

            CurrentResourceTarget = hit.collider.transform;
            CurrentAttackTarget = null;

            // Move to resource node's adjacent tile
            Vector2Int nodeGrid   = GridSettings.WorldToGrid(CurrentResourceTarget.position);
            Vector2Int playerGrid = GridSettings.WorldToGrid(transform.position);

            Vector2Int bestAdj = FindBestAdjacentTile(nodeGrid, playerGrid);

            DestinationGrid = bestAdj;
            HasDestination = true;
            return;
        }

        // -------------------------------------------------
        // 3) Ground click → walk (Shift = ignore NPC blocking)
        // -------------------------------------------------
        if (Physics.Raycast(ray, out hit, 200f, groundMask))
        {
            CurrentAttackTarget = null;
            CurrentResourceTarget = null;

            _movement.SetIgnoreDynamicBlockers(forceWalk);

            DestinationGrid = GridSettings.WorldToGrid(hit.point);
            HasDestination = true;
        }
    }

    /// <summary>
    /// Finds the adjacent tile around centerGrid that is closest to playerGrid.
    /// Uses 8-neighbor (including diagonals).
    /// </summary>
    private Vector2Int FindBestAdjacentTile(Vector2Int centerGrid, Vector2Int playerGrid)
    {
        Vector2Int[] offsets = new[]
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

        Vector2Int best = playerGrid;
        int bestDist = int.MaxValue;

        foreach (var off in offsets)
        {
            Vector2Int candidate = centerGrid + off;

            int dx = Mathf.Abs(candidate.x - playerGrid.x);
            int dy = Mathf.Abs(candidate.y - playerGrid.y);
            int chebyshev = Mathf.Max(dx, dy);

            if (chebyshev < bestDist)
            {
                bestDist = chebyshev;
                best = candidate;
            }
        }

        return best;
    }

    public void ClearDestination()
    {
        HasDestination = false;
    }

    public void ClearResourceTarget()
    {
        CurrentResourceTarget = null;
    }
}
