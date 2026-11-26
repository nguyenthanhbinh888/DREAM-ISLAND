using UnityEngine;

namespace DreamIsland.World
{
    /// <summary>
    /// Shared integer grid coordinate conversion consistent across Farming and Building systems.
    /// </summary>
    public static class GridCoordinateService
    {
        public static Vector2Int WorldToCell(Vector2 worldPos)
        {
            return new Vector2Int(Mathf.FloorToInt(worldPos.x), Mathf.FloorToInt(worldPos.y));
        }

        public static Vector3 CellToWorldCenter(Vector2Int cell, float z = 0f)
        {
            return new Vector3(cell.x + 0.5f, cell.y + 0.5f, z);
        }

        public static Vector2Int GetFrontCell(Vector2 origin, Vector2 facingDirection, float reachDistance = 0.85f)
        {
            Vector2 dir = facingDirection.sqrMagnitude > 0.0001f ? facingDirection.normalized : Vector2.down;
            return WorldToCell(origin + dir * reachDistance);
        }
    }
}
