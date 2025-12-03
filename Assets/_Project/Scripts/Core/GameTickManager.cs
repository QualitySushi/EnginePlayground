using System;
using UnityEngine;

public class GameTickManager : MonoBehaviour
{
    public static GameTickManager Instance { get; private set; }

    [Tooltip("Length of one game tick in seconds. OSRS = 0.6f")]
    public float tickLength = 0.6f;

    public static event Action<int> OnTick;

    /// <summary>Current tick index (starts at 0, increments every tick).</summary>
    public int CurrentTick => _tickCount;

    /// <summary>0..1 progress through the current tick.</summary>
    public float TickProgress { get; private set; }

    private float _timer;
    private int _tickCount = 0;

    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Update()
    {
        _timer += Time.deltaTime;

        if (_timer >= tickLength)
        {
            // Lock ticks to exact multiples of tickLength for clean animation.
            _timer = 0f;
            _tickCount++;
            OnTick?.Invoke(_tickCount);
        }

        TickProgress = Mathf.Clamp01(_timer / tickLength);
    }
}
