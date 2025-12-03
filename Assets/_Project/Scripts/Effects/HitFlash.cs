using UnityEngine;

public class HitFlash : MonoBehaviour
{
    [Tooltip("How long the flash lasts in seconds.")]
    public float flashDuration = 0.1f;

    private Renderer[] _renderers;
    private MaterialPropertyBlock _mpb;
    private float _flashTimer;
    private bool _isFlashing;

    private void Awake()
    {
        _renderers = GetComponentsInChildren<Renderer>();
        _mpb = new MaterialPropertyBlock();
    }

    private void Update()
    {
        if (!_isFlashing) return;

        _flashTimer -= Time.deltaTime;
        if (_flashTimer <= 0f)
        {
            EndFlash();
        }
    }

    public void PlayFlash()
    {
        _isFlashing = true;
        _flashTimer = flashDuration;

        foreach (var r in _renderers)
        {
            r.GetPropertyBlock(_mpb);
            _mpb.SetColor("_Color", Color.white);
            r.SetPropertyBlock(_mpb);
        }
    }

    private void EndFlash()
    {
        _isFlashing = false;

        foreach (var r in _renderers)
        {
            r.GetPropertyBlock(_mpb);
            _mpb.Clear();
            r.SetPropertyBlock(_mpb);
        }
    }
}
