using System;
using System.Collections.Generic;
using DreamIsland.Farming;

namespace DreamIsland.Save
{
    /// <summary>
    /// Serializable slot entry without any UnityEngine.Object references.
    /// </summary>
    [Serializable]
    public struct InventorySlotSaveData
    {
        public int slotIndex;
        public string itemId;
        public int count;
    }

    /// <summary>
    /// Serializable farm plot entry without any UnityEngine.Object references.
    /// </summary>
    [Serializable]
    public struct CropPlotSaveData
    {
        public int cellX;
        public int cellY;
        public PlotStage stage;
        public string cropId;
        public int daysGrown;
        public bool isWateredToday;
    }

    /// <summary>
    /// Root JSON DTO for DREAM ISLAND local saves (schemaVersion = 1).
    /// </summary>
    [Serializable]
    public sealed class GameSaveData
    {
        public const int CurrentSchemaVersion = 1;

        public int schemaVersion = CurrentSchemaVersion;
        public string savedAtUtc = string.Empty;
        public float playerPosX;
        public float playerPosY;
        public int selectedHotbarIndex;
        public int currentDay = 1;
        public float currentHour = 6f;
        public List<InventorySlotSaveData> inventorySlots = new List<InventorySlotSaveData>();
        public List<CropPlotSaveData> cropPlots = new List<CropPlotSaveData>();
    }
}
