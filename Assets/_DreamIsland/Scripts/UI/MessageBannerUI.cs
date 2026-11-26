using DreamIsland.Core;
using DreamIsland.Interaction;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DreamIsland.UI
{
    /// <summary>
    /// Displays short interaction/feedback messages to the player with close button support.
    /// </summary>
    public sealed class MessageBannerUI : MonoBehaviour
    {
        [SerializeField] private GameObject m_BannerRoot;
        [SerializeField] private TMP_Text m_MessageLabel;
        [SerializeField] private Button m_CloseButton;
        [SerializeField] private PlayerInteractor m_Interactor;
        [SerializeField] private float m_AutoHideSeconds = 5f;

        private float _hideAtUnscaledTime = -1f;
        private GameStateService _gameStateService;

        public bool IsVisible => m_BannerRoot != null && m_BannerRoot.activeSelf;
        public string CurrentMessage => m_MessageLabel != null ? m_MessageLabel.text : string.Empty;

        public void Configure(GameObject bannerRoot, TMP_Text messageLabel, Button closeButton, PlayerInteractor interactor)
        {
            UnbindEvents();
            m_BannerRoot = bannerRoot;
            m_MessageLabel = messageLabel;
            m_CloseButton = closeButton;
            m_Interactor = interactor;
            BindEvents();
            Hide();
        }

        public void SetGameStateService(GameStateService gameStateService)
        {
            if (_gameStateService != null)
            {
                _gameStateService.StateChanged -= OnGameStateChanged;
            }

            _gameStateService = gameStateService;

            if (isActiveAndEnabled && _gameStateService != null)
            {
                _gameStateService.StateChanged += OnGameStateChanged;
            }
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

        public void ShowMessage(string message)
        {
            if (m_BannerRoot == null || string.IsNullOrEmpty(message))
            {
                return;
            }

            if (m_MessageLabel != null)
            {
                m_MessageLabel.text = message;
            }

            m_BannerRoot.SetActive(true);
            _hideAtUnscaledTime = m_AutoHideSeconds > 0f ? Time.unscaledTime + m_AutoHideSeconds : -1f;
        }

        public void Hide()
        {
            if (m_BannerRoot != null)
            {
                m_BannerRoot.SetActive(false);
            }

            _hideAtUnscaledTime = -1f;
        }

        private void BindEvents()
        {
            if (m_Interactor != null)
            {
                m_Interactor.InteractionFeedback -= OnInteractionFeedback;
                m_Interactor.InteractionFeedback += OnInteractionFeedback;
            }

            if (m_CloseButton != null)
            {
                m_CloseButton.onClick.RemoveListener(Hide);
                m_CloseButton.onClick.AddListener(Hide);
            }

            if (_gameStateService != null)
            {
                _gameStateService.StateChanged -= OnGameStateChanged;
                _gameStateService.StateChanged += OnGameStateChanged;
            }
        }

        private void UnbindEvents()
        {
            if (m_Interactor != null)
            {
                m_Interactor.InteractionFeedback -= OnInteractionFeedback;
            }

            if (m_CloseButton != null)
            {
                m_CloseButton.onClick.RemoveListener(Hide);
            }

            if (_gameStateService != null)
            {
                _gameStateService.StateChanged -= OnGameStateChanged;
            }
        }

        private void OnInteractionFeedback(string message, bool succeeded)
        {
            ShowMessage(message);
        }

        private void OnGameStateChanged(GameState oldState, GameState newState)
        {
            if (newState == GameState.Paused)
            {
                Hide();
            }
        }
    }
}
