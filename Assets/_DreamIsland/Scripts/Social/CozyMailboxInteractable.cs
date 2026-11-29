using System;
using DreamIsland.Interaction;
using UnityEngine;

namespace DreamIsland.Social
{
    /// <summary>
    /// Cottage mailbox interactable allowing [E] interaction to read island letters and claim gift attachments.
    /// </summary>
    public sealed class CozyMailboxInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private GameObject m_UnreadIndicator;
        [SerializeField] private int m_Priority = 3;

        private MailboxService _mailboxService;
        private Action _openMailboxCallback;

        public string InteractionId => "world_home_mailbox";
        public int Priority => m_Priority;
        public Transform InteractionTransform => transform;

        public string PromptText
        {
            get
            {
                int unread = _mailboxService != null ? _mailboxService.UnreadCount : 0;
                return unread > 0 ? $"Mở Hòm thư ({unread} thư mới) [E]" : "Kiểm tra Hòm thư [E]";
            }
        }

        public void Configure(GameObject unreadIndicator)
        {
            m_UnreadIndicator = unreadIndicator;
            RefreshUnreadIndicator();
        }

        public void SetDependencies(MailboxService mailboxService, Action openMailboxCallback)
        {
            Unbind();
            _mailboxService = mailboxService;
            _openMailboxCallback = openMailboxCallback;
            Bind();
            RefreshUnreadIndicator();
        }

        private void OnEnable()
        {
            Bind();
            RefreshUnreadIndicator();
        }

        private void OnDisable()
        {
            Unbind();
        }

        public bool CanInteract(InteractionContext context, out string blockedReason)
        {
            if (_mailboxService == null || _openMailboxCallback == null)
            {
                blockedReason = "Hòm thư chưa sẵn sàng.";
                return false;
            }

            blockedReason = string.Empty;
            return true;
        }

        public InteractionResult Interact(InteractionContext context)
        {
            if (_openMailboxCallback == null)
            {
                return InteractionResult.Failure("Không thể mở hòm thư lúc này.");
            }

            _openMailboxCallback.Invoke();
            return InteractionResult.Success();
        }

        private void Bind()
        {
            if (!isActiveAndEnabled || _mailboxService == null) return;
            _mailboxService.MailboxChanged -= RefreshUnreadIndicator;
            _mailboxService.MailboxChanged += RefreshUnreadIndicator;
        }

        private void Unbind()
        {
            if (_mailboxService != null)
            {
                _mailboxService.MailboxChanged -= RefreshUnreadIndicator;
            }
        }

        private void RefreshUnreadIndicator()
        {
            if (m_UnreadIndicator != null)
            {
                bool hasUnread = _mailboxService != null && _mailboxService.UnreadCount > 0;
                m_UnreadIndicator.SetActive(hasUnread);
            }
        }
    }
}
