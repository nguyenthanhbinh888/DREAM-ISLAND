using System;

namespace DreamIsland.Quest
{
    public enum QuestStatus
    {
        Locked = 0,
        Active = 1,
        ReadyToClaim = 2,
        Claimed = 3
    }

    public enum QuestClaimFailure
    {
        None = 0,
        UnknownQuest = 1,
        NotReady = 2,
        AlreadyClaimed = 3,
        InventoryFull = 4
    }

    public readonly struct QuestClaimResult
    {
        public bool Succeeded { get; }
        public QuestClaimFailure FailureReason { get; }
        public string QuestId { get; }
        public string Message { get; }

        private QuestClaimResult(bool succeeded, QuestClaimFailure reason, string questId, string message)
        {
            Succeeded = succeeded;
            FailureReason = reason;
            QuestId = questId ?? string.Empty;
            Message = message ?? string.Empty;
        }

        public static QuestClaimResult Success(string questId, string message) =>
            new QuestClaimResult(true, QuestClaimFailure.None, questId, message);

        public static QuestClaimResult Fail(QuestClaimFailure reason, string questId, string message) =>
            new QuestClaimResult(false, reason, questId, message);
    }

    /// <summary>
    /// Mutable runtime progress snapshot for a single quest decoupled from Unity assets.
    /// </summary>
    public sealed class QuestRuntimeState
    {
        public string QuestId { get; }
        public QuestStatus Status { get; set; }
        public int[] ProgressCounts { get; }

        public QuestRuntimeState(string questId, QuestStatus status, int objectiveCount)
        {
            QuestId = questId ?? string.Empty;
            Status = status;
            ProgressCounts = new int[Math.Max(0, objectiveCount)];
        }

        public QuestRuntimeState Clone()
        {
            var copy = new QuestRuntimeState(QuestId, Status, ProgressCounts.Length);
            Array.Copy(ProgressCounts, copy.ProgressCounts, ProgressCounts.Length);
            return copy;
        }
    }
}
