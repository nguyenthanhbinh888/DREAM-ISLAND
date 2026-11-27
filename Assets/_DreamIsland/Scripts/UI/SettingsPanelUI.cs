using System;
using DreamIsland.Audio;
using DreamIsland.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DreamIsland.UI
{
    /// <summary>
    /// Audio (Master/Music/SFX) and Display (Resolution/Fullscreen) settings panel usable in MainMenu and Game.
    /// </summary>
    public sealed class SettingsPanelUI : MonoBehaviour, IManagedPanel
    {
        [SerializeField] private GameObject m_PanelRoot;
        [SerializeField] private Slider m_MasterSlider;
        [SerializeField] private Slider m_MusicSlider;
        [SerializeField] private Slider m_SfxSlider;
        [SerializeField] private TMP_Text m_MasterValueLabel;
        [SerializeField] private TMP_Text m_MusicValueLabel;
        [SerializeField] private TMP_Text m_SfxValueLabel;
        [SerializeField] private Button m_ResolutionButton;
        [SerializeField] private TMP_Text m_ResolutionValueLabel;
        [SerializeField] private Toggle m_FullscreenToggle;
        [SerializeField] private Button m_ResetButton;
        [SerializeField] private Button m_SaveButton;
        [SerializeField] private Button m_CloseButton;
        [SerializeField] private TMP_Text m_StatusLabel;

        private SettingsService _settingsService;
        private GameStateService _gameStateService;
        private AudioService _audioService;
        private bool _openedFromPlayingState;

        public string PanelId => "settings";
        public bool IsOpen => m_PanelRoot != null && m_PanelRoot.activeSelf;

        public event Action Closed;

        public void Configure(
            GameObject panelRoot,
            Slider masterSlider,
            Slider musicSlider,
            Slider sfxSlider,
            TMP_Text masterValueLabel,
            TMP_Text musicValueLabel,
            TMP_Text sfxValueLabel,
            Button resolutionButton,
            TMP_Text resolutionValueLabel,
            Toggle fullscreenToggle,
            Button resetButton,
            Button saveButton,
            Button closeButton,
            TMP_Text statusLabel)
        {
            UnbindUi();
            m_PanelRoot = panelRoot;
            m_MasterSlider = masterSlider;
            m_MusicSlider = musicSlider;
            m_SfxSlider = sfxSlider;
            m_MasterValueLabel = masterValueLabel;
            m_MusicValueLabel = musicValueLabel;
            m_SfxValueLabel = sfxValueLabel;
            m_ResolutionButton = resolutionButton;
            m_ResolutionValueLabel = resolutionValueLabel;
            m_FullscreenToggle = fullscreenToggle;
            m_ResetButton = resetButton;
            m_SaveButton = saveButton;
            m_CloseButton = closeButton;
            m_StatusLabel = statusLabel;
            BindUi();

            if (m_PanelRoot != null)
            {
                m_PanelRoot.SetActive(false);
            }
        }

        public void SetDependencies(
            SettingsService settingsService,
            GameStateService gameStateService = null,
            AudioService audioService = null)
        {
            _settingsService = settingsService ?? SettingsService.Shared;
            _gameStateService = gameStateService;
            _audioService = audioService;
            RefreshView();
        }

        private void Awake()
        {
            if (_settingsService == null)
            {
                _settingsService = SettingsService.Shared;
            }
        }

        private void OnEnable()
        {
            BindUi();
            RefreshView();
        }

        private void OnDisable()
        {
            UnbindUi();
        }

        public void Open()
        {
            EnsureSettingsService();

            _openedFromPlayingState = _gameStateService != null &&
                                      _gameStateService.CurrentState == GameState.Playing;
            if (_openedFromPlayingState)
            {
                _gameStateService.SetState(GameState.PanelOpen);
            }

            if (m_PanelRoot != null)
            {
                m_PanelRoot.SetActive(true);
                m_PanelRoot.transform.SetAsLastSibling();
            }

            if (m_StatusLabel != null)
            {
                m_StatusLabel.text = string.Empty;
            }

            RefreshView();
        }

        public void Close()
        {
            bool wasOpen = IsOpen;
            EnsureSettingsService().Persist();

            if (m_PanelRoot != null)
            {
                m_PanelRoot.SetActive(false);
            }

            if (_openedFromPlayingState &&
                _gameStateService != null &&
                _gameStateService.CurrentState == GameState.PanelOpen)
            {
                _gameStateService.SetState(GameState.Playing);
            }

            _openedFromPlayingState = false;

            if (wasOpen)
            {
                Closed?.Invoke();
            }
        }

        public void RefreshView()
        {
            SettingsService service = EnsureSettingsService();
            SettingsData data = service.Current;

            if (m_MasterSlider != null) m_MasterSlider.SetValueWithoutNotify(data.masterVolume);
            if (m_MusicSlider != null) m_MusicSlider.SetValueWithoutNotify(data.musicVolume);
            if (m_SfxSlider != null) m_SfxSlider.SetValueWithoutNotify(data.sfxVolume);

            if (m_MasterValueLabel != null) m_MasterValueLabel.text = $"{Mathf.RoundToInt(data.masterVolume * 100f)}%";
            if (m_MusicValueLabel != null) m_MusicValueLabel.text = $"{Mathf.RoundToInt(data.musicVolume * 100f)}%";
            if (m_SfxValueLabel != null) m_SfxValueLabel.text = $"{Mathf.RoundToInt(data.sfxVolume * 100f)}%";

            if (m_ResolutionValueLabel != null)
            {
                ResolutionPreset preset = SettingsService.GetPreset(data.resolutionIndex);
                m_ResolutionValueLabel.text = preset.Label;
            }

            if (m_FullscreenToggle != null)
            {
                m_FullscreenToggle.SetIsOnWithoutNotify(data.fullscreen);
            }
        }

        private SettingsService EnsureSettingsService()
        {
            if (_settingsService == null)
            {
                _settingsService = SettingsService.Shared;
            }
            return _settingsService;
        }

        private void BindUi()
        {
            if (m_MasterSlider != null)
            {
                m_MasterSlider.onValueChanged.RemoveListener(HandleVolumeChanged);
                m_MasterSlider.onValueChanged.AddListener(HandleVolumeChanged);
            }

            if (m_MusicSlider != null)
            {
                m_MusicSlider.onValueChanged.RemoveListener(HandleVolumeChanged);
                m_MusicSlider.onValueChanged.AddListener(HandleVolumeChanged);
            }

            if (m_SfxSlider != null)
            {
                m_SfxSlider.onValueChanged.RemoveListener(HandleVolumeChanged);
                m_SfxSlider.onValueChanged.AddListener(HandleVolumeChanged);
            }

            if (m_ResolutionButton != null)
            {
                m_ResolutionButton.onClick.RemoveListener(HandleCycleResolutionClicked);
                m_ResolutionButton.onClick.AddListener(HandleCycleResolutionClicked);
            }

            if (m_FullscreenToggle != null)
            {
                m_FullscreenToggle.onValueChanged.RemoveListener(HandleFullscreenChanged);
                m_FullscreenToggle.onValueChanged.AddListener(HandleFullscreenChanged);
            }

            if (m_ResetButton != null)
            {
                m_ResetButton.onClick.RemoveListener(HandleResetClicked);
                m_ResetButton.onClick.AddListener(HandleResetClicked);
            }

            if (m_SaveButton != null)
            {
                m_SaveButton.onClick.RemoveListener(HandleSaveClicked);
                m_SaveButton.onClick.AddListener(HandleSaveClicked);
            }

            if (m_CloseButton != null)
            {
                m_CloseButton.onClick.RemoveListener(HandleCloseClicked);
                m_CloseButton.onClick.AddListener(HandleCloseClicked);
            }
        }

        private void UnbindUi()
        {
            if (m_MasterSlider != null) m_MasterSlider.onValueChanged.RemoveListener(HandleVolumeChanged);
            if (m_MusicSlider != null) m_MusicSlider.onValueChanged.RemoveListener(HandleVolumeChanged);
            if (m_SfxSlider != null) m_SfxSlider.onValueChanged.RemoveListener(HandleVolumeChanged);
            if (m_ResolutionButton != null) m_ResolutionButton.onClick.RemoveListener(HandleCycleResolutionClicked);
            if (m_FullscreenToggle != null) m_FullscreenToggle.onValueChanged.RemoveListener(HandleFullscreenChanged);
            if (m_ResetButton != null) m_ResetButton.onClick.RemoveListener(HandleResetClicked);
            if (m_SaveButton != null) m_SaveButton.onClick.RemoveListener(HandleSaveClicked);
            if (m_CloseButton != null) m_CloseButton.onClick.RemoveListener(HandleCloseClicked);
        }

        private void HandleVolumeChanged(float _)
        {
            SettingsService service = EnsureSettingsService();
            float master = m_MasterSlider != null ? m_MasterSlider.value : service.Current.masterVolume;
            float music = m_MusicSlider != null ? m_MusicSlider.value : service.Current.musicVolume;
            float sfx = m_SfxSlider != null ? m_SfxSlider.value : service.Current.sfxVolume;

            service.ApplyAudio(master, music, sfx, persist: false);
            RefreshView();
        }

        private void HandleCycleResolutionClicked()
        {
            _audioService?.PlaySfx(SoundCueId.UiClick);
            SettingsService service = EnsureSettingsService();
            int nextIndex = (service.Current.resolutionIndex + 1) % SettingsService.ResolutionPresets.Length;
            service.ApplyDisplay(nextIndex, service.Current.fullscreen, persist: false);
            RefreshView();
        }

        private void HandleFullscreenChanged(bool isFullscreen)
        {
            _audioService?.PlaySfx(SoundCueId.UiClick);
            SettingsService service = EnsureSettingsService();
            service.ApplyDisplay(service.Current.resolutionIndex, isFullscreen, persist: false);
            RefreshView();
        }

        private void HandleResetClicked()
        {
            _audioService?.PlaySfx(SoundCueId.UiClick);
            EnsureSettingsService().ResetToDefaults(persist: true);
            RefreshView();
            if (m_StatusLabel != null)
            {
                m_StatusLabel.text = "Đã khôi phục cài đặt mặc định!";
            }
        }

        private void HandleSaveClicked()
        {
            _audioService?.PlaySfx(SoundCueId.UiClick);
            bool saved = EnsureSettingsService().Persist();
            if (m_StatusLabel != null)
            {
                m_StatusLabel.text = saved ? "Đã lưu cài đặt!" : "Không thể lưu cài đặt.";
            }
        }

        private void HandleCloseClicked()
        {
            _audioService?.PlaySfx(SoundCueId.UiClick);
            Close();
        }
    }
}
