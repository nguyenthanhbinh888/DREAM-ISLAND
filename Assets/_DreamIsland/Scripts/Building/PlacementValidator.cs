using System.Collections.Generic;
using UnityEngine;

namespace DreamIsland.Building
{
    public interface IPlacementEnvironment
    {
        bool IsWithinBounds(Vector2Int cell);
        bool IsForbiddenTerrain(Vector2Int cell);
        bool DoesOverlapPlayer(Vector2Int cell);
    }

    public sealed class InMemoryPlacementEnvironment : IPlacementEnvironment
    {
        private readonly HashSet<Vector2Int> _forbiddenCells = new HashSet<Vector2Int>();
        private readonly HashSet<Vector2Int> _playerCells = new HashSet<Vector2Int>();

        public Vector2Int MinCell { get; set; }
        public Vector2Int MaxCell { get; set; }

        public InMemoryPlacementEnvironment(Vector2Int minCell, Vector2Int maxCell)
        {
            MinCell = minCell;
            MaxCell = maxCell;
        }

        public void SetForbiddenCell(Vector2Int cell, bool forbidden = true)
        {
            if (forbidden) _forbiddenCells.Add(cell);
            else _forbiddenCells.Remove(cell);
        }

        public void SetPlayerCell(Vector2Int cell)
        {
            _playerCells.Clear();
            _playerCells.Add(cell);
        }

        public bool IsWithinBounds(Vector2Int cell) =>
            cell.x >= MinCell.x && cell.x <= MaxCell.x && cell.y >= MinCell.y && cell.y <= MaxCell.y;

        public bool IsForbiddenTerrain(Vector2Int cell) => _forbiddenCells.Contains(cell);

        public bool DoesOverlapPlayer(Vector2Int cell) => _playerCells.Contains(cell);
    }

    public readonly struct PlacementValidationResult
    {
        public bool IsValid { get; }
        public PlacementFailureReason FailureReason { get; }
        public string Message { get; }
        public List<Vector2Int> FootprintCells { get; }

        private PlacementValidationResult(
            bool isValid,
            PlacementFailureReason reason,
            string message,
            List<Vector2Int> cells)
        {
            IsValid = isValid;
            FailureReason = reason;
            Message = message ?? string.Empty;
            FootprintCells = cells;
        }

        public static PlacementValidationResult Valid(List<Vector2Int> cells) =>
            new PlacementValidationResult(true, PlacementFailureReason.None, string.Empty, cells);

        public static PlacementValidationResult Invalid(PlacementFailureReason reason, string message, List<Vector2Int> cells) =>
            new PlacementValidationResult(false, reason, message, cells);
    }

    /// <summary>
    /// Validates grid placement rules: furniture definition, island bounds, terrain/water/path rules,
    /// player overlap, and existing grid occupancy.
    /// </summary>
    public sealed class PlacementValidator
    {
        private readonly IFurnitureCatalog _furnitureCatalog;
        private readonly GridOccupancyService _occupancy;
        private readonly IPlacementEnvironment _environment;

        public PlacementValidator(
            IFurnitureCatalog furnitureCatalog,
            GridOccupancyService occupancy,
            IPlacementEnvironment environment)
        {
            _furnitureCatalog = furnitureCatalog;
            _occupancy = occupancy;
            _environment = environment;
        }

        public PlacementValidationResult Validate(
            string furnitureId,
            Vector2Int originCell,
            int rotationSteps,
            string ignoreInstanceId = null)
        {
            if (_furnitureCatalog == null || !_furnitureCatalog.TryGetFurniture(furnitureId, out FurnitureCatalogInfo info))
            {
                return PlacementValidationResult.Invalid(
                    PlacementFailureReason.InvalidFurniture,
                    "Vật phẩm trang trí không hợp lệ.",
                    new List<Vector2Int>());
            }

            int effectiveRot = info.CanRotate ? PlacedObjectState.NormalizeRotationSteps(rotationSteps) : 0;
            List<Vector2Int> cells = PlacedObjectState.ComputeOccupiedCells(originCell, info.FootprintSize, effectiveRot);

            for (int i = 0; i < cells.Count; i++)
            {
                Vector2Int cell = cells[i];
                if (_environment != null && !_environment.IsWithinBounds(cell))
                {
                    return PlacementValidationResult.Invalid(
                        PlacementFailureReason.OutOfBounds,
                        "Vị trí nằm ngoài khu vực hòn đảo!",
                        cells);
                }

                if (_environment != null && _environment.IsForbiddenTerrain(cell))
                {
                    return PlacementValidationResult.Invalid(
                        PlacementFailureReason.BlockedTerrain,
                        "Không thể đặt vật phẩm lên nước, đất trồng hoặc lối đi!",
                        cells);
                }

                if (_environment != null && _environment.DoesOverlapPlayer(cell))
                {
                    return PlacementValidationResult.Invalid(
                        PlacementFailureReason.CollidesWithPlayer,
                        "Không thể đặt chồng lên vị trí nhân vật!",
                        cells);
                }
            }

            if (_occupancy == null || !_occupancy.AreCellsFree(cells, ignoreInstanceId))
            {
                return PlacementValidationResult.Invalid(
                    PlacementFailureReason.CellOccupied,
                    "Ô này đã có vật phẩm trang trí khác!",
                    cells);
            }

            return PlacementValidationResult.Valid(cells);
        }
    }
}
