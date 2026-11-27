using System;
using System.Collections.Generic;
using UnityEngine;

namespace DreamIsland.Building
{
    public enum PlacementFailureReason
    {
        None = 0,
        InvalidFurniture = 1,
        OutOfBounds = 2,
        BlockedTerrain = 3,
        CellOccupied = 4,
        CollidesWithPlayer = 5,
        NotOwnedInInventory = 6,
        InventoryFullOnRefund = 7
    }

    public readonly struct PlacementActionResult
    {
        public bool Succeeded { get; }
        public PlacementFailureReason FailureReason { get; }
        public string Message { get; }
        public PlacedObjectState PlacedState { get; }

        private PlacementActionResult(
            bool succeeded,
            PlacementFailureReason reason,
            string message,
            PlacedObjectState placedState)
        {
            Succeeded = succeeded;
            FailureReason = reason;
            Message = message ?? string.Empty;
            PlacedState = placedState;
        }

        public static PlacementActionResult Success(PlacedObjectState state, string message) =>
            new PlacementActionResult(true, PlacementFailureReason.None, message, state);

        public static PlacementActionResult Fail(PlacementFailureReason reason, string message) =>
            new PlacementActionResult(false, reason, message, null);
    }

    /// <summary>
    /// Pure runtime state for one placed furniture/decoration instance on the island grid.
    /// </summary>
    public sealed class PlacedObjectState
    {
        public string InstanceId { get; }
        public string FurnitureId { get; }
        public Vector2Int OriginCell { get; set; }
        public int RotationSteps { get; set; }

        public PlacedObjectState(string instanceId, string furnitureId, Vector2Int originCell, int rotationSteps = 0)
        {
            InstanceId = instanceId ?? string.Empty;
            FurnitureId = furnitureId ?? string.Empty;
            OriginCell = originCell;
            RotationSteps = NormalizeRotationSteps(rotationSteps);
        }

        public PlacedObjectState Clone() =>
            new PlacedObjectState(InstanceId, FurnitureId, OriginCell, RotationSteps);

        public static int NormalizeRotationSteps(int steps)
        {
            int mod = steps % 4;
            return mod < 0 ? mod + 4 : mod;
        }

        public static Vector2Int GetRotatedFootprint(Vector2Int baseFootprint, int rotationSteps)
        {
            int w = Math.Max(1, baseFootprint.x);
            int h = Math.Max(1, baseFootprint.y);
            int norm = NormalizeRotationSteps(rotationSteps);
            return (norm % 2 != 0) ? new Vector2Int(h, w) : new Vector2Int(w, h);
        }

        public static List<Vector2Int> ComputeOccupiedCells(Vector2Int originCell, Vector2Int baseFootprint, int rotationSteps)
        {
            Vector2Int size = GetRotatedFootprint(baseFootprint, rotationSteps);
            var cells = new List<Vector2Int>(size.x * size.y);
            for (int dy = 0; dy < size.y; dy++)
            {
                for (int dx = 0; dx < size.x; dx++)
                {
                    cells.Add(new Vector2Int(originCell.x + dx, originCell.y + dy));
                }
            }

            return cells;
        }
    }
}
