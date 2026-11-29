using System;
using DreamIsland.Audio;
using DreamIsland.Core;
using DreamIsland.Save;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DreamIsland.UI
{
    /// <summary>
    /// Controller for MainMenu.unity handling Continue availability, New Game overwrite confirm, Settings, Credits, and Exit.
    /// </summary>
    public sealed class MainMenuUI : MonoBehaviour
    {
        [SerializeField] private Button m_ContinueButton;
        [SerializeField] private TMP_Text m_ContinueStatusLabel;
        [SerializeField] private Button m_NewGameButton;
        [SerializeField] private Button m_SettingsButton;
        [SerializeField] private Button m_CreditsButton;
        [SerializeField] private Button m_ExitButton;

        [Header("Sub-Panels")]
        [SerializeField] private GameObject m_ConfirmNewGamePanel;
        [SerializeField] private Button m_ConfirmNewGameYesButton;
        [SerializeField] private Button m_ConfirmNewGameNoButton;
        [SerializeField] private SettingsPanelUI m_SettingsPanel;
        [SerializeField] private CreditsPanelUI m_CreditsPanel;
        [SerializeField] private AudioService m_AudioService;

        private ISaveRepository _saveRepository;
        private Action<string> _sceneLoaderOverride;

        public bool IsContinueInteractable => m_ContinueButton != null && m_ContinueButton.interactable;
        public bool IsConfirmPanelOpen => m_ConfirmNewGamePanel != null && m_ConfirmNewGamePanel.activeSelf;

        public void Configure(
            Button continueButton,
            TMP_Text continueStatusLabel,
            Button newGameButton,
            Button settingsButton,
            Button creditsButton,
            Button exitButton,
            GameObject confirmNewGamePanel,
            Button confirmYesButton,
            Button confirmNoButton,
            SettingsPanelUI settingsPanel,
            CreditsPanelUI creditsPanel,
            AudioService audioService = null)
        {
            UnbindUi();
            m_ContinueButton = continueButton;
            m_ContinueStatusLabel = continueStatusLabel;
            m_NewGameButton = newGameButton;
            m_SettingsButton = settingsButton;
            m_CreditsButton = creditsButton;
            m_ExitButton = exitButton;
            m_ConfirmNewGamePanel = confirmNewGamePanel;
            m_ConfirmNewGameYesButton = confirmYesButton;
            m_ConfirmNewGameNoButton = confirmNoButton;
            m_SettingsPanel = settingsPanel;
            m_CreditsPanel = creditsPanel;
            m_AudioService = audioService;
            BindUi();
        }

        public void OverrideSaveRepository(ISaveRepository repository)
        {
            _saveRepository = repository;
            RefreshContinueButton();
        }

        public void OverrideSceneLoader(Action<string> sceneLoader)
        {
            _sceneLoaderOverride = sceneLoader;
        }

        private void Awake()
        {
            Time.timeScale = 1f;
            if (_saveRepository == null)
            {
                _saveRepository = new JsonSaveRepository(SceneFlowController.DefaultSavePathOverride);
            }

            if (m_AudioService == null)
            {
                m_AudioService = FindAnyObjectByType<AudioService>(FindObjectsInactive.Include);
            }

            m_AudioService?.SetSettingsService(SettingsService.Shared);
            m_SettingsPanel?.SetDependencies(SettingsService.Shared, null, m_AudioService);
            m_CreditsPanel?.SetAudioService(m_AudioService);
        }

        private void OnEnable()
        {
            BindUi();
        }

        private void Start()
        {
            CloseSubPanels();
            RefreshContinueButton();
        }

        private void OnDisable()
        {
            UnbindUi();
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                HandleEscapePressed();
            }
        }

        public void RefreshContinueButton()
        {
            bool hasSave = _saveRepository != null && _saveRepository.Exists();
            if (m_ContinueButton != null)
            {
                m_ContinueButton.interactable = hasSave;
            }

            if (m_ContinueStatusLabel != null)
            {
                m_ContinueStatusLabel.text = hasSave
                    ? "Đã tìm thấy bản lưu sẵn sàng"
                    : "Chưa có dữ liệu lưu";
            }
        }

        public bool HandleEscapePressed()
        {
            if (m_SettingsPanel != null && m_SettingsPanel.IsOpen)
            {
                m_SettingsPanel.Close();
                return true;
            }

            if (m_CreditsPanel != null && m_CreditsPanel.IsOpen)
            {
                m_CreditsPanel.Close();
                return true;
            }

            if (IsConfirmPanelOpen)
            {
                m_ConfirmNewGamePanel.SetActive(false);
                return true;
            }

            return false;
        }

        private void BindUi()
        {
            if (m_ContinueButton != null)
            {
                m_ContinueButton.onClick.RemoveListener(HandleContinueClicked);
                m_ContinueButton.onClick.AddListener(HandleContinueClicked);
            }

            if (m_NewGameButton != null)
            {
                m_NewGameButton.onClick.RemoveListener(HandleNewGameClicked);
                m_NewGameButton.onClick.AddListener(HandleNewGameClicked);
            }

            if (m_SettingsButton != null)
            {
                m_SettingsButton.onClick.RemoveListener(HandleSettingsClicked);
                m_SettingsButton.onClick.AddListener(HandleSettingsClicked);
            }

            if (m_CreditsButton != null)
            {
                m_CreditsButton.onClick.RemoveListener(HandleCreditsClicked);
                m_CreditsButton.onClick.AddListener(HandleCreditsClicked);
            }

            if (m_ExitButton != null)
            {
                m_ExitButton.onClick.RemoveListener(HandleExitClicked);
                m_ExitButton.onClick.AddListener(HandleExitClicked);
            }

            if (m_ConfirmNewGameYesButton != null)
            {
                m_ConfirmNewGameYesButton.onClick.RemoveListener(HandleConfirmNewGameYesClicked);
                m_ConfirmNewGameYesButton.onClick.AddListener(HandleConfirmNewGameYesClicked);
            }

            if (m_ConfirmNewGameNoButton != null)
            {
                m_ConfirmNewGameNoButton.onClick.RemoveListener(HandleConfirmNewGameNoClicked);
                m_ConfirmNewGameNoButton.onClick.AddListener(HandleConfirmNewGameNoClicked);
            }
        }

        private void UnbindUi()
        {
            if (m_ContinueButton != null) m_ContinueButton.onClick.RemoveListener(HandleContinueClicked);
            if (m_NewGameButton != null) m_NewGameButton.onClick.RemoveListener(HandleNewGameClicked);
            if (m_SettingsButton != null) m_SettingsButton.onClick.RemoveListener(HandleSettingsClicked);
            if (m_CreditsButton != null) m_CreditsButton.onClick.RemoveListener(HandleCreditsClicked);
            if (m_ExitButton != null) m_ExitButton.onClick.RemoveListener(HandleExitClicked);
            if (m_ConfirmNewGameYesButton != null) m_ConfirmNewGameYesButton.onClick.RemoveListener(HandleConfirmNewGameYesClicked);
            if (m_ConfirmNewGameNoButton != null) m_ConfirmNewGameNoButton.onClick.RemoveListener(HandleConfirmNewGameNoClicked);
        }

        private void CloseSubPanels()
        {
            if (m_ConfirmNewGamePanel != null) m_ConfirmNewGamePanel.SetActive(false);
            if (m_SettingsPanel != null && m_SettingsPanel.IsOpen) m_SettingsPanel.Close();
            if (m_CreditsPanel != null && m_CreditsPanel.IsOpen) m_CreditsPanel.Close();
        }

        private void HandleContinueClicked()
        {
            m_AudioService?.PlaySfx(SoundCueId.UiClick);
            if (_saveRepository == null || !_saveRepository.Exists())
            {
                RefreshContinueButton();
                return;
            }

            if (!_saveRepository.TryLoad(out _, out string loadNote))
            {
                if (m_ContinueStatusLabel != null)
                {
                    m_ContinueStatusLabel.text = string.IsNullOrWhiteSpace(loadNote)
                        ? "Không thể đọc dữ liệu lưu (hỏng cấu trúc). Hãy chọn Chơi mới."
                        : loadNote;
                    m_ContinueStatusLabel.color = new Color(0.76f, 0.22f, 0.20f, 1f);
                }
                return;
            }

            SceneFlowController.TryContinueGame(_saveRepository, _sceneLoaderOverride);
        }

        private void HandleNewGameClicked()
        {
            m_AudioService?.PlaySfx(SoundCueId.UiClick);
            bool hasSave = _saveRepository != null && _saveRepository.Exists();
            if (hasSave && m_ConfirmNewGamePanel != null)
            {
                CloseSubPanels();
                m_ConfirmNewGamePanel.SetActive(true);
                m_ConfirmNewGamePanel.transform.SetAsLastSibling();
                return;
            }

            SceneFlowController.StartNewGame(_saveRepository, clearSaveIfRequested: false, _sceneLoaderOverride);
        }

        private void HandleConfirmNewGameYesClicked()
        {
            m_AudioService?.PlaySfx(SoundCueId.UiClick);
            if (m_ConfirmNewGamePanel != null)
            {
                m_ConfirmNewGamePanel.SetActive(false);
            }

            SceneFlowController.StartNewGame(_saveRepository, clearSaveIfRequested: true, _sceneLoaderOverride);
        }

        private void HandleConfirmNewGameNoClicked()
        {
            m_AudioService?.PlaySfx(SoundCueId.UiClick);
            if (m_ConfirmNewGamePanel != null)
            {
                m_ConfirmNewGamePanel.SetActive(false);
            }
        }

        private void HandleSettingsClicked()
        {
            m_AudioService?.PlaySfx(SoundCueId.UiClick);
            CloseSubPanels();
            m_SettingsPanel?.Open();
        }

        private void HandleCreditsClicked()
        {
            m_AudioService?.PlaySfx(SoundCueId.UiClick);
            CloseSubPanels();
            m_CreditsPanel?.Open();
        }

        private void HandleExitClicked()
        {
            m_AudioService?.PlaySfx(SoundCueId.UiClick);
            SceneFlowController.QuitGame();
        }
    }
}
