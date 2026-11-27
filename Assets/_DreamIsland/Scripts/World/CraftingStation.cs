using System;
using DreamIsland.Interaction;
using UnityEngine;

namespace DreamIsland.Crafting
{
    /// <summary>
    /// World Crafting Workbench interactable opening CraftingPanelUI (`[E]`).
    /// </summary>
    public sealed class CraftingStation : MonoBehaviour, IInteractable
    {
        [SerializeField] private string m_StationId = "station_home_workbench";
        [SerializeField] private string m_DisplayName = "Bàn chế tạo";
        [SerializeField] private int m_Priority = 3;

        private Action _openCraftingCallback;

        public string InteractionId => m_StationId;
        public string PromptText => $"Mở {m_DisplayName} [E]";
        public int Priority => m_Priority;
        public Transform InteractionTransform => transform;

        public void SetOpenCraftingCallback(Action callback)
        {
            _openCraftingCallback = callback;
        }

        public bool CanInteract(InteractionContext context, out string blockedReason)
        {
            if (_openCraftingCallback == null)
            {
                blockedReason = "Bàn chế tạo chưa sẵn sàng.";
                return false;
            }

            blockedReason = string.Empty;
            return true;
        }

        public InteractionResult Interact(InteractionContext context)
        {
            _openCraftingCallback?.Invoke();
            return InteractionResult.Success($"Đã mở {m_DisplayName}.");
        }
    }
}
