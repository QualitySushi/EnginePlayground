using UnityEngine;

public class SnapToGrid : MonoBehaviour
{
    private void Start()
    {
        Vector3 pos = transform.position;
        pos = GridSettings.SnapWorldToGrid(pos, pos.y);
        transform.position = pos;
    }
}
