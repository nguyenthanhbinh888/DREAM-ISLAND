using System;
using System.Collections.Generic;
using DreamIsland.Animals;
using DreamIsland.Building;
using DreamIsland.Economy;
using DreamIsland.Farming;
using DreamIsland.Inventory;
using DreamIsland.Player;
using DreamIsland.Quest;
using DreamIsland.Social;
using DreamIsland.TimeSystem;
using UnityEngine;

namespace DreamIsland.Save
{
    /// <summary>
    /// Orchestrates capturing, validating, saving, and restoring runtime state without Unity object references.
    /// </summary>
    public sealed class SaveService
    {
        private readonly ISaveRepository _repository;
        private readonly InventoryService _inventory;
        private readonly Func<Vector2> _getPlayerPosition;
        private readonly Action<Vector2> _setPlayerPosition;
        private GameClock _gameClock;
        private FarmingService _farmingService;
        private EconomyService _economyService;
        private QuestService _questService;
        private PlacementService _placementService;
        private Func<IReadOnlyList<string>> _getUnlockedAreas;
        private Action<IEnumerable<string>> _restoreUnlockedAreas;
        private Func<bool> _getTutorialDismissed;
        private Action<bool> _restoreTutorialDismissed;
        private AnimalService _animalService;
        private WeatherService _weatherService;
        private EnergyService _energyService;
        private NpcService _npcService;
        private MailboxService _mailboxService;

        public string SavePath => _repository.SavePath;
        public bool HasSaveFile => _repository.Exists();

        public event Action<bool, string> SaveCompleted;
        public event Action<bool, string> LoadCompleted;

        public SaveService(
            ISaveRepository repository,
            InventoryService inventory,
            Func<Vector2> getPlayerPosition,
            Action<Vector2> setPlayerPosition,
            GameClock gameClock = null,
            FarmingService farmingService = null,
            EconomyService economyService = null,
            QuestService questService = null,
            PlacementService placementService = null,
            Func<IReadOnlyList<string>> getUnlockedAreas = null,
            Action<IEnumerable<string>> restoreUnlockedAreas = null)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            _getPlayerPosition = getPlayerPosition ?? (() => Vector2.zero);
            _setPlayerPosition = setPlayerPosition ?? (_ => { });
            _gameClock = gameClock;
            _farmingService = farmingService;
            _economyService = economyService;
            _questService = questService;
            _placementService = placementService;
            _getUnlockedAreas = getUnlockedAreas;
            _restoreUnlockedAreas = restoreUnlockedAreas;
        }

        public void BindWorldSystems(
            GameClock gameClock,
            FarmingService farmingService,
            EconomyService economyService = null,
            QuestService questService = null,
            PlacementService placementService = null,
            Func<IReadOnlyList<string>> getUnlockedAreas = null,
            Action<IEnumerable<string>> restoreUnlockedAreas = null)
        {
            _gameClock = gameClock;
            _farmingService = farmingService;
            if (economyService != null) _economyService = economyService;
            if (questService != null) _questService = questService;
            if (placementService != null) _placementService = placementService;
            if (getUnlockedAreas != null) _getUnlockedAreas = getUnlockedAreas;
            if (restoreUnlockedAreas != null) _restoreUnlockedAreas = restoreUnlockedAreas;
        }

        public void BindTutorialState(
            Func<bool> getTutorialDismissed,
            Action<bool> restoreTutorialDismissed)
        {
            _getTutorialDismissed = getTutorialDismissed;
            _restoreTutorialDismissed = restoreTutorialDismissed;
        }

        public void BindAnimalService(AnimalService animalService)
        {
            _animalService = animalService;
        }

        public void BindCozyLivingServices(
            WeatherService weatherService,
            EnergyService energyService,
            NpcService npcService,
            MailboxService mailboxService)
        {
            _weatherService = weatherService;
            _energyService = energyService;
            _npcService = npcService;
            _mailboxService = mailboxService;
        }

        public GameSaveData CaptureSnapshot()
        {
            Vector2 pos = _getPlayerPosition();
            var data = new GameSaveData
            {
                schemaVersion = GameSaveData.CurrentSchemaVersion,
                savedAtUtc = DateTime.UtcNow.ToString("O"),
                playerPosX = pos.x,
                playerPosY = pos.y,
                selectedHotbarIndex = _inventory.SelectedHotbarIndex,
                currentDay = _gameClock != null ? _gameClock.CurrentDay : 1,
                currentHour = _gameClock != null ? _gameClock.CurrentHourFloat : 6f,
                gold = _economyService != null ? _economyService.Gold : EconomyService.DefaultStartingGold,
                hasGold = _economyService != null,
                inventorySlots = new List<InventorySlotSaveData>(),
                cropPlots = new List<CropPlotSaveData>(),
                quests = new List<QuestSaveData>(),
                processedQuestEventIds = new List<string>(),
                placedObjects = new List<PlacedObjectSaveData>(),
                unlockedAreaIds = new List<string>(),
                animals = new List<AnimalSaveData>(),
                weatherType = _weatherService != null ? (int)_weatherService.CurrentWeather : 0,
                energy = _energyService != null ? _energyService.CurrentEnergy : EnergyService.DefaultMaxEnergy,
                hasEnergy = _energyService != null,
                npcs = new List<NpcSaveData>(),
                readMailIds = _mailboxService != null ? _mailboxService.GetReadIdsSnapshot() : new List<string>(),
                claimedMailIds = _mailboxService != null ? _mailboxService.GetClaimedIdsSnapshot() : new List<string>()
            };

            InventorySlotState[] slots = _inventory.GetSlotsSnapshot();
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i].IsEmpty)
                {
                    continue;
                }

                data.inventorySlots.Add(new InventorySlotSaveData
                {
                    slotIndex = slots[i].SlotIndex,
                    itemId = slots[i].ItemId,
                    count = slots[i].Count
                });
            }

            if (_farmingService != null)
            {
                List<CropPlotState> plots = _farmingService.GetAllPlotSnapshots();
                for (int i = 0; i < plots.Count; i++)
                {
                    CropPlotState plot = plots[i];
                    if (plot.Stage == PlotStage.Empty && !plot.IsWateredToday)
                    {
                        continue;
                    }

                    data.cropPlots.Add(new CropPlotSaveData
                    {
                        cellX = plot.Cell.x,
                        cellY = plot.Cell.y,
                        stage = plot.Stage,
                        cropId = plot.CropId,
                        daysGrown = plot.DaysGrown,
                        isWateredToday = plot.IsWateredToday
                    });
                }
            }

            if (_questService != null)
            {
                List<QuestRuntimeState> quests = _questService.GetAllSnapshots();
                for (int i = 0; i < quests.Count; i++)
                {
                    QuestRuntimeState q = quests[i];
                    data.quests.Add(new QuestSaveData
                    {
                        questId = q.QuestId,
                        status = q.Status,
                        progressCounts = new List<int>(q.ProgressCounts)
                    });
                }

                foreach (string eventId in _questService.GetProcessedEventIds())
                {
                    data.processedQuestEventIds.Add(eventId);
                }
            }

            if (_placementService != null)
            {
                List<PlacedObjectState> placed = _placementService.GetAllSnapshots();
                for (int i = 0; i < placed.Count; i++)
                {
                    PlacedObjectState p = placed[i];
                    data.placedObjects.Add(new PlacedObjectSaveData
                    {
                        instanceId = p.InstanceId,
                        furnitureId = p.FurnitureId,
                        cellX = p.OriginCell.x,
                        cellY = p.OriginCell.y,
                        rotationSteps = p.RotationSteps
                    });
                }
            }

            if (_getUnlockedAreas != null)
            {
                IReadOnlyList<string> areas = _getUnlockedAreas();
                if (areas != null)
                {
                    for (int i = 0; i < areas.Count; i++)
                    {
                        if (!string.IsNullOrWhiteSpace(areas[i]))
                        {
                            data.unlockedAreaIds.Add(areas[i]);
                        }
                    }
                }
            }

            data.tutorialDismissed = _getTutorialDismissed != null && _getTutorialDismissed();

            if (_animalService != null)
            {
                List<AnimalRuntimeState> animals = _animalService.GetAllSnapshots();
                for (int i = 0; i < animals.Count; i++)
                {
                    AnimalRuntimeState a = animals[i];
                    data.animals.Add(new AnimalSaveData
                    {
                        instanceId = a.InstanceId,
                        animalId = a.AnimalId,
                        posX = a.Position.x,
                        posY = a.Position.y,
                        fedToday = a.FedToday,
                        pettedToday = a.PettedToday,
                        producedToday = a.ProducedToday,
                        hasReadyProduct = a.HasReadyProduct
                    });
                }
            }

            if (_npcService != null)
            {
                List<NpcRuntimeState> npcs = _npcService.GetAllSnapshots();
                for (int i = 0; i < npcs.Count; i++)
                {
                    NpcRuntimeState n = npcs[i];
                    data.npcs.Add(new NpcSaveData
                    {
                        npcId = n.NpcId,
                        friendshipPoints = n.FriendshipPoints,
                        talkedToday = n.TalkedToday,
                        giftedToday = n.GiftedToday
                    });
                }
            }

            return data;
        }

        public bool SaveGame(out string statusMessage)
        {
            GameSaveData snapshot = CaptureSnapshot();
            if (_repository.TrySave(snapshot, out string err))
            {
                statusMessage = "Đã lưu game!";
                SaveCompleted?.Invoke(true, statusMessage);
                return true;
            }

            statusMessage = err;
            SaveCompleted?.Invoke(false, statusMessage);
            return false;
        }

        public bool LoadGame(out string statusMessage)
        {
            if (!_repository.TryLoad(out GameSaveData data, out string err))
            {
                statusMessage = err;
                LoadCompleted?.Invoke(false, statusMessage);
                return false;
            }

            data = SaveMigrator.MigrateToLatest(data, out bool migrated, out string migrateNote);

            var loadedSlots = new List<InventorySlotState>(data.inventorySlots.Count);
            for (int i = 0; i < data.inventorySlots.Count; i++)
            {
                InventorySlotSaveData entry = data.inventorySlots[i];
                loadedSlots.Add(new InventorySlotState(entry.slotIndex, entry.itemId, entry.count));
            }

            int skippedUnknown = _inventory.LoadSlots(loadedSlots, data.selectedHotbarIndex);
            _setPlayerPosition(new Vector2(data.playerPosX, data.playerPosY));

            if (_gameClock != null)
            {
                _gameClock.LoadState(data.currentDay, data.currentHour);
            }

            if (_farmingService != null)
            {
                var plotStates = new List<CropPlotState>(data.cropPlots?.Count ?? 0);
                if (data.cropPlots != null)
                {
                    for (int i = 0; i < data.cropPlots.Count; i++)
                    {
                        CropPlotSaveData saved = data.cropPlots[i];
                        plotStates.Add(new CropPlotState(new Vector2Int(saved.cellX, saved.cellY))
                        {
                            Stage = saved.stage,
                            CropId = saved.cropId,
                            DaysGrown = saved.daysGrown,
                            IsWateredToday = saved.isWateredToday
                        });
                    }
                }

                _farmingService.LoadPlotStates(plotStates);
            }

            if (_economyService != null)
            {
                int restoredGold = data.hasGold ? data.gold : EconomyService.DefaultStartingGold;
                _economyService.LoadGold(restoredGold);
            }

            if (_questService != null)
            {
                var questStates = new List<QuestRuntimeState>(data.quests?.Count ?? 0);
                if (data.quests != null)
                {
                    for (int i = 0; i < data.quests.Count; i++)
                    {
                        QuestSaveData saved = data.quests[i];
                        int objLen = saved.progressCounts != null ? saved.progressCounts.Count : 0;
                        var runtime = new QuestRuntimeState(saved.questId, saved.status, objLen);
                        for (int j = 0; j < objLen; j++)
                        {
                            runtime.ProgressCounts[j] = saved.progressCounts[j];
                        }
                        questStates.Add(runtime);
                    }
                }

                _questService.LoadStates(questStates, data.processedQuestEventIds);
            }

            // Restore unlocked areas BEFORE placed objects so Meadow Farm cells exist when objects reload
            _restoreUnlockedAreas?.Invoke(data.unlockedAreaIds ?? new List<string>());

            if (_placementService != null)
            {
                var placedStates = new List<PlacedObjectState>(data.placedObjects?.Count ?? 0);
                if (data.placedObjects != null)
                {
                    for (int i = 0; i < data.placedObjects.Count; i++)
                    {
                        PlacedObjectSaveData saved = data.placedObjects[i];
                        placedStates.Add(new PlacedObjectState(
                            saved.instanceId,
                            saved.furnitureId,
                            new Vector2Int(saved.cellX, saved.cellY),
                            saved.rotationSteps));
                    }
                }

                _placementService.LoadStates(placedStates);
            }

            _restoreTutorialDismissed?.Invoke(data.tutorialDismissed);

            if (_animalService != null && data.animals != null)
            {
                var loadedAnimals = new List<AnimalRuntimeState>(data.animals.Count);
                for (int i = 0; i < data.animals.Count; i++)
                {
                    AnimalSaveData saved = data.animals[i];
                    loadedAnimals.Add(new AnimalRuntimeState(
                        saved.instanceId,
                        saved.animalId,
                        new Vector2(saved.posX, saved.posY))
                    {
                        FedToday = saved.fedToday,
                        PettedToday = saved.pettedToday,
                        ProducedToday = saved.producedToday,
                        HasReadyProduct = saved.hasReadyProduct
                    });
                }
                _animalService.LoadStates(loadedAnimals);
            }

            if (_weatherService != null)
            {
                WeatherType loadedWeather = Enum.IsDefined(typeof(WeatherType), data.weatherType)
                    ? (WeatherType)data.weatherType
                    : WeatherType.Sunny;
                _weatherService.LoadWeather(loadedWeather);
            }

            if (_energyService != null)
            {
                int restoredEnergy = data.hasEnergy ? data.energy : EnergyService.DefaultMaxEnergy;
                _energyService.LoadEnergy(restoredEnergy);
            }

            if (_npcService != null && data.npcs != null)
            {
                var loadedNpcs = new List<NpcRuntimeState>(data.npcs.Count);
                for (int i = 0; i < data.npcs.Count; i++)
                {
                    NpcSaveData saved = data.npcs[i];
                    loadedNpcs.Add(new NpcRuntimeState(saved.npcId)
                    {
                        FriendshipPoints = saved.friendshipPoints,
                        TalkedToday = saved.talkedToday,
                        GiftedToday = saved.giftedToday
                    });
                }
                _npcService.LoadStates(loadedNpcs);
            }

            if (_mailboxService != null)
            {
                _mailboxService.LoadState(data.readMailIds, data.claimedMailIds);
            }

            if (!string.IsNullOrWhiteSpace(err))
            {
                statusMessage = err;
            }
            else if (skippedUnknown > 0)
            {
                statusMessage = $"Đã tải dữ liệu (bỏ qua {skippedUnknown} vật phẩm không hợp lệ).";
            }
            else if (migrated && !string.IsNullOrWhiteSpace(migrateNote))
            {
                statusMessage = migrateNote;
            }
            else
            {
                statusMessage = "Đã tải dữ liệu lưu!";
            }

            LoadCompleted?.Invoke(true, statusMessage);
            return true;
        }
    }
}
