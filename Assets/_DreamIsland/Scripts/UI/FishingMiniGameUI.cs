using System;
using DreamIsland.Audio;
using DreamIsland.Core;
using DreamIsland.TimeSystem;
using DreamIsland.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DreamIsland.Fishing
{
    /// <summary>
    /// Simple cozy timing-bar fishing mini-game panel (`Space` / Button to hook, `Esc` to cancel cleanly).
    /// </summary>
    public sealed class FishingMiniGameUI : MonoBehaviour, IManagedPanel
    {
        [SerializeField] private GameObject m_PanelRoot;
        [SerializeField] private RectTransform m_BarTrackRect;
        [SerializeField] private RectTransform m_TargetZoneRect;
        [SerializeField] private RectTransform m_CursorRect;
        [SerializeField] private TMP_Text m_StatusLabel;
        [SerializeField] private Button m_CatchButton;
        [SerializeField] private Button m_CancelButton;
        [SerializeField] private float m_CursorSpeed = 1.15f;

        private FishingService _fishingService;
        private GameStateService _gameStateService;
        private GameClock _gameClock;
        private AudioService _audioService;
        private FishingSpot _activeSpot;

        private float _cursorPhase;
        private float _targetCenter01 = 0.5f;
        private float _targetWidth01 = 0.30f;

        public string PanelId => "fishing_minigame";
        public bool IsOpen => m_PanelRoot != null && m_PanelRoot.activeSelf;
        public float CurrentCursor01 { get; private set; } = 0.5f;
        public FishingCatchResult LastResult { get; private set; }

        public event Action<string, bool> FishingResultToast;
        public event Action Closed;

        public void Configure(
            GameObject panelRoot,
            RectTransform barTrackRect,
            RectTransform targetZoneRect,
            RectTransform cursorRect,
            TMP_Text statusLabel,
            Button catchButton,
            Button cancelButton)
        {
            UnbindUi();
            m_PanelRoot = panelRoot;
            m_BarTrackRect = barTrackRect;
            m_TargetZoneRect = targetZoneRect;
            m_CursorRect = cursorRect;
            m_StatusLabel = statusLabel;
            m_CatchButton = catchButton;
            m_CancelButton = cancelButton;
            BindUi();

            if (m_PanelRoot != null)
            {
                m_PanelRoot.SetActive(false);
            }
        }

        public void SetDependencies(
            FishingService fishingService,
            GameStateService gameStateService,
            GameClock gameClock,
            AudioService audioService = null)
        {
            _fishingService = fishingService;
            _gameStateService = gameStateService;
            _gameClock = gameClock;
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

        private void Update()
        {
            if (!IsOpen)
            {
                return;
            }

            _cursorPhase += Time.unscaledDeltaTime * m_CursorSpeed;
            CurrentCursor01 = Mathf.PingPong(_cursorPhase, 1f);
            UpdateBarVisuals();

            Keyboard kb = Keyboard.current;
            if (kb != null && kb.spaceKey.wasPressedThisFrame)
            {
                AttemptCatch();
            }
        }

        public void OpenForSpot(FishingSpot spot)
        {
            _activeSpot = spot;
            _targetCenter01 = 0.5f;
            _targetWidth01 = 0.32f;
            _cursorPhase = 0.25f;
            CurrentCursor01 = 0.25f;

            if (m_StatusLabel != null)
            {
                m_StatusLabel.text = "Bấm [Giật cần!] hoặc [Space] khi kim vào vùng xanh!";
            }

            Open();
            UpdateBarVisuals();
        }

        public void Open()
        {
            if (_gameStateService != null && _gameStateService.CurrentState == GameState.Paused)
            {
                return;
            }

            if (m_PanelRoot != null)
            {
                m_PanelRoot.SetActive(true);
                m_PanelRoot.transform.SetAsLastSibling();
            }

            _gameStateService?.SetState(GameState.PanelOpen);
        }

        public void Close()
        {
            bool wasOpen = IsOpen;
            if (m_PanelRoot != null)
            {
                m_PanelRoot.SetActive(false);
            }

            _activeSpot = null;
            if (_gameStateService != null && _gameStateService.CurrentState == GameState.PanelOpen)
            {
                _gameStateService.SetState(GameState.Playing);
            }

            if (wasOpen)
            {
                Closed?.Invoke();
            }
        }

        public FishingCatchResult AttemptCatch(float? forcedCursorPos01 = null)
        {
            if (_fishingService == null)
            {
                return FishingCatchResult.Fail("Hệ thống câu cá chưa sẵn sàng.");
            }

            float cursor = forcedCursorPos01 ?? CurrentCursor01;
            string locTag = _activeSpot != null ? _activeSpot.LocationTag : "shore";
            float hour = _gameClock != null ? _gameClock.CurrentHourFloat : 10f;

            LastResult = _fishingService.ResolveTimingAttempt(cursor, _targetCenter01, _targetWidth01, locTag, hour);
            _audioService?.PlaySfx(SoundCueId.FishSplash);
            FishingResultToast?.Invoke(LastResult.Message, LastResult.Succeeded);

            Close();
            return LastResult;
        }

        private void UpdateBarVisuals()
        {
            if (m_BarTrackRect == null) return;
            float width = m_BarTrackRect.rect.width > 10f ? m_BarTrackRect.rect.width : 420f;

            if (m_TargetZoneRect != null)
            {
                float zoneWidth = width * _targetWidth01;
                float zoneX = Mathf.Lerp(-width * 0.5f, width * 0.5f, _targetCenter01);
                m_TargetZoneRect.sizeDelta = new Vector2(zoneWidth, m_TargetZoneRect.sizeDelta.y);
                m_TargetZoneRect.anchoredPosition = new Vector2(zoneX, 0f);
            }

            if (m_CursorRect != null)
            {
                float cursorX = Mathf.Lerp(-width * 0.5f, width * 0.5f, CurrentCursor01);
                m_CursorRect.anchoredPosition = new Vector2(cursorX, 0f);
            }
        }

        private void BindUi()
        {
            if (m_CatchButton != null)
            {
                m_CatchButton.onClick.RemoveListener(HandleCatchClicked);
                m_CatchButton.onClick.AddListener(HandleCatchClicked);
            }

            if (m_CancelButton != null)
            {
                m_CancelButton.onClick.RemoveListener(HandleCancelClicked);
                m_CancelButton.onClick.AddListener(HandleCancelClicked);
            }
        }

        private void UnbindUi()
        {
            if (m_CatchButton != null) m_CatchButton.onClick.RemoveListener(HandleCatchClicked);
            if (m_CancelButton != null) m_CancelButton.onClick.RemoveListener(HandleCancelClicked);
        }

        private void HandleCatchClicked()
        {
            AttemptCatch();
        }

        private void HandleCancelClicked()
        {
            _audioService?.PlaySfx(SoundCueId.UiClick);
            Close();
        }
    }
}
