using System;
using DreamIsland.Interaction;
using UnityEngine;

namespace DreamIsland.World
{
    /// <summary>
    /// Sleep / Rest interactable advancing to 06:00 next day, ticking crops, respawning nodes, and auto-saving.
    /// </summary>
    public sealed class BedInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string m_InteractionId = "bed_home_cove";
        [SerializeField] private string m_PromptText = "Nghỉ ngơi qua ngày mới";
        [SerializeField] private int m_Priority = 2;

        private Func<string> _sleepCallback;

        public int SleepCount { get; private set; }
        public string InteractionId => m_InteractionId;
        public string PromptText => m_PromptText;
        public int Priority => m_Priority;
        public Transform InteractionTransform => transform;

        public event Action<string, bool> SleepFeedback;

        public void Configure(string interactionId, string promptText, int priority = 2)
        {
            m_InteractionId = interactionId;
            m_PromptText = promptText;
            m_Priority = priority;
        }

        public void SetSleepCallback(Func<string> sleepCallback)
        {
            _sleepCallback = sleepCallback;
        }

        public bool CanInteract(InteractionContext context, out string blockedReason)
        {
            if (_sleepCallback == null)
            {
                blockedReason = "Chỗ nghỉ ngơi chưa được kết nối.";
                return false;
            }

            blockedReason = string.Empty;
            return true;
        }

        public InteractionResult Interact(InteractionContext context)
        {
            if (_sleepCallback == null)
            {
                return InteractionResult.Failure("Chỗ nghỉ ngơi chưa được kết nối.");
            }

            SleepCount++;
            string morningMessage = _sleepCallback.Invoke();
            if (!string.IsNullOrEmpty(morningMessage))
            {
                SleepFeedback?.Invoke(morningMessage, true);
            }

            // Route morning banner as crisp Toast without blocking modal dialog
            return InteractionResult.Success(string.Empty);
        }
    }
}
