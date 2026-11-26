using System;
using UnityEngine;

namespace DreamIsland.Farming
{
    /// <summary>
    /// Plot growth lifecycle matching GDD §7.3.
    /// </summary>
    public enum PlotStage
    {
        Empty = 0,
        Tilled = 1,
        Planted = 2,
        Growing = 3,
        Mature = 4
    }

    /// <summary>
    /// Runtime state for a single arable soil cell.
    /// </summary>
    public sealed class CropPlotState
    {
        public Vector2Int Cell { get; }
        public PlotStage Stage { get; set; }
        public string CropId { get; set; } = string.Empty;
        public int DaysGrown { get; set; }
        public bool IsWateredToday { get; set; }

        public CropPlotState(Vector2Int cell)
        {
            Cell = cell;
            Stage = PlotStage.Empty;
        }

        public CropPlotState Clone()
        {
            return new CropPlotState(Cell)
            {
                Stage = Stage,
                CropId = CropId,
                DaysGrown = DaysGrown,
                IsWateredToday = IsWateredToday
            };
        }

        public void ResetToEmpty()
        {
            Stage = PlotStage.Empty;
            CropId = string.Empty;
            DaysGrown = 0;
            IsWateredToday = false;
        }
    }

    public enum PlotFailureReason
    {
        None = 0,
        NotArable = 1,
        NotEmpty = 2,
        NotTilled = 3,
        InvalidSeed = 4,
        NoSeedInInventory = 5,
        CannotWaterEmptyPlot = 6,
        AlreadyWateredToday = 7,
        NotMature = 8,
        InventoryFull = 9
    }

    public readonly struct PlotActionResult
    {
        public bool Succeeded { get; }
        public PlotFailureReason FailureReason { get; }
        public string Message { get; }

        private PlotActionResult(bool succeeded, PlotFailureReason reason, string message)
        {
            Succeeded = succeeded;
            FailureReason = reason;
            Message = message ?? string.Empty;
        }

        public static PlotActionResult Success(string message) =>
            new PlotActionResult(true, PlotFailureReason.None, message);

        public static PlotActionResult Fail(PlotFailureReason reason, string message) =>
            new PlotActionResult(false, reason, message);
    }
}
