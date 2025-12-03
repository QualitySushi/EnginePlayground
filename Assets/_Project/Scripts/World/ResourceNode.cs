using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// A simple tick-based resource node (e.g. ore vein).
/// - Has a limited number of "charges" (gathers).
/// - When charges reach 0, it becomes depleted and cannot be gathered from
///   until it respawns after a set number of ticks.
/// - Collider is disabled when depleted so it can't be clicked.
/// - ResourceNodeVFX (optional) handles visuals.
/// </summary>
[RequireComponent(typeof(Collider))]
public class ResourceNode : MonoBehaviour
{
    [Header("Resource Settings")]
    public string resourceName = "Copper Ore";

    [Tooltip("How many times this node can be gathered before it depletes.")]
    public int maxCharges = 5;

    [Tooltip("Ticks until this node respawns after being depleted.")]
    public int respawnTicks = 50;

    [Header("Events (optional, for hooking in the Inspector)")]
    public UnityEvent onDepleted;
    public UnityEvent onRespawned;

    public bool IsDepleted => _charges <= 0;

    private int _charges;
    private int _respawnAtTick = -1;

    private Collider _collider;
    private ResourceNodeVFX _vfx;

    private void Awake()
    {
        _collider = GetComponent<Collider>();
        _vfx = GetComponent<ResourceNodeVFX>();
    }

    private void OnEnable()
    {
        _charges = maxCharges;
        _respawnAtTick = -1;
        SetUsable(true);

        GameTickManager.OnTick += HandleTick;
    }

    private void OnDisable()
    {
        GameTickManager.OnTick -= HandleTick;
    }

    /// <summary>
    /// Attempt to extract some resource from this node.
    /// Returns how much was actually gathered (0 if depleted).
    /// </summary>
    public int Extract(int amount, int currentTick)
    {
        if (IsDepleted)
            return 0;

        int taken = Mathf.Min(amount, _charges);
        _charges -= taken;

        // Tell VFX we're being worked on
        if (taken > 0 && _vfx != null)
        {
            _vfx.OnExtractTick();
        }

        if (_charges <= 0)
        {
            _charges = 0;
            _respawnAtTick = currentTick + Mathf.Max(1, respawnTicks);

            SetUsable(false);

            // VFX
            if (_vfx != null)
                _vfx.OnDepleted();

            onDepleted?.Invoke();
        }

        return taken;
    }

    private void HandleTick(int tick)
    {
        if (_respawnAtTick > 0 && tick >= _respawnAtTick)
        {
            _charges = maxCharges;
            _respawnAtTick = -1;

            SetUsable(true);

            if (_vfx != null)
                _vfx.OnRespawned();

            onRespawned?.Invoke();
        }
    }

    /// <summary>
    /// Controls whether this node can be interacted with.
    /// Visuals are handled by ResourceNodeVFX.
    /// </summary>
    private void SetUsable(bool usable)
    {
        if (_collider != null)
            _collider.enabled = usable;
    }
}
