using System;
using System.Collections.Generic;
using DreamIsland.Audio;
using DreamIsland.Core;
using DreamIsland.Inventory;
using DreamIsland.Social;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DreamIsland.UI
{
    /// <summary>
    /// Mailbox modal panel allowing the player to browse island letters and claim attached items safely once.
    /// </summary>
    public sealed class MailboxPanelUI : MonoBehaviour, IManagedPanel
    {
        [SerializeField] private GameObject m_PanelRoot;
        [SerializeField] private TMP_Text m_HeaderLabel;
        [SerializeField] private TMP_Text m_SenderLabel;
        [SerializeField] private TMP_Text m_SubjectLabel;
        [SerializeField] private TMP_Text m_BodyLabel;
        [SerializeField] private TMP_Text m_AttachmentLabel;
        [SerializeField] private Button m_PrevButton;
        [SerializeField] private Button m_NextButton;
        [SerializeField] private Button m_ClaimButton;
        [SerializeField] private TMP_Text m_ClaimButtonLabel;
        [SerializeField] private Button m_CloseButton;

        private MailboxService _mailboxService;
        private ItemDatabase _itemDatabase;
        private GameStateService _gameStateService;
        private UIPanelManager _panelManager;
        private AudioService _audioService;
        private int _selectedIndex;

        public string PanelId => "mailbox";
        public bool IsOpen => m_PanelRoot != null && m_PanelRoot.activeSelf;
        public int SelectedIndex => _selectedIndex;
        public bool CanClaimCurrent => m_ClaimButton != null && m_ClaimButton.interactable;

        public event Action<string, bool> MailboxFeedback;

        public void Configure(
            GameObject panelRoot,
            TMP_Text headerLabel,
            TMP_Text senderLabel,
            TMP_Text subjectLabel,
            TMP_Text bodyLabel,
            TMP_Text attachmentLabel,
            Button prevButton,
            Button nextButton,
            Button claimButton,
            TMP_Text claimButtonLabel,
            Button closeButton)
        {
            UnbindUi();
            m_PanelRoot = panelRoot;
            m_HeaderLabel = headerLabel;
            m_SenderLabel = senderLabel;
            m_SubjectLabel = subjectLabel;
            m_BodyLabel = bodyLabel;
            m_AttachmentLabel = attachmentLabel;
            m_PrevButton = prevButton;
            m_NextButton = nextButton;
            m_ClaimButton = claimButton;
            m_ClaimButtonLabel = claimButtonLabel;
            m_CloseButton = closeButton;
            BindUi();

            if (m_PanelRoot != null)
            {
                m_PanelRoot.SetActive(false);
            }
        }

        public void SetDependencies(
            MailboxService mailboxService,
            ItemDatabase itemDatabase,
            GameStateService gameStateService,
            UIPanelManager panelManager,
            AudioService audioService = null)
        {
            UnbindDomain();
            _mailboxService = mailboxService;
            _itemDatabase = itemDatabase;
            _gameStateService = gameStateService;
            _panelManager = panelManager;
            _audioService = audioService;
            BindDomain();
            RefreshView();
        }

        private void OnEnable()
        {
            BindUi();
            BindDomain();
        }

        private void OnDisable()
        {
            UnbindUi();
            UnbindDomain();
        }

        public void OpenPanel()
        {
            if (_gameStateService != null && _gameStateService.CurrentState == GameState.Paused) return;
            if (_panelManager != null)
            {
                _panelManager.OpenExclusiveModal(this);
            }
            else
            {
                Open();
            }

            _audioService?.PlaySfx(SoundCueId.NpcChime);
        }

        public void Open()
        {
            if (m_PanelRoot != null)
            {
                m_PanelRoot.SetActive(true);
            }

            if (_panelManager == null && _gameStateService != null && _gameStateService.CurrentState != GameState.Paused)
            {
                _gameStateService.SetState(GameState.PanelOpen);
            }

            MarkCurrentRead();
            RefreshView();
        }

        public void Close()
        {
            if (m_PanelRoot != null && m_PanelRoot.activeSelf)
            {
                m_PanelRoot.SetActive(false);
            }

            _panelManager?.NotifyPanelClosedExternally(this);
            if (_panelManager == null && _gameStateService != null && _gameStateService.CurrentState == GameState.PanelOpen)
            {
                _gameStateService.SetState(GameState.Playing);
            }
        }

        public bool ClaimCurrentAttachment()
        {
            if (_mailboxService == null) return false;
            IReadOnlyList<IslandMailEntry> inbox = _mailboxService.GetInbox();
            if (inbox.Count == 0) return false;

            int idx = Mathf.Clamp(_selectedIndex, 0, inbox.Count - 1);
            IslandMailEntry mail = inbox[idx];
            bool ok = _mailboxService.TryClaimAttachment(mail.MailId, out string msg);
            MailboxFeedback?.Invoke(msg, ok);
            _audioService?.PlaySfx(ok ? SoundCueId.QuestComplete : SoundCueId.UiClick);
            RefreshView();
            return ok;
        }

        private void MarkCurrentRead()
        {
            if (_mailboxService == null) return;
            IReadOnlyList<IslandMailEntry> inbox = _mailboxService.GetInbox();
            if (inbox.Count == 0) return;

            int idx = Mathf.Clamp(_selectedIndex, 0, inbox.Count - 1);
            _mailboxService.MarkRead(inbox[idx].MailId);
        }

        private void RefreshView()
        {
            if (_mailboxService == null) return;
            IReadOnlyList<IslandMailEntry> inbox = _mailboxService.GetInbox();
            int count = inbox.Count;

            if (count == 0)
            {
                if (m_HeaderLabel != null) m_HeaderLabel.text = "HÒM THƯ ĐẢO MƠ (0 thư)";
                if (m_SenderLabel != null) m_SenderLabel.text = string.Empty;
                if (m_SubjectLabel != null) m_SubjectLabel.text = "Hộp thư đang trống.";
                if (m_BodyLabel != null) m_BodyLabel.text = string.Empty;
                if (m_AttachmentLabel != null) m_AttachmentLabel.text = string.Empty;
                if (m_ClaimButton != null) m_ClaimButton.interactable = false;
                if (m_PrevButton != null) m_PrevButton.interactable = false;
                if (m_NextButton != null) m_NextButton.interactable = false;
                return;
            }

            _selectedIndex = Mathf.Clamp(_selectedIndex, 0, count - 1);
            IslandMailEntry mail = inbox[_selectedIndex];

            if (m_HeaderLabel != null) m_HeaderLabel.text = $"HÒM THƯ ĐẢO MƠ ({_selectedIndex + 1}/{count})";
            if (m_SenderLabel != null) m_SenderLabel.text = $"Người gửi: {mail.Sender}";
            if (m_SubjectLabel != null) m_SubjectLabel.text = mail.Subject;
            if (m_BodyLabel != null) m_BodyLabel.text = mail.Body;

            bool hasGift = !string.IsNullOrWhiteSpace(mail.GiftItemId) && mail.GiftAmount > 0;
            bool claimed = _mailboxService.IsGiftClaimed(mail.MailId);

            if (m_AttachmentLabel != null)
            {
                if (!hasGift)
                {
                    m_AttachmentLabel.text = "Không có quà đính kèm.";
                }
                else
                {
                    string itemName = mail.GiftItemId;
                    if (_itemDatabase != null && _itemDatabase.TryGetDefinition(mail.GiftItemId, out ItemDefinition itemDef))
                    {
                        itemName = itemDef.DisplayName;
                    }
                    m_AttachmentLabel.text = claimed
                        ? $"Quà đính kèm: +{mail.GiftAmount} {itemName} (Đã nhận)"
                        : $"Quà đính kèm: +{mail.GiftAmount} {itemName}";
                }
            }

            if (m_ClaimButton != null) m_ClaimButton.interactable = hasGift && !claimed;
            if (m_ClaimButtonLabel != null)
            {
                m_ClaimButtonLabel.text = !hasGift ? "Không có quà" : (claimed ? "Đã nhận quà" : "Nhận quà");
            }
            if (m_PrevButton != null) m_PrevButton.interactable = _selectedIndex > 0;
            if (m_NextButton != null) m_NextButton.interactable = _selectedIndex < count - 1;
        }

        private void OnPrevClicked()
        {
            if (_mailboxService == null) return;
            _selectedIndex = Mathf.Max(0, _selectedIndex - 1);
            MarkCurrentRead();
            RefreshView();
            _audioService?.PlaySfx(SoundCueId.UiClick);
        }

        private void OnNextClicked()
        {
            if (_mailboxService == null) return;
            int count = _mailboxService.GetInbox().Count;
            _selectedIndex = Mathf.Min(Mathf.Max(0, count - 1), _selectedIndex + 1);
            MarkCurrentRead();
            RefreshView();
            _audioService?.PlaySfx(SoundCueId.UiClick);
        }

        private void OnClaimClicked() => ClaimCurrentAttachment();

        private void OnCloseClicked()
        {
            _audioService?.PlaySfx(SoundCueId.UiClick);
            if (_panelManager != null)
            {
                _panelManager.ClosePanel(this);
            }
            else
            {
                Close();
            }
        }

        private void BindDomain()
        {
            if (!isActiveAndEnabled || _mailboxService == null) return;
            _mailboxService.MailboxChanged -= RefreshView;
            _mailboxService.MailboxChanged += RefreshView;
        }

        private void UnbindDomain()
        {
            if (_mailboxService != null)
            {
                _mailboxService.MailboxChanged -= RefreshView;
            }
        }

        private void BindUi()
        {
            if (m_PrevButton != null)
            {
                m_PrevButton.onClick.RemoveListener(OnPrevClicked);
                m_PrevButton.onClick.AddListener(OnPrevClicked);
            }
            if (m_NextButton != null)
            {
                m_NextButton.onClick.RemoveListener(OnNextClicked);
                m_NextButton.onClick.AddListener(OnNextClicked);
            }
            if (m_ClaimButton != null)
            {
                m_ClaimButton.onClick.RemoveListener(OnClaimClicked);
                m_ClaimButton.onClick.AddListener(OnClaimClicked);
            }
            if (m_CloseButton != null)
            {
                m_CloseButton.onClick.RemoveListener(OnCloseClicked);
                m_CloseButton.onClick.AddListener(OnCloseClicked);
            }
        }

        private void UnbindUi()
        {
            if (m_PrevButton != null) m_PrevButton.onClick.RemoveListener(OnPrevClicked);
            if (m_NextButton != null) m_NextButton.onClick.RemoveListener(OnNextClicked);
            if (m_ClaimButton != null) m_ClaimButton.onClick.RemoveListener(OnClaimClicked);
            if (m_CloseButton != null) m_CloseButton.onClick.RemoveListener(OnCloseClicked);
        }
    }
}
