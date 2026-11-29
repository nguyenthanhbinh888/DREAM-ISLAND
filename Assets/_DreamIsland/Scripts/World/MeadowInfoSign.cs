using DreamIsland.Interaction;
using UnityEngine;

namespace DreamIsland.World
{
    /// <summary>
    /// Meadow Farm wooden info board interactable describing the expanded second island zone.
    /// Kept separate from Home Cove's SignpostInteractable so M1 tests remain deterministic.
    /// </summary>
    public sealed class MeadowInfoSign : MonoBehaviour, IInteractable
    {
        [SerializeField] private string m_InteractionId = "meadow_signpost";
        [SerializeField] private string m_PromptText = "Đọc bảng Meadow Farm [E]";
        [TextArea(2, 4)]
        [SerializeField] private string m_MessageText =
            "Meadow Farm: Khu đất mở rộng với 6 ô vườn màu mỡ, gỗ đá, gà thỏ và điểm câu cá bờ Nam!";
        [SerializeField] private int m_Priority = 1;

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
            return InteractionResult.Success(m_MessageText);
        }
    }
}
