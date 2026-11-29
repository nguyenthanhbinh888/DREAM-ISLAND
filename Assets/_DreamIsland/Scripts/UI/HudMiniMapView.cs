using System;
using DreamIsland.Core;
using DreamIsland.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DreamIsland.UI
{
    /// <summary>
    /// Compact top-right live MiniMap widget displaying real-time player/NPC pins,
    /// bridge unlock state, and clicking opens the full MapPanel [M].
    /// </summary>
    public sealed class HudMiniMapView : MonoBehaviour
    {
        private static readonly Color UnlockedMeadowColor = new Color(0.62f, 0.85f, 0.56f, 1f);
        private static readonly Color LockedMeadowColor = new Color(0.80f, 0.77f, 0.71f, 1f);
        private static readonly Color UnlockedBridgeColor = new Color(0.76f, 0.54f, 0.34f, 1f);
        private static readonly Color LockedBridgeColor = new Color(0.74f, 0.34f, 0.30f, 1f);

        [SerializeField] private GameObject m_MiniMapRoot;
        [SerializeField] private RectTransform m_SurfaceRect;
        [SerializeField] private RectTransform m_PlayerPinRect;
        [SerializeField] private RectTransform m_BacBaPinRect;
        [SerializeField] private RectTransform m_BeMayPinRect;
        [SerializeField] private Image m_MeadowZoneImage;
        [SerializeField] private Image m_BridgeIndicator;
        [SerializeField] private TMP_Text m_AreaLabel;
        [SerializeField] private Button m_OpenMapButton;

        private Transform _playerTransform;
        private Transform _bacBaTransform;
        private Transform _beMayTransform;
        private AreaGate _meadowGate;
        private IslandBounds2D _islandBounds;
        private GameStateService _gameStateService;
        private Action _openMapCallback;

        public bool IsVisible => m_MiniMapRoot != null && m_MiniMapRoot.activeInHierarchy;
        public Vector2 PlayerPinAnchoredPos => m_PlayerPinRect != null ? m_PlayerPinRect.anchoredPosition : Vector2.zero;
        public Button OpenMapButton => m_OpenMapButton;
        public string DisplayedAreaText => m_AreaLabel != null ? m_AreaLabel.text : string.Empty;

        public void Configure(
            GameObject miniMapRoot,
            RectTransform surfaceRect,
            RectTransform playerPinRect,
            RectTransform bacBaPinRect,
            RectTransform beMayPinRect,
            Image meadowZoneImage,
            Image bridgeIndicator,
            TMP_Text areaLabel,
            Button openMapButton)
        {
            UnbindUi();
            m_MiniMapRoot = miniMapRoot;
            m_SurfaceRect = surfaceRect;
            m_PlayerPinRect = playerPinRect;
            m_BacBaPinRect = bacBaPinRect;
            m_BeMayPinRect = beMayPinRect;
            m_MeadowZoneImage = meadowZoneImage;
            m_BridgeIndicator = bridgeIndicator;
            m_AreaLabel = areaLabel;
            m_OpenMapButton = openMapButton;
            BindUi();
            RefreshView();
        }

        public void SetDependencies(
            Transform playerTransform,
            Transform bacBaTransform,
            Transform beMayTransform,
            AreaGate meadowGate,
            IslandBounds2D islandBounds,
            GameStateService gameStateService,
            Action openMapCallback)
        {
            UnbindDomain();
            _playerTransform = playerTransform;
            _bacBaTransform = bacBaTransform;
            _beMayTransform = beMayTransform;
            _meadowGate = meadowGate;
            _islandBounds = islandBounds;
            _gameStateService = gameStateService;
            _openMapCallback = openMapCallback;
            BindDomain();
            RefreshView();
        }

        private void OnEnable()
        {
            BindUi();
            BindDomain();
            RefreshView();
        }

        private void OnDisable()
        {
            UnbindUi();
            UnbindDomain();
        }

        private void Update()
        {
            if (IsVisible)
            {
                RefreshPinsAndArea();
            }
        }

        public void RefreshView()
        {
            if (m_MiniMapRoot != null)
            {
                bool show = _gameStateService == null || _gameStateService.CurrentState != GameState.MainMenu;
                m_MiniMapRoot.SetActive(show);
            }

            RefreshPinsAndArea();
        }

        private void RefreshPinsAndArea()
        {
            bool meadowUnlocked = _meadowGate != null && _meadowGate.IsUnlocked;
            if (m_MeadowZoneImage != null)
            {
                m_MeadowZoneImage.color = meadowUnlocked ? UnlockedMeadowColor : LockedMeadowColor;
            }

            if (m_BridgeIndicator != null)
            {
                m_BridgeIndicator.color = meadowUnlocked ? UnlockedBridgeColor : LockedBridgeColor;
            }

            Vector2 playerPos = _playerTransform != null ? (Vector2)_playerTransform.position : Vector2.zero;
            if (m_AreaLabel != null)
            {
                string area = playerPos.x >= 11.5f ? "Meadow Farm" : "Home Cove";
                m_AreaLabel.text = $"{area} [M]";
            }

            if (m_SurfaceRect == null) return;
            Bounds bounds = _islandBounds != null
                ? _islandBounds.WorldBounds
                : new Bounds(new Vector3(6f, 0f, 0f), new Vector3(40f, 20f, 0f));

            UpdatePin(_playerTransform, m_PlayerPinRect, bounds);
            UpdatePin(_bacBaTransform, m_BacBaPinRect, bounds);
            UpdatePin(_beMayTransform, m_BeMayPinRect, bounds);
        }

        private void UpdatePin(Transform target, RectTransform pinRect, Bounds bounds)
        {
            if (pinRect == null) return;
            if (target == null)
            {
                pinRect.gameObject.SetActive(false);
                return;
            }

            pinRect.gameObject.SetActive(true);
            Vector2 worldPos = target.position;
            float nx = Mathf.InverseLerp(bounds.min.x, bounds.max.x, worldPos.x);
            float ny = Mathf.InverseLerp(bounds.min.y, bounds.max.y, worldPos.y);

            Rect surface = m_SurfaceRect.rect;
            float halfW = surface.width > 1f ? surface.width * 0.44f : 82f;
            float halfH = surface.height > 1f ? surface.height * 0.40f : 32f;
            pinRect.anchoredPosition = new Vector2(Mathf.Lerp(-halfW, halfW, nx), Mathf.Lerp(-halfH, halfH, ny));
        }

        private void BindUi()
        {
            if (m_OpenMapButton != null)
            {
                m_OpenMapButton.onClick.RemoveListener(HandleOpenClicked);
                m_OpenMapButton.onClick.AddListener(HandleOpenClicked);
            }
        }

        private void UnbindUi()
        {
            if (m_OpenMapButton != null)
            {
                m_OpenMapButton.onClick.RemoveListener(HandleOpenClicked);
            }
        }

        private void BindDomain()
        {
            if (!isActiveAndEnabled) return;
            if (_gameStateService != null)
            {
                _gameStateService.StateChanged -= OnStateChanged;
                _gameStateService.StateChanged += OnStateChanged;
            }
        }

        private void UnbindDomain()
        {
            if (_gameStateService != null)
            {
                _gameStateService.StateChanged -= OnStateChanged;
            }
        }

        private void OnStateChanged(GameState _, GameState __) => RefreshView();
        private void HandleOpenClicked() => _openMapCallback?.Invoke();
    }
}
