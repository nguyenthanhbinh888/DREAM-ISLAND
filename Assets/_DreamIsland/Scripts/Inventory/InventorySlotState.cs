using System;

namespace DreamIsland.Inventory
{
    /// <summary>
    /// Immutable snapshot of a single inventory slot.
    /// </summary>
    public readonly struct InventorySlotState : IEquatable<InventorySlotState>
    {
        public int SlotIndex { get; }
        public string ItemId { get; }
        public int Count { get; }
        public bool IsEmpty => string.IsNullOrEmpty(ItemId) || Count <= 0;

        public InventorySlotState(int slotIndex, string itemId, int count)
        {
            SlotIndex = slotIndex;
            if (string.IsNullOrEmpty(itemId) || count <= 0)
            {
                ItemId = string.Empty;
                Count = 0;
            }
            else
            {
                ItemId = itemId;
                Count = count;
            }
        }

        public static InventorySlotState Empty(int slotIndex) => new InventorySlotState(slotIndex, string.Empty, 0);

        public bool Equals(InventorySlotState other)
        {
            return SlotIndex == other.SlotIndex
                && Count == other.Count
                && string.Equals(ItemId, other.ItemId, StringComparison.Ordinal);
        }

        public override bool Equals(object obj) => obj is InventorySlotState other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = SlotIndex;
                hash = (hash * 397) ^ (ItemId != null ? StringComparer.Ordinal.GetHashCode(ItemId) : 0);
                hash = (hash * 397) ^ Count;
                return hash;
            }
        }
    }

    public enum InventoryFailureReason
    {
        None = 0,
        InvalidItem = 1,
        InvalidAmount = 2,
        InventoryFull = 3,
        InsufficientItems = 4,
        InvalidSlot = 5
    }

    /// <summary>
    /// Structured result returned by atomic inventory operations so callers never lose remainder counts.
    /// </summary>
    public readonly struct InventoryTransactionResult
    {
        public bool Succeeded { get; }
        public int RequestedAmount { get; }
        public int AppliedAmount { get; }
        public int RemainderAmount { get; }
        public InventoryFailureReason FailureReason { get; }

        private InventoryTransactionResult(
            bool succeeded,
            int requestedAmount,
            int appliedAmount,
            int remainderAmount,
            InventoryFailureReason failureReason)
        {
            Succeeded = succeeded;
            RequestedAmount = requestedAmount;
            AppliedAmount = appliedAmount;
            RemainderAmount = remainderAmount;
            FailureReason = failureReason;
        }

        public static InventoryTransactionResult Success(int amount) =>
            new InventoryTransactionResult(true, amount, amount, 0, InventoryFailureReason.None);

        public static InventoryTransactionResult Partial(
            int requested,
            int applied,
            int remainder,
            InventoryFailureReason reason = InventoryFailureReason.InventoryFull) =>
            new InventoryTransactionResult(false, requested, applied, remainder, reason);

        public static InventoryTransactionResult Fail(int requested, InventoryFailureReason reason) =>
            new InventoryTransactionResult(false, requested, 0, requested, reason);
    }
}
