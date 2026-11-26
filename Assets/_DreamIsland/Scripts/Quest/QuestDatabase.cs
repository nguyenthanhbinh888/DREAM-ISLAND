using System;
using System.Collections.Generic;
using DreamIsland.Inventory;
using UnityEngine;

namespace DreamIsland.Quest
{
    public readonly struct QuestCatalogInfo
    {
        public string QuestId { get; }
        public string Title { get; }
        public string Description { get; }
        public string PrerequisiteQuestId { get; }
        public QuestObjectiveDefinition[] Objectives { get; }
        public int RewardGold { get; }
        public string RewardItemId { get; }
        public int RewardItemAmount { get; }

        public QuestCatalogInfo(
            string questId,
            string title,
            string description,
            string prerequisiteQuestId,
            QuestObjectiveDefinition[] objectives,
            int rewardGold,
            string rewardItemId = "",
            int rewardItemAmount = 0)
        {
            QuestId = questId ?? string.Empty;
            Title = title ?? string.Empty;
            Description = description ?? string.Empty;
            PrerequisiteQuestId = prerequisiteQuestId ?? string.Empty;
            Objectives = objectives ?? Array.Empty<QuestObjectiveDefinition>();
            RewardGold = Math.Max(0, rewardGold);
            RewardItemId = rewardItemId ?? string.Empty;
            RewardItemAmount = string.IsNullOrEmpty(RewardItemId) ? 0 : Math.Max(0, rewardItemAmount);
        }
    }

    public interface IQuestCatalog
    {
        IReadOnlyList<QuestCatalogInfo> GetQuests();
        bool TryGetQuest(string questId, out QuestCatalogInfo info);
    }

    public sealed class InMemoryQuestCatalog : IQuestCatalog
    {
        private readonly List<QuestCatalogInfo> _ordered = new List<QuestCatalogInfo>();
        private readonly Dictionary<string, QuestCatalogInfo> _lookup = new Dictionary<string, QuestCatalogInfo>(StringComparer.Ordinal);

        public void Register(QuestCatalogInfo info)
        {
            if (string.IsNullOrWhiteSpace(info.QuestId))
            {
                throw new ArgumentException("QuestId cannot be empty.", nameof(info));
            }

            if (_lookup.ContainsKey(info.QuestId))
            {
                for (int i = 0; i < _ordered.Count; i++)
                {
                    if (string.Equals(_ordered[i].QuestId, info.QuestId, StringComparison.Ordinal))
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

            _lookup[info.QuestId] = info;
        }

        public IReadOnlyList<QuestCatalogInfo> GetQuests() => _ordered;

        public bool TryGetQuest(string questId, out QuestCatalogInfo info)
        {
            if (string.IsNullOrWhiteSpace(questId))
            {
                info = default;
                return false;
            }

            return _lookup.TryGetValue(questId, out info);
        }
    }

    /// <summary>
    /// Central catalog asset storing all QuestDefinitions and validating prerequisites & rewards.
    /// </summary>
    [CreateAssetMenu(fileName = "QuestDatabase", menuName = "Dream Island/Data/Quest Database")]
    public sealed class QuestDatabase : ScriptableObject, IQuestCatalog
    {
        [SerializeField] private List<QuestDefinition> m_Quests = new List<QuestDefinition>();

        private List<QuestCatalogInfo> _cachedInfos;
        private Dictionary<string, QuestCatalogInfo> _lookup;

        public IReadOnlyList<QuestDefinition> Quests => m_Quests;

        public void SetQuests(IEnumerable<QuestDefinition> quests)
        {
            m_Quests.Clear();
            if (quests != null)
            {
                foreach (QuestDefinition q in quests)
                {
                    if (q != null)
                    {
                        m_Quests.Add(q);
                    }
                }
            }

            RebuildLookup();
        }

        public IReadOnlyList<QuestCatalogInfo> GetQuests()
        {
            EnsureLookup();
            return _cachedInfos;
        }

        public bool TryGetQuest(string questId, out QuestCatalogInfo info)
        {
            if (string.IsNullOrWhiteSpace(questId))
            {
                info = default;
                return false;
            }

            EnsureLookup();
            return _lookup.TryGetValue(questId, out info);
        }

        public bool TryGetDefinition(string questId, out QuestDefinition def)
        {
            if (string.IsNullOrWhiteSpace(questId))
            {
                def = null;
                return false;
            }

            for (int i = 0; i < m_Quests.Count; i++)
            {
                if (m_Quests[i] != null && string.Equals(m_Quests[i].QuestId, questId, StringComparison.Ordinal))
                {
                    def = m_Quests[i];
                    return true;
                }
            }

            def = null;
            return false;
        }

        public List<string> Validate(ItemDatabase itemDatabase)
        {
            var errors = new List<string>();
            var seenIds = new HashSet<string>(StringComparer.Ordinal);

            for (int i = 0; i < m_Quests.Count; i++)
            {
                QuestDefinition q = m_Quests[i];
                if (q == null)
                {
                    errors.Add($"Null QuestDefinition at index {i}.");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(q.QuestId))
                {
                    errors.Add($"Quest '{q.name}' has empty questId.");
                    continue;
                }

                if (!seenIds.Add(q.QuestId))
                {
                    errors.Add($"Duplicate questId '{q.QuestId}'.");
                }

                if (q.Objectives == null || q.Objectives.Length == 0)
                {
                    errors.Add($"Quest '{q.QuestId}' has no objectives.");
                }
                else
                {
                    for (int objIdx = 0; objIdx < q.Objectives.Length; objIdx++)
                    {
                        if (q.Objectives[objIdx].requiredCount <= 0)
                        {
                            errors.Add($"Quest '{q.QuestId}' objective[{objIdx}] requiredCount must be > 0.");
                        }
                    }
                }

                if (!string.IsNullOrEmpty(q.RewardItemId))
                {
                    if (q.RewardItemAmount <= 0)
                    {
                        errors.Add($"Quest '{q.QuestId}' rewardItemAmount must be > 0.");
                    }

                    if (itemDatabase != null && !itemDatabase.ContainsItem(q.RewardItemId))
                    {
                        errors.Add($"Quest '{q.QuestId}' references unknown rewardItemId '{q.RewardItemId}'.");
                    }
                }
            }

            for (int i = 0; i < m_Quests.Count; i++)
            {
                QuestDefinition q = m_Quests[i];
                if (q != null && !string.IsNullOrEmpty(q.PrerequisiteQuestId) && !seenIds.Contains(q.PrerequisiteQuestId))
                {
                    errors.Add($"Quest '{q.QuestId}' references unknown prerequisiteQuestId '{q.PrerequisiteQuestId}'.");
                }
            }

            return errors;
        }

        private void EnsureLookup()
        {
            if (_lookup == null || _cachedInfos == null || _cachedInfos.Count != m_Quests.Count)
            {
                RebuildLookup();
            }
        }

        private void RebuildLookup()
        {
            _cachedInfos = new List<QuestCatalogInfo>(m_Quests.Count);
            _lookup = new Dictionary<string, QuestCatalogInfo>(StringComparer.Ordinal);

            for (int i = 0; i < m_Quests.Count; i++)
            {
                QuestDefinition q = m_Quests[i];
                if (q == null || string.IsNullOrWhiteSpace(q.QuestId))
                {
                    continue;
                }

                var info = new QuestCatalogInfo(
                    q.QuestId,
                    q.Title,
                    q.Description,
                    q.PrerequisiteQuestId,
                    q.Objectives,
                    q.RewardGold,
                    q.RewardItemId,
                    q.RewardItemAmount);
                _cachedInfos.Add(info);
                _lookup[info.QuestId] = info;
            }
        }
    }
}
