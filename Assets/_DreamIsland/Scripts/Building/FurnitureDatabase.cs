using System;
using System.Collections.Generic;
using DreamIsland.Economy;
using DreamIsland.Inventory;
using UnityEngine;

namespace DreamIsland.Building
{
    public readonly struct FurnitureCatalogInfo
    {
        public string FurnitureId { get; }
        public string DisplayName { get; }
        public Vector2Int FootprintSize { get; }
        public bool CanRotate { get; }
        public int BuyPrice { get; }
        public int SellPrice { get; }

        public FurnitureCatalogInfo(
            string furnitureId,
            string displayName,
            Vector2Int footprintSize,
            bool canRotate,
            int buyPrice,
            int sellPrice)
        {
            FurnitureId = furnitureId ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
            FootprintSize = new Vector2Int(Math.Max(1, footprintSize.x), Math.Max(1, footprintSize.y));
            CanRotate = canRotate;
            BuyPrice = Math.Max(0, buyPrice);
            SellPrice = Math.Max(0, sellPrice);
        }
    }

    public interface IFurnitureCatalog
    {
        IReadOnlyList<FurnitureCatalogInfo> GetAll();
        bool TryGetFurniture(string furnitureId, out FurnitureCatalogInfo info);
    }

    public sealed class InMemoryFurnitureCatalog : IFurnitureCatalog
    {
        private readonly List<FurnitureCatalogInfo> _ordered = new List<FurnitureCatalogInfo>();
        private readonly Dictionary<string, FurnitureCatalogInfo> _lookup = new Dictionary<string, FurnitureCatalogInfo>(StringComparer.Ordinal);

        public void Register(FurnitureCatalogInfo info)
        {
            if (string.IsNullOrWhiteSpace(info.FurnitureId))
            {
                throw new ArgumentException("FurnitureId cannot be empty.", nameof(info));
            }

            if (_lookup.ContainsKey(info.FurnitureId))
            {
                for (int i = 0; i < _ordered.Count; i++)
                {
                    if (string.Equals(_ordered[i].FurnitureId, info.FurnitureId, StringComparison.Ordinal))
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

            _lookup[info.FurnitureId] = info;
        }

        public IReadOnlyList<FurnitureCatalogInfo> GetAll() => _ordered;

        public bool TryGetFurniture(string furnitureId, out FurnitureCatalogInfo info)
        {
            if (string.IsNullOrWhiteSpace(furnitureId))
            {
                info = default;
                return false;
            }

            return _lookup.TryGetValue(furnitureId, out info);
        }
    }

    /// <summary>
    /// Central catalog asset storing all MVP FurnitureDefinitions and validating item & shop links.
    /// </summary>
    [CreateAssetMenu(fileName = "FurnitureDatabase", menuName = "Dream Island/Data/Furniture Database")]
    public sealed class FurnitureDatabase : ScriptableObject, IFurnitureCatalog
    {
        [SerializeField] private List<FurnitureDefinition> m_Furniture = new List<FurnitureDefinition>();

        private List<FurnitureCatalogInfo> _cachedInfos;
        private Dictionary<string, FurnitureCatalogInfo> _lookup;

        public IReadOnlyList<FurnitureDefinition> Furniture => m_Furniture;

        public void SetFurniture(IEnumerable<FurnitureDefinition> items)
        {
            m_Furniture.Clear();
            if (items != null)
            {
                foreach (FurnitureDefinition def in items)
                {
                    if (def != null) m_Furniture.Add(def);
                }
            }

            RebuildLookup();
        }

        public IReadOnlyList<FurnitureCatalogInfo> GetAll()
        {
            EnsureLookup();
            return _cachedInfos;
        }

        public bool TryGetFurniture(string furnitureId, out FurnitureCatalogInfo info)
        {
            if (string.IsNullOrWhiteSpace(furnitureId))
            {
                info = default;
                return false;
            }

            EnsureLookup();
            return _lookup.TryGetValue(furnitureId, out info);
        }

        public bool TryGetDefinition(string furnitureId, out FurnitureDefinition def)
        {
            if (string.IsNullOrWhiteSpace(furnitureId))
            {
                def = null;
                return false;
            }

            for (int i = 0; i < m_Furniture.Count; i++)
            {
                if (m_Furniture[i] != null && string.Equals(m_Furniture[i].FurnitureId, furnitureId, StringComparison.Ordinal))
                {
                    def = m_Furniture[i];
                    return true;
                }
            }

            def = null;
            return false;
        }

        public List<string> Validate(ItemDatabase itemDatabase, ShopCatalogDefinition shopCatalog = null)
        {
            var errors = new List<string>();
            var seenIds = new HashSet<string>(StringComparer.Ordinal);

            if (m_Furniture.Count < 6)
            {
                errors.Add($"Expected at least 6 MVP FurnitureDefinitions, found {m_Furniture.Count}.");
            }

            for (int i = 0; i < m_Furniture.Count; i++)
            {
                FurnitureDefinition f = m_Furniture[i];
                if (f == null)
                {
                    errors.Add($"Null FurnitureDefinition at index {i}.");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(f.FurnitureId))
                {
                    errors.Add($"Furniture '{f.name}' has empty furnitureId.");
                    continue;
                }

                if (!seenIds.Add(f.FurnitureId))
                {
                    errors.Add($"Duplicate furnitureId '{f.FurnitureId}'.");
                }

                if (f.PreviewSprite == null)
                {
                    errors.Add($"Furniture '{f.FurnitureId}' is missing PreviewSprite.");
                }

                if (f.WorldPrefab == null)
                {
                    errors.Add($"Furniture '{f.FurnitureId}' is missing WorldPrefab.");
                }

                if (f.BuyPrice <= 0)
                {
                    errors.Add($"Furniture '{f.FurnitureId}' must have positive BuyPrice.");
                }

                if (itemDatabase != null)
                {
                    if (!itemDatabase.TryGetDefinition(f.FurnitureId, out ItemDefinition itemDef))
                    {
                        errors.Add($"Furniture '{f.FurnitureId}' missing matching ItemDefinition in ItemDatabase.");
                    }
                    else if (itemDef.Category != ItemCategory.Furniture)
                    {
                        errors.Add($"ItemDefinition '{f.FurnitureId}' must have Category = Furniture.");
                    }
                }

                if (shopCatalog != null)
                {
                    bool inShop = false;
                    for (int s = 0; s < shopCatalog.Entries.Count; s++)
                    {
                        if (string.Equals(shopCatalog.Entries[s].itemId, f.FurnitureId, StringComparison.Ordinal))
                        {
                            inShop = true;
                            break;
                        }
                    }

                    if (!inShop)
                    {
                        errors.Add($"Furniture '{f.FurnitureId}' is not listed in ShopCatalogDefinition.");
                    }
                }
            }

            return errors;
        }

        private void EnsureLookup()
        {
            if (_lookup == null || _cachedInfos == null || _cachedInfos.Count != m_Furniture.Count)
            {
                RebuildLookup();
            }
        }

        private void RebuildLookup()
        {
            _cachedInfos = new List<FurnitureCatalogInfo>(m_Furniture.Count);
            _lookup = new Dictionary<string, FurnitureCatalogInfo>(StringComparer.Ordinal);

            for (int i = 0; i < m_Furniture.Count; i++)
            {
                FurnitureDefinition f = m_Furniture[i];
                if (f == null || string.IsNullOrWhiteSpace(f.FurnitureId)) continue;

                var info = new FurnitureCatalogInfo(
                    f.FurnitureId,
                    f.DisplayName,
                    f.FootprintSize,
                    f.CanRotate,
                    f.BuyPrice,
                    f.SellPrice);
                _cachedInfos.Add(info);
                _lookup[info.FurnitureId] = info;
            }
        }
    }
}
