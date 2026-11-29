using System;
using System.Collections.Generic;
using DreamIsland.Inventory;
using UnityEngine;

namespace DreamIsland.Farming
{
    /// <summary>
    /// Pure domain farming orchestrator handling till, plant, water, day growth ticks, and atomic harvest.
    /// </summary>
    public sealed class FarmingService
    {
        private readonly ICropCatalog _cropCatalog;
        private readonly InventoryService _inventory;
        private readonly HashSet<Vector2Int> _arableCells;
        private readonly Dictionary<Vector2Int, CropPlotState> _plots;

        public event Action<Vector2Int> PlotChanged;
        public event Action AllPlotsChanged;
        public event Action<Vector2Int> PlotTilled;
        public event Action<Vector2Int, string> SeedPlanted;
        public event Action<Vector2Int> PlotWatered;
        public event Action<string, int> CropHarvested;

        public FarmingService(
            ICropCatalog cropCatalog,
            InventoryService inventory,
            IEnumerable<Vector2Int> arableCells)
        {
            _cropCatalog = cropCatalog ?? throw new ArgumentNullException(nameof(cropCatalog));
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            _arableCells = new HashSet<Vector2Int>(arableCells ?? Array.Empty<Vector2Int>());
            _plots = new Dictionary<Vector2Int, CropPlotState>(_arableCells.Count);

            foreach (Vector2Int cell in _arableCells)
            {
                _plots[cell] = new CropPlotState(cell);
            }
        }

        public bool IsArableCell(Vector2Int cell) => _arableCells.Contains(cell);

        public CropPlotState GetPlotSnapshot(Vector2Int cell)
        {
            return _plots.TryGetValue(cell, out CropPlotState state) ? state.Clone() : null;
        }

        public List<CropPlotState> GetAllPlotSnapshots()
        {
            var list = new List<CropPlotState>(_plots.Count);
            foreach (CropPlotState plot in _plots.Values)
            {
                list.Add(plot.Clone());
            }
            return list;
        }

        public PlotActionResult TryTill(Vector2Int cell)
        {
            if (!_plots.TryGetValue(cell, out CropPlotState plot))
            {
                return PlotActionResult.Fail(PlotFailureReason.NotArable, "Đất này không thể trồng trọt!");
            }

            if (plot.Stage != PlotStage.Empty)
            {
                return PlotActionResult.Fail(PlotFailureReason.NotEmpty, "Ô đất này đã được xới rồi.");
            }

            plot.Stage = PlotStage.Tilled;
            PlotChanged?.Invoke(cell);
            PlotTilled?.Invoke(cell);
            return PlotActionResult.Success("Đã cuốc đất!");
        }

        public PlotActionResult TryPlant(Vector2Int cell, string seedItemId, int preferredSlotIndex = -1)
        {
            if (!_plots.TryGetValue(cell, out CropPlotState plot))
            {
                return PlotActionResult.Fail(PlotFailureReason.NotArable, "Không thể trồng trên ô đất này!");
            }

            if (plot.Stage != PlotStage.Tilled)
            {
                string msg = plot.Stage == PlotStage.Empty
                    ? "Hãy dùng Cuốc đất [3] xới đất trước khi gieo hạt!"
                    : "Ô đất này đã có cây trồng.";
                return PlotActionResult.Fail(PlotFailureReason.NotTilled, msg);
            }

            if (!_cropCatalog.TryGetCropBySeed(seedItemId, out CropCatalogInfo crop))
            {
                return PlotActionResult.Fail(PlotFailureReason.InvalidSeed, "Vật phẩm này không phải hạt giống!");
            }

            InventoryTransactionResult deductResult;
            if (preferredSlotIndex >= 0)
            {
                InventorySlotState slot = _inventory.GetSlot(preferredSlotIndex);
                if (!slot.IsEmpty && string.Equals(slot.ItemId, seedItemId, StringComparison.Ordinal))
                {
                    deductResult = _inventory.RemoveFromSlot(preferredSlotIndex, 1);
                }
                else
                {
                    deductResult = _inventory.RemoveItem(seedItemId, 1);
                }
            }
            else
            {
                deductResult = _inventory.RemoveItem(seedItemId, 1);
            }

            if (!deductResult.Succeeded)
            {
                return PlotActionResult.Fail(PlotFailureReason.NoSeedInInventory, "Không đủ hạt giống để gieo!");
            }

            plot.Stage = PlotStage.Planted;
            plot.CropId = crop.CropId;
            plot.DaysGrown = 0;

            PlotChanged?.Invoke(cell);
            SeedPlanted?.Invoke(cell, crop.CropId);
            return PlotActionResult.Success($"Đã gieo hạt {crop.DisplayName}!");
        }

        public PlotActionResult TryWater(Vector2Int cell)
        {
            if (!_plots.TryGetValue(cell, out CropPlotState plot))
            {
                return PlotActionResult.Fail(PlotFailureReason.NotArable, "Không thể tưới ô đất này!");
            }

            if (plot.Stage == PlotStage.Empty)
            {
                return PlotActionResult.Fail(PlotFailureReason.CannotWaterEmptyPlot, "Hãy cuốc đất trước khi tưới nước!");
            }

            if (plot.IsWateredToday)
            {
                return PlotActionResult.Fail(PlotFailureReason.AlreadyWateredToday, "Ô đất này hôm nay đã được tưới rồi.");
            }

            plot.IsWateredToday = true;
            PlotChanged?.Invoke(cell);
            PlotWatered?.Invoke(cell);
            return PlotActionResult.Success("Đã tưới nước!");
        }

        public void AdvanceDay()
        {
            foreach (CropPlotState plot in _plots.Values)
            {
                if ((plot.Stage == PlotStage.Planted || plot.Stage == PlotStage.Growing) &&
                    _cropCatalog.TryGetCrop(plot.CropId, out CropCatalogInfo crop))
                {
                    if (!crop.RequiresDailyWater || plot.IsWateredToday)
                    {
                        plot.DaysGrown += 1;
                        plot.Stage = plot.DaysGrown >= crop.GrowthDays
                            ? PlotStage.Mature
                            : PlotStage.Growing;
                    }
                }

                plot.IsWateredToday = false;
            }

            AllPlotsChanged?.Invoke();
        }

        public int WaterAllTilledPlots()
        {
            int count = 0;
            foreach (CropPlotState plot in _plots.Values)
            {
                if ((plot.Stage == PlotStage.Tilled || plot.Stage == PlotStage.Planted || plot.Stage == PlotStage.Growing) &&
                    !plot.IsWateredToday)
                {
                    plot.IsWateredToday = true;
                    count++;
                }
            }

            if (count > 0)
            {
                AllPlotsChanged?.Invoke();
            }

            return count;
        }

        public PlotActionResult TryHarvest(Vector2Int cell)
        {
            if (!_plots.TryGetValue(cell, out CropPlotState plot))
            {
                return PlotActionResult.Fail(PlotFailureReason.NotArable, "Không phải ô đất trồng!");
            }

            if (plot.Stage != PlotStage.Mature || !_cropCatalog.TryGetCrop(plot.CropId, out CropCatalogInfo crop))
            {
                return PlotActionResult.Fail(PlotFailureReason.NotMature, "Cây chưa trưởng thành để thu hoạch!");
            }

            if (!_inventory.CanAddExact(crop.HarvestItemId, crop.HarvestAmount))
            {
                return PlotActionResult.Fail(PlotFailureReason.InventoryFull, "Túi đồ đã đầy! Không thể thu hoạch.");
            }

            CropPlotState backup = plot.Clone();
            plot.ResetToEmpty();

            InventoryTransactionResult grant = _inventory.TryAddExact(crop.HarvestItemId, crop.HarvestAmount);
            if (!grant.Succeeded)
            {
                plot.Stage = backup.Stage;
                plot.CropId = backup.CropId;
                plot.DaysGrown = backup.DaysGrown;
                plot.IsWateredToday = backup.IsWateredToday;
                return PlotActionResult.Fail(PlotFailureReason.InventoryFull, "Túi đồ đã đầy! Không thể thu hoạch.");
            }

            PlotChanged?.Invoke(cell);
            CropHarvested?.Invoke(crop.CropId, crop.HarvestAmount);
            return PlotActionResult.Success($"+{crop.HarvestAmount} {crop.DisplayName}!");
        }

        public void LoadPlotStates(IEnumerable<CropPlotState> savedStates)
        {
            foreach (CropPlotState plot in _plots.Values)
            {
                plot.ResetToEmpty();
            }

            if (savedStates != null)
            {
                foreach (CropPlotState saved in savedStates)
                {
                    if (saved == null || !_plots.TryGetValue(saved.Cell, out CropPlotState target))
                    {
                        continue;
                    }

                    if ((saved.Stage == PlotStage.Planted || saved.Stage == PlotStage.Growing || saved.Stage == PlotStage.Mature) &&
                        !_cropCatalog.TryGetCrop(saved.CropId, out _))
                    {
                        continue;
                    }

                    target.Stage = saved.Stage;
                    target.CropId = saved.CropId ?? string.Empty;
                    target.DaysGrown = Mathf.Max(0, saved.DaysGrown);
                    target.IsWateredToday = saved.IsWateredToday;
                }
            }

            AllPlotsChanged?.Invoke();
        }
    }
}
