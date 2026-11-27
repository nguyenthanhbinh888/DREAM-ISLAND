using System;
using DreamIsland.Economy;
using DreamIsland.Interaction;
using DreamIsland.Inventory;
using UnityEngine;

namespace DreamIsland.World
{
    /// <summary>
    /// Unlockable bridge / barrier leading from Home Cove into Meadow Farm.
    /// Atomically verifies and consumes Gold + Wood + Stone before unlocking.
    /// </summary>
    public sealed class AreaGate : MonoBehaviour, IInteractable
    {
        [Header("Gate Configuration")]
        [SerializeField] private string m_AreaId = "meadow_farm";
        [SerializeField] private string m_DisplayName = "Cầu Meadow Farm";
        [SerializeField] private int m_RequiredGold = 30;
        [SerializeField] private int m_RequiredWood = 2;
        [SerializeField] private int m_RequiredStone = 2;
        [SerializeField] private int m_Priority = 2;

        [Header("Scene References")]
        [SerializeField] private Collider2D m_BlockingCollider;
        [SerializeField] private GameObject m_LockedVisual;
        [SerializeField] private GameObject m_UnlockedVisual;

        private EconomyService _economy;
        private InventoryService _inventory;

        public string AreaId => m_AreaId;
        public int RequiredGold => Mathf.Max(0, m_RequiredGold);
        public int RequiredWood => Mathf.Max(0, m_RequiredWood);
        public int RequiredStone => Mathf.Max(0, m_RequiredStone);
        public bool IsUnlocked { get; private set; }

        public string InteractionId => $"gate_{m_AreaId}";
        public string PromptText => IsUnlocked
            ? string.Empty
            : $"Khôi phục {m_DisplayName} ({RequiredGold}G, {RequiredWood} Gỗ, {RequiredStone} Đá) [E]";
        public int Priority => m_Priority;
        public Transform InteractionTransform => transform;

        public event Action<string> AreaUnlocked;
        public event Action<string, bool> GateFeedback;

        public void Configure(
            string areaId,
            string displayName,
            int requiredGold,
            int requiredWood,
            int requiredStone,
            Collider2D blockingCollider,
            GameObject lockedVisual,
            GameObject unlockedVisual)
        {
            m_AreaId = areaId;
            m_DisplayName = displayName;
            m_RequiredGold = Mathf.Max(0, requiredGold);
            m_RequiredWood = Mathf.Max(0, requiredWood);
            m_RequiredStone = Mathf.Max(0, requiredStone);
            m_BlockingCollider = blockingCollider;
            m_LockedVisual = lockedVisual;
            m_UnlockedVisual = unlockedVisual;
            ApplyUnlockedState(IsUnlocked);
        }

        public void SetDependencies(EconomyService economy, InventoryService inventory)
        {
            _economy = economy;
            _inventory = inventory;
            ApplyUnlockedState(IsUnlocked);
        }

        public void LoadUnlockedState(bool unlocked)
        {
            ApplyUnlockedState(unlocked);
        }

        public bool CanInteract(InteractionContext context, out string blockedReason)
        {
            if (IsUnlocked)
            {
                blockedReason = string.Empty;
                return false;
            }

            if (_economy == null || _inventory == null)
            {
                blockedReason = "Cổng khu vực chưa sẵn sàng.";
                return false;
            }

            blockedReason = string.Empty;
            return true;
        }

        public InteractionResult Interact(InteractionContext context)
        {
            if (IsUnlocked)
            {
                return InteractionResult.Failure($"{m_DisplayName} đã được mở khóa.");
            }

            if (!TryUnlock(out string message))
            {
                GateFeedback?.Invoke(message, false);
                return InteractionResult.Failure(message);
            }

            GateFeedback?.Invoke(message, true);
            return InteractionResult.Success(string.Empty);
        }

        public bool TryUnlock(out string message)
        {
            if (IsUnlocked)
            {
                message = $"{m_DisplayName} đã mở khóa sẵn.";
                return false;
            }

            if (_economy == null || _inventory == null)
            {
                message = "Hệ thống mở khóa chưa sẵn sàng.";
                return false;
            }

            int haveGold = _economy.Gold;
            int haveWood = _inventory.GetItemCount("res_wood");
            int haveStone = _inventory.GetItemCount("res_stone");

            if (haveGold < RequiredGold || haveWood < RequiredWood || haveStone < RequiredStone)
            {
                message = $"Chưa đủ tài nguyên! Cần {RequiredGold} G (có {haveGold}), {RequiredWood} Gỗ (có {haveWood}), {RequiredStone} Đá (có {haveStone}).";
                return false;
            }

            if (RequiredGold > 0 && !_economy.TrySpendGold(RequiredGold))
            {
                message = "Không đủ Gold!";
                return false;
            }

            if (RequiredWood > 0 && !_inventory.RemoveItem("res_wood", RequiredWood).Succeeded)
            {
                if (RequiredGold > 0) _economy.TryAddGold(RequiredGold);
                message = "Không đủ Gỗ!";
                return false;
            }

            if (RequiredStone > 0 && !_inventory.RemoveItem("res_stone", RequiredStone).Succeeded)
            {
                if (RequiredWood > 0) _inventory.AddItem("res_wood", RequiredWood);
                if (RequiredGold > 0) _economy.TryAddGold(RequiredGold);
                message = "Không đủ Đá!";
                return false;
            }

            ApplyUnlockedState(true);
            AreaUnlocked?.Invoke(m_AreaId);
            message = $"Đã khôi phục {m_DisplayName}! Khu vực mới đã mở khóa.";
            return true;
        }

        private void ApplyUnlockedState(bool unlocked)
        {
            IsUnlocked = unlocked;
            if (m_BlockingCollider != null)
            {
                m_BlockingCollider.enabled = !unlocked;
            }

            if (m_LockedVisual != null)
            {
                m_LockedVisual.SetActive(!unlocked);
            }

            if (m_UnlockedVisual != null)
            {
                m_UnlockedVisual.SetActive(unlocked);
            }
        }
    }
}
