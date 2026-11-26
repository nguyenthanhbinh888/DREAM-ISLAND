using System;
using System.Collections.Generic;
using DreamIsland.Farming;
using DreamIsland.Inventory;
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
            FarmingService farmingService = null)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            _getPlayerPosition = getPlayerPosition ?? (() => Vector2.zero);
            _setPlayerPosition = setPlayerPosition ?? (_ => { });
            _gameClock = gameClock;
            _farmingService = farmingService;
        }

        public void BindWorldSystems(GameClock gameClock, FarmingService farmingService)
        {
            _gameClock = gameClock;
            _farmingService = farmingService;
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
                inventorySlots = new List<InventorySlotSaveData>(),
                cropPlots = new List<CropPlotSaveData>()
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

            statusMessage = skippedUnknown > 0
                ? $"Đã tải dữ liệu (bỏ qua {skippedUnknown} vật phẩm không hợp lệ)."
                : "Đã tải dữ liệu lưu!";
            LoadCompleted?.Invoke(true, statusMessage);
            return true;
        }
    }
}
