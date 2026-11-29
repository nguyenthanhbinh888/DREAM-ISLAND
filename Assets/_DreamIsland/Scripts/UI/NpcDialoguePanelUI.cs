using System;
using DreamIsland.Audio;
using DreamIsland.Core;
using DreamIsland.Inventory;
using DreamIsland.Social;
using DreamIsland.TimeSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DreamIsland.UI
{
    /// <summary>
    /// Cozy villager dialogue modal supporting daily greeting, time/weather dialogue, friendship hearts, and gift giving.
    /// </summary>
    public sealed class NpcDialoguePanelUI : MonoBehaviour, IManagedPanel
    {
        [SerializeField] private GameObject m_PanelRoot;
        [SerializeField] private Image m_PortraitImage;
        [SerializeField] private Image m_HeartIcon;
        [SerializeField] private TMP_Text m_NameLabel;
        [SerializeField] private TMP_Text m_RoleLabel;
        [SerializeField] private TMP_Text m_FriendshipLabel;
        [SerializeField] private TMP_Text m_DialogueLabel;
        [SerializeField] private Button m_TalkButton;
        [SerializeField] private Button m_GiftButton;
        [SerializeField] private TMP_Text m_GiftButtonLabel;
        [SerializeField] private Button m_CloseButton;

        private NpcService _npcService;
        private NpcDatabase _npcDatabase;
        private InventoryService _inventory;
        private ItemDatabase _itemDatabase;
        private GameClock _gameClock;
        private WeatherService _weatherService;
        private GameStateService _gameStateService;
        private UIPanelManager _panelManager;
        private AudioService _audioService;
        private string _activeNpcId = string.Empty;

        public string PanelId => "npc_dialogue";
        public bool IsOpen => m_PanelRoot != null && m_PanelRoot.activeSelf;
        public string ActiveNpcId => _activeNpcId;
        public string DisplayedDialogue => m_DialogueLabel != null ? m_DialogueLabel.text : string.Empty;
        public string DisplayedFriendship => m_FriendshipLabel != null ? m_FriendshipLabel.text : string.Empty;

        public event Action<string, bool> DialogueFeedback;

        public void Configure(
            GameObject panelRoot,
            Image portraitImage,
            Image heartIcon,
            TMP_Text nameLabel,
            TMP_Text roleLabel,
            TMP_Text friendshipLabel,
            TMP_Text dialogueLabel,
            Button talkButton,
            Button giftButton,
            TMP_Text giftButtonLabel,
            Button closeButton)
        {
            UnbindUi();
            m_PanelRoot = panelRoot;
            m_PortraitImage = portraitImage;
            m_HeartIcon = heartIcon;
            m_NameLabel = nameLabel;
            m_RoleLabel = roleLabel;
            m_FriendshipLabel = friendshipLabel;
            m_DialogueLabel = dialogueLabel;
            m_TalkButton = talkButton;
            m_GiftButton = giftButton;
            m_GiftButtonLabel = giftButtonLabel;
            m_CloseButton = closeButton;
            BindUi();

            if (m_PanelRoot != null)
            {
                m_PanelRoot.SetActive(false);
            }
        }

        public void SetDependencies(
            NpcService npcService,
            NpcDatabase npcDatabase,
            InventoryService inventory,
            ItemDatabase itemDatabase,
            GameClock gameClock,
            WeatherService weatherService,
            GameStateService gameStateService,
            UIPanelManager panelManager,
            AudioService audioService = null)
        {
            _npcService = npcService;
            _npcDatabase = npcDatabase;
            _inventory = inventory;
            _itemDatabase = itemDatabase;
            _gameClock = gameClock;
            _weatherService = weatherService;
            _gameStateService = gameStateService;
            _panelManager = panelManager;
            _audioService = audioService;
        }

        private void OnEnable()
        {
            BindUi();
        }

        private void OnDisable()
        {
            UnbindUi();
        }

        public void OpenForNpc(string npcId)
        {
            if (string.IsNullOrWhiteSpace(npcId)) return;
            if (_gameStateService != null && _gameStateService.CurrentState == GameState.Paused) return;

            _activeNpcId = npcId;
            if (_panelManager != null)
            {
                _panelManager.OpenExclusiveModal(this);
            }
            else
            {
                Open();
            }

            PerformTalk(playChime: true);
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

            RefreshView(customDialogueLine: null);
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

        public NpcGiftResult GiveSelectedHotbarGift()
        {
            if (_npcService == null || _inventory == null || string.IsNullOrEmpty(_activeNpcId))
            {
                return NpcGiftResult.Fail("Không thể tặng quà lúc này.");
            }

            NpcGiftResult res = _npcService.TryGiveSelectedGift(_activeNpcId, _inventory.SelectedHotbarIndex);
            RefreshView(res.ReplyLine);
            if (!string.IsNullOrEmpty(res.ToastMessage))
            {
                DialogueFeedback?.Invoke(res.ToastMessage, res.Succeeded);
            }

            _audioService?.PlaySfx(res.Succeeded ? SoundCueId.NpcChime : SoundCueId.UiClick);
            return res;
        }

        private void PerformTalk(bool playChime)
        {
            if (_npcService == null || string.IsNullOrEmpty(_activeNpcId))
            {
                RefreshView(null);
                return;
            }

            float hour = _gameClock != null ? _gameClock.CurrentHourFloat : 9f;
            WeatherType weather = _weatherService != null ? _weatherService.CurrentWeather : WeatherType.Sunny;
            NpcTalkResult res = _npcService.Talk(_activeNpcId, hour, weather);
            RefreshView(res.Line);

            if (res.GrantedTalkBonus)
            {
                DialogueFeedback?.Invoke($"Trò chuyện cùng {res.DisplayName} (+{NpcService.TalkDailyPoints} ♥)", true);
            }

            _audioService?.PlaySfx(playChime ? SoundCueId.NpcChime : SoundCueId.UiClick);
        }

        private void RefreshView(string customDialogueLine)
        {
            if (string.IsNullOrEmpty(_activeNpcId)) return;

            NpcDefinition def = null;
            _npcDatabase?.TryGetDefinition(_activeNpcId, out def);
            NpcRuntimeState state = _npcService?.GetSnapshot(_activeNpcId);

            if (m_PortraitImage != null)
            {
                m_PortraitImage.sprite = def != null ? def.Portrait : null;
                m_PortraitImage.enabled = m_PortraitImage.sprite != null;
            }

            if (m_NameLabel != null)
            {
                m_NameLabel.text = def != null ? def.DisplayName : _activeNpcId;
            }

            if (m_RoleLabel != null)
            {
                m_RoleLabel.text = def != null ? def.RoleTitle : string.Empty;
            }

            if (m_FriendshipLabel != null)
            {
                int pts = state != null ? state.FriendshipPoints : 0;
                int hearts = state != null ? state.HeartLevel : 0;
                m_FriendshipLabel.text = $"Thân thiết: {hearts}/5 ♥ ({pts}/{NpcService.MaxFriendshipPoints})";
            }

            if (m_DialogueLabel != null && !string.IsNullOrWhiteSpace(customDialogueLine))
            {
                m_DialogueLabel.text = customDialogueLine;
            }

            if (m_GiftButton != null && m_GiftButtonLabel != null)
            {
                bool alreadyGifted = state != null && state.GiftedToday;
                string selectedLabel = "Quà trên tay";
                bool canGift = !alreadyGifted && _inventory != null;

                if (_inventory != null)
                {
                    InventorySlotState slot = _inventory.GetSlot(_inventory.SelectedHotbarIndex);
                    if (slot.IsEmpty || _itemDatabase == null || !_itemDatabase.TryGetDefinition(slot.ItemId, out ItemDefinition itemDef))
                    {
                        selectedLabel = "Chọn quà ở Hotbar";
                    }
                    else if (itemDef.Category == ItemCategory.Tool)
                    {
                        selectedLabel = "Công cụ (không tặng)";
                    }
                    else
                    {
                        selectedLabel = $"Tặng {itemDef.DisplayName}";
                    }
                }

                m_GiftButton.interactable = canGift;
                m_GiftButtonLabel.text = alreadyGifted ? "Đã tặng hôm nay" : selectedLabel;
            }
        }

        private void OnTalkClicked() => PerformTalk(playChime: false);
        private void OnGiftClicked() => GiveSelectedHotbarGift();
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

        private void BindUi()
        {
            if (m_TalkButton != null)
            {
                m_TalkButton.onClick.RemoveListener(OnTalkClicked);
                m_TalkButton.onClick.AddListener(OnTalkClicked);
            }

            if (m_GiftButton != null)
            {
                m_GiftButton.onClick.RemoveListener(OnGiftClicked);
                m_GiftButton.onClick.AddListener(OnGiftClicked);
            }

            if (m_CloseButton != null)
            {
                m_CloseButton.onClick.RemoveListener(OnCloseClicked);
                m_CloseButton.onClick.AddListener(OnCloseClicked);
            }
        }

        private void UnbindUi()
        {
            if (m_TalkButton != null) m_TalkButton.onClick.RemoveListener(OnTalkClicked);
            if (m_GiftButton != null) m_GiftButton.onClick.RemoveListener(OnGiftClicked);
            if (m_CloseButton != null) m_CloseButton.onClick.RemoveListener(OnCloseClicked);
        }
    }
}
