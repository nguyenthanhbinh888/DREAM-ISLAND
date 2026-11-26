using System;
using DreamIsland.Interaction;
using UnityEngine;

namespace DreamIsland.World
{
    /// <summary>
    /// World Market Stall interactable opening the Island Shop UI.
    /// </summary>
    public sealed class ShopStand : MonoBehaviour, IInteractable
    {
        [SerializeField] private string m_InteractionId = "shop_island_stand";
        [SerializeField] private string m_PromptText = "Mở Cửa hàng Đảo";
        [SerializeField] private int m_Priority = 2;

        private Action _openShopCallback;

        public string InteractionId => m_InteractionId;
        public string PromptText => m_PromptText;
        public int Priority => m_Priority;
        public Transform InteractionTransform => transform;

        public void Configure(string interactionId, string promptText, int priority = 2)
        {
            m_InteractionId = interactionId;
            m_PromptText = promptText;
            m_Priority = priority;
        }

        public void SetOpenShopCallback(Action openShopCallback)
        {
            _openShopCallback = openShopCallback;
        }

        public bool CanInteract(InteractionContext context, out string blockedReason)
        {
            if (_openShopCallback == null)
            {
                blockedReason = "Cửa hàng chưa sẵn sàng.";
                return false;
            }

            blockedReason = string.Empty;
            return true;
        }

        public InteractionResult Interact(InteractionContext context)
        {
            if (_openShopCallback == null)
            {
                return InteractionResult.Failure("Cửa hàng chưa sẵn sàng.");
            }

            _openShopCallback.Invoke();
            return InteractionResult.Success(string.Empty);
        }
    }
}
