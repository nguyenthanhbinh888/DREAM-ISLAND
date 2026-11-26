using System;
using System.Collections.Generic;
using DreamIsland.Inventory;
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

        public string SavePath => _repository.SavePath;
        public bool HasSaveFile => _repository.Exists();

        public event Action<bool, string> SaveCompleted;
        public event Action<bool, string> LoadCompleted;

        public SaveService(
            ISaveRepository repository,
            InventoryService inventory,
            Func<Vector2> getPlayerPosition,
            Action<Vector2> setPlayerPosition)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            _getPlayerPosition = getPlayerPosition ?? (() => Vector2.zero);
            _setPlayerPosition = setPlayerPosition ?? (_ => { });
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
                inventorySlots = new List<InventorySlotSaveData>()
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

            statusMessage = skippedUnknown > 0
                ? $"Đã tải dữ liệu (bỏ qua {skippedUnknown} vật phẩm không hợp lệ)."
                : "Đã tải dữ liệu lưu!";
            LoadCompleted?.Invoke(true, statusMessage);
            return true;
        }
    }
}
