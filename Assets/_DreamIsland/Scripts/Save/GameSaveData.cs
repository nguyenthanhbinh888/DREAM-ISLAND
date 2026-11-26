using System;
using System.Collections.Generic;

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
        public List<InventorySlotSaveData> inventorySlots = new List<InventorySlotSaveData>();
    }
}
