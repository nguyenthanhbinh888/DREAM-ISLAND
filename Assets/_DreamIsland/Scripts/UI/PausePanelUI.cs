using DreamIsland.Core;
using DreamIsland.Save;
using UnityEngine;
using UnityEngine.UI;

namespace DreamIsland.UI
{
    /// <summary>
    /// Controls the Pause UI panel synchronized with GameStateService and manual Save/Load triggers.
    /// </summary>
    public sealed class PausePanelUI : MonoBehaviour
    {
        [SerializeField] private GameObject m_PanelRoot;
        [SerializeField] private Button m_ResumeButton;
        [SerializeField] private Button m_SaveButton;
        [SerializeField] private Button m_LoadButton;
        [SerializeField] private Button m_QuitButton;

        private GameStateService _gameStateService;
        private SaveService _saveService;

        public bool IsOpen => m_PanelRoot != null && m_PanelRoot.activeSelf;

        public void Configure(GameObject panelRoot, Button resumeButton, Button quitButton)
        {
            Configure(panelRoot, resumeButton, null, null, quitButton);
        }

        public void Configure(
            GameObject panelRoot,
            Button resumeButton,
            Button saveButton,
            Button loadButton,
            Button quitButton)
        {
            UnbindButtons();
            m_PanelRoot = panelRoot;
            m_ResumeButton = resumeButton;
            m_SaveButton = saveButton;
            m_LoadButton = loadButton;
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

        public void SetSaveService(SaveService saveService)
        {
            _saveService = saveService;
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
            BindButton(m_ResumeButton, OnResumeClicked);
            BindButton(m_SaveButton, OnSaveClicked);
            BindButton(m_LoadButton, OnLoadClicked);
            BindButton(m_QuitButton, OnQuitClicked);
        }

        private void UnbindButtons()
        {
            UnbindButton(m_ResumeButton, OnResumeClicked);
            UnbindButton(m_SaveButton, OnSaveClicked);
            UnbindButton(m_LoadButton, OnLoadClicked);
            UnbindButton(m_QuitButton, OnQuitClicked);
        }

        private static void BindButton(Button button, UnityEngine.Events.UnityAction handler)
        {
            if (button == null) return;
            button.onClick.RemoveListener(handler);
            button.onClick.AddListener(handler);
        }

        private static void UnbindButton(Button button, UnityEngine.Events.UnityAction handler)
        {
            if (button != null)
            {
                button.onClick.RemoveListener(handler);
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

            if (m_SaveButton != null)
            {
                m_SaveButton.interactable = _saveService != null;
            }

            if (m_LoadButton != null)
            {
                m_LoadButton.interactable = _saveService != null && _saveService.HasSaveFile;
            }
        }

        private void OnResumeClicked()
        {
            _gameStateService?.SetState(GameState.Playing);
        }

        private void OnSaveClicked()
        {
            _saveService?.SaveGame(out _);
            RefreshView();
        }

        private void OnLoadClicked()
        {
            if (_saveService != null && _saveService.LoadGame(out _))
            {
                _gameStateService?.SetState(GameState.Playing);
            }
            else
            {
                RefreshView();
            }
        }

        private void OnQuitClicked()
        {
            Time.timeScale = 1f;
            Application.Quit();
        }
    }
}
