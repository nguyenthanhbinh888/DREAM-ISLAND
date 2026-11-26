using UnityEngine;

namespace DreamIsland.Inventory
{
    /// <summary>
    /// Immutable-at-runtime ScriptableObject definition for an inventory item or tool.
    /// </summary>
    [CreateAssetMenu(fileName = "Item_", menuName = "Dream Island/Data/Item Definition")]
    public sealed class ItemDefinition : ScriptableObject
    {
        [SerializeField] private string m_ItemId = string.Empty;
        [SerializeField] private string m_DisplayName = string.Empty;
        [SerializeField, TextArea(2, 4)] private string m_Description = string.Empty;
        [SerializeField] private Sprite m_Icon;
        [SerializeField] private ItemCategory m_Category = ItemCategory.Resource;
        [SerializeField] private ToolType m_ToolType = ToolType.None;
        [SerializeField] private int m_EnergyCost;
        [SerializeField] private int m_MaxStack = 99;
        [SerializeField] private int m_BuyPrice;
        [SerializeField] private int m_SellPrice;
        [SerializeField] private bool m_IsSellable = true;
        [SerializeField] private GameObject m_WorldPrefab;

        public string ItemId => m_ItemId;
        public string DisplayName => m_DisplayName;
        public string Description => m_Description;
        public Sprite Icon => m_Icon;
        public ItemCategory Category => m_Category;
        public ToolType ToolType => m_ToolType;
        public int EnergyCost => m_EnergyCost;
        public int MaxStack => Mathf.Max(1, m_MaxStack);
        public int BuyPrice => Mathf.Max(0, m_BuyPrice);
        public int SellPrice => Mathf.Max(0, m_SellPrice);
        public bool IsSellable => m_IsSellable;
        public GameObject WorldPrefab => m_WorldPrefab;

        public void Configure(
            string itemId,
            string displayName,
            string description,
            Sprite icon,
            ItemCategory category,
            ToolType toolType,
            int maxStack,
            int buyPrice,
            int sellPrice,
            bool isSellable,
            int energyCost = 0,
            GameObject worldPrefab = null)
        {
            m_ItemId = itemId != null ? itemId.Trim() : string.Empty;
            m_DisplayName = displayName ?? string.Empty;
            m_Description = description ?? string.Empty;
            m_Icon = icon;
            m_Category = category;
            m_ToolType = category == ItemCategory.Tool ? toolType : ToolType.None;
            m_EnergyCost = Mathf.Max(0, energyCost);
            m_MaxStack = Mathf.Max(1, maxStack);
            m_BuyPrice = Mathf.Max(0, buyPrice);
            m_SellPrice = Mathf.Max(0, sellPrice);
            m_IsSellable = isSellable;
            m_WorldPrefab = worldPrefab;
        }

        private void OnValidate()
        {
            if (m_ItemId != null)
            {
                m_ItemId = m_ItemId.Trim();
            }

            m_MaxStack = Mathf.Max(1, m_MaxStack);
            m_BuyPrice = Mathf.Max(0, m_BuyPrice);
            m_SellPrice = Mathf.Max(0, m_SellPrice);
            m_EnergyCost = Mathf.Max(0, m_EnergyCost);

            if (m_Category != ItemCategory.Tool)
            {
                m_ToolType = ToolType.None;
            }
        }
    }
}
