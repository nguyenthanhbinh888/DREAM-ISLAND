using System;
using System.Collections.Generic;
using DreamIsland.Economy;
using DreamIsland.Farming;
using DreamIsland.Quest;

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
    /// Serializable quest state entry keyed by stable questId.
    /// </summary>
    [Serializable]
    public struct QuestSaveData
    {
        public string questId;
        public QuestStatus status;
        public List<int> progressCounts;
    }

    /// <summary>
    /// Serializable placed furniture/decoration entry without UnityEngine.Object references.
    /// </summary>
    [Serializable]
    public struct PlacedObjectSaveData
    {
        public string instanceId;
        public string furnitureId;
        public int cellX;
        public int cellY;
        public int rotationSteps;
    }

    /// <summary>
    /// Serializable animal care & position entry without UnityEngine.Object references.
    /// </summary>
    [Serializable]
    public struct AnimalSaveData
    {
        public string instanceId;
        public string animalId;
        public float posX;
        public float posY;
        public bool fedToday;
        public bool pettedToday;
        public bool producedToday;
        public bool hasReadyProduct;
    }

    /// <summary>
    /// Serializable villager friendship & daily interaction entry without UnityEngine.Object references.
    /// </summary>
    [Serializable]
    public struct NpcSaveData
    {
        public string npcId;
        public int friendshipPoints;
        public bool talkedToday;
        public bool giftedToday;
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
        public int gold = EconomyService.DefaultStartingGold;
        public bool hasGold;
        public List<InventorySlotSaveData> inventorySlots = new List<InventorySlotSaveData>();
        public List<CropPlotSaveData> cropPlots = new List<CropPlotSaveData>();
        public List<QuestSaveData> quests = new List<QuestSaveData>();
        public List<string> processedQuestEventIds = new List<string>();
        public List<PlacedObjectSaveData> placedObjects = new List<PlacedObjectSaveData>();
        public List<string> unlockedAreaIds = new List<string>();
        public bool tutorialDismissed;
        public List<AnimalSaveData> animals = new List<AnimalSaveData>();
        public int weatherType;
        public int energy = 100;
        public bool hasEnergy;
        public List<NpcSaveData> npcs = new List<NpcSaveData>();
        public List<string> readMailIds = new List<string>();
        public List<string> claimedMailIds = new List<string>();
    }
}
