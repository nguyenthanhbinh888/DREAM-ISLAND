using System;
using System.Collections.Generic;
using UnityEngine;

namespace DreamIsland.Inventory
{
    /// <summary>
    /// Central catalog asset storing all valid ItemDefinitions and guaranteeing stable ID lookup.
    /// </summary>
    [CreateAssetMenu(fileName = "ItemDatabase", menuName = "Dream Island/Data/Item Database")]
    public sealed class ItemDatabase : ScriptableObject, IItemCatalog
    {
        [SerializeField] private List<ItemDefinition> m_Items = new List<ItemDefinition>();

        private Dictionary<string, ItemDefinition> _lookup;

        public IReadOnlyList<ItemDefinition> Items => m_Items;

        public void SetItems(IEnumerable<ItemDefinition> items)
        {
            m_Items.Clear();
            if (items != null)
            {
                foreach (ItemDefinition def in items)
                {
                    if (def != null)
                    {
                        m_Items.Add(def);
                    }
                }
            }

            RebuildLookup();
        }

        public bool ContainsItem(string itemId)
        {
            return TryGetDefinition(itemId, out _);
        }

        public int GetMaxStack(string itemId)
        {
            return TryGetDefinition(itemId, out ItemDefinition def) ? def.MaxStack : 1;
        }

        public bool TryGetItemInfo(string itemId, out ItemCatalogInfo info)
        {
            if (!TryGetDefinition(itemId, out ItemDefinition def))
            {
                info = default;
                return false;
            }

            info = new ItemCatalogInfo(
                def.ItemId,
                def.DisplayName,
                def.Category,
                def.ToolType,
                def.MaxStack,
                def.BuyPrice,
                def.SellPrice,
                def.IsSellable);
            return true;
        }

        public bool TryGetDefinition(string itemId, out ItemDefinition definition)
        {
            if (string.IsNullOrWhiteSpace(itemId))
            {
                definition = null;
                return false;
            }

            EnsureLookup();
            return _lookup.TryGetValue(itemId, out definition);
        }

        public ItemDefinition FindToolDefinition(ToolType toolType)
        {
            if (toolType == ToolType.None)
            {
                return null;
            }

            EnsureLookup();
            for (int i = 0; i < m_Items.Count; i++)
            {
                ItemDefinition def = m_Items[i];
                if (def != null && def.Category == ItemCategory.Tool && def.ToolType == toolType)
                {
                    return def;
                }
            }

            return null;
        }

        public List<string> Validate()
        {
            var errors = new List<string>();
            var seenIds = new HashSet<string>(StringComparer.Ordinal);

            for (int i = 0; i < m_Items.Count; i++)
            {
                ItemDefinition def = m_Items[i];
                if (def == null)
                {
                    errors.Add($"ItemDatabase contains null ItemDefinition at index {i}.");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(def.ItemId))
                {
                    errors.Add($"ItemDefinition '{def.name}' has empty ItemId.");
                    continue;
                }

                if (!seenIds.Add(def.ItemId))
                {
                    errors.Add($"Duplicate ItemId '{def.ItemId}' found on '{def.name}'.");
                }

                if (def.Category == ItemCategory.Tool && def.ToolType == ToolType.None)
                {
                    errors.Add($"Tool ItemDefinition '{def.ItemId}' has ToolType.None.");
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
            if (_lookup == null)
            {
                RebuildLookup();
            }
        }

        private void RebuildLookup()
        {
            _lookup = new Dictionary<string, ItemDefinition>(StringComparer.Ordinal);
            if (m_Items == null)
            {
                return;
            }

            for (int i = 0; i < m_Items.Count; i++)
            {
                ItemDefinition def = m_Items[i];
                if (def == null || string.IsNullOrWhiteSpace(def.ItemId))
                {
                    continue;
                }

                _lookup[def.ItemId] = def;
            }
        }
    }
}
