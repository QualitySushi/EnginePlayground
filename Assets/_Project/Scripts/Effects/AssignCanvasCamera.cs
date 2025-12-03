using UnityEngine;

/// <summary>
/// Ensures a World Space Canvas on this GameObject
/// uses the scene's main camera and renders on top.
/// Attach this to the root of your DamageNumber prefab.
/// </summary>
[RequireComponent(typeof(Canvas))]
public class AssignCanvasCamera : MonoBehaviour
{
    private void Awake()
    {
        var canvas = GetComponent<Canvas>();
        if (canvas == null)
            return;

        if (canvas.renderMode == RenderMode.WorldSpace)
        {
            // Assign the main scene camera at runtime
            canvas.worldCamera = Camera.main;

            // Make sure it renders above most world stuff
            canvas.sortingLayerName = "Default";
            canvas.sortingOrder = 100;
        }
    }
}
