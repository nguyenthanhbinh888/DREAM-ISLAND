using DreamIsland.Core;
using DreamIsland.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DreamIsland.UI
{
    /// <summary>
    /// Top-left HUD energy meter directly beneath HudGold, synchronized with EnergyService.
    /// </summary>
    public sealed class HudEnergyView : MonoBehaviour
    {
        private static readonly Color HighColor = new Color(0.28f, 0.72f, 0.42f, 1f);
        private static readonly Color MidColor = new Color(0.92f, 0.72f, 0.24f, 1f);
        private static readonly Color LowColor = new Color(0.86f, 0.36f, 0.30f, 1f);

        [SerializeField] private GameObject m_EnergyRoot;
        [SerializeField] private Image m_FillImage;
        [SerializeField] private TMP_Text m_EnergyLabel;

        private EnergyService _energyService;
        private GameStateService _gameStateService;

        public string DisplayedEnergyText => m_EnergyLabel != null ? m_EnergyLabel.text : string.Empty;

        public void Configure(GameObject energyRoot, Image fillImage, TMP_Text energyLabel)
        {
            m_EnergyRoot = energyRoot;
            m_FillImage = fillImage;
            m_EnergyLabel = energyLabel;
            RefreshView();
        }

        public void SetDependencies(EnergyService energyService, GameStateService gameStateService)
        {
            UnbindEvents();
            _energyService = energyService;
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

            if (_energyService != null)
            {
                _energyService.EnergyChanged -= OnEnergyChanged;
                _energyService.EnergyChanged += OnEnergyChanged;
            }

            if (_gameStateService != null)
            {
                _gameStateService.StateChanged -= OnStateChanged;
                _gameStateService.StateChanged += OnStateChanged;
            }
        }

        private void UnbindEvents()
        {
            if (_energyService != null) _energyService.EnergyChanged -= OnEnergyChanged;
            if (_gameStateService != null) _gameStateService.StateChanged -= OnStateChanged;
        }

        private void OnEnergyChanged(int _, int __) => RefreshView();
        private void OnStateChanged(GameState _, GameState __) => RefreshView();

        private void RefreshView()
        {
            if (m_EnergyRoot != null)
            {
                bool show = _gameStateService == null || _gameStateService.CurrentState != GameState.MainMenu;
                m_EnergyRoot.SetActive(show);
            }

            int current = _energyService != null ? _energyService.CurrentEnergy : EnergyService.DefaultMaxEnergy;
            int max = _energyService != null ? _energyService.MaxEnergy : EnergyService.DefaultMaxEnergy;
            float norm = max > 0 ? Mathf.Clamp01((float)current / max) : 1f;

            if (m_FillImage != null)
            {
                RectTransform fillRect = m_FillImage.rectTransform;
                fillRect.anchorMax = new Vector2(norm, 1f);
                m_FillImage.color = norm >= 0.50f ? HighColor : (norm >= 0.25f ? MidColor : LowColor);
            }

            if (m_EnergyLabel != null)
            {
                m_EnergyLabel.text = $"NL: {current}/{max}";
            }
        }
    }
}
