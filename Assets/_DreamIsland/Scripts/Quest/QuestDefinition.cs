using System;
using UnityEngine;

namespace DreamIsland.Quest
{
    public enum QuestObjectiveType
    {
        GatherItem = 0,
        TillPlot = 1,
        PlantSeed = 2,
        WaterPlot = 3,
        HarvestCrop = 4,
        SellItem = 5,
        BuyItem = 6,
        PlaceDecoration = 7,
        UnlockArea = 8,
        CatchFish = 9,
        CraftItem = 10,
        CareAnimal = 11
    }

    [Serializable]
    public struct QuestObjectiveDefinition
    {
        public string description;
        public QuestObjectiveType objectiveType;
        [Tooltip("Empty/null matches any target of the objectiveType (e.g. any crop or any furniture).")]
        public string targetId;
        public int requiredCount;
    }

    /// <summary>
    /// Immutable-at-runtime ScriptableObject describing one tutorial or progression quest.
    /// </summary>
    [CreateAssetMenu(fileName = "Quest_", menuName = "Dream Island/Data/Quest Definition")]
    public sealed class QuestDefinition : ScriptableObject
    {
        [SerializeField] private string m_QuestId = string.Empty;
        [SerializeField] private string m_Title = string.Empty;
        [SerializeField, TextArea(2, 4)] private string m_Description = string.Empty;
        [SerializeField] private string m_PrerequisiteQuestId = string.Empty;
        [SerializeField] private QuestObjectiveDefinition[] m_Objectives = Array.Empty<QuestObjectiveDefinition>();
        [SerializeField] private int m_RewardGold;
        [SerializeField] private string m_RewardItemId = string.Empty;
        [SerializeField] private int m_RewardItemAmount;

        public string QuestId => m_QuestId;
        public string Title => m_Title;
        public string Description => m_Description;
        public string PrerequisiteQuestId => m_PrerequisiteQuestId;
        public QuestObjectiveDefinition[] Objectives => m_Objectives;
        public int RewardGold => Mathf.Max(0, m_RewardGold);
        public string RewardItemId => m_RewardItemId;
        public int RewardItemAmount => Mathf.Max(0, m_RewardItemAmount);

        public void Configure(
            string questId,
            string title,
            string description,
            string prerequisiteQuestId,
            QuestObjectiveDefinition[] objectives,
            int rewardGold,
            string rewardItemId = "",
            int rewardItemAmount = 0)
        {
            m_QuestId = questId != null ? questId.Trim() : string.Empty;
            m_Title = title ?? string.Empty;
            m_Description = description ?? string.Empty;
            m_PrerequisiteQuestId = prerequisiteQuestId != null ? prerequisiteQuestId.Trim() : string.Empty;
            m_Objectives = objectives ?? Array.Empty<QuestObjectiveDefinition>();
            m_RewardGold = Mathf.Max(0, rewardGold);
            m_RewardItemId = rewardItemId != null ? rewardItemId.Trim() : string.Empty;
            m_RewardItemAmount = string.IsNullOrEmpty(m_RewardItemId) ? 0 : Mathf.Max(0, rewardItemAmount);
        }

        private void OnValidate()
        {
            if (m_QuestId != null) m_QuestId = m_QuestId.Trim();
            if (m_PrerequisiteQuestId != null) m_PrerequisiteQuestId = m_PrerequisiteQuestId.Trim();
            if (m_RewardItemId != null) m_RewardItemId = m_RewardItemId.Trim();
            m_RewardGold = Mathf.Max(0, m_RewardGold);
            m_RewardItemAmount = string.IsNullOrEmpty(m_RewardItemId) ? 0 : Mathf.Max(0, m_RewardItemAmount);
        }
    }
}
