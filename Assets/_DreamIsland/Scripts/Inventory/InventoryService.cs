using System;
using System.Collections.Generic;
using UnityEngine;

namespace DreamIsland.Inventory
{
    /// <summary>
    /// Domain inventory model managing fixed slots, stack limits, hotbar view selection, and atomic transactions.
    /// </summary>
    public sealed class InventoryService
    {
        private readonly IItemCatalog _catalog;
        private readonly InventorySlotState[] _slots;

        public int SlotCount => _slots.Length;
        public int HotbarSize { get; }
        public int SelectedHotbarIndex { get; private set; }
        public InventorySlotState SelectedHotbarSlot => GetSlot(SelectedHotbarIndex);

        public event Action<IReadOnlyList<int>> InventoryChanged;
        public event Action<int> SelectedHotbarSlotChanged;

        public InventoryService(IItemCatalog catalog, int slotCount = 24, int hotbarSize = 6)
        {
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            if (slotCount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(slotCount), "Inventory must have at least 1 slot.");
            }

            _slots = new InventorySlotState[slotCount];
            HotbarSize = Mathf.Clamp(hotbarSize, 1, slotCount);
            SelectedHotbarIndex = 0;

            for (int i = 0; i < _slots.Length; i++)
            {
                _slots[i] = InventorySlotState.Empty(i);
            }
        }

        public InventorySlotState GetSlot(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= _slots.Length)
            {
                return InventorySlotState.Empty(slotIndex);
            }

            return _slots[slotIndex];
        }

        public InventorySlotState[] GetSlotsSnapshot()
        {
            var copy = new InventorySlotState[_slots.Length];
            Array.Copy(_slots, copy, _slots.Length);
            return copy;
        }

        public int GetItemCount(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId))
            {
                return 0;
            }

            int total = 0;
            for (int i = 0; i < _slots.Length; i++)
            {
                if (!_slots[i].IsEmpty && string.Equals(_slots[i].ItemId, itemId, StringComparison.Ordinal))
                {
                    total += _slots[i].Count;
                }
            }

            return total;
        }

        public bool SelectHotbarSlot(int hotbarIndex)
        {
            if (hotbarIndex < 0 || hotbarIndex >= HotbarSize)
            {
                return false;
            }

            if (SelectedHotbarIndex == hotbarIndex)
            {
                return true;
            }

            SelectedHotbarIndex = hotbarIndex;
            SelectedHotbarSlotChanged?.Invoke(SelectedHotbarIndex);
            return true;
        }

        public int CycleHotbarSlot(int delta)
        {
            if (delta == 0 || HotbarSize <= 1)
            {
                return SelectedHotbarIndex;
            }

            int next = (SelectedHotbarIndex + delta) % HotbarSize;
            if (next < 0)
            {
                next += HotbarSize;
            }

            SelectHotbarSlot(next);
            return SelectedHotbarIndex;
        }

        public bool CanAddExact(string itemId, int amount)
        {
            if (amount <= 0 || !_catalog.ContainsItem(itemId))
            {
                return false;
            }

            int maxStack = Mathf.Max(1, _catalog.GetMaxStack(itemId));
            int remaining = amount;

            for (int i = 0; i < _slots.Length && remaining > 0; i++)
            {
                InventorySlotState slot = _slots[i];
                if (!slot.IsEmpty && string.Equals(slot.ItemId, itemId, StringComparison.Ordinal) && slot.Count < maxStack)
                {
                    remaining -= Mathf.Min(remaining, maxStack - slot.Count);
                }
            }

            for (int i = 0; i < _slots.Length && remaining > 0; i++)
            {
                if (_slots[i].IsEmpty)
                {
                    remaining -= Mathf.Min(remaining, maxStack);
                }
            }

            return remaining <= 0;
        }

        public InventoryTransactionResult TryAddExact(string itemId, int amount)
        {
            if (amount <= 0)
            {
                return InventoryTransactionResult.Fail(amount, InventoryFailureReason.InvalidAmount);
            }

            if (!_catalog.ContainsItem(itemId))
            {
                return InventoryTransactionResult.Fail(amount, InventoryFailureReason.InvalidItem);
            }

            if (!CanAddExact(itemId, amount))
            {
                return InventoryTransactionResult.Fail(amount, InventoryFailureReason.InventoryFull);
            }

            return AddItem(itemId, amount);
        }

        public InventoryTransactionResult AddItem(string itemId, int amount)
        {
            if (amount <= 0)
            {
                return InventoryTransactionResult.Fail(amount, InventoryFailureReason.InvalidAmount);
            }

            if (!_catalog.ContainsItem(itemId))
            {
                return InventoryTransactionResult.Fail(amount, InventoryFailureReason.InvalidItem);
            }

            int maxStack = Mathf.Max(1, _catalog.GetMaxStack(itemId));
            int remaining = amount;
            var changedSlots = new List<int>(4);

            // First top up existing stacks of the same itemId
            for (int i = 0; i < _slots.Length && remaining > 0; i++)
            {
                InventorySlotState slot = _slots[i];
                if (slot.IsEmpty || !string.Equals(slot.ItemId, itemId, StringComparison.Ordinal) || slot.Count >= maxStack)
                {
                    continue;
                }

                int addHere = Mathf.Min(remaining, maxStack - slot.Count);
                _slots[i] = new InventorySlotState(i, itemId, slot.Count + addHere);
                remaining -= addHere;
                changedSlots.Add(i);
            }

            // Then fill empty slots up to maxStack
            for (int i = 0; i < _slots.Length && remaining > 0; i++)
            {
                if (!_slots[i].IsEmpty)
                {
                    continue;
                }

                int addHere = Mathf.Min(remaining, maxStack);
                _slots[i] = new InventorySlotState(i, itemId, addHere);
                remaining -= addHere;
                changedSlots.Add(i);
            }

            int applied = amount - remaining;
            if (applied > 0)
            {
                InventoryChanged?.Invoke(changedSlots);
            }

            if (remaining == 0)
            {
                return InventoryTransactionResult.Success(amount);
            }

            return applied == 0
                ? InventoryTransactionResult.Fail(amount, InventoryFailureReason.InventoryFull)
                : InventoryTransactionResult.Partial(amount, applied, remaining, InventoryFailureReason.InventoryFull);
        }

        public InventoryTransactionResult RemoveItem(string itemId, int amount)
        {
            if (amount <= 0)
            {
                return InventoryTransactionResult.Fail(amount, InventoryFailureReason.InvalidAmount);
            }

            if (string.IsNullOrWhiteSpace(itemId))
            {
                return InventoryTransactionResult.Fail(amount, InventoryFailureReason.InvalidItem);
            }

            int available = GetItemCount(itemId);
            if (available < amount)
            {
                return InventoryTransactionResult.Fail(amount, InventoryFailureReason.InsufficientItems);
            }

            int remaining = amount;
            var changedSlots = new List<int>(4);

            // Remove from trailing slots backwards so hotbar stacks stay stable longer
            for (int i = _slots.Length - 1; i >= 0 && remaining > 0; i--)
            {
                InventorySlotState slot = _slots[i];
                if (slot.IsEmpty || !string.Equals(slot.ItemId, itemId, StringComparison.Ordinal))
                {
                    continue;
                }

                int take = Mathf.Min(remaining, slot.Count);
                int nextCount = slot.Count - take;
                _slots[i] = nextCount > 0 ? new InventorySlotState(i, itemId, nextCount) : InventorySlotState.Empty(i);
                remaining -= take;
                changedSlots.Add(i);
            }

            InventoryChanged?.Invoke(changedSlots);
            return InventoryTransactionResult.Success(amount);
        }

        public InventoryTransactionResult RemoveFromSlot(int slotIndex, int amount)
        {
            if (slotIndex < 0 || slotIndex >= _slots.Length)
            {
                return InventoryTransactionResult.Fail(amount, InventoryFailureReason.InvalidSlot);
            }

            if (amount <= 0)
            {
                return InventoryTransactionResult.Fail(amount, InventoryFailureReason.InvalidAmount);
            }

            InventorySlotState slot = _slots[slotIndex];
            if (slot.IsEmpty || slot.Count < amount)
            {
                return InventoryTransactionResult.Fail(amount, InventoryFailureReason.InsufficientItems);
            }

            int nextCount = slot.Count - amount;
            _slots[slotIndex] = nextCount > 0
                ? new InventorySlotState(slotIndex, slot.ItemId, nextCount)
                : InventorySlotState.Empty(slotIndex);

            InventoryChanged?.Invoke(new[] { slotIndex });
            return InventoryTransactionResult.Success(amount);
        }

        public bool SwapOrMergeSlots(int sourceIndex, int targetIndex)
        {
            if (sourceIndex < 0 || sourceIndex >= _slots.Length ||
                targetIndex < 0 || targetIndex >= _slots.Length ||
                sourceIndex == targetIndex)
            {
                return false;
            }

            InventorySlotState source = _slots[sourceIndex];
            InventorySlotState target = _slots[targetIndex];
            if (source.IsEmpty)
            {
                return false;
            }

            if (!target.IsEmpty && string.Equals(source.ItemId, target.ItemId, StringComparison.Ordinal))
            {
                int maxStack = Mathf.Max(1, _catalog.GetMaxStack(target.ItemId));
                if (target.Count < maxStack)
                {
                    int transfer = Mathf.Min(source.Count, maxStack - target.Count);
                    _slots[targetIndex] = new InventorySlotState(targetIndex, target.ItemId, target.Count + transfer);
                    int leftover = source.Count - transfer;
                    _slots[sourceIndex] = leftover > 0
                        ? new InventorySlotState(sourceIndex, source.ItemId, leftover)
                        : InventorySlotState.Empty(sourceIndex);

                    InventoryChanged?.Invoke(new[] { sourceIndex, targetIndex });
                    return true;
                }
            }

            _slots[sourceIndex] = target.IsEmpty
                ? InventorySlotState.Empty(sourceIndex)
                : new InventorySlotState(sourceIndex, target.ItemId, target.Count);
            _slots[targetIndex] = new InventorySlotState(targetIndex, source.ItemId, source.Count);

            InventoryChanged?.Invoke(new[] { sourceIndex, targetIndex });
            return true;
        }

        public int LoadSlots(IEnumerable<InventorySlotState> savedSlots, int selectedHotbarIndex)
        {
            int skippedUnknown = 0;
            var changed = new List<int>(_slots.Length);

            for (int i = 0; i < _slots.Length; i++)
            {
                _slots[i] = InventorySlotState.Empty(i);
                changed.Add(i);
            }

            if (savedSlots != null)
            {
                foreach (InventorySlotState entry in savedSlots)
                {
                    if (entry.SlotIndex < 0 || entry.SlotIndex >= _slots.Length || entry.IsEmpty)
                    {
                        continue;
                    }

                    if (!_catalog.ContainsItem(entry.ItemId))
                    {
                        skippedUnknown++;
                        continue;
                    }

                    int maxStack = Mathf.Max(1, _catalog.GetMaxStack(entry.ItemId));
                    int clampedCount = Mathf.Clamp(entry.Count, 1, maxStack);
                    _slots[entry.SlotIndex] = new InventorySlotState(entry.SlotIndex, entry.ItemId, clampedCount);
                }
            }

            int clampedHotbar = Mathf.Clamp(selectedHotbarIndex, 0, HotbarSize - 1);
            bool hotbarChanged = SelectedHotbarIndex != clampedHotbar;
            SelectedHotbarIndex = clampedHotbar;

            InventoryChanged?.Invoke(changed);
            if (hotbarChanged)
            {
                SelectedHotbarSlotChanged?.Invoke(SelectedHotbarIndex);
            }

            return skippedUnknown;
        }

        public void Clear()
        {
            var changed = new List<int>(_slots.Length);
            for (int i = 0; i < _slots.Length; i++)
            {
                if (!_slots[i].IsEmpty)
                {
                    _slots[i] = InventorySlotState.Empty(i);
                    changed.Add(i);
                }
            }

            if (changed.Count > 0)
            {
                InventoryChanged?.Invoke(changed);
            }
        }
    }
}
