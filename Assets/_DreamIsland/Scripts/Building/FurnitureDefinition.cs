using UnityEngine;

namespace DreamIsland.Building
{
    /// <summary>
    /// Immutable-at-runtime ScriptableObject describing a placeable furniture or decoration item.
    /// </summary>
    [CreateAssetMenu(fileName = "Furn_", menuName = "Dream Island/Data/Furniture Definition")]
    public sealed class FurnitureDefinition : ScriptableObject
    {
        [SerializeField] private string m_FurnitureId = string.Empty;
        [SerializeField] private string m_DisplayName = string.Empty;
        [SerializeField, TextArea(2, 4)] private string m_Description = string.Empty;
        [SerializeField] private Vector2Int m_FootprintSize = Vector2Int.one;
        [SerializeField] private bool m_CanRotate = true;
        [SerializeField] private int m_BuyPrice = 20;
        [SerializeField] private int m_SellPrice = 10;
        [SerializeField] private Sprite m_PreviewSprite;
        [SerializeField] private GameObject m_WorldPrefab;

        public string FurnitureId => m_FurnitureId;
        public string DisplayName => m_DisplayName;
        public string Description => m_Description;
        public Vector2Int FootprintSize => new Vector2Int(Mathf.Max(1, m_FootprintSize.x), Mathf.Max(1, m_FootprintSize.y));
        public bool CanRotate => m_CanRotate;
        public int BuyPrice => Mathf.Max(0, m_BuyPrice);
        public int SellPrice => Mathf.Max(0, m_SellPrice);
        public Sprite PreviewSprite => m_PreviewSprite;
        public GameObject WorldPrefab => m_WorldPrefab;

        public void Configure(
            string furnitureId,
            string displayName,
            string description,
            Vector2Int footprintSize,
            bool canRotate,
            int buyPrice,
            int sellPrice,
            Sprite previewSprite,
            GameObject worldPrefab)
        {
            m_FurnitureId = furnitureId != null ? furnitureId.Trim() : string.Empty;
            m_DisplayName = displayName ?? string.Empty;
            m_Description = description ?? string.Empty;
            m_FootprintSize = new Vector2Int(Mathf.Max(1, footprintSize.x), Mathf.Max(1, footprintSize.y));
            m_CanRotate = canRotate;
            m_BuyPrice = Mathf.Max(0, buyPrice);
            m_SellPrice = Mathf.Max(0, sellPrice);
            m_PreviewSprite = previewSprite;
            m_WorldPrefab = worldPrefab;
        }

        private void OnValidate()
        {
            if (m_FurnitureId != null) m_FurnitureId = m_FurnitureId.Trim();
            m_FootprintSize = new Vector2Int(Mathf.Max(1, m_FootprintSize.x), Mathf.Max(1, m_FootprintSize.y));
            m_BuyPrice = Mathf.Max(0, m_BuyPrice);
            m_SellPrice = Mathf.Max(0, m_SellPrice);
        }
    }
}
