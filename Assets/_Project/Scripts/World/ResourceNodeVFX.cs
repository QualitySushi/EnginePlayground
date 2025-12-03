using System.Collections;
using UnityEngine;

/// <summary>
/// Visual feedback for a ResourceNode:
/// - Pulses (scale + color) when being extracted.
/// - Shows a "depleted" look when the node runs out.
/// - Restores original look on respawn.
/// </summary>
[RequireComponent(typeof(ResourceNode))]
public class ResourceNodeVFX : MonoBehaviour
{
    [Header("Pulse On Extract")]
    public Color pulseColor = new Color(0.3f, 0.8f, 1f); // cyan-ish
    public float pulseScaleMultiplier = 1.1f;
    public float pulseDuration = 0.12f;

    [Header("Depleted State")]
    public Color depletedColor = Color.gray;
    public float depletedScaleMultiplier = 0.9f;

    private Renderer[] _renderers;
    private Color[] _originalColors;
    private Vector3 _originalScale;

    private Coroutine _pulseRoutine;

    private bool _isDepleted = false;

    private void Awake()
    {
        _renderers = GetComponentsInChildren<Renderer>();
        _originalColors = new Color[_renderers.Length];

        for (int i = 0; i < _renderers.Length; i++)
        {
            if (_renderers[i].material != null)
            {
                _originalColors[i] = _renderers[i].material.color;
            }
            else
            {
                _originalColors[i] = Color.white;
            }
        }

        _originalScale = transform.localScale;
    }

    /// <summary>
    /// Called by ResourceNode each time extraction succeeds.
    /// </summary>
    public void OnExtractTick()
    {
        if (_isDepleted)
            return;

        if (_pulseRoutine != null)
            StopCoroutine(_pulseRoutine);

        _pulseRoutine = StartCoroutine(PulseRoutine());
    }

    /// <summary>
    /// Called by ResourceNode when it becomes depleted.
    /// </summary>
    public void OnDepleted()
    {
        _isDepleted = true;

        // Stop any ongoing pulse
        if (_pulseRoutine != null)
        {
            StopCoroutine(_pulseRoutine);
            _pulseRoutine = null;
        }

        // Apply "depleted" look
        transform.localScale = _originalScale * depletedScaleMultiplier;

        for (int i = 0; i < _renderers.Length; i++)
        {
            if (_renderers[i] != null)
            {
                _renderers[i].material.color = depletedColor;
            }
        }
    }

    /// <summary>
    /// Called by ResourceNode when it respawns.
    /// </summary>
    public void OnRespawned()
    {
        _isDepleted = false;

        // Restore original look
        transform.localScale = _originalScale;

        for (int i = 0; i < _renderers.Length; i++)
        {
            if (_renderers[i] != null)
            {
                _renderers[i].material.color = _originalColors[i];
            }
        }
    }

    private IEnumerator PulseRoutine()
    {
        float t = 0f;

        // Capture current colors as start for pulse
        Color[] startColors = new Color[_renderers.Length];
        for (int i = 0; i < _renderers.Length; i++)
        {
            if (_renderers[i] != null)
            {
                startColors[i] = _renderers[i].material.color;
            }
        }

        while (t < 1f)
        {
            t += Time.deltaTime / pulseDuration;
            float eased = 1f - Mathf.Abs(2f * t - 1f); // simple ease in/out

            // Scale pulse
            transform.localScale = Vector3.Lerp(
                _originalScale,
                _originalScale * pulseScaleMultiplier,
                eased
            );

            // Color pulse
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] != null)
                {
                    _renderers[i].material.color = Color.Lerp(
                        startColors[i],
                        pulseColor,
                        eased
                    );
                }
            }

            yield return null;
        }

        // Restore original scale & color (if not depleted)
        if (!_isDepleted)
        {
            transform.localScale = _originalScale;

            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] != null)
                {
                    _renderers[i].material.color = _originalColors[i];
                }
            }
        }

        _pulseRoutine = null;
    }
}
