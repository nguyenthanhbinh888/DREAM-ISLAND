using UnityEngine;

namespace DreamIsland.Fishing
{
    public enum FishRarity
    {
        Common = 0,
        Uncommon = 1,
        Rare = 2,
        Epic = 3
    }

    /// <summary>
    /// Immutable-at-runtime ScriptableObject definition describing one catchable fish species.
    /// </summary>
    [CreateAssetMenu(fileName = "Fish_", menuName = "Dream Island/Data/Fish Definition")]
    public sealed class FishDefinition : ScriptableObject
    {
        [SerializeField] private string m_FishId = string.Empty;
        [SerializeField] private string m_DisplayName = string.Empty;
        [SerializeField] private FishRarity m_Rarity = FishRarity.Common;
        [SerializeField] private string m_ItemId = string.Empty;
        [SerializeField] private float m_CatchWeight = 25f;
        [SerializeField] private string m_LocationTag = "any";
        [SerializeField] private float m_MinHour = 6f;
        [SerializeField] private float m_MaxHour = 24f;
        [SerializeField] private float m_SweetSpotWidth = 0.28f;
        [SerializeField] private Sprite m_Icon;

        public string FishId => m_FishId;
        public string DisplayName => m_DisplayName;
        public FishRarity Rarity => m_Rarity;
        public string ItemId => m_ItemId;
        public float CatchWeight => Mathf.Max(0.1f, m_CatchWeight);
        public string LocationTag => string.IsNullOrWhiteSpace(m_LocationTag) ? "any" : m_LocationTag;
        public float MinHour => Mathf.Clamp(m_MinHour, 0f, 24f);
        public float MaxHour => Mathf.Clamp(m_MaxHour, MinHour, 24f);
        public float SweetSpotWidth => Mathf.Clamp(m_SweetSpotWidth, 0.14f, 0.45f);
        public Sprite Icon => m_Icon;

        public void Configure(
            string fishId,
            string displayName,
            FishRarity rarity,
            string itemId,
            float catchWeight,
            string locationTag,
            float minHour,
            float maxHour,
            float sweetSpotWidth,
            Sprite icon)
        {
            m_FishId = fishId != null ? fishId.Trim() : string.Empty;
            m_DisplayName = displayName ?? string.Empty;
            m_Rarity = rarity;
            m_ItemId = itemId != null ? itemId.Trim() : string.Empty;
            m_CatchWeight = Mathf.Max(0.1f, catchWeight);
            m_LocationTag = string.IsNullOrWhiteSpace(locationTag) ? "any" : locationTag.Trim();
            m_MinHour = Mathf.Clamp(minHour, 0f, 24f);
            m_MaxHour = Mathf.Clamp(maxHour, m_MinHour, 24f);
            m_SweetSpotWidth = Mathf.Clamp(sweetSpotWidth, 0.14f, 0.45f);
            m_Icon = icon;
        }
    }
}
