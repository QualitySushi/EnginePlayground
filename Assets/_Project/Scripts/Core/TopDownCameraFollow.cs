using UnityEngine;

/// <summary>
/// Smooth top-down camera follow tuned for smoothed grid/tick movement.
/// </summary>
public class TopDownCameraSmoothGrid : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new Vector3(0f, 12f, -10f);
    public float smoothTime = 0.08f;

    private Vector3 _velocity;

    private void LateUpdate()
    {
        if (target == null) return;

        Vector3 desiredPos = target.position + offset;

        transform.position = Vector3.SmoothDamp(
            transform.position,
            desiredPos,
            ref _velocity,
            smoothTime
        );

        Vector3 lookDir = (target.position - transform.position).normalized;
        transform.rotation = Quaternion.LookRotation(lookDir, Vector3.up);
    }
}
