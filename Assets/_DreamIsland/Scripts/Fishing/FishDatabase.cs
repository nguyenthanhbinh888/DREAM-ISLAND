using System;
using System.Collections.Generic;
using DreamIsland.Inventory;
using UnityEngine;

namespace DreamIsland.Fishing
{
    public readonly struct FishCatalogInfo
    {
        public string FishId { get; }
        public string DisplayName { get; }
        public FishRarity Rarity { get; }
        public string ItemId { get; }
        public float CatchWeight { get; }
        public string LocationTag { get; }
        public float MinHour { get; }
        public float MaxHour { get; }
        public float SweetSpotWidth { get; }

        public FishCatalogInfo(
            string fishId,
            string displayName,
            FishRarity rarity,
            string itemId,
            float catchWeight,
            string locationTag = "any",
            float minHour = 6f,
            float maxHour = 24f,
            float sweetSpotWidth = 0.28f)
        {
            FishId = fishId ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
            Rarity = rarity;
            ItemId = itemId ?? string.Empty;
            CatchWeight = Mathf.Max(0.1f, catchWeight);
            LocationTag = string.IsNullOrWhiteSpace(locationTag) ? "any" : locationTag;
            MinHour = Mathf.Clamp(minHour, 0f, 24f);
            MaxHour = Mathf.Clamp(maxHour, MinHour, 24f);
            SweetSpotWidth = Mathf.Clamp(sweetSpotWidth, 0.14f, 0.45f);
        }
    }

    public interface IFishCatalog
    {
        IReadOnlyList<FishCatalogInfo> GetAllFish();
        bool TryGetFish(string fishId, out FishCatalogInfo info);
    }

    public sealed class InMemoryFishCatalog : IFishCatalog
    {
        private readonly List<FishCatalogInfo> _ordered = new List<FishCatalogInfo>();
        private readonly Dictionary<string, FishCatalogInfo> _lookup = new Dictionary<string, FishCatalogInfo>(StringComparer.Ordinal);

        public void Register(FishCatalogInfo info)
        {
            if (string.IsNullOrWhiteSpace(info.FishId)) throw new ArgumentException("FishId required.");
            if (_lookup.ContainsKey(info.FishId))
            {
                for (int i = 0; i < _ordered.Count; i++)
                {
                    if (string.Equals(_ordered[i].FishId, info.FishId, StringComparison.Ordinal))
                    {
                        _ordered[i] = info;
                        break;
                    }
                }
            }
            else
            {
                _ordered.Add(info);
            }

            _lookup[info.FishId] = info;
        }

        public IReadOnlyList<FishCatalogInfo> GetAllFish() => _ordered;

        public bool TryGetFish(string fishId, out FishCatalogInfo info)
        {
            if (string.IsNullOrWhiteSpace(fishId))
            {
                info = default;
                return false;
            }
            return _lookup.TryGetValue(fishId, out info);
        }
    }

    /// <summary>
    /// Central catalog storing catchable fish species and validating matching ItemDefinitions.
    /// </summary>
    [CreateAssetMenu(fileName = "FishDatabase", menuName = "Dream Island/Data/Fish Database")]
    public sealed class FishDatabase : ScriptableObject, IFishCatalog
    {
        [SerializeField] private List<FishDefinition> m_Fish = new List<FishDefinition>();

        private List<FishCatalogInfo> _cached;
        private Dictionary<string, FishCatalogInfo> _lookup;

        public IReadOnlyList<FishDefinition> Fish => m_Fish;

        public void SetFish(IEnumerable<FishDefinition> fish)
        {
            m_Fish.Clear();
            if (fish != null)
            {
                foreach (FishDefinition f in fish)
                {
                    if (f != null) m_Fish.Add(f);
                }
            }
            RebuildCache();
        }

        public IReadOnlyList<FishCatalogInfo> GetAllFish()
        {
            EnsureCache();
            return _cached;
        }

        public bool TryGetFish(string fishId, out FishCatalogInfo info)
        {
            if (string.IsNullOrWhiteSpace(fishId))
            {
                info = default;
                return false;
            }
            EnsureCache();
            return _lookup.TryGetValue(fishId, out info);
        }

        public List<string> Validate(ItemDatabase itemDatabase)
        {
            var errors = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < m_Fish.Count; i++)
            {
                FishDefinition f = m_Fish[i];
                if (f == null)
                {
                    errors.Add($"Null FishDefinition at index {i}.");
                    continue;
                }
                if (string.IsNullOrWhiteSpace(f.FishId) || !seen.Add(f.FishId))
                {
                    errors.Add($"Invalid or duplicate FishId '{f.FishId}'.");
                }
                if (f.Icon == null)
                {
                    errors.Add($"Fish '{f.FishId}' is missing Icon.");
                }
                if (itemDatabase != null && !itemDatabase.TryGetDefinition(f.ItemId, out ItemDefinition itemDef))
                {
                    errors.Add($"Fish '{f.FishId}' references unknown ItemId '{f.ItemId}'.");
                }
                else if (itemDatabase != null && itemDatabase.TryGetDefinition(f.ItemId, out itemDef) && itemDef.Category != ItemCategory.Fish)
                {
                    errors.Add($"ItemDefinition '{f.ItemId}' must have Category = Fish.");
                }
            }
            return errors;
        }

        private void EnsureCache()
        {
            if (_cached == null || _lookup == null || _cached.Count != m_Fish.Count)
            {
                RebuildCache();
            }
        }

        private void RebuildCache()
        {
            _cached = new List<FishCatalogInfo>(m_Fish.Count);
            _lookup = new Dictionary<string, FishCatalogInfo>(StringComparer.Ordinal);
            for (int i = 0; i < m_Fish.Count; i++)
            {
                FishDefinition f = m_Fish[i];
                if (f == null || string.IsNullOrWhiteSpace(f.FishId)) continue;
                var info = new FishCatalogInfo(
                    f.FishId,
                    f.DisplayName,
                    f.Rarity,
                    f.ItemId,
                    f.CatchWeight,
                    f.LocationTag,
                    f.MinHour,
                    f.MaxHour,
                    f.SweetSpotWidth);
                _cached.Add(info);
                _lookup[info.FishId] = info;
            }
        }
    }
}
