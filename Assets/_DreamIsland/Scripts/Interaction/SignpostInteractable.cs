using UnityEngine;

namespace DreamIsland.Interaction
{
    /// <summary>
    /// Sample M1 interactable signpost displaying a Vietnamese welcome message.
    /// </summary>
    public sealed class SignpostInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string m_InteractionId = "signpost_home_cove";
        [SerializeField] private string m_PromptText = "Đọc biển chỉ dẫn";
        [TextArea(2, 4)]
        [SerializeField] private string m_MessageText =
            "Chào mừng đến với Đảo Mơ! Dùng WASD để di chuyển, nhấn E để tương tác và Esc để tạm dừng.";
        [SerializeField] private int m_Priority = 1;

        public int InteractCount { get; private set; }
        public string InteractionId => m_InteractionId;
        public string PromptText => m_PromptText;
        public int Priority => m_Priority;
        public Transform InteractionTransform => transform;

        public void Configure(string interactionId, string promptText, string messageText)
        {
            m_InteractionId = interactionId;
            m_PromptText = promptText;
            m_MessageText = messageText;
        }

        public bool CanInteract(InteractionContext context, out string blockedReason)
        {
            blockedReason = string.Empty;
            return true;
        }

        public InteractionResult Interact(InteractionContext context)
        {
            InteractCount++;
            return InteractionResult.Success(m_MessageText);
        }
    }
}
