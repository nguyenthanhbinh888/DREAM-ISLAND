using System;
using System.Collections.Generic;
using DreamIsland.Inventory;
using UnityEngine;

namespace DreamIsland.Farming
{
    public readonly struct CropCatalogInfo
    {
        public string CropId { get; }
        public string DisplayName { get; }
        public string SeedItemId { get; }
        public string HarvestItemId { get; }
        public int HarvestAmount { get; }
        public int GrowthDays { get; }
        public bool RequiresDailyWater { get; }

        public CropCatalogInfo(
            string cropId,
            string displayName,
            string seedItemId,
            string harvestItemId,
            int harvestAmount,
            int growthDays,
            bool requiresDailyWater)
        {
            CropId = cropId ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
            SeedItemId = seedItemId ?? string.Empty;
            HarvestItemId = harvestItemId ?? string.Empty;
            HarvestAmount = Mathf.Max(1, harvestAmount);
            GrowthDays = Mathf.Max(1, growthDays);
            RequiresDailyWater = requiresDailyWater;
        }
    }

    public interface ICropCatalog
    {
        bool TryGetCrop(string cropId, out CropCatalogInfo info);
        bool TryGetCropBySeed(string seedItemId, out CropCatalogInfo info);
    }

    public sealed class InMemoryCropCatalog : ICropCatalog
    {
        private readonly Dictionary<string, CropCatalogInfo> _byId = new Dictionary<string, CropCatalogInfo>(StringComparer.Ordinal);
        private readonly Dictionary<string, CropCatalogInfo> _bySeed = new Dictionary<string, CropCatalogInfo>(StringComparer.Ordinal);

        public void Register(CropCatalogInfo info)
        {
            _byId[info.CropId] = info;
            _bySeed[info.SeedItemId] = info;
        }

        public bool TryGetCrop(string cropId, out CropCatalogInfo info)
        {
            if (string.IsNullOrEmpty(cropId))
            {
                info = default;
                return false;
            }

            return _byId.TryGetValue(cropId, out info);
        }

        public bool TryGetCropBySeed(string seedItemId, out CropCatalogInfo info)
        {
            if (string.IsNullOrEmpty(seedItemId))
            {
                info = default;
                return false;
            }

            return _bySeed.TryGetValue(seedItemId, out info);
        }
    }

    /// <summary>
    /// ScriptableObject crop catalog backing FarmingService and Editor validation.
    /// </summary>
    [CreateAssetMenu(fileName = "CropDatabase", menuName = "Dream Island/Data/Crop Database")]
    public sealed class CropDatabase : ScriptableObject, ICropCatalog
    {
        [SerializeField] private List<CropDefinition> m_Crops = new List<CropDefinition>();

        private Dictionary<string, CropDefinition> _byCropId;
        private Dictionary<string, CropDefinition> _bySeedItemId;

        public IReadOnlyList<CropDefinition> Crops => m_Crops;

        public void SetCrops(IEnumerable<CropDefinition> crops)
        {
            m_Crops.Clear();
            if (crops != null)
            {
                foreach (CropDefinition c in crops)
                {
                    if (c != null)
                    {
                        m_Crops.Add(c);
                    }
                }
            }

            RebuildLookup();
        }

        public bool TryGetDefinition(string cropId, out CropDefinition def)
        {
            if (string.IsNullOrWhiteSpace(cropId))
            {
                def = null;
                return false;
            }

            EnsureLookup();
            return _byCropId.TryGetValue(cropId, out def);
        }

        public bool TryGetDefinitionBySeed(string seedItemId, out CropDefinition def)
        {
            if (string.IsNullOrWhiteSpace(seedItemId))
            {
                def = null;
                return false;
            }

            EnsureLookup();
            return _bySeedItemId.TryGetValue(seedItemId, out def);
        }

        public bool TryGetCrop(string cropId, out CropCatalogInfo info)
        {
            if (!TryGetDefinition(cropId, out CropDefinition def))
            {
                info = default;
                return false;
            }

            info = ToInfo(def);
            return true;
        }

        public bool TryGetCropBySeed(string seedItemId, out CropCatalogInfo info)
        {
            if (!TryGetDefinitionBySeed(seedItemId, out CropDefinition def))
            {
                info = default;
                return false;
            }

            info = ToInfo(def);
            return true;
        }

        public List<string> Validate(ItemDatabase itemDatabase)
        {
            var errors = new List<string>();
            var seenCropIds = new HashSet<string>(StringComparer.Ordinal);
            var seenSeeds = new HashSet<string>(StringComparer.Ordinal);

            for (int i = 0; i < m_Crops.Count; i++)
            {
                CropDefinition def = m_Crops[i];
                if (def == null)
                {
                    errors.Add($"CropDatabase has null entry at index {i}.");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(def.CropId) || !seenCropIds.Add(def.CropId))
                {
                    errors.Add($"CropDefinition '{def.name}' has missing or duplicate CropId '{def.CropId}'.");
                }

                if (string.IsNullOrWhiteSpace(def.SeedItemId) || !seenSeeds.Add(def.SeedItemId))
                {
                    errors.Add($"CropDefinition '{def.CropId}' has missing or duplicate SeedItemId '{def.SeedItemId}'.");
                }

                if (itemDatabase != null)
                {
                    if (!itemDatabase.ContainsItem(def.SeedItemId))
                    {
                        errors.Add($"CropDefinition '{def.CropId}' SeedItemId '{def.SeedItemId}' missing in ItemDatabase.");
                    }
                    if (!itemDatabase.ContainsItem(def.HarvestItemId))
                    {
                        errors.Add($"CropDefinition '{def.CropId}' HarvestItemId '{def.HarvestItemId}' missing in ItemDatabase.");
                    }
                }

                if (def.StageSprites == null || def.StageSprites.Length < 2)
                {
                    errors.Add($"CropDefinition '{def.CropId}' must define at least 2 growth stage sprites.");
                }
            }

            return errors;
        }

        private void OnEnable()
        {
            RebuildLookup();
        }

        private void EnsureLookup()
        {
            if (_byCropId == null || _bySeedItemId == null)
            {
                RebuildLookup();
            }
        }

        private void RebuildLookup()
        {
            _byCropId = new Dictionary<string, CropDefinition>(StringComparer.Ordinal);
            _bySeedItemId = new Dictionary<string, CropDefinition>(StringComparer.Ordinal);

            if (m_Crops == null)
            {
                return;
            }

            for (int i = 0; i < m_Crops.Count; i++)
            {
                CropDefinition def = m_Crops[i];
                if (def == null)
                {
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(def.CropId))
                {
                    _byCropId[def.CropId] = def;
                }

                if (!string.IsNullOrWhiteSpace(def.SeedItemId))
                {
                    _bySeedItemId[def.SeedItemId] = def;
                }
            }
        }

        private static CropCatalogInfo ToInfo(CropDefinition def)
        {
            return new CropCatalogInfo(
                def.CropId,
                def.DisplayName,
                def.SeedItemId,
                def.HarvestItemId,
                def.HarvestAmount,
                def.GrowthDays,
                def.RequiresDailyWater);
        }
    }
}
