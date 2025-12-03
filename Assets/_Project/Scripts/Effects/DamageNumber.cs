using UnityEngine;
using UnityEngine.UI;

public class DamageNumber : MonoBehaviour
{
    public Text text;
    public float floatUpSpeed = 1f;
    public float lifeTime = 0.8f;

    private float _timer;

    public void Initialize(int value)
    {
        text.text = value.ToString();
    }

    private void Update()
    {
        _timer += Time.deltaTime;

        transform.position += Vector3.up * floatUpSpeed * Time.deltaTime;
        Color c = text.color;
        c.a = Mathf.Lerp(1f, 0f, _timer / lifeTime);
        text.color = c;

        if (_timer >= lifeTime)
            Destroy(gameObject);
    }
}
