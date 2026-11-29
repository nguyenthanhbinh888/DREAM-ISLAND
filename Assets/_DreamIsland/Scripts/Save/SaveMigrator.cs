using System;
using System.Collections.Generic;
using DreamIsland.Economy;
using DreamIsland.Player;

namespace DreamIsland.Save
{
    /// <summary>
    /// Normalizes legacy/corrupt fields and upgrades save schemas safely while preserving valid progression.
    /// </summary>
    public static class SaveMigrator
    {
        public const int LatestSupportedSchemaVersion = 2;

        public static GameSaveData MigrateToLatest(
            GameSaveData data,
            out bool wasMigrated,
            out string migrationNote)
        {
            wasMigrated = false;
            migrationNote = string.Empty;

            if (data == null)
            {
                return null;
            }

            if (data.schemaVersion <= 0)
            {
                data.schemaVersion = GameSaveData.CurrentSchemaVersion;
                wasMigrated = true;
                migrationNote = "Đã nâng cấp dữ liệu lưu từ phiên bản cũ lên schema hiện tại.";
            }

            SanitizeCollectionsAndBounds(data);
            return data;
        }

        /// <summary>
        /// Explicitly upgrades a v1 GameSaveData payload to v2 schema format without dropping progression data.
        /// </summary>
        public static GameSaveData UpgradeV1ToV2(
            GameSaveData v1Data,
            out bool upgraded,
            out string note)
        {
            upgraded = false;
            note = string.Empty;

            if (v1Data == null)
            {
                return null;
            }

            SanitizeCollectionsAndBounds(v1Data);

            if (v1Data.schemaVersion < LatestSupportedSchemaVersion)
            {
                int prevVersion = Math.Max(1, v1Data.schemaVersion);
                v1Data.schemaVersion = LatestSupportedSchemaVersion;
                if (!v1Data.hasEnergy)
                {
                    v1Data.energy = EnergyService.DefaultMaxEnergy;
                    v1Data.hasEnergy = true;
                }
                upgraded = true;
                note = $"Đã chuyển đổi dữ liệu lưu v{prevVersion} → v{LatestSupportedSchemaVersion}.";
            }

            return v1Data;
        }

        /// <summary>
        /// Filters unknown/obsolete item IDs safely without failing save restoration.
        /// </summary>
        public static int SanitizeUnknownItems(GameSaveData data, Func<string, bool> itemExists)
        {
            if (data == null || data.inventorySlots == null || itemExists == null)
            {
                return 0;
            }

            int removed = 0;
            for (int i = data.inventorySlots.Count - 1; i >= 0; i--)
            {
                InventorySlotSaveData slot = data.inventorySlots[i];
                if (string.IsNullOrWhiteSpace(slot.itemId) || slot.count <= 0 || !itemExists(slot.itemId))
                {
                    data.inventorySlots.RemoveAt(i);
                    removed++;
                }
            }

            return removed;
        }

        private static void SanitizeCollectionsAndBounds(GameSaveData data)
        {
            data.inventorySlots ??= new List<InventorySlotSaveData>();
            data.cropPlots ??= new List<CropPlotSaveData>();
            data.quests ??= new List<QuestSaveData>();
            data.processedQuestEventIds ??= new List<string>();
            data.placedObjects ??= new List<PlacedObjectSaveData>();
            data.unlockedAreaIds ??= new List<string>();
            data.animals ??= new List<AnimalSaveData>();
            data.npcs ??= new List<NpcSaveData>();
            data.readMailIds ??= new List<string>();
            data.claimedMailIds ??= new List<string>();

            if (data.currentDay < 1) data.currentDay = 1;
            if (float.IsNaN(data.currentHour) || data.currentHour < 6f || data.currentHour > 24f) data.currentHour = 6f;
            if (data.gold < 0) data.gold = 0;
            if (!data.hasGold && data.gold == 0 && data.currentDay == 1 && data.quests.Count == 0)
            {
                data.gold = EconomyService.DefaultStartingGold;
            }

            if (data.energy < 0 || data.energy > EnergyService.DefaultMaxEnergy)
            {
                data.energy = EnergyService.DefaultMaxEnergy;
            }
        }
    }
}
