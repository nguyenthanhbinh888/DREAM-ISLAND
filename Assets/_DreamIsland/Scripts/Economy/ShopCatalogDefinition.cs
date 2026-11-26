using System;
using System.Collections.Generic;
using DreamIsland.Inventory;
using UnityEngine;

namespace DreamIsland.Economy
{
    /// <summary>
    /// Serializable shop listing configuration inside ShopCatalogDefinition.
    /// </summary>
    [Serializable]
    public struct ShopCatalogEntry
    {
        public string itemId;
        public int buyPriceOverride;
        [Tooltip("Negative means unlimited stock; >= 0 limits stock per session/refresh.")]
        public int maxStock;
    }

    /// <summary>
    /// Lightweight resolved listing metadata for domain ShopService & EditMode tests.
    /// </summary>
    public readonly struct ShopListingInfo
    {
        public string ItemId { get; }
        public int BuyPrice { get; }
        public int MaxStock { get; }
        public bool HasUnlimitedStock => MaxStock < 0;

        public ShopListingInfo(string itemId, int buyPrice, int maxStock = -1)
        {
            ItemId = itemId ?? string.Empty;
            BuyPrice = Math.Max(0, buyPrice);
            MaxStock = maxStock < 0 ? -1 : maxStock;
        }
    }

    public interface IShopCatalog
    {
        IReadOnlyList<ShopListingInfo> GetListings();
        bool TryGetListing(string itemId, out ShopListingInfo listing);
    }

    public sealed class InMemoryShopCatalog : IShopCatalog
    {
        private readonly List<ShopListingInfo> _ordered = new List<ShopListingInfo>();
        private readonly Dictionary<string, ShopListingInfo> _lookup = new Dictionary<string, ShopListingInfo>(StringComparer.Ordinal);

        public void Register(string itemId, int buyPrice, int maxStock = -1)
        {
            var info = new ShopListingInfo(itemId, buyPrice, maxStock);
            if (_lookup.ContainsKey(info.ItemId))
            {
                for (int i = 0; i < _ordered.Count; i++)
                {
                    if (string.Equals(_ordered[i].ItemId, info.ItemId, StringComparison.Ordinal))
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

            _lookup[info.ItemId] = info;
        }

        public IReadOnlyList<ShopListingInfo> GetListings() => _ordered;

        public bool TryGetListing(string itemId, out ShopListingInfo listing)
        {
            if (string.IsNullOrWhiteSpace(itemId))
            {
                listing = default;
                return false;
            }

            return _lookup.TryGetValue(itemId, out listing);
        }
    }

    /// <summary>
    /// ScriptableObject catalog listing buyable items for the Island Shop.
    /// </summary>
    [CreateAssetMenu(fileName = "ShopCatalog", menuName = "Dream Island/Data/Shop Catalog")]
    public sealed class ShopCatalogDefinition : ScriptableObject
    {
        [SerializeField] private List<ShopCatalogEntry> m_Entries = new List<ShopCatalogEntry>();

        public IReadOnlyList<ShopCatalogEntry> Entries => m_Entries;

        public void Configure(IEnumerable<ShopCatalogEntry> entries)
        {
            m_Entries.Clear();
            if (entries != null)
            {
                m_Entries.AddRange(entries);
            }
        }

        public IShopCatalog BuildRuntimeCatalog(IItemCatalog itemCatalog)
        {
            var catalog = new InMemoryShopCatalog();
            if (itemCatalog == null)
            {
                return catalog;
            }

            for (int i = 0; i < m_Entries.Count; i++)
            {
                ShopCatalogEntry entry = m_Entries[i];
                if (string.IsNullOrWhiteSpace(entry.itemId))
                {
                    continue;
                }

                if (!itemCatalog.TryGetItemInfo(entry.itemId, out ItemCatalogInfo itemInfo))
                {
                    continue;
                }

                int resolvedPrice = entry.buyPriceOverride > 0 ? entry.buyPriceOverride : itemInfo.BuyPrice;
                catalog.Register(entry.itemId, resolvedPrice, entry.maxStock);
            }

            return catalog;
        }

        public List<string> Validate(ItemDatabase itemDatabase)
        {
            var errors = new List<string>();
            var seenIds = new HashSet<string>(StringComparer.Ordinal);

            if (m_Entries.Count == 0)
            {
                errors.Add("ShopCatalogDefinition has no entries.");
            }

            for (int i = 0; i < m_Entries.Count; i++)
            {
                ShopCatalogEntry entry = m_Entries[i];
                if (string.IsNullOrWhiteSpace(entry.itemId))
                {
                    errors.Add($"ShopCatalog entry at index {i} has empty itemId.");
                    continue;
                }

                if (!seenIds.Add(entry.itemId))
                {
                    errors.Add($"Duplicate shop itemId '{entry.itemId}'.");
                }

                if (itemDatabase == null || !itemDatabase.TryGetDefinition(entry.itemId, out ItemDefinition itemDef))
                {
                    errors.Add($"ShopCatalog item '{entry.itemId}' does not exist in ItemDatabase.");
                    continue;
                }

                int resolvedPrice = entry.buyPriceOverride > 0 ? entry.buyPriceOverride : itemDef.BuyPrice;
                if (resolvedPrice <= 0)
                {
                    errors.Add($"ShopCatalog item '{entry.itemId}' must have a positive buy price.");
                }
            }

            return errors;
        }
    }
}
