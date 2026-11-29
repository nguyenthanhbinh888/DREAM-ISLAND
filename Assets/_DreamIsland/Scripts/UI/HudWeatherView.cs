using DreamIsland.Core;
using DreamIsland.TimeSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DreamIsland.UI
{
    /// <summary>
    /// Top-left HUD weather badge showing live Sunny / Rainy status beside HudClock.
    /// </summary>
    public sealed class HudWeatherView : MonoBehaviour
    {
        [SerializeField] private GameObject m_WeatherRoot;
        [SerializeField] private Image m_WeatherIcon;
        [SerializeField] private TMP_Text m_WeatherLabel;
        [SerializeField] private Sprite m_SunSprite;
        [SerializeField] private Sprite m_RainSprite;

        private WeatherService _weatherService;
        private GameStateService _gameStateService;

        public string DisplayedWeatherText => m_WeatherLabel != null ? m_WeatherLabel.text : string.Empty;

        public void Configure(
            GameObject weatherRoot,
            Image weatherIcon,
            TMP_Text weatherLabel,
            Sprite sunSprite,
            Sprite rainSprite)
        {
            m_WeatherRoot = weatherRoot;
            m_WeatherIcon = weatherIcon;
            m_WeatherLabel = weatherLabel;
            m_SunSprite = sunSprite;
            m_RainSprite = rainSprite;
            RefreshView();
        }

        public void SetDependencies(WeatherService weatherService, GameStateService gameStateService)
        {
            UnbindEvents();
            _weatherService = weatherService;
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
            if (!isActiveAndEnabled) return;

            if (_weatherService != null)
            {
                _weatherService.WeatherChanged -= OnWeatherChanged;
                _weatherService.WeatherChanged += OnWeatherChanged;
            }

            if (_gameStateService != null)
            {
                _gameStateService.StateChanged -= OnStateChanged;
                _gameStateService.StateChanged += OnStateChanged;
            }
        }

        private void UnbindEvents()
        {
            if (_weatherService != null) _weatherService.WeatherChanged -= OnWeatherChanged;
            if (_gameStateService != null) _gameStateService.StateChanged -= OnStateChanged;
        }

        private void OnWeatherChanged(WeatherType _) => RefreshView();
        private void OnStateChanged(GameState _, GameState __) => RefreshView();

        private void RefreshView()
        {
            if (m_WeatherRoot != null)
            {
                bool show = _gameStateService == null || _gameStateService.CurrentState != GameState.MainMenu;
                m_WeatherRoot.SetActive(show);
            }

            bool isRainy = _weatherService != null && _weatherService.IsRainy;
            if (m_WeatherIcon != null)
            {
                m_WeatherIcon.sprite = isRainy ? m_RainSprite : m_SunSprite;
                m_WeatherIcon.enabled = m_WeatherIcon.sprite != null;
            }

            if (m_WeatherLabel != null)
            {
                m_WeatherLabel.text = _weatherService != null ? _weatherService.GetDisplayLabel() : "Nắng đẹp";
            }
        }
    }
}
