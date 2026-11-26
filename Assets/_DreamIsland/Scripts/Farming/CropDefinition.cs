using System;
using UnityEngine;

namespace DreamIsland.Farming
{
    /// <summary>
    /// Immutable-at-runtime crop definition mapping seed item, growth days, stage sprites, and harvest yield.
    /// </summary>
    [CreateAssetMenu(fileName = "Crop_", menuName = "Dream Island/Data/Crop Definition")]
    public sealed class CropDefinition : ScriptableObject
    {
        [SerializeField] private string m_CropId = string.Empty;
        [SerializeField] private string m_DisplayName = string.Empty;
        [SerializeField] private string m_SeedItemId = string.Empty;
        [SerializeField] private string m_HarvestItemId = string.Empty;
        [SerializeField] private int m_HarvestAmount = 1;
        [SerializeField] private int m_GrowthDays = 2;
        [SerializeField] private bool m_RequiresDailyWater = true;
        [SerializeField] private Sprite[] m_StageSprites = Array.Empty<Sprite>();

        public string CropId => m_CropId;
        public string DisplayName => m_DisplayName;
        public string SeedItemId => m_SeedItemId;
        public string HarvestItemId => m_HarvestItemId;
        public int HarvestAmount => Mathf.Max(1, m_HarvestAmount);
        public int GrowthDays => Mathf.Max(1, m_GrowthDays);
        public bool RequiresDailyWater => m_RequiresDailyWater;
        public Sprite[] StageSprites => m_StageSprites;

        public void Configure(
            string cropId,
            string displayName,
            string seedItemId,
            string harvestItemId,
            int harvestAmount,
            int growthDays,
            bool requiresDailyWater,
            Sprite[] stageSprites)
        {
            m_CropId = cropId != null ? cropId.Trim() : string.Empty;
            m_DisplayName = displayName ?? string.Empty;
            m_SeedItemId = seedItemId != null ? seedItemId.Trim() : string.Empty;
            m_HarvestItemId = harvestItemId != null ? harvestItemId.Trim() : string.Empty;
            m_HarvestAmount = Mathf.Max(1, harvestAmount);
            m_GrowthDays = Mathf.Max(1, growthDays);
            m_RequiresDailyWater = requiresDailyWater;
            m_StageSprites = stageSprites ?? Array.Empty<Sprite>();
        }

        public Sprite ResolveStageSprite(PlotStage stage, int daysGrown)
        {
            if (m_StageSprites == null || m_StageSprites.Length == 0)
            {
                return null;
            }

            if (stage == PlotStage.Mature || daysGrown >= GrowthDays)
            {
                return m_StageSprites[m_StageSprites.Length - 1];
            }

            if (stage == PlotStage.Planted || daysGrown <= 0 || m_StageSprites.Length <= 2)
            {
                return m_StageSprites[0];
            }

            // Map intermediate growing days cleanly across [1 .. Length - 2]
            float progress = Mathf.Clamp01((float)daysGrown / GrowthDays);
            int maxIntermediate = m_StageSprites.Length - 2;
            int idx = Mathf.Clamp(Mathf.CeilToInt(progress * maxIntermediate), 1, maxIntermediate);
            return m_StageSprites[idx];
        }

        private void OnValidate()
        {
            m_CropId = m_CropId?.Trim() ?? string.Empty;
            m_SeedItemId = m_SeedItemId?.Trim() ?? string.Empty;
            m_HarvestItemId = m_HarvestItemId?.Trim() ?? string.Empty;
            m_HarvestAmount = Mathf.Max(1, m_HarvestAmount);
            m_GrowthDays = Mathf.Max(1, m_GrowthDays);
        }
    }
}
