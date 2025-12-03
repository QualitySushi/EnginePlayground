using UnityEngine;

public class ImpactPuff : MonoBehaviour
{
    public float lifeTime = 0.2f;
    public float maxScale = 0.6f;

    private float _timer;

    private void Update()
    {
        _timer += Time.deltaTime;

        float t = _timer / lifeTime;
        float scale = Mathf.Lerp(0.01f, maxScale, t);

        transform.localScale = new Vector3(scale, scale, scale);
        transform.Rotate(Vector3.up, 90f * Time.deltaTime);

        if (_timer >= lifeTime)
            Destroy(gameObject);
    }
}
