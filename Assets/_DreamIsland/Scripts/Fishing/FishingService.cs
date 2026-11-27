using System;
using System.Collections.Generic;
using DreamIsland.Inventory;
using UnityEngine;

namespace DreamIsland.Fishing
{
    public readonly struct FishingCatchResult
    {
        public bool Succeeded { get; }
        public FishCatalogInfo CaughtFish { get; }
        public int Amount { get; }
        public string Message { get; }

        private FishingCatchResult(bool succeeded, FishCatalogInfo fish, int amount, string message)
        {
            Succeeded = succeeded;
            CaughtFish = fish;
            Amount = amount;
            Message = message ?? string.Empty;
        }

        public static FishingCatchResult Success(FishCatalogInfo fish, int amount, string message)
        {
            return new FishingCatchResult(true, fish, amount, message);
        }

        public static FishingCatchResult Fail(string message)
        {
            return new FishingCatchResult(false, default, 0, message);
        }
    }

    /// <summary>
    /// Pure domain Fishing orchestrator supporting weighted deterministic RNG rolls and atomic Inventory grants.
    /// </summary>
    public sealed class FishingService
    {
        private readonly IFishCatalog _catalog;
        private readonly InventoryService _inventory;
        private System.Random _rng;

        public event Action<FishCatalogInfo, int> FishCaught;
        public event Action<string> CatchFailed;

        public FishingService(IFishCatalog catalog, InventoryService inventory, int seed = 1337)
        {
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            _rng = new System.Random(seed);
        }

        public void SetSeed(int seed)
        {
            _rng = new System.Random(seed);
        }

        public bool HasFishingRod()
        {
            InventorySlotState[] slots = _inventory.GetSlotsSnapshot();
            for (int i = 0; i < slots.Length; i++)
            {
                if (!slots[i].IsEmpty && string.Equals(slots[i].ItemId, "tool_fishing_rod", StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        public FishCatalogInfo PickWeightedFish(string locationTag, float hourFloat)
        {
            return PickWeightedFish(locationTag, hourFloat, _rng.NextDouble());
        }

        public FishCatalogInfo PickWeightedFish(string locationTag, float hourFloat, double normalizedRoll01)
        {
            IReadOnlyList<FishCatalogInfo> all = _catalog.GetAllFish();
            if (all.Count == 0)
            {
                throw new InvalidOperationException("FishCatalog contains no fish.");
            }

            var eligible = new List<FishCatalogInfo>(all.Count);
            float clampedHour = Mathf.Clamp(hourFloat, 0f, 24f);
            string tag = string.IsNullOrWhiteSpace(locationTag) ? "any" : locationTag;

            for (int i = 0; i < all.Count; i++)
            {
                FishCatalogInfo f = all[i];
                bool matchesLoc = string.Equals(f.LocationTag, "any", StringComparison.OrdinalIgnoreCase) ||
                                  string.Equals(tag, "any", StringComparison.OrdinalIgnoreCase) ||
                                  string.Equals(f.LocationTag, tag, StringComparison.OrdinalIgnoreCase);
                bool matchesHour = clampedHour >= f.MinHour && clampedHour <= f.MaxHour;
                if (matchesLoc && matchesHour)
                {
                    eligible.Add(f);
                }
            }

            if (eligible.Count == 0)
            {
                for (int i = 0; i < all.Count; i++) eligible.Add(all[i]);
            }

            double totalWeight = 0d;
            for (int i = 0; i < eligible.Count; i++)
            {
                totalWeight += Math.Max(0.01f, eligible[i].CatchWeight);
            }

            double target = Math.Max(0d, Math.Min(0.999999d, normalizedRoll01)) * totalWeight;
            double acc = 0d;
            for (int i = 0; i < eligible.Count; i++)
            {
                acc += Math.Max(0.01f, eligible[i].CatchWeight);
                if (target <= acc)
                {
                    return eligible[i];
                }
            }

            return eligible[eligible.Count - 1];
        }

        public FishingCatchResult ResolveTimingAttempt(
            float cursorPosition01,
            float targetCenter01,
            float targetWidth01,
            string locationTag,
            float hourFloat,
            double? forcedRoll01 = null)
        {
            float halfWidth = Mathf.Clamp(targetWidth01, 0.05f, 0.9f) * 0.5f;
            float dist = Mathf.Abs(Mathf.Clamp01(cursorPosition01) - Mathf.Clamp01(targetCenter01));
            if (dist > halfWidth)
            {
                const string missMsg = "Hụt rồi! Hãy bấm khi kim nằm trong vùng xanh.";
                CatchFailed?.Invoke(missMsg);
                return FishingCatchResult.Fail(missMsg);
            }

            FishCatalogInfo caught = forcedRoll01.HasValue
                ? PickWeightedFish(locationTag, hourFloat, forcedRoll01.Value)
                : PickWeightedFish(locationTag, hourFloat);

            if (!_inventory.CanAddExact(caught.ItemId, 1))
            {
                string fullMsg = $"Câu được {caught.DisplayName} nhưng túi đồ đã đầy!";
                CatchFailed?.Invoke(fullMsg);
                return FishingCatchResult.Fail(fullMsg);
            }

            InventoryTransactionResult addRes = _inventory.TryAddExact(caught.ItemId, 1);
            if (!addRes.Succeeded)
            {
                string errMsg = $"Không thể thêm {caught.DisplayName} vào túi đồ.";
                CatchFailed?.Invoke(errMsg);
                return FishingCatchResult.Fail(errMsg);
            }

            string okMsg = $"Tuyệt vời! Bạn đã câu được {caught.DisplayName}!";
            FishCaught?.Invoke(caught, 1);
            return FishingCatchResult.Success(caught, 1, okMsg);
        }
    }
}
