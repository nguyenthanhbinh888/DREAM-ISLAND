using System;
using System.Collections.Generic;
using DreamIsland.Inventory;
using UnityEngine;

namespace DreamIsland.Animals
{
    public sealed class AnimalRuntimeState
    {
        public string InstanceId { get; }
        public string AnimalId { get; }
        public Vector2 Position { get; set; }
        public bool FedToday { get; set; }
        public bool PettedToday { get; set; }
        public bool ProducedToday { get; set; }
        public bool HasReadyProduct { get; set; }

        public AnimalRuntimeState(string instanceId, string animalId, Vector2 position)
        {
            InstanceId = instanceId ?? string.Empty;
            AnimalId = animalId ?? string.Empty;
            Position = position;
        }

        public AnimalRuntimeState Clone()
        {
            return new AnimalRuntimeState(InstanceId, AnimalId, Position)
            {
                FedToday = FedToday,
                PettedToday = PettedToday,
                ProducedToday = ProducedToday,
                HasReadyProduct = HasReadyProduct
            };
        }
    }

    public readonly struct AnimalActionResult
    {
        public bool Succeeded { get; }
        public string Message { get; }

        private AnimalActionResult(bool succeeded, string message)
        {
            Succeeded = succeeded;
            Message = message ?? string.Empty;
        }

        public static AnimalActionResult Success(string message) => new AnimalActionResult(true, message);
        public static AnimalActionResult Fail(string message) => new AnimalActionResult(false, message);
    }

    /// <summary>
    /// Pure domain Animal care & daily once-per-day production orchestrator with full save/load support.
    /// </summary>
    public sealed class AnimalService
    {
        private readonly IAnimalCatalog _catalog;
        private readonly InventoryService _inventory;
        private readonly Dictionary<string, AnimalRuntimeState> _animals = new Dictionary<string, AnimalRuntimeState>(StringComparer.Ordinal);
        private readonly List<string> _orderedIds = new List<string>();

        public event Action<string> AnimalStateChanged;
        public event Action<string, string> AnimalCared;
        public event Action<string, string, int> ProductCollected;
        public event Action AnimalsReloaded;

        public AnimalService(IAnimalCatalog catalog, InventoryService inventory)
        {
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
        }

        public void RegisterAnimal(string instanceId, string animalId, Vector2 initialPosition)
        {
            if (string.IsNullOrWhiteSpace(instanceId) || string.IsNullOrWhiteSpace(animalId)) return;
            if (!_animals.ContainsKey(instanceId))
            {
                _orderedIds.Add(instanceId);
            }
            _animals[instanceId] = new AnimalRuntimeState(instanceId, animalId, initialPosition);
        }

        public AnimalRuntimeState GetSnapshot(string instanceId)
        {
            return !string.IsNullOrWhiteSpace(instanceId) && _animals.TryGetValue(instanceId, out AnimalRuntimeState s)
                ? s.Clone()
                : null;
        }

        public List<AnimalRuntimeState> GetAllSnapshots()
        {
            var list = new List<AnimalRuntimeState>(_orderedIds.Count);
            for (int i = 0; i < _orderedIds.Count; i++)
            {
                if (_animals.TryGetValue(_orderedIds[i], out AnimalRuntimeState s))
                {
                    list.Add(s.Clone());
                }
            }
            return list;
        }

        public void UpdatePosition(string instanceId, Vector2 position)
        {
            if (!string.IsNullOrWhiteSpace(instanceId) && _animals.TryGetValue(instanceId, out AnimalRuntimeState s))
            {
                s.Position = position;
            }
        }

        public AnimalActionResult Interact(string instanceId)
        {
            if (string.IsNullOrWhiteSpace(instanceId) || !_animals.TryGetValue(instanceId, out AnimalRuntimeState state))
            {
                return AnimalActionResult.Fail("Không tìm thấy vật nuôi.");
            }

            if (!_catalog.TryGetAnimal(state.AnimalId, out AnimalCatalogInfo info))
            {
                return AnimalActionResult.Fail("Dữ liệu vật nuôi không hợp lệ.");
            }

            if (state.HasReadyProduct)
            {
                if (!_inventory.CanAddExact(info.ProductItemId, info.ProductAmount))
                {
                    return AnimalActionResult.Fail("Túi đồ đầy! Chưa thể thu hoạch sản phẩm vật nuôi.");
                }

                InventoryTransactionResult addRes = _inventory.TryAddExact(info.ProductItemId, info.ProductAmount);
                if (!addRes.Succeeded)
                {
                    return AnimalActionResult.Fail("Túi đồ đầy! Chưa thể thu hoạch sản phẩm vật nuôi.");
                }

                state.HasReadyProduct = false;
                state.ProducedToday = true;
                AnimalStateChanged?.Invoke(instanceId);
                ProductCollected?.Invoke(instanceId, info.ProductItemId, info.ProductAmount);
                return AnimalActionResult.Success($"Đã thu sản phẩm từ {info.DisplayName}!");
            }

            if (state.FedToday)
            {
                if (!state.PettedToday)
                {
                    state.PettedToday = true;
                    AnimalStateChanged?.Invoke(instanceId);
                    return AnimalActionResult.Success($"Đã vuốt ve {info.DisplayName}! Hôm nay bé đã no rồi.");
                }

                return AnimalActionResult.Success($"{info.DisplayName} đã ăn no và nghỉ ngơi hôm nay.");
            }

            // Try feed first if player owns feed item
            if (_inventory.GetItemCount(info.FeedItemId) > 0)
            {
                InventoryTransactionResult removeRes = _inventory.RemoveItem(info.FeedItemId, 1);
                if (!removeRes.Succeeded)
                {
                    return AnimalActionResult.Fail("Không đủ thức ăn chăn nuôi.");
                }

                state.FedToday = true;
                if (!state.ProducedToday)
                {
                    state.HasReadyProduct = true;
                }

                AnimalStateChanged?.Invoke(instanceId);
                AnimalCared?.Invoke(instanceId, state.AnimalId);
                return AnimalActionResult.Success($"Đã cho {info.DisplayName} ăn! Nhấn [E] lần nữa để thu sản phẩm.");
            }

            if (!state.PettedToday)
            {
                state.PettedToday = true;
                AnimalStateChanged?.Invoke(instanceId);
                return AnimalActionResult.Success($"Đã vuốt ve {info.DisplayName}! Cần 'Cỏ thức ăn' (Shop / Chế tạo) để cho bé ăn.");
            }

            return AnimalActionResult.Fail("Cần 'Cỏ thức ăn' để cho ăn và thu sản phẩm.");
        }

        public void AdvanceDay()
        {
            foreach (AnimalRuntimeState state in _animals.Values)
            {
                state.FedToday = false;
                state.PettedToday = false;
                state.ProducedToday = false;
                state.HasReadyProduct = false;
                AnimalStateChanged?.Invoke(state.InstanceId);
            }
        }

        public void LoadStates(IEnumerable<AnimalRuntimeState> loadedStates)
        {
            if (loadedStates == null) return;
            foreach (AnimalRuntimeState incoming in loadedStates)
            {
                if (incoming == null || string.IsNullOrWhiteSpace(incoming.InstanceId)) continue;
                if (_animals.TryGetValue(incoming.InstanceId, out AnimalRuntimeState existing))
                {
                    existing.Position = incoming.Position;
                    existing.FedToday = incoming.FedToday;
                    existing.PettedToday = incoming.PettedToday;
                    existing.ProducedToday = incoming.ProducedToday;
                    existing.HasReadyProduct = incoming.HasReadyProduct;
                }
            }

            AnimalsReloaded?.Invoke();
        }
    }
}
