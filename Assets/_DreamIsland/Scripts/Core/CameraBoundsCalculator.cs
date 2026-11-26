using UnityEngine;

namespace DreamIsland.Core
{
    /// <summary>
    /// Pure domain calculator clamping an orthographic camera inside world bounds.
    /// </summary>
    public static class CameraBoundsCalculator
    {
        public static Vector3 ClampCameraPosition(
            Vector3 desiredPosition,
            Bounds worldBounds,
            float orthographicSize,
            float aspect)
        {
            float halfHeight = Mathf.Max(0.01f, orthographicSize);
            float halfWidth = halfHeight * Mathf.Max(0.01f, aspect);

            float minX = worldBounds.min.x + halfWidth;
            float maxX = worldBounds.max.x - halfWidth;
            float clampedX = minX > maxX
                ? worldBounds.center.x
                : Mathf.Clamp(desiredPosition.x, minX, maxX);

            float minY = worldBounds.min.y + halfHeight;
            float maxY = worldBounds.max.y - halfHeight;
            float clampedY = minY > maxY
                ? worldBounds.center.y
                : Mathf.Clamp(desiredPosition.y, minY, maxY);

            return new Vector3(clampedX, clampedY, desiredPosition.z);
        }
    }
}
