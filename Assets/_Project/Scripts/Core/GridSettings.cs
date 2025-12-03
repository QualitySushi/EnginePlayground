using UnityEngine;

/// <summary>
/// Central grid configuration & helpers.
/// Each grid cell is TILE_SIZE x TILE_SIZE, and grid coordinates
/// refer to the *center* of a cell, not the corners.
/// Cell (0,0) is centered at world position (0.5, 0.5) if TILE_SIZE = 1.
/// </summary>
public static class GridSettings
{
    public const float TILE_SIZE = 1f;

    /// <summary>
    /// Convert grid coordinates (cell index) to world position at cell center.
    /// </summary>
    public static Vector3 GridToWorld(Vector2Int grid, float y = 0f)
    {
        float x = (grid.x + 0.5f) * TILE_SIZE;
        float z = (grid.y + 0.5f) * TILE_SIZE;
        return new Vector3(x, y, z);
    }

    /// <summary>
    /// Convert a world position to the grid cell that contains it.
    /// Uses Floor so that each [n, n+1) interval maps to cell n.
    /// Works with negative coordinates too.
    /// </summary>
    public static Vector2Int WorldToGrid(Vector3 worldPos)
    {
        float tx = worldPos.x / TILE_SIZE;
        float tz = worldPos.z / TILE_SIZE;

        int gx = Mathf.FloorToInt(tx);
        int gz = Mathf.FloorToInt(tz);

        return new Vector2Int(gx, gz);
    }

    /// <summary>
    /// Snap an arbitrary world position to the center of its containing cell.
    /// </summary>
    public static Vector3 SnapWorldToGrid(Vector3 worldPos, float y = 0f)
    {
        var g = WorldToGrid(worldPos);
        return GridToWorld(g, y);
    }
}
