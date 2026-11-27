using System;
using System.Collections.Generic;
using DreamIsland.Inventory;
using UnityEngine;

namespace DreamIsland.Building
{
    /// <summary>
    /// Atomic domain service orchestrating furniture placement, rotation, move, remove/refund, and save state load.
    /// </summary>
    public sealed class PlacementService
    {
        private readonly IFurnitureCatalog _furnitureCatalog;
        private readonly GridOccupancyService _occupancy;
        private readonly PlacementValidator _validator;
        private readonly InventoryService _inventory;
        private int _nextInstanceSeq = 1;

        public GridOccupancyService Occupancy => _occupancy;

        public event Action<PlacedObjectState> ObjectPlaced;
        public event Action<PlacedObjectState> ObjectRemoved;
        public event Action<PlacedObjectState> ObjectMoved;
        public event Action PlacedObjectsReloaded;

        public PlacementService(
            IFurnitureCatalog furnitureCatalog,
            GridOccupancyService occupancy,
            PlacementValidator validator,
            InventoryService inventory)
        {
            _furnitureCatalog = furnitureCatalog ?? throw new ArgumentNullException(nameof(furnitureCatalog));
            _occupancy = occupancy ?? throw new ArgumentNullException(nameof(occupancy));
            _validator = validator ?? throw new ArgumentNullException(nameof(validator));
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
        }

        public PlacementValidationResult PreviewPlacement(
            string furnitureId,
            Vector2Int originCell,
            int rotationSteps,
            string ignoreInstanceId = null)
        {
            return _validator.Validate(furnitureId, originCell, rotationSteps, ignoreInstanceId);
        }

        public PlacementActionResult TryPlaceFromSlot(int slotIndex, Vector2Int originCell, int rotationSteps)
        {
            InventorySlotState slot = _inventory.GetSlot(slotIndex);
            if (slot.IsEmpty || !_furnitureCatalog.TryGetFurniture(slot.ItemId, out FurnitureCatalogInfo info))
            {
                return PlacementActionResult.Fail(PlacementFailureReason.NotOwnedInInventory, "Không có vật phẩm trang trí hợp lệ trong ô đang chọn!");
            }

            PlacementValidationResult check = _validator.Validate(info.FurnitureId, originCell, rotationSteps);
            if (!check.IsValid)
            {
                return PlacementActionResult.Fail(check.FailureReason, check.Message);
            }

            InventoryTransactionResult deduct = _inventory.RemoveFromSlot(slotIndex, 1);
            if (!deduct.Succeeded)
            {
                return PlacementActionResult.Fail(PlacementFailureReason.NotOwnedInInventory, "Không đủ vật phẩm để đặt!");
            }

            int normRot = info.CanRotate ? PlacedObjectState.NormalizeRotationSteps(rotationSteps) : 0;
            string instanceId = $"placed_{_nextInstanceSeq++}";
            var state = new PlacedObjectState(instanceId, info.FurnitureId, originCell, normRot);

            if (!_occupancy.TryRegister(state, check.FootprintCells))
            {
                // Atomic rollback
                _inventory.AddItem(info.FurnitureId, 1);
                return PlacementActionResult.Fail(PlacementFailureReason.CellOccupied, "Không thể đặt vào ô đã chiếm!");
            }

            ObjectPlaced?.Invoke(state.Clone());
            return PlacementActionResult.Success(state.Clone(), $"Đã đặt {info.DisplayName}!");
        }

        public PlacementActionResult TryRemoveById(string instanceId)
        {
            if (string.IsNullOrWhiteSpace(instanceId))
            {
                return PlacementActionResult.Fail(PlacementFailureReason.InvalidFurniture, "Không tìm thấy vật phẩm.");
            }

            List<PlacedObjectState> all = _occupancy.GetAllStates();
            PlacedObjectState target = null;
            for (int i = 0; i < all.Count; i++)
            {
                if (string.Equals(all[i].InstanceId, instanceId, StringComparison.Ordinal))
                {
                    target = all[i];
                    break;
                }
            }

            if (target == null)
            {
                return PlacementActionResult.Fail(PlacementFailureReason.InvalidFurniture, "Vật phẩm không tồn tại trên lưới.");
            }

            return RemoveInternal(target);
        }

        public PlacementActionResult TryRemoveAtCell(Vector2Int cell)
        {
            if (!_occupancy.TryGetAtCell(cell, out PlacedObjectState target))
            {
                return PlacementActionResult.Fail(PlacementFailureReason.InvalidFurniture, "Ô này không có vật phẩm trang trí.");
            }

            return RemoveInternal(target);
        }

        public PlacementActionResult TryMoveById(string instanceId, Vector2Int newOriginCell, int newRotationSteps)
        {
            List<PlacedObjectState> all = _occupancy.GetAllStates();
            PlacedObjectState existing = null;
            for (int i = 0; i < all.Count; i++)
            {
                if (string.Equals(all[i].InstanceId, instanceId, StringComparison.Ordinal))
                {
                    existing = all[i];
                    break;
                }
            }

            if (existing == null || !_furnitureCatalog.TryGetFurniture(existing.FurnitureId, out FurnitureCatalogInfo info))
            {
                return PlacementActionResult.Fail(PlacementFailureReason.InvalidFurniture, "Không tìm thấy vật phẩm để di chuyển.");
            }

            PlacementValidationResult check = _validator.Validate(
                existing.FurnitureId,
                newOriginCell,
                newRotationSteps,
                ignoreInstanceId: instanceId);
            if (!check.IsValid)
            {
                return PlacementActionResult.Fail(check.FailureReason, check.Message);
            }

            if (!_occupancy.TryRemoveById(instanceId, out PlacedObjectState removedBackup))
            {
                return PlacementActionResult.Fail(PlacementFailureReason.InvalidFurniture, "Không thể di chuyển vật phẩm.");
            }

            int normRot = info.CanRotate ? PlacedObjectState.NormalizeRotationSteps(newRotationSteps) : 0;
            var moved = new PlacedObjectState(instanceId, existing.FurnitureId, newOriginCell, normRot);
            if (!_occupancy.TryRegister(moved, check.FootprintCells))
            {
                // Rollback to prior cell cleanly
                List<Vector2Int> prevCells = PlacedObjectState.ComputeOccupiedCells(
                    removedBackup.OriginCell,
                    info.FootprintSize,
                    removedBackup.RotationSteps);
                _occupancy.TryRegister(removedBackup, prevCells);
                return PlacementActionResult.Fail(PlacementFailureReason.CellOccupied, "Không thể di chuyển tới vị trí này.");
            }

            ObjectMoved?.Invoke(moved.Clone());
            return PlacementActionResult.Success(moved.Clone(), $"Đã di chuyển {info.DisplayName}!");
        }

        public List<PlacedObjectState> GetAllSnapshots() => _occupancy.GetAllStates();

        public void LoadStates(IEnumerable<PlacedObjectState> savedStates)
        {
            _occupancy.Clear();
            int maxSeq = 0;

            if (savedStates != null)
            {
                foreach (PlacedObjectState saved in savedStates)
                {
                    if (saved == null || string.IsNullOrWhiteSpace(saved.FurnitureId) ||
                        !_furnitureCatalog.TryGetFurniture(saved.FurnitureId, out FurnitureCatalogInfo info))
                    {
                        continue;
                    }

                    string id = string.IsNullOrWhiteSpace(saved.InstanceId)
                        ? $"placed_{++maxSeq}"
                        : saved.InstanceId;

                    if (id.StartsWith("placed_", StringComparison.Ordinal) &&
                        int.TryParse(id.Substring("placed_".Length), out int parsedSeq) &&
                        parsedSeq > maxSeq)
                    {
                        maxSeq = parsedSeq;
                    }

                    int normRot = info.CanRotate ? PlacedObjectState.NormalizeRotationSteps(saved.RotationSteps) : 0;
                    var restored = new PlacedObjectState(id, info.FurnitureId, saved.OriginCell, normRot);
                    List<Vector2Int> cells = PlacedObjectState.ComputeOccupiedCells(restored.OriginCell, info.FootprintSize, normRot);
                    _occupancy.TryRegister(restored, cells);
                }
            }

            _nextInstanceSeq = Math.Max(1, maxSeq + 1);
            PlacedObjectsReloaded?.Invoke();
        }

        private PlacementActionResult RemoveInternal(PlacedObjectState target)
        {
            if (!_inventory.CanAddExact(target.FurnitureId, 1))
            {
                return PlacementActionResult.Fail(
                    PlacementFailureReason.InventoryFullOnRefund,
                    "Túi đồ đã đầy! Không thể thu hồi vật phẩm trang trí.");
            }

            if (!_occupancy.TryRemoveById(target.InstanceId, out PlacedObjectState removed))
            {
                return PlacementActionResult.Fail(PlacementFailureReason.InvalidFurniture, "Không thể thu hồi vật phẩm.");
            }

            InventoryTransactionResult refund = _inventory.TryAddExact(removed.FurnitureId, 1);
            if (!refund.Succeeded)
            {
                if (_furnitureCatalog.TryGetFurniture(removed.FurnitureId, out FurnitureCatalogInfo info))
                {
                    List<Vector2Int> cells = PlacedObjectState.ComputeOccupiedCells(
                        removed.OriginCell,
                        info.FootprintSize,
                        removed.RotationSteps);
                    _occupancy.TryRegister(removed, cells);
                }
                return PlacementActionResult.Fail(PlacementFailureReason.InventoryFullOnRefund, "Túi đồ đã đầy!");
            }

            string displayName = _furnitureCatalog.TryGetFurniture(removed.FurnitureId, out FurnitureCatalogInfo itemInfo)
                ? itemInfo.DisplayName
                : removed.FurnitureId;

            ObjectRemoved?.Invoke(removed.Clone());
            return PlacementActionResult.Success(removed.Clone(), $"Đã thu hồi +1 {displayName} vào túi.");
        }
    }
}
