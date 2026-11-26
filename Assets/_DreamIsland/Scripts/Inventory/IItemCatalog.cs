using System;
using System.Collections.Generic;
using UnityEngine;

namespace DreamIsland.Inventory
{
    /// <summary>
    /// Lightweight metadata snapshot decoupled from ScriptableObject instances for domain services and tests.
    /// </summary>
    public readonly struct ItemCatalogInfo
    {
        public string ItemId { get; }
        public string DisplayName { get; }
        public ItemCategory Category { get; }
        public ToolType ToolType { get; }
        public int MaxStack { get; }
        public int BuyPrice { get; }
        public int SellPrice { get; }
        public bool IsSellable { get; }

        public ItemCatalogInfo(
            string itemId,
            string displayName,
            ItemCategory category,
            ToolType toolType,
            int maxStack,
            int buyPrice,
            int sellPrice,
            bool isSellable)
        {
            ItemId = itemId ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
            Category = category;
            ToolType = toolType;
            MaxStack = Mathf.Max(1, maxStack);
            BuyPrice = Mathf.Max(0, buyPrice);
            SellPrice = Mathf.Max(0, sellPrice);
            IsSellable = isSellable;
        }
    }

    /// <summary>
    /// Abstraction allowing pure domain services (InventoryService, SaveService) to validate item IDs and stack limits.
    /// </summary>
    public interface IItemCatalog
    {
        bool ContainsItem(string itemId);
        int GetMaxStack(string itemId);
        bool TryGetItemInfo(string itemId, out ItemCatalogInfo info);
    }

    /// <summary>
    /// Pure C# in-memory catalog implementation for isolated EditMode domain tests.
    /// </summary>
    public sealed class InMemoryItemCatalog : IItemCatalog
    {
        private readonly Dictionary<string, ItemCatalogInfo> _items = new Dictionary<string, ItemCatalogInfo>(StringComparer.Ordinal);

        public void Register(ItemCatalogInfo info)
        {
            if (string.IsNullOrWhiteSpace(info.ItemId))
            {
                throw new ArgumentException("ItemId cannot be null or whitespace.", nameof(info));
            }

            _items[info.ItemId] = info;
        }

        public void Register(string itemId, int maxStack, ItemCategory category = ItemCategory.Resource, ToolType toolType = ToolType.None)
        {
            Register(new ItemCatalogInfo(itemId, itemId, category, toolType, maxStack, 0, 0, true));
        }

        public bool ContainsItem(string itemId)
        {
            return !string.IsNullOrWhiteSpace(itemId) && _items.ContainsKey(itemId);
        }

        public int GetMaxStack(string itemId)
        {
            return TryGetItemInfo(itemId, out ItemCatalogInfo info) ? info.MaxStack : 1;
        }

        public bool TryGetItemInfo(string itemId, out ItemCatalogInfo info)
        {
            if (string.IsNullOrWhiteSpace(itemId))
            {
                info = default;
                return false;
            }

            return _items.TryGetValue(itemId, out info);
        }
    }
}
