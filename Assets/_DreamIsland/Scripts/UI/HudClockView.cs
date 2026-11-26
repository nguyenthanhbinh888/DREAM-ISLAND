using DreamIsland.Core;
using DreamIsland.TimeSystem;
using TMPro;
using UnityEngine;

namespace DreamIsland.UI
{
    /// <summary>
    /// Top-left HUD readout displaying current in-game Day and Hour:Minute from GameClock.
    /// </summary>
    public sealed class HudClockView : MonoBehaviour
    {
        [SerializeField] private GameObject m_ClockRoot;
        [SerializeField] private TMP_Text m_ClockLabel;

        private GameClock _clock;
        private GameStateService _gameStateService;

        public string DisplayedText => m_ClockLabel != null ? m_ClockLabel.text : string.Empty;

        public void Configure(GameObject clockRoot, TMP_Text clockLabel)
        {
            m_ClockRoot = clockRoot;
            m_ClockLabel = clockLabel;
            RefreshView();
        }

        public void SetDependencies(GameClock clock, GameStateService gameStateService)
        {
            UnbindEvents();
            _clock = clock;
            _gameStateService = gameStateService;
            BindEvents();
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
            if (!isActiveAndEnabled)
            {
                return;
            }

            if (_clock != null)
            {
                _clock.TimeChanged -= OnTimeChanged;
                _clock.TimeChanged += OnTimeChanged;
            }

            if (_gameStateService != null)
            {
                _gameStateService.StateChanged -= OnStateChanged;
                _gameStateService.StateChanged += OnStateChanged;
            }
        }

        private void UnbindEvents()
        {
            if (_clock != null)
            {
                _clock.TimeChanged -= OnTimeChanged;
            }

            if (_gameStateService != null)
            {
                _gameStateService.StateChanged -= OnStateChanged;
            }
        }

        private void OnTimeChanged(int _, int __, int ___) => RefreshView();
        private void OnStateChanged(GameState _, GameState __) => RefreshView();

        private void RefreshView()
        {
            if (m_ClockRoot != null)
            {
                bool show = _gameStateService == null || _gameStateService.CurrentState != GameState.MainMenu;
                m_ClockRoot.SetActive(show);
            }

            if (m_ClockLabel != null && _clock != null)
            {
                m_ClockLabel.text = _clock.FormatDisplayText();
            }
        }
    }
}
