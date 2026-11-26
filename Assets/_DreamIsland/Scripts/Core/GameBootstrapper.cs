using DreamIsland.Farming;
using DreamIsland.Interaction;
using DreamIsland.Inventory;
using DreamIsland.Player;
using DreamIsland.Save;
using DreamIsland.TimeSystem;
using DreamIsland.UI;
using DreamIsland.World;
using UnityEngine;

namespace DreamIsland.Core
{
    /// <summary>
    /// Scene composition root wiring GameStateService, Inventory/Farming/Clock/Save services, player controllers, camera, and UI.
    /// </summary>
    public sealed class GameBootstrapper : MonoBehaviour
    {
        [Header("M1 Core References")]
        [SerializeField] private PlayerInputController m_PlayerInput;
        [SerializeField] private PlayerMotor2D m_PlayerMotor;
        [SerializeField] private PlayerInteractor m_PlayerInteractor;
        [SerializeField] private CameraFollow2D m_CameraFollow;
        [SerializeField] private IslandBounds2D m_IslandBounds;
        [SerializeField] private InteractionPromptUI m_InteractionPromptUI;
        [SerializeField] private MessageBannerUI m_MessageBannerUI;
        [SerializeField] private PausePanelUI m_PausePanelUI;

        [Header("M2 Inventory, Tools & Save References")]
        [SerializeField] private ItemDatabase m_ItemDatabase;
        [SerializeField] private PlayerToolController m_PlayerToolController;
        [SerializeField] private HotbarUI m_HotbarUI;
        [SerializeField] private InventoryPanelUI m_InventoryPanelUI;
        [SerializeField] private ToastFeedbackUI m_ToastFeedbackUI;

        [Header("M3 Clock, Farming & Sleep References")]
        [SerializeField] private GameClockConfig m_ClockConfig;
        [SerializeField] private FarmManager m_FarmManager;
        [SerializeField] private BedInteractable m_BedInteractable;
        [SerializeField] private HudClockView m_HudClockView;
        [SerializeField] private TileHighlightView m_TileHighlightView;

        private ISaveRepository _saveRepositoryOverride;
        private ResourceNode[] _resourceNodes = System.Array.Empty<ResourceNode>();

        public GameStateService GameStateService { get; private set; }
        public ItemDatabase ItemDatabase => m_ItemDatabase;
        public InventoryService InventoryService { get; private set; }
        public GameClock GameClock { get; private set; }
        public FarmingService FarmingService { get; private set; }
        public SaveService SaveService { get; private set; }

        private void Awake()
        {
            GameStateService = new GameStateService(GameState.Playing, controlTimeScale: true);

            IItemCatalog catalog = m_ItemDatabase != null
                ? (IItemCatalog)m_ItemDatabase
                : new InMemoryItemCatalog();
            InventoryService = new InventoryService(catalog, slotCount: 24, hotbarSize: 6);
            GrantStarterKit();

            GameClock = GameClock.FromConfig(m_ClockConfig);
            FarmingService = m_FarmManager != null ? m_FarmManager.Initialize(InventoryService) : null;

            ISaveRepository repo = _saveRepositoryOverride ?? new JsonSaveRepository();
            SaveService = new SaveService(
                repo,
                InventoryService,
                GetPlayerPosition,
                SetPlayerPosition,
                GameClock,
                FarmingService);

            WireDependencies();
        }

        private void Update()
        {
            if (GameStateService != null && !GameStateService.IsTimePaused)
            {
                GameClock?.AdvanceSeconds(Time.deltaTime);
            }
        }

        private void OnEnable()
        {
            if (m_PlayerInput != null)
            {
                m_PlayerInput.PauseOrClosePressed -= HandlePauseOrClosePressed;
                m_PlayerInput.PauseOrClosePressed += HandlePauseOrClosePressed;
                m_PlayerInput.ToggleInventoryPressed -= HandleToggleInventoryPressed;
                m_PlayerInput.ToggleInventoryPressed += HandleToggleInventoryPressed;
            }
        }

        private void OnDisable()
        {
            if (m_PlayerInput != null)
            {
                m_PlayerInput.PauseOrClosePressed -= HandlePauseOrClosePressed;
                m_PlayerInput.ToggleInventoryPressed -= HandleToggleInventoryPressed;
            }
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
        }

        public void OverrideSaveRepository(ISaveRepository repository)
        {
            _saveRepositoryOverride = repository;
            if (InventoryService != null && repository != null)
            {
                SaveService = new SaveService(
                    repository,
                    InventoryService,
                    GetPlayerPosition,
                    SetPlayerPosition,
                    GameClock,
                    FarmingService);
                WireUiServices();
            }
        }

        public void ConfigureReferences(
            PlayerInputController playerInput,
            PlayerMotor2D playerMotor,
            PlayerInteractor playerInteractor,
            CameraFollow2D cameraFollow,
            IslandBounds2D islandBounds,
            InteractionPromptUI interactionPromptUI,
            MessageBannerUI messageBannerUI,
            PausePanelUI pausePanelUI)
        {
            m_PlayerInput = playerInput;
            m_PlayerMotor = playerMotor;
            m_PlayerInteractor = playerInteractor;
            m_CameraFollow = cameraFollow;
            m_IslandBounds = islandBounds;
            m_InteractionPromptUI = interactionPromptUI;
            m_MessageBannerUI = messageBannerUI;
            m_PausePanelUI = pausePanelUI;
        }

        public void ConfigureM2References(
            ItemDatabase itemDatabase,
            PlayerToolController playerToolController,
            HotbarUI hotbarUI,
            InventoryPanelUI inventoryPanelUI,
            ToastFeedbackUI toastFeedbackUI)
        {
            m_ItemDatabase = itemDatabase;
            m_PlayerToolController = playerToolController;
            m_HotbarUI = hotbarUI;
            m_InventoryPanelUI = inventoryPanelUI;
            m_ToastFeedbackUI = toastFeedbackUI;
        }

        public void ConfigureM3References(
            GameClockConfig clockConfig,
            FarmManager farmManager,
            BedInteractable bedInteractable,
            HudClockView hudClockView,
            TileHighlightView tileHighlightView)
        {
            m_ClockConfig = clockConfig;
            m_FarmManager = farmManager;
            m_BedInteractable = bedInteractable;
            m_HudClockView = hudClockView;
            m_TileHighlightView = tileHighlightView;
        }

        private void WireDependencies()
        {
            m_PlayerInput?.SetGameStateService(GameStateService);
            m_PlayerMotor?.SetGameStateService(GameStateService);
            m_PlayerInteractor?.SetGameStateService(GameStateService);
            m_PlayerToolController?.SetDependencies(GameStateService, InventoryService, m_ItemDatabase);
            m_BedInteractable?.SetSleepCallback(PerformSleepAndAutoSave);

            if (m_CameraFollow != null && m_PlayerMotor != null)
            {
                m_CameraFollow.Configure(m_PlayerMotor.transform, m_IslandBounds);
            }

            _resourceNodes = FindObjectsByType<ResourceNode>(FindObjectsInactive.Include);
            for (int i = 0; i < _resourceNodes.Length; i++)
            {
                if (_resourceNodes[i] != null)
                {
                    _resourceNodes[i].SetDependencies(InventoryService, m_ItemDatabase);
                }
            }

            WireUiServices();
        }

        private void WireUiServices()
        {
            m_InteractionPromptUI?.SetGameStateService(GameStateService);
            m_MessageBannerUI?.SetGameStateService(GameStateService);

            if (m_PausePanelUI != null)
            {
                m_PausePanelUI.SetGameStateService(GameStateService);
                m_PausePanelUI.SetSaveService(SaveService);
            }

            m_HotbarUI?.SetDependencies(InventoryService, m_ItemDatabase, GameStateService, m_InventoryPanelUI);
            m_InventoryPanelUI?.SetDependencies(InventoryService, m_ItemDatabase, GameStateService);
            m_ToastFeedbackUI?.SetDependencies(m_PlayerToolController, SaveService, m_BedInteractable);
            m_HudClockView?.SetDependencies(GameClock, GameStateService);
            m_TileHighlightView?.SetDependencies(GameStateService, FarmingService);
        }

        public string PerformSleepAndAutoSave()
        {
            if (GameClock == null)
            {
                return string.Empty;
            }

            GameClock.SleepToNextDay();
            FarmingService?.AdvanceDay();

            if (_resourceNodes != null)
            {
                for (int i = 0; i < _resourceNodes.Length; i++)
                {
                    if (_resourceNodes[i] != null && _resourceNodes[i].IsDepleted)
                    {
                        _resourceNodes[i].RespawnImmediate();
                    }
                }
            }

            SaveService?.SaveGame(out _);
            return $"Chào buổi sáng! Ngày {GameClock.CurrentDay} ({GameClock.DisplayHour:00}:{GameClock.DisplayMinute:00}) — Đã tự động lưu.";
        }

        private void GrantStarterKit()
        {
            if (m_ItemDatabase == null || InventoryService == null)
            {
                return;
            }

            // GDD / DEC-007 starter tools + initial carrot seeds
            string[] starterIds = { "tool_axe", "tool_pickaxe", "tool_hoe", "tool_watering_can" };
            for (int i = 0; i < starterIds.Length; i++)
            {
                if (m_ItemDatabase.ContainsItem(starterIds[i]))
                {
                    InventoryService.AddItem(starterIds[i], 1);
                }
            }

            if (m_ItemDatabase.ContainsItem("seed_carrot"))
            {
                InventoryService.AddItem("seed_carrot", 3);
            }
        }

        private Vector2 GetPlayerPosition()
        {
            if (m_PlayerMotor == null)
            {
                return Vector2.zero;
            }

            Rigidbody2D rb = m_PlayerMotor.GetComponent<Rigidbody2D>();
            return rb != null ? rb.position : (Vector2)m_PlayerMotor.transform.position;
        }

        private void SetPlayerPosition(Vector2 position)
        {
            if (m_PlayerMotor == null)
            {
                return;
            }

            Rigidbody2D rb = m_PlayerMotor.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
                rb.position = position;
            }

            m_PlayerMotor.transform.position = new Vector3(position.x, position.y, m_PlayerMotor.transform.position.z);
            Physics2D.SyncTransforms();
        }

        private void HandleToggleInventoryPressed()
        {
            if (GameStateService == null || GameStateService.CurrentState == GameState.Paused)
            {
                return;
            }

            m_InventoryPanelUI?.Toggle();
        }

        private void HandlePauseOrClosePressed()
        {
            if (m_InventoryPanelUI != null && m_InventoryPanelUI.IsOpen)
            {
                m_InventoryPanelUI.Close();
                return;
            }

            GameStateService?.TogglePause();
        }
    }
}
