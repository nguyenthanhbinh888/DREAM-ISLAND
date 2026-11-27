using System;
using DreamIsland.Audio;
using DreamIsland.Core;
using DreamIsland.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DreamIsland.UI
{
    /// <summary>
    /// Island World Map panel (`M`) showing Home Cove, Meadow Farm unlock status, and live player position.
    /// </summary>
    public sealed class MapPanelUI : MonoBehaviour, IManagedPanel
    {
        private static readonly Color UnlockedColor = new Color(0.76f, 0.90f, 0.72f, 1f);
        private static readonly Color LockedColor = new Color(0.84f, 0.80f, 0.75f, 1f);

        [SerializeField] private GameObject m_PanelRoot;
        [SerializeField] private RectTransform m_MapSurfaceRect;
        [SerializeField] private RectTransform m_PlayerPinRect;
        [SerializeField] private Image m_MeadowZoneImage;
        [SerializeField] private TMP_Text m_HomeStatusLabel;
        [SerializeField] private TMP_Text m_MeadowStatusLabel;
        [SerializeField] private TMP_Text m_CoordsLabel;
        [SerializeField] private Button m_CloseButton;

        private Transform _playerTransform;
        private AreaGate _meadowGate;
        private IslandBounds2D _islandBounds;
        private GameStateService _gameStateService;
        private AudioService _audioService;

        public string PanelId => "map";
        public bool IsOpen => m_PanelRoot != null && m_PanelRoot.activeSelf;

        public event Action Closed;

        public void Configure(
            GameObject panelRoot,
            RectTransform mapSurfaceRect,
            RectTransform playerPinRect,
            Image meadowZoneImage,
            TMP_Text homeStatusLabel,
            TMP_Text meadowStatusLabel,
            TMP_Text coordsLabel,
            Button closeButton)
        {
            UnbindUi();
            m_PanelRoot = panelRoot;
            m_MapSurfaceRect = mapSurfaceRect;
            m_PlayerPinRect = playerPinRect;
            m_MeadowZoneImage = meadowZoneImage;
            m_HomeStatusLabel = homeStatusLabel;
            m_MeadowStatusLabel = meadowStatusLabel;
            m_CoordsLabel = coordsLabel;
            m_CloseButton = closeButton;
            BindUi();

            if (m_PanelRoot != null)
            {
                m_PanelRoot.SetActive(false);
            }
        }

        public void SetDependencies(
            Transform playerTransform,
            AreaGate meadowGate,
            IslandBounds2D islandBounds,
            GameStateService gameStateService,
            AudioService audioService = null)
        {
            _playerTransform = playerTransform;
            _meadowGate = meadowGate;
            _islandBounds = islandBounds;
            _gameStateService = gameStateService;
            _audioService = audioService;
            RefreshView();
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
            if (IsOpen)
            {
                RefreshView();
            }
        }

        public void Open()
        {
            if (m_PanelRoot != null)
            {
                m_PanelRoot.SetActive(true);
                m_PanelRoot.transform.SetAsLastSibling();
            }

            if (_gameStateService != null && _gameStateService.CurrentState == GameState.Playing)
            {
                _gameStateService.SetState(GameState.PanelOpen);
            }

            RefreshView();
        }

        public void Close()
        {
            bool wasOpen = IsOpen;
            if (m_PanelRoot != null)
            {
                m_PanelRoot.SetActive(false);
            }

            if (_gameStateService != null && _gameStateService.CurrentState == GameState.PanelOpen)
            {
                _gameStateService.SetState(GameState.Playing);
            }

            if (wasOpen)
            {
                Closed?.Invoke();
            }
        }

        public void RefreshView()
        {
            bool meadowUnlocked = _meadowGate != null && _meadowGate.IsUnlocked;

            if (m_HomeStatusLabel != null)
            {
                m_HomeStatusLabel.text = "Home Cove\nĐã mở khóa";
            }

            if (m_MeadowStatusLabel != null)
            {
                m_MeadowStatusLabel.text = meadowUnlocked
                    ? "Meadow Farm\nĐã mở khóa"
                    : "Meadow Farm\nChưa mở (Khôi phục cầu)";
            }

            if (m_MeadowZoneImage != null)
            {
                m_MeadowZoneImage.color = meadowUnlocked ? UnlockedColor : LockedColor;
            }

            Vector2 playerPos = _playerTransform != null ? (Vector2)_playerTransform.position : Vector2.zero;
            if (m_CoordsLabel != null)
            {
                string areaName = playerPos.x >= 11.5f ? "Meadow Farm" : "Home Cove";
                m_CoordsLabel.text = $"Vị trí hiện tại: {areaName}  ({playerPos.x:0.0}, {playerPos.y:0.0})";
            }

            if (m_MapSurfaceRect != null && m_PlayerPinRect != null)
            {
                Bounds bounds = _islandBounds != null
                    ? _islandBounds.WorldBounds
                    : new Bounds(new Vector3(6f, 0f, 0f), new Vector3(40f, 20f, 0f));

                float nx = Mathf.InverseLerp(bounds.min.x, bounds.max.x, playerPos.x);
                float ny = Mathf.InverseLerp(bounds.min.y, bounds.max.y, playerPos.y);

                Rect surface = m_MapSurfaceRect.rect;
                float px = Mathf.Lerp(-surface.width * 0.45f, surface.width * 0.45f, nx);
                float py = Mathf.Lerp(-surface.height * 0.42f, surface.height * 0.42f, ny);
                m_PlayerPinRect.anchoredPosition = new Vector2(px, py);
            }
        }

        private void BindUi()
        {
            if (m_CloseButton != null)
            {
                m_CloseButton.onClick.RemoveListener(HandleCloseClicked);
                m_CloseButton.onClick.AddListener(HandleCloseClicked);
            }
        }

        private void UnbindUi()
        {
            if (m_CloseButton != null)
            {
                m_CloseButton.onClick.RemoveListener(HandleCloseClicked);
            }
        }

        private void HandleCloseClicked()
        {
            _audioService?.PlaySfx(SoundCueId.UiClick);
            Close();
        }
    }
}
