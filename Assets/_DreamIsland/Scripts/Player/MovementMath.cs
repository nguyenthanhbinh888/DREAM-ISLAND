using UnityEngine;

namespace DreamIsland.Player
{
    /// <summary>
    /// Pure movement normalization and facing-direction helpers for 8-directional top-down movement.
    /// </summary>
    public static class MovementMath
    {
        public const float InputDeadzone = 0.05f;

        public static Vector2 NormalizeMoveInput(Vector2 rawInput)
        {
            float sqr = rawInput.sqrMagnitude;
            if (sqr < InputDeadzone * InputDeadzone)
            {
                return Vector2.zero;
            }

            return sqr > 1f ? rawInput.normalized : rawInput;
        }

        public static Vector2 ResolveFacingDirection(Vector2 moveInput, Vector2 currentFacing)
        {
            if (moveInput.sqrMagnitude >= InputDeadzone * InputDeadzone)
            {
                return moveInput.normalized;
            }

            return currentFacing.sqrMagnitude > 0.001f ? currentFacing.normalized : Vector2.down;
        }
    }
}
