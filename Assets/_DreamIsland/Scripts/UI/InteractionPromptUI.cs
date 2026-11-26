using DreamIsland.Core;
using DreamIsland.Interaction;
using TMPro;
using UnityEngine;

namespace DreamIsland.UI
{
    /// <summary>
    /// Displays the current interaction prompt when a valid IInteractable is in range.
    /// </summary>
    public sealed class InteractionPromptUI : MonoBehaviour
    {
        [SerializeField] private GameObject m_PromptRoot;
        [SerializeField] private TMP_Text m_PromptLabel;
        [SerializeField] private PlayerInteractor m_Interactor;

        private GameStateService _gameStateService;

        public bool IsVisible => m_PromptRoot != null && m_PromptRoot.activeSelf;
        public string DisplayedText => m_PromptLabel != null ? m_PromptLabel.text : string.Empty;

        public void Configure(GameObject promptRoot, TMP_Text promptLabel, PlayerInteractor interactor)
        {
            UnbindEvents();
            m_PromptRoot = promptRoot;
            m_PromptLabel = promptLabel;
            m_Interactor = interactor;
            BindEvents();
            RefreshView();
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

            RefreshView();
        }

        private void OnEnable()
        {
            BindEvents();
            RefreshView();
        }

        private void OnDisable()
        {
            UnbindEvents();
        }

        private void BindEvents()
        {
            if (m_Interactor != null)
            {
                m_Interactor.TargetChanged -= OnTargetChanged;
                m_Interactor.TargetChanged += OnTargetChanged;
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
                m_Interactor.TargetChanged -= OnTargetChanged;
            }

            if (_gameStateService != null)
            {
                _gameStateService.StateChanged -= OnGameStateChanged;
            }
        }

        private void OnTargetChanged(IInteractable target)
        {
            RefreshView();
        }

        private void OnGameStateChanged(GameState oldState, GameState newState)
        {
            RefreshView();
        }

        private void RefreshView()
        {
            if (m_PromptRoot == null)
            {
                return;
            }

            bool canShow = (_gameStateService == null || _gameStateService.IsGameplayInputAllowed)
                           && m_Interactor != null
                           && m_Interactor.CurrentTarget != null;

            m_PromptRoot.SetActive(canShow);
            if (canShow && m_PromptLabel != null)
            {
                m_PromptLabel.text = $"[E] {m_Interactor.CurrentTarget.PromptText}";
            }
        }
    }
}
