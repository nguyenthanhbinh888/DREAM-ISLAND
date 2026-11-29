using DreamIsland.Animals;
using DreamIsland.Building;
using DreamIsland.Core;
using DreamIsland.Fishing;
using DreamIsland.Player;
using DreamIsland.Quest;
using DreamIsland.Save;
using DreamIsland.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DreamIsland.UI
{
    /// <summary>
    /// Non-blocking HUD toast displaying crisp tool gathering gains, error feedback, sleep, and save notifications.
    /// </summary>
    public sealed class ToastFeedbackUI : MonoBehaviour
    {
        private static readonly Color SuccessTextColor = new Color(0.16f, 0.45f, 0.22f, 1f);
        private static readonly Color ErrorTextColor = new Color(0.72f, 0.21f, 0.20f, 1f);

        [SerializeField] private GameObject m_ToastRoot;
        [SerializeField] private Image m_BackgroundImage;
        [SerializeField] private TMP_Text m_MessageLabel;
        [SerializeField] private PlayerToolController m_ToolController;
        [SerializeField] private BedInteractable m_BedInteractable;
        [SerializeField] private ShopPanelUI m_ShopPanel;
        [SerializeField] private PlacementController m_PlacementController;
        [SerializeField] private AreaGate m_AreaGate;
        [SerializeField] private float m_AutoHideSeconds = 2.4f;

        private SaveService _saveService;
        private QuestService _questService;
        private FishingMiniGameUI _fishingMiniGameUI;
        private CraftingPanelUI _craftingPanelUI;
        private FishingSpot[] _fishingSpots = System.Array.Empty<FishingSpot>();
        private AnimalController[] _animals = System.Array.Empty<AnimalController>();
        private NpcDialoguePanelUI _npcDialoguePanel;
        private MailboxPanelUI _mailboxPanel;
        private GameBootstrapper _secondaryActionSource;
        private float _hideAtUnscaledTime = -1f;

        public bool IsVisible => m_ToastRoot != null && m_ToastRoot.activeSelf;
        public string CurrentMessage => m_MessageLabel != null ? m_MessageLabel.text : string.Empty;

        public void Configure(
            GameObject toastRoot,
            Image backgroundImage,
            TMP_Text messageLabel,
            PlayerToolController toolController)
        {
            UnbindEvents();
            m_ToastRoot = toastRoot;
            m_BackgroundImage = backgroundImage;
            m_MessageLabel = messageLabel;
            m_ToolController = toolController;
            BindEvents();
            Hide();
        }

        public void SetDependencies(
            PlayerToolController toolController,
            SaveService saveService,
            BedInteractable bedInteractable = null,
            ShopPanelUI shopPanel = null,
            QuestService questService = null,
            PlacementController placementController = null,
            AreaGate areaGate = null)
        {
            UnbindEvents();
            m_ToolController = toolController;
            _saveService = saveService;
            if (bedInteractable != null) m_BedInteractable = bedInteractable;
            if (shopPanel != null) m_ShopPanel = shopPanel;
            if (placementController != null) m_PlacementController = placementController;
            if (areaGate != null) m_AreaGate = areaGate;
            _questService = questService;
            BindEvents();
        }

        public void SetM6Sources(
            FishingMiniGameUI fishingMiniGameUI,
            CraftingPanelUI craftingPanelUI,
            FishingSpot[] fishingSpots,
            AnimalController[] animals)
        {
            UnbindEvents();
            _fishingMiniGameUI = fishingMiniGameUI;
            _craftingPanelUI = craftingPanelUI;
            _fishingSpots = fishingSpots ?? System.Array.Empty<FishingSpot>();
            _animals = animals ?? System.Array.Empty<AnimalController>();
            BindEvents();
        }

        public void SetCozyLivingSources(
            NpcDialoguePanelUI npcDialoguePanel,
            MailboxPanelUI mailboxPanel,
            GameBootstrapper secondaryActionSource)
        {
            UnbindEvents();
            _npcDialoguePanel = npcDialoguePanel;
            _mailboxPanel = mailboxPanel;
            _secondaryActionSource = secondaryActionSource;
            BindEvents();
        }

        private void OnEnable()
        {
            BindEvents();
            Hide();
        }

        private void OnDisable()
        {
            UnbindEvents();
        }

        private void Update()
        {
            if (IsVisible && _hideAtUnscaledTime > 0f && Time.unscaledTime >= _hideAtUnscaledTime)
            {
                Hide();
            }
        }

        public void ShowToast(string message, bool isSuccess)
        {
            if (m_ToastRoot == null || string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            if (m_MessageLabel != null)
            {
                m_MessageLabel.text = message;
                m_MessageLabel.color = isSuccess ? SuccessTextColor : ErrorTextColor;
            }

            if (m_BackgroundImage != null)
            {
                m_BackgroundImage.color = isSuccess
                    ? new Color(0.98f, 0.96f, 0.89f, 0.96f)
                    : new Color(1f, 0.92f, 0.90f, 0.96f);
            }

            m_ToastRoot.SetActive(true);
            _hideAtUnscaledTime = m_AutoHideSeconds > 0f ? Time.unscaledTime + m_AutoHideSeconds : -1f;
        }

        public void Hide()
        {
            if (m_ToastRoot != null)
            {
                m_ToastRoot.SetActive(false);
            }

            _hideAtUnscaledTime = -1f;
        }

        private void BindEvents()
        {
            if (!isActiveAndEnabled)
            {
                return;
            }

            if (m_ToolController != null)
            {
                m_ToolController.ToolFeedback -= OnFeedback;
                m_ToolController.ToolFeedback += OnFeedback;
            }

            if (m_BedInteractable != null)
            {
                m_BedInteractable.SleepFeedback -= OnFeedback;
                m_BedInteractable.SleepFeedback += OnFeedback;
            }

            if (m_ShopPanel != null)
            {
                m_ShopPanel.TransactionFeedback -= OnFeedback;
                m_ShopPanel.TransactionFeedback += OnFeedback;
            }

            if (m_PlacementController != null)
            {
                m_PlacementController.PlacementFeedback -= OnFeedback;
                m_PlacementController.PlacementFeedback += OnFeedback;
            }

            if (m_AreaGate != null)
            {
                m_AreaGate.GateFeedback -= OnFeedback;
                m_AreaGate.GateFeedback += OnFeedback;
            }

            if (_questService != null)
            {
                _questService.QuestReadyToClaim -= OnQuestNotification;
                _questService.QuestReadyToClaim += OnQuestNotification;
                _questService.QuestClaimed -= OnQuestNotification;
                _questService.QuestClaimed += OnQuestNotification;
            }

            if (_saveService != null)
            {
                _saveService.SaveCompleted -= OnSaveOrLoadFeedback;
                _saveService.SaveCompleted += OnSaveOrLoadFeedback;
                _saveService.LoadCompleted -= OnSaveOrLoadFeedback;
                _saveService.LoadCompleted += OnSaveOrLoadFeedback;
            }

            if (_fishingMiniGameUI != null)
            {
                _fishingMiniGameUI.FishingResultToast -= OnFeedback;
                _fishingMiniGameUI.FishingResultToast += OnFeedback;
            }

            if (_craftingPanelUI != null)
            {
                _craftingPanelUI.CraftingFeedback -= OnFeedback;
                _craftingPanelUI.CraftingFeedback += OnFeedback;
            }

            for (int i = 0; i < _fishingSpots.Length; i++)
            {
                if (_fishingSpots[i] != null)
                {
                    _fishingSpots[i].FishingFeedback -= OnFeedback;
                    _fishingSpots[i].FishingFeedback += OnFeedback;
                }
            }

            for (int i = 0; i < _animals.Length; i++)
            {
                if (_animals[i] != null)
                {
                    _animals[i].AnimalFeedback -= OnFeedback;
                    _animals[i].AnimalFeedback += OnFeedback;
                }
            }

            if (_npcDialoguePanel != null)
            {
                _npcDialoguePanel.DialogueFeedback -= OnFeedback;
                _npcDialoguePanel.DialogueFeedback += OnFeedback;
            }

            if (_mailboxPanel != null)
            {
                _mailboxPanel.MailboxFeedback -= OnFeedback;
                _mailboxPanel.MailboxFeedback += OnFeedback;
            }

            if (_secondaryActionSource != null)
            {
                _secondaryActionSource.SecondaryActionFeedback -= OnFeedback;
                _secondaryActionSource.SecondaryActionFeedback += OnFeedback;
            }
        }

        private void UnbindEvents()
        {
            if (m_ToolController != null)
            {
                m_ToolController.ToolFeedback -= OnFeedback;
            }

            if (m_BedInteractable != null)
            {
                m_BedInteractable.SleepFeedback -= OnFeedback;
            }

            if (m_ShopPanel != null)
            {
                m_ShopPanel.TransactionFeedback -= OnFeedback;
            }

            if (m_PlacementController != null)
            {
                m_PlacementController.PlacementFeedback -= OnFeedback;
            }

            if (m_AreaGate != null)
            {
                m_AreaGate.GateFeedback -= OnFeedback;
            }

            if (_questService != null)
            {
                _questService.QuestReadyToClaim -= OnQuestNotification;
                _questService.QuestClaimed -= OnQuestNotification;
            }

            if (_saveService != null)
            {
                _saveService.SaveCompleted -= OnSaveOrLoadFeedback;
                _saveService.LoadCompleted -= OnSaveOrLoadFeedback;
            }

            if (_fishingMiniGameUI != null)
            {
                _fishingMiniGameUI.FishingResultToast -= OnFeedback;
            }

            if (_craftingPanelUI != null)
            {
                _craftingPanelUI.CraftingFeedback -= OnFeedback;
            }

            for (int i = 0; i < _fishingSpots.Length; i++)
            {
                if (_fishingSpots[i] != null)
                {
                    _fishingSpots[i].FishingFeedback -= OnFeedback;
                }
            }

            for (int i = 0; i < _animals.Length; i++)
            {
                if (_animals[i] != null)
                {
                    _animals[i].AnimalFeedback -= OnFeedback;
                }
            }

            if (_npcDialoguePanel != null) _npcDialoguePanel.DialogueFeedback -= OnFeedback;
            if (_mailboxPanel != null) _mailboxPanel.MailboxFeedback -= OnFeedback;
            if (_secondaryActionSource != null) _secondaryActionSource.SecondaryActionFeedback -= OnFeedback;
        }

        private void OnQuestNotification(string _, string message)
        {
            ShowToast(message, true);
        }

        private void OnFeedback(string message, bool succeeded) => ShowToast(message, succeeded);
        private void OnSaveOrLoadFeedback(bool succeeded, string message) => ShowToast(message, succeeded);
    }
}
