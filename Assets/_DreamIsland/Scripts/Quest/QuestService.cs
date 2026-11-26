using System;
using System.Collections.Generic;
using DreamIsland.Economy;
using DreamIsland.Inventory;

namespace DreamIsland.Quest
{
    /// <summary>
    /// Pure domain Quest orchestrator tracking active objectives, deduplicating event keys,
    /// granting single-claim rewards atomically, and unlocking prerequisite chains.
    /// </summary>
    public sealed class QuestService
    {
        private readonly IQuestCatalog _catalog;
        private readonly EconomyService _economy;
        private readonly InventoryService _inventory;
        private readonly IItemCatalog _itemCatalog;
        private readonly Dictionary<string, QuestRuntimeState> _states = new Dictionary<string, QuestRuntimeState>(StringComparer.Ordinal);
        private readonly HashSet<string> _processedEventIds = new HashSet<string>(StringComparer.Ordinal);

        public event Action QuestProgressChanged;
        public event Action<string, string> QuestReadyToClaim;
        public event Action<string, string> QuestClaimed;

        public QuestService(
            IQuestCatalog catalog,
            EconomyService economy,
            InventoryService inventory,
            IItemCatalog itemCatalog = null)
        {
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _economy = economy ?? throw new ArgumentNullException(nameof(economy));
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            _itemCatalog = itemCatalog;

            InitializeFreshStates();
        }

        public void InitializeFreshStates()
        {
            _states.Clear();
            _processedEventIds.Clear();

            IReadOnlyList<QuestCatalogInfo> quests = _catalog.GetQuests();
            for (int i = 0; i < quests.Count; i++)
            {
                QuestCatalogInfo info = quests[i];
                QuestStatus initialStatus = string.IsNullOrEmpty(info.PrerequisiteQuestId)
                    ? QuestStatus.Active
                    : QuestStatus.Locked;
                _states[info.QuestId] = new QuestRuntimeState(info.QuestId, initialStatus, info.Objectives.Length);
            }
        }

        public List<QuestRuntimeState> GetAllSnapshots()
        {
            IReadOnlyList<QuestCatalogInfo> quests = _catalog.GetQuests();
            var list = new List<QuestRuntimeState>(quests.Count);
            for (int i = 0; i < quests.Count; i++)
            {
                if (_states.TryGetValue(quests[i].QuestId, out QuestRuntimeState state))
                {
                    list.Add(state.Clone());
                }
            }
            return list;
        }

        public QuestRuntimeState GetQuestSnapshot(string questId)
        {
            return !string.IsNullOrWhiteSpace(questId) && _states.TryGetValue(questId, out QuestRuntimeState state)
                ? state.Clone()
                : null;
        }

        public IReadOnlyCollection<string> GetProcessedEventIds() => _processedEventIds;

        public QuestRuntimeState GetPrimaryFocusQuest(out QuestCatalogInfo info)
        {
            IReadOnlyList<QuestCatalogInfo> quests = _catalog.GetQuests();
            for (int i = 0; i < quests.Count; i++)
            {
                if (_states.TryGetValue(quests[i].QuestId, out QuestRuntimeState state) &&
                    state.Status == QuestStatus.ReadyToClaim)
                {
                    info = quests[i];
                    return state.Clone();
                }
            }

            for (int i = 0; i < quests.Count; i++)
            {
                if (_states.TryGetValue(quests[i].QuestId, out QuestRuntimeState state) &&
                    state.Status == QuestStatus.Active)
                {
                    info = quests[i];
                    return state.Clone();
                }
            }

            info = default;
            return null;
        }

        public bool RecordEvent(
            QuestObjectiveType objectiveType,
            string targetId = "",
            int amount = 1,
            string eventId = null)
        {
            if (amount <= 0)
            {
                return false;
            }

            if (!string.IsNullOrWhiteSpace(eventId) && !_processedEventIds.Add(eventId))
            {
                return false;
            }

            bool anyUpdated = false;
            var newlyReady = new List<QuestCatalogInfo>(2);

            IReadOnlyList<QuestCatalogInfo> quests = _catalog.GetQuests();
            for (int qIdx = 0; qIdx < quests.Count; qIdx++)
            {
                QuestCatalogInfo info = quests[qIdx];
                if (!_states.TryGetValue(info.QuestId, out QuestRuntimeState state) || state.Status != QuestStatus.Active)
                {
                    continue;
                }

                bool questChanged = false;
                bool allDone = true;

                for (int oIdx = 0; oIdx < info.Objectives.Length; oIdx++)
                {
                    QuestObjectiveDefinition obj = info.Objectives[oIdx];
                    int current = state.ProgressCounts[oIdx];
                    if (current < obj.requiredCount && MatchesObjective(obj, objectiveType, targetId))
                    {
                        int next = Math.Min(obj.requiredCount, current + amount);
                        if (next != current)
                        {
                            state.ProgressCounts[oIdx] = next;
                            questChanged = true;
                        }
                    }

                    if (state.ProgressCounts[oIdx] < obj.requiredCount)
                    {
                        allDone = false;
                    }
                }

                if (questChanged)
                {
                    anyUpdated = true;
                }

                if (allDone)
                {
                    state.Status = QuestStatus.ReadyToClaim;
                    newlyReady.Add(info);
                    anyUpdated = true;
                }
            }

            if (anyUpdated)
            {
                QuestProgressChanged?.Invoke();
                for (int i = 0; i < newlyReady.Count; i++)
                {
                    QuestReadyToClaim?.Invoke(newlyReady[i].QuestId, $"Hoàn thành mục tiêu: {newlyReady[i].Title}! Nhấn [J] để nhận thưởng.");
                }
            }

            return anyUpdated;
        }

        public QuestClaimResult ClaimReward(string questId)
        {
            if (string.IsNullOrWhiteSpace(questId) || !_catalog.TryGetQuest(questId, out QuestCatalogInfo info) ||
                !_states.TryGetValue(questId, out QuestRuntimeState state))
            {
                return QuestClaimResult.Fail(QuestClaimFailure.UnknownQuest, questId, "Không tìm thấy nhiệm vụ.");
            }

            if (state.Status == QuestStatus.Claimed)
            {
                return QuestClaimResult.Fail(QuestClaimFailure.AlreadyClaimed, questId, "Phần thưởng nhiệm vụ này đã được nhận rồi.");
            }

            if (state.Status != QuestStatus.ReadyToClaim)
            {
                return QuestClaimResult.Fail(QuestClaimFailure.NotReady, questId, "Chưa hoàn thành tất cả mục tiêu nhiệm vụ!");
            }

            bool hasItemReward = !string.IsNullOrEmpty(info.RewardItemId) && info.RewardItemAmount > 0;
            if (hasItemReward && !_inventory.CanAddExact(info.RewardItemId, info.RewardItemAmount))
            {
                return QuestClaimResult.Fail(
                    QuestClaimFailure.InventoryFull,
                    questId,
                    "Túi đồ đã đầy! Hãy chừa chỗ trước khi nhận thưởng.");
            }

            // Lock Claimed state BEFORE granting rewards to guarantee single-claim semantics
            state.Status = QuestStatus.Claimed;

            if (info.RewardGold > 0)
            {
                _economy.TryAddGold(info.RewardGold);
            }

            if (hasItemReward)
            {
                InventoryTransactionResult grant = _inventory.TryAddExact(info.RewardItemId, info.RewardItemAmount);
                if (!grant.Succeeded)
                {
                    // Defensive rollback
                    state.Status = QuestStatus.ReadyToClaim;
                    if (info.RewardGold > 0)
                    {
                        _economy.TrySpendGold(info.RewardGold);
                    }
                    return QuestClaimResult.Fail(QuestClaimFailure.InventoryFull, questId, "Túi đồ đã đầy!");
                }
            }

            UnlockDependentQuests(questId);

            string rewardSummary = BuildRewardSummary(info);
            string toast = $"Nhận thưởng {info.Title}: {rewardSummary}";
            QuestProgressChanged?.Invoke();
            QuestClaimed?.Invoke(questId, toast);

            return QuestClaimResult.Success(questId, toast);
        }

        public void LoadStates(IEnumerable<QuestRuntimeState> savedStates, IEnumerable<string> savedProcessedEventIds = null)
        {
            InitializeFreshStates();

            if (savedProcessedEventIds != null)
            {
                foreach (string eventId in savedProcessedEventIds)
                {
                    if (!string.IsNullOrWhiteSpace(eventId))
                    {
                        _processedEventIds.Add(eventId);
                    }
                }
            }

            if (savedStates != null)
            {
                foreach (QuestRuntimeState saved in savedStates)
                {
                    if (saved == null || !_catalog.TryGetQuest(saved.QuestId, out QuestCatalogInfo info) ||
                        !_states.TryGetValue(saved.QuestId, out QuestRuntimeState target))
                    {
                        continue;
                    }

                    target.Status = saved.Status;
                    int copyLen = Math.Min(target.ProgressCounts.Length, saved.ProgressCounts.Length);
                    for (int i = 0; i < copyLen; i++)
                    {
                        int maxReq = info.Objectives[i].requiredCount;
                        target.ProgressCounts[i] = Math.Max(0, Math.Min(maxReq, saved.ProgressCounts[i]));
                    }
                }
            }

            // Ensure any prerequisite already Claimed unlocks downstream Locked quests
            IReadOnlyList<QuestCatalogInfo> quests = _catalog.GetQuests();
            for (int i = 0; i < quests.Count; i++)
            {
                QuestCatalogInfo info = quests[i];
                if (_states.TryGetValue(info.QuestId, out QuestRuntimeState state) && state.Status == QuestStatus.Claimed)
                {
                    UnlockDependentQuests(info.QuestId);
                }
            }

            QuestProgressChanged?.Invoke();
        }

        private void UnlockDependentQuests(string completedQuestId)
        {
            IReadOnlyList<QuestCatalogInfo> quests = _catalog.GetQuests();
            for (int i = 0; i < quests.Count; i++)
            {
                QuestCatalogInfo candidate = quests[i];
                if (!string.Equals(candidate.PrerequisiteQuestId, completedQuestId, StringComparison.Ordinal))
                {
                    continue;
                }

                if (_states.TryGetValue(candidate.QuestId, out QuestRuntimeState state) && state.Status == QuestStatus.Locked)
                {
                    state.Status = QuestStatus.Active;
                }
            }
        }

        private static bool MatchesObjective(
            QuestObjectiveDefinition objective,
            QuestObjectiveType eventType,
            string targetId)
        {
            if (objective.objectiveType != eventType)
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(objective.targetId))
            {
                return true;
            }

            return string.Equals(objective.targetId, targetId ?? string.Empty, StringComparison.Ordinal);
        }

        private string BuildRewardSummary(QuestCatalogInfo info)
        {
            var parts = new List<string>(2);
            if (info.RewardGold > 0)
            {
                parts.Add($"+{info.RewardGold} G");
            }

            if (!string.IsNullOrEmpty(info.RewardItemId) && info.RewardItemAmount > 0)
            {
                string itemName = _itemCatalog != null && _itemCatalog.TryGetItemInfo(info.RewardItemId, out ItemCatalogInfo itemInfo)
                    ? itemInfo.DisplayName
                    : info.RewardItemId;
                parts.Add($"+{info.RewardItemAmount} {itemName}");
            }

            return parts.Count > 0 ? string.Join(", ", parts) : "Hoàn tất";
        }
    }
}
