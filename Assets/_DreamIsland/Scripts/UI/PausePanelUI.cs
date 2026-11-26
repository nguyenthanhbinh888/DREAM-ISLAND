using DreamIsland.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DreamIsland.UI
{
    /// <summary>
    /// Controls the basic Pause UI panel synchronized with GameStateService.
    /// </summary>
    public sealed class PausePanelUI : MonoBehaviour
    {
        [SerializeField] private GameObject m_PanelRoot;
        [SerializeField] private Button m_ResumeButton;
        [SerializeField] private Button m_QuitButton;

        private GameStateService _gameStateService;

        public bool IsOpen => m_PanelRoot != null && m_PanelRoot.activeSelf;

        public void Configure(GameObject panelRoot, Button resumeButton, Button quitButton)
        {
            UnbindButtons();
            m_PanelRoot = panelRoot;
            m_ResumeButton = resumeButton;
            m_QuitButton = quitButton;
            BindButtons();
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
            BindButtons();
            if (_gameStateService != null)
            {
                _gameStateService.StateChanged -= OnGameStateChanged;
                _gameStateService.StateChanged += OnGameStateChanged;
            }

            RefreshView();
        }

        private void OnDisable()
        {
            UnbindButtons();
            if (_gameStateService != null)
            {
                _gameStateService.StateChanged -= OnGameStateChanged;
            }
        }

        private void BindButtons()
        {
            if (m_ResumeButton != null)
            {
                m_ResumeButton.onClick.RemoveListener(OnResumeClicked);
                m_ResumeButton.onClick.AddListener(OnResumeClicked);
            }

            if (m_QuitButton != null)
            {
                m_QuitButton.onClick.RemoveListener(OnQuitClicked);
                m_QuitButton.onClick.AddListener(OnQuitClicked);
            }
        }

        private void UnbindButtons()
        {
            if (m_ResumeButton != null)
            {
                m_ResumeButton.onClick.RemoveListener(OnResumeClicked);
            }

            if (m_QuitButton != null)
            {
                m_QuitButton.onClick.RemoveListener(OnQuitClicked);
            }
        }

        private void OnGameStateChanged(GameState oldState, GameState newState)
        {
            RefreshView();
        }

        private void RefreshView()
        {
            if (m_PanelRoot == null)
            {
                return;
            }

            bool paused = _gameStateService != null && _gameStateService.CurrentState == GameState.Paused;
            m_PanelRoot.SetActive(paused);
        }

        private void OnResumeClicked()
        {
            _gameStateService?.SetState(GameState.Playing);
        }

        private void OnQuitClicked()
        {
            Time.timeScale = 1f;
            Application.Quit();
        }
    }
}
