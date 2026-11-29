using DreamIsland.Animals;
using DreamIsland.Audio;
using DreamIsland.Building;
using DreamIsland.Crafting;
using DreamIsland.Economy;
using DreamIsland.Farming;
using DreamIsland.Fishing;
using DreamIsland.Interaction;
using DreamIsland.Inventory;
using DreamIsland.Player;
using DreamIsland.Quest;
using DreamIsland.Save;
using DreamIsland.Social;
using DreamIsland.TimeSystem;
using DreamIsland.UI;
using DreamIsland.World;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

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

        [Header("M4 Economy, Shop & Quest References")]
        [SerializeField] private ShopCatalogDefinition m_ShopCatalog;
        [SerializeField] private QuestDatabase m_QuestDatabase;
        [SerializeField] private ShopStand m_ShopStand;
        [SerializeField] private HudGoldView m_HudGoldView;
        [SerializeField] private HudQuestHintView m_HudQuestHintView;
        [SerializeField] private ShopPanelUI m_ShopPanelUI;
        [SerializeField] private QuestJournalUI m_QuestJournalUI;

        [Header("M5 Decoration & Island Progression References")]
        [SerializeField] private FurnitureDatabase m_FurnitureDatabase;
        [SerializeField] private PlacementController m_PlacementController;
        [SerializeField] private AreaGate m_MeadowGate;
        [SerializeField] private Tilemap m_WaterTilemap;
        [SerializeField] private Tilemap m_GroundTilemap;
        [SerializeField] private Tilemap m_ObstacleTilemap;

        [Header("M7 UI Stack, Audio, Map, Lighting, VFX & Tutorial References")]
        [SerializeField] private SettingsPanelUI m_SettingsPanelUI;
        [SerializeField] private MapPanelUI m_MapPanelUI;
        [SerializeField] private TutorialController m_TutorialController;
        [SerializeField] private AudioService m_AudioService;
        [SerializeField] private DayNightLighting2D m_DayNightLighting;
        [SerializeField] private WorldVfxController m_WorldVfxController;

        [Header("M6 Fishing, Crafting, Animals & Content References")]
        [SerializeField] private FishDatabase m_FishDatabase;
        [SerializeField] private CraftingDatabase m_CraftingDatabase;
        [SerializeField] private AnimalDatabase m_AnimalDatabase;
        [SerializeField] private CraftingStation m_CraftingStation;
        [SerializeField] private FishingMiniGameUI m_FishingMiniGameUI;
        [SerializeField] private CraftingPanelUI m_CraftingPanelUI;

        [Header("Cozy Living Island References")]
        [SerializeField] private NpcDatabase m_NpcDatabase;
        [SerializeField] private NpcDialoguePanelUI m_NpcDialoguePanelUI;
        [SerializeField] private MailboxPanelUI m_MailboxPanelUI;
        [SerializeField] private HudWeatherView m_HudWeatherView;
        [SerializeField] private HudEnergyView m_HudEnergyView;
        [SerializeField] private HudMiniMapView m_HudMiniMapView;
        [SerializeField] private CozyMailboxInteractable m_HomeMailbox;
        [SerializeField] private CozyAtmosphereController m_CozyAtmosphere;

        private ISaveRepository _saveRepositoryOverride;
        private ResourceNode[] _resourceNodes = System.Array.Empty<ResourceNode>();
        private FishingSpot[] _fishingSpots = System.Array.Empty<FishingSpot>();
        private AnimalController[] _animals = System.Array.Empty<AnimalController>();
        private IslandNpcController[] _npcs = System.Array.Empty<IslandNpcController>();
        private int _progressionEventSeq;

        public GameStateService GameStateService { get; private set; }
        public UIPanelManager UIPanelManager { get; private set; }
        public ItemDatabase ItemDatabase => m_ItemDatabase;
        public InventoryService InventoryService { get; private set; }
        public GameClock GameClock { get; private set; }
        public FarmingService FarmingService { get; private set; }
        public EconomyService EconomyService { get; private set; }
        public ShopService ShopService { get; private set; }
        public QuestService QuestService { get; private set; }
        public GridOccupancyService GridOccupancyService { get; private set; }
        public PlacementService PlacementService { get; private set; }
        public FishingService FishingService { get; private set; }
        public CraftingService CraftingService { get; private set; }
        public AnimalService AnimalService { get; private set; }
        public WeatherService WeatherService { get; private set; }
        public EnergyService EnergyService { get; private set; }
        public NpcService NpcService { get; private set; }
        public MailboxService MailboxService { get; private set; }
        public SaveService SaveService { get; private set; }
        public SettingsPanelUI SettingsPanelUI => m_SettingsPanelUI;
        public MapPanelUI MapPanelUI => m_MapPanelUI;
        public TutorialController TutorialController => m_TutorialController;
        public AudioService AudioService => m_AudioService;
        public DayNightLighting2D DayNightLighting => m_DayNightLighting;
        public WorldVfxController WorldVfxController => m_WorldVfxController;
        public FishingMiniGameUI FishingMiniGameUI => m_FishingMiniGameUI;
        public CraftingPanelUI CraftingPanelUI => m_CraftingPanelUI;
        public NpcDialoguePanelUI NpcDialoguePanelUI => m_NpcDialoguePanelUI;
        public MailboxPanelUI MailboxPanelUI => m_MailboxPanelUI;
        public HudWeatherView HudWeatherView => m_HudWeatherView;
        public HudEnergyView HudEnergyView => m_HudEnergyView;
        public HudMiniMapView HudMiniMapView => m_HudMiniMapView;

        public event System.Action<string, bool> SecondaryActionFeedback;

        private void Awake()
        {
            GameStateService = new GameStateService(GameState.Playing, controlTimeScale: true);
            UIPanelManager = new UIPanelManager(GameStateService);

            IItemCatalog catalog = m_ItemDatabase != null
                ? (IItemCatalog)m_ItemDatabase
                : new InMemoryItemCatalog();
            InventoryService = new InventoryService(catalog, slotCount: 24, hotbarSize: 6);
            GrantStarterKit();

            GameClock = GameClock.FromConfig(m_ClockConfig);
            FarmingService = m_FarmManager != null ? m_FarmManager.Initialize(InventoryService) : null;

            EconomyService = new EconomyService(EconomyService.DefaultStartingGold);
            IShopCatalog shopCatalog = m_ShopCatalog != null
                ? m_ShopCatalog.BuildRuntimeCatalog(catalog)
                : new InMemoryShopCatalog();
            ShopService = new ShopService(shopCatalog, catalog, InventoryService, EconomyService);

            IQuestCatalog questCatalog = m_QuestDatabase != null
                ? (IQuestCatalog)m_QuestDatabase
                : new InMemoryQuestCatalog();
            QuestService = new QuestService(questCatalog, EconomyService, InventoryService, catalog);

            IFurnitureCatalog furnCatalog = m_FurnitureDatabase != null
                ? (IFurnitureCatalog)m_FurnitureDatabase
                : new InMemoryFurnitureCatalog();
            GridOccupancyService = new GridOccupancyService();
            var placementEnv = new ScenePlacementEnvironment(
                m_WaterTilemap,
                m_GroundTilemap,
                m_ObstacleTilemap,
                FarmingService,
                m_MeadowGate,
                m_PlayerMotor != null ? m_PlayerMotor.transform : null);
            var placementValidator = new PlacementValidator(furnCatalog, GridOccupancyService, placementEnv);
            PlacementService = new PlacementService(furnCatalog, GridOccupancyService, placementValidator, InventoryService);

            IFishCatalog fishCatalog = m_FishDatabase != null
                ? (IFishCatalog)m_FishDatabase
                : new InMemoryFishCatalog();
            FishingService = new FishingService(fishCatalog, InventoryService);

            ICraftingCatalog craftCatalog = m_CraftingDatabase != null
                ? (ICraftingCatalog)m_CraftingDatabase
                : new InMemoryCraftingCatalog();
            CraftingService = new CraftingService(craftCatalog, catalog, InventoryService);

            IAnimalCatalog animalCatalog = m_AnimalDatabase != null
                ? (IAnimalCatalog)m_AnimalDatabase
                : new InMemoryAnimalCatalog();
            AnimalService = new AnimalService(animalCatalog, InventoryService);

            WeatherService = new WeatherService();
            EnergyService = new EnergyService();
            INpcCatalog npcCatalog = m_NpcDatabase != null
                ? (INpcCatalog)m_NpcDatabase
                : new InMemoryNpcCatalog();
            NpcService = new NpcService(npcCatalog, catalog, InventoryService);
            MailboxService = new MailboxService(InventoryService);
            GardenLampLightController.SetGlobalClock(GameClock);

            ISaveRepository repo = _saveRepositoryOverride ?? new JsonSaveRepository(SceneFlowController.DefaultSavePathOverride);
            SaveService = new SaveService(
                repo,
                InventoryService,
                GetPlayerPosition,
                SetPlayerPosition,
                GameClock,
                FarmingService,
                EconomyService,
                QuestService,
                PlacementService,
                GetUnlockedAreaIds,
                RestoreUnlockedAreaIds);
            SaveService.BindTutorialState(GetTutorialDismissedState, RestoreTutorialDismissedState);
            SaveService.BindAnimalService(AnimalService);
            SaveService.BindCozyLivingServices(WeatherService, EnergyService, NpcService, MailboxService);

            WireDependencies();
        }

        private void Start()
        {
            GameLaunchMode launchMode = SceneFlowController.ConsumeLaunchMode();
            if (launchMode == GameLaunchMode.Continue && SaveService != null && SaveService.HasSaveFile)
            {
                SaveService.LoadGame(out _);
                m_DayNightLighting?.RefreshLighting();
                m_CozyAtmosphere?.RefreshAtmosphereParticles();
                m_PausePanelUI?.SetSaveService(SaveService);
                m_MapPanelUI?.RefreshView();
            }

            CheckAndDeliverMilestoneMail();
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
                m_PlayerInput.SecondaryActionPressed -= HandleSecondaryActionPressed;
                m_PlayerInput.SecondaryActionPressed += HandleSecondaryActionPressed;
                m_PlayerInput.ToggleInventoryPressed -= HandleToggleInventoryPressed;
                m_PlayerInput.ToggleInventoryPressed += HandleToggleInventoryPressed;
                m_PlayerInput.ToggleQuestPressed -= HandleToggleQuestPressed;
                m_PlayerInput.ToggleQuestPressed += HandleToggleQuestPressed;
                m_PlayerInput.ToggleMapPressed -= HandleToggleMapPressed;
                m_PlayerInput.ToggleMapPressed += HandleToggleMapPressed;
            }
        }

        private void OnDisable()
        {
            if (m_PlayerInput != null)
            {
                m_PlayerInput.PauseOrClosePressed -= HandlePauseOrClosePressed;
                m_PlayerInput.SecondaryActionPressed -= HandleSecondaryActionPressed;
                m_PlayerInput.ToggleInventoryPressed -= HandleToggleInventoryPressed;
                m_PlayerInput.ToggleQuestPressed -= HandleToggleQuestPressed;
                m_PlayerInput.ToggleMapPressed -= HandleToggleMapPressed;
            }
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            UnbindProgressionEvents();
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
                    FarmingService,
                    EconomyService,
                    QuestService,
                    PlacementService,
                    GetUnlockedAreaIds,
                    RestoreUnlockedAreaIds);
                SaveService.BindTutorialState(GetTutorialDismissedState, RestoreTutorialDismissedState);
                SaveService.BindAnimalService(AnimalService);
                SaveService.BindCozyLivingServices(WeatherService, EnergyService, NpcService, MailboxService);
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

        public void ConfigureM4References(
            ShopCatalogDefinition shopCatalog,
            QuestDatabase questDatabase,
            ShopStand shopStand,
            HudGoldView hudGoldView,
            HudQuestHintView hudQuestHintView,
            ShopPanelUI shopPanelUI,
            QuestJournalUI questJournalUI)
        {
            m_ShopCatalog = shopCatalog;
            m_QuestDatabase = questDatabase;
            m_ShopStand = shopStand;
            m_HudGoldView = hudGoldView;
            m_HudQuestHintView = hudQuestHintView;
            m_ShopPanelUI = shopPanelUI;
            m_QuestJournalUI = questJournalUI;
        }

        public void ConfigureM5References(
            FurnitureDatabase furnitureDatabase,
            PlacementController placementController,
            AreaGate meadowGate,
            Tilemap waterTilemap,
            Tilemap groundTilemap,
            Tilemap obstacleTilemap)
        {
            m_FurnitureDatabase = furnitureDatabase;
            m_PlacementController = placementController;
            m_MeadowGate = meadowGate;
            m_WaterTilemap = waterTilemap;
            m_GroundTilemap = groundTilemap;
            m_ObstacleTilemap = obstacleTilemap;
        }

        public void ConfigureM7References(
            SettingsPanelUI settingsPanelUI,
            MapPanelUI mapPanelUI,
            TutorialController tutorialController,
            AudioService audioService,
            DayNightLighting2D dayNightLighting,
            WorldVfxController worldVfxController)
        {
            m_SettingsPanelUI = settingsPanelUI;
            m_MapPanelUI = mapPanelUI;
            m_TutorialController = tutorialController;
            m_AudioService = audioService;
            m_DayNightLighting = dayNightLighting;
            m_WorldVfxController = worldVfxController;
        }

        public void ConfigureM6References(
            FishDatabase fishDatabase,
            CraftingDatabase craftingDatabase,
            AnimalDatabase animalDatabase,
            CraftingStation craftingStation,
            FishingMiniGameUI fishingMiniGameUI,
            CraftingPanelUI craftingPanelUI)
        {
            m_FishDatabase = fishDatabase;
            m_CraftingDatabase = craftingDatabase;
            m_AnimalDatabase = animalDatabase;
            m_CraftingStation = craftingStation;
            m_FishingMiniGameUI = fishingMiniGameUI;
            m_CraftingPanelUI = craftingPanelUI;
        }

        public void ConfigureCozyLivingReferences(
            NpcDatabase npcDatabase,
            NpcDialoguePanelUI npcDialoguePanelUI,
            MailboxPanelUI mailboxPanelUI,
            HudWeatherView hudWeatherView,
            HudEnergyView hudEnergyView,
            CozyMailboxInteractable homeMailbox,
            CozyAtmosphereController cozyAtmosphere,
            HudMiniMapView hudMiniMapView = null)
        {
            m_NpcDatabase = npcDatabase;
            m_NpcDialoguePanelUI = npcDialoguePanelUI;
            m_MailboxPanelUI = mailboxPanelUI;
            m_HudWeatherView = hudWeatherView;
            m_HudEnergyView = hudEnergyView;
            m_HomeMailbox = homeMailbox;
            m_CozyAtmosphere = cozyAtmosphere;
            if (hudMiniMapView != null) m_HudMiniMapView = hudMiniMapView;
        }

        private void WireDependencies()
        {
            if (m_AudioService == null)
            {
                m_AudioService = FindAnyObjectByType<AudioService>(FindObjectsInactive.Include);
            }

            m_AudioService?.SetSettingsService(SettingsService.Shared);
            m_DayNightLighting?.SetGameClock(GameClock);

            m_PlayerInput?.SetGameStateService(GameStateService);
            m_PlayerMotor?.SetGameStateService(GameStateService);
            m_PlayerInteractor?.SetGameStateService(GameStateService);
            m_PlayerToolController?.SetDependencies(GameStateService, InventoryService, m_ItemDatabase);
            m_PlayerToolController?.SetEnergyService(EnergyService);
            PlayerActionVisualController actionVisuals = m_PlayerMotor != null ? m_PlayerMotor.GetComponent<PlayerActionVisualController>() : null;
            actionVisuals?.SetDependencies(m_PlayerMotor, m_PlayerToolController, m_ItemDatabase, InventoryService);
            m_BedInteractable?.SetSleepCallback(PerformSleepAndAutoSave);
            m_ShopStand?.SetOpenShopCallback(OpenShopPanel);
            m_CraftingStation?.SetOpenCraftingCallback(OpenCraftingPanel);
            m_HomeMailbox?.SetDependencies(MailboxService, OpenMailboxPanel);
            m_MeadowGate?.SetDependencies(EconomyService, InventoryService);
            m_PlacementController?.SetDependencies(PlacementService, GameStateService, InventoryService, m_ItemDatabase);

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

            _fishingSpots = FindObjectsByType<FishingSpot>(FindObjectsInactive.Include);
            for (int i = 0; i < _fishingSpots.Length; i++)
            {
                if (_fishingSpots[i] != null)
                {
                    _fishingSpots[i].SetDependencies(FishingService, OpenFishingMiniGame);
                }
            }

            _animals = FindObjectsByType<AnimalController>(FindObjectsInactive.Include);
            for (int i = 0; i < _animals.Length; i++)
            {
                if (_animals[i] != null)
                {
                    _animals[i].SetDependencies(AnimalService, GameStateService);
                }
            }

            _npcs = FindObjectsByType<IslandNpcController>(FindObjectsInactive.Include);
            for (int i = 0; i < _npcs.Length; i++)
            {
                if (_npcs[i] != null)
                {
                    _npcs[i].SetDependencies(NpcService, GameClock, GameStateService, OpenNpcDialogue);
                }
            }

            m_CozyAtmosphere?.SetDependencies(
                WeatherService,
                GameClock,
                GameStateService,
                m_PlayerMotor,
                m_AudioService,
                m_DayNightLighting != null ? m_DayNightLighting.GetComponent<Light2D>() : null);

            m_WorldVfxController?.SetDependencies(
                FarmingService,
                PlacementService,
                m_MeadowGate,
                _resourceNodes,
                m_PlayerMotor != null ? m_PlayerMotor.transform : null);
            m_WorldVfxController?.SetM6Services(FishingService, CraftingService, AnimalService);

            BindProgressionEvents();
            WireUiServices();
        }

        private void WireUiServices()
        {
            UIPanelManager?.SetGameStateService(GameStateService);

            m_InteractionPromptUI?.SetGameStateService(GameStateService);
            m_MessageBannerUI?.SetGameStateService(GameStateService);

            if (m_PausePanelUI != null)
            {
                m_PausePanelUI.SetGameStateService(GameStateService);
                m_PausePanelUI.SetSaveService(SaveService);
                m_PausePanelUI.SetCallbacks(OpenSettingsFromPause, ReplayTutorialFromPause, ReturnToMainMenu);
                m_PausePanelUI.SetAudioService(m_AudioService);
            }

            m_HotbarUI?.SetDependencies(InventoryService, m_ItemDatabase, GameStateService, m_InventoryPanelUI);
            m_InventoryPanelUI?.SetDependencies(InventoryService, m_ItemDatabase, GameStateService);
            m_ToastFeedbackUI?.SetDependencies(m_PlayerToolController, SaveService, m_BedInteractable, m_ShopPanelUI, QuestService, m_PlacementController, m_MeadowGate);
            m_ToastFeedbackUI?.SetM6Sources(m_FishingMiniGameUI, m_CraftingPanelUI, _fishingSpots, _animals);
            m_ToastFeedbackUI?.SetCozyLivingSources(m_NpcDialoguePanelUI, m_MailboxPanelUI, this);
            m_HudClockView?.SetDependencies(GameClock, GameStateService);
            m_HudWeatherView?.SetDependencies(WeatherService, GameStateService);
            m_TileHighlightView?.SetDependencies(GameStateService, FarmingService);
            m_HudGoldView?.SetDependencies(EconomyService);
            m_HudEnergyView?.SetDependencies(EnergyService, GameStateService);
            m_HudQuestHintView?.SetDependencies(QuestService, ToggleQuestJournal);
            m_ShopPanelUI?.SetDependencies(ShopService, EconomyService, InventoryService, m_ItemDatabase, GameStateService);
            m_QuestJournalUI?.SetDependencies(QuestService, m_QuestDatabase, m_ItemDatabase, GameStateService);
            m_FishingMiniGameUI?.SetDependencies(FishingService, GameStateService, GameClock, m_AudioService);
            m_CraftingPanelUI?.SetDependencies(CraftingService, m_CraftingDatabase, InventoryService, m_ItemDatabase, GameStateService, m_AudioService);
            m_NpcDialoguePanelUI?.SetDependencies(NpcService, m_NpcDatabase, InventoryService, m_ItemDatabase, GameClock, WeatherService, GameStateService, UIPanelManager, m_AudioService);
            m_MailboxPanelUI?.SetDependencies(MailboxService, m_ItemDatabase, GameStateService, UIPanelManager, m_AudioService);
            m_SettingsPanelUI?.SetDependencies(SettingsService.Shared, GameStateService, m_AudioService);
            m_MapPanelUI?.SetDependencies(
                m_PlayerMotor != null ? m_PlayerMotor.transform : null,
                m_MeadowGate,
                m_IslandBounds,
                GameStateService,
                m_AudioService);

            Transform baTf = null;
            Transform mayTf = null;
            if (_npcs != null)
            {
                for (int i = 0; i < _npcs.Length; i++)
                {
                    if (_npcs[i] == null) continue;
                    if (string.Equals(_npcs[i].NpcId, "npc_ba", System.StringComparison.Ordinal)) baTf = _npcs[i].transform;
                    else if (string.Equals(_npcs[i].NpcId, "npc_may", System.StringComparison.Ordinal)) mayTf = _npcs[i].transform;
                }
            }

            m_HudMiniMapView?.SetDependencies(
                m_PlayerMotor != null ? m_PlayerMotor.transform : null,
                baTf,
                mayTf,
                m_MeadowGate,
                m_IslandBounds,
                GameStateService,
                HandleToggleMapPressed);
            m_TutorialController?.SetDependencies(
                GameStateService,
                m_PlayerMotor != null ? m_PlayerMotor.transform : null,
                _resourceNodes,
                FarmingService,
                ShopService,
                QuestService,
                GameClock,
                m_MeadowGate,
                m_AudioService);
        }

        private void BindProgressionEvents()
        {
            UnbindProgressionEvents();
            if (QuestService == null)
            {
                return;
            }

            if (_resourceNodes != null)
            {
                for (int i = 0; i < _resourceNodes.Length; i++)
                {
                    if (_resourceNodes[i] != null)
                    {
                        _resourceNodes[i].NodeDepleted += HandleResourceNodeDepleted;
                    }
                }
            }

            if (FarmingService != null)
            {
                FarmingService.PlotTilled += HandlePlotTilled;
                FarmingService.SeedPlanted += HandleSeedPlanted;
                FarmingService.PlotWatered += HandlePlotWatered;
                FarmingService.CropHarvested += HandleCropHarvested;
            }

            if (ShopService != null)
            {
                ShopService.ItemBought += HandleShopItemBought;
                ShopService.ItemSold += HandleShopItemSold;
            }

            if (PlacementService != null)
            {
                PlacementService.ObjectPlaced += HandleObjectPlaced;
            }

            if (m_MeadowGate != null)
            {
                m_MeadowGate.AreaUnlocked += HandleAreaUnlocked;
            }

            if (QuestService != null)
            {
                QuestService.QuestClaimed += HandleQuestClaimed;
            }

            if (m_PlayerToolController != null)
            {
                m_PlayerToolController.ToolFeedback += HandleToolFeedbackAudio;
            }

            if (FishingService != null)
            {
                FishingService.FishCaught += HandleFishCaughtProgression;
            }

            if (CraftingService != null)
            {
                CraftingService.ItemCrafted += HandleItemCraftedProgression;
            }

            if (AnimalService != null)
            {
                AnimalService.AnimalCared += HandleAnimalCaredProgression;
            }

            if (NpcService != null)
            {
                NpcService.FriendshipChanged += HandleNpcFriendshipMilestone;
            }
        }

        private void UnbindProgressionEvents()
        {
            if (_resourceNodes != null)
            {
                for (int i = 0; i < _resourceNodes.Length; i++)
                {
                    if (_resourceNodes[i] != null)
                    {
                        _resourceNodes[i].NodeDepleted -= HandleResourceNodeDepleted;
                    }
                }
            }

            if (FarmingService != null)
            {
                FarmingService.PlotTilled -= HandlePlotTilled;
                FarmingService.SeedPlanted -= HandleSeedPlanted;
                FarmingService.PlotWatered -= HandlePlotWatered;
                FarmingService.CropHarvested -= HandleCropHarvested;
            }

            if (ShopService != null)
            {
                ShopService.ItemBought -= HandleShopItemBought;
                ShopService.ItemSold -= HandleShopItemSold;
            }

            if (PlacementService != null)
            {
                PlacementService.ObjectPlaced -= HandleObjectPlaced;
            }

            if (m_MeadowGate != null)
            {
                m_MeadowGate.AreaUnlocked -= HandleAreaUnlocked;
            }

            if (QuestService != null)
            {
                QuestService.QuestClaimed -= HandleQuestClaimed;
            }

            if (m_PlayerToolController != null)
            {
                m_PlayerToolController.ToolFeedback -= HandleToolFeedbackAudio;
            }

            if (FishingService != null) FishingService.FishCaught -= HandleFishCaughtProgression;
            if (CraftingService != null) CraftingService.ItemCrafted -= HandleItemCraftedProgression;
            if (AnimalService != null) AnimalService.AnimalCared -= HandleAnimalCaredProgression;
            if (NpcService != null) NpcService.FriendshipChanged -= HandleNpcFriendshipMilestone;
        }

        private void HandleResourceNodeDepleted(ResourceNode node)
        {
            if (node == null || QuestService == null) return;
            string eventKey = $"gather_{node.InteractionId}_{node.DepletionSequence}";
            QuestService.RecordEvent(QuestObjectiveType.GatherItem, node.DropItemId, node.DropAmount, eventKey);
            m_AudioService?.PlaySfx(SoundCueId.ToolSwing);
        }

        private void HandlePlotTilled(Vector2Int cell)
        {
            QuestService?.RecordEvent(QuestObjectiveType.TillPlot, string.Empty, 1, $"till_{cell.x}_{cell.y}_{++_progressionEventSeq}");
            m_AudioService?.PlaySfx(SoundCueId.FarmTill);
        }

        private void HandleSeedPlanted(Vector2Int cell, string cropId)
        {
            QuestService?.RecordEvent(QuestObjectiveType.PlantSeed, cropId, 1, $"plant_{cell.x}_{cell.y}_{++_progressionEventSeq}");
        }

        private void HandlePlotWatered(Vector2Int cell)
        {
            QuestService?.RecordEvent(QuestObjectiveType.WaterPlot, string.Empty, 1, $"water_{cell.x}_{cell.y}_{++_progressionEventSeq}");
            m_AudioService?.PlaySfx(SoundCueId.FarmWater);
        }

        private void HandleCropHarvested(string cropId, int amount)
        {
            QuestService?.RecordEvent(QuestObjectiveType.HarvestCrop, cropId, amount, $"harvest_{cropId}_{++_progressionEventSeq}");
            m_AudioService?.PlaySfx(SoundCueId.Harvest);
        }

        private void HandleShopItemBought(string itemId, int quantity, int _)
        {
            QuestService?.RecordEvent(QuestObjectiveType.BuyItem, itemId, quantity, $"buy_{itemId}_{++_progressionEventSeq}");
            m_AudioService?.PlaySfx(SoundCueId.ShopCoin);
        }

        private void HandleShopItemSold(string itemId, int quantity, int _)
        {
            QuestService?.RecordEvent(QuestObjectiveType.SellItem, itemId, quantity, $"sell_{itemId}_{++_progressionEventSeq}");
            m_AudioService?.PlaySfx(SoundCueId.ShopCoin);
        }

        private void HandleObjectPlaced(PlacedObjectState state)
        {
            if (state == null || QuestService == null) return;
            QuestService.RecordEvent(QuestObjectiveType.PlaceDecoration, state.FurnitureId, 1, $"place_{state.InstanceId}");
            m_AudioService?.PlaySfx(SoundCueId.ToolSwing);
        }

        private void HandleAreaUnlocked(string areaId)
        {
            if (string.IsNullOrWhiteSpace(areaId) || QuestService == null) return;
            QuestService.RecordEvent(QuestObjectiveType.UnlockArea, areaId, 1, $"unlock_{areaId}");
            m_AudioService?.PlaySfx(SoundCueId.QuestComplete);
            CheckAndDeliverMilestoneMail();
        }

        private void HandleQuestClaimed(string _, string __)
        {
            m_AudioService?.PlaySfx(SoundCueId.QuestComplete);
        }

        private void HandleFishCaughtProgression(FishCatalogInfo fish, int amount)
        {
            QuestService?.RecordEvent(QuestObjectiveType.CatchFish, fish.FishId, amount, $"fish_{fish.FishId}_{++_progressionEventSeq}");
        }

        private void HandleItemCraftedProgression(string recipeId, string outputItemId, int amount)
        {
            QuestService?.RecordEvent(QuestObjectiveType.CraftItem, outputItemId, amount, $"craft_{recipeId}_{++_progressionEventSeq}");
        }

        private void HandleAnimalCaredProgression(string instanceId, string animalId)
        {
            QuestService?.RecordEvent(QuestObjectiveType.CareAnimal, animalId, 1, $"care_{instanceId}_{++_progressionEventSeq}");
            m_AudioService?.PlaySfx(SoundCueId.Harvest);
        }

        private void HandleToolFeedbackAudio(string _, bool __)
        {
            if (m_PlayerToolController == null) return;
            ToolType equipped = m_PlayerToolController.EquippedTool;
            if (equipped == ToolType.Axe || equipped == ToolType.Pickaxe)
            {
                m_AudioService?.PlaySfx(SoundCueId.ToolSwing);
            }
        }

        private bool GetTutorialDismissedState()
        {
            return m_TutorialController != null && m_TutorialController.IsDismissed;
        }

        private void RestoreTutorialDismissedState(bool dismissed)
        {
            m_TutorialController?.LoadDismissedState(dismissed);
        }

        private IReadOnlyList<string> GetUnlockedAreaIds()
        {
            var list = new List<string>(1);
            if (m_MeadowGate != null && m_MeadowGate.IsUnlocked && !string.IsNullOrWhiteSpace(m_MeadowGate.AreaId))
            {
                list.Add(m_MeadowGate.AreaId);
            }
            return list;
        }

        private void RestoreUnlockedAreaIds(IEnumerable<string> unlockedIds)
        {
            if (m_MeadowGate == null) return;

            bool shouldUnlock = false;
            if (unlockedIds != null)
            {
                foreach (string id in unlockedIds)
                {
                    if (string.Equals(id, m_MeadowGate.AreaId, System.StringComparison.Ordinal))
                    {
                        shouldUnlock = true;
                        break;
                    }
                }
            }

            m_MeadowGate.LoadUnlockedState(shouldUnlock);
        }

        public string PerformSleepAndAutoSave()
        {
            if (GameClock == null)
            {
                return string.Empty;
            }

            GameClock.SleepToNextDay();
            WeatherType todayWeather = WeatherService != null
                ? WeatherService.AdvanceDay(GameClock.CurrentDay)
                : WeatherType.Sunny;
            EnergyService?.RestoreFull();
            NpcService?.AdvanceDay();
            FarmingService?.AdvanceDay();
            if (todayWeather == WeatherType.Rainy && FarmingService != null)
            {
                FarmingService.WaterAllTilledPlots();
            }
            AnimalService?.AdvanceDay();
            ShopService?.ResetDailyStock();
            CheckAndDeliverMilestoneMail();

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
            m_CozyAtmosphere?.RefreshAtmosphereParticles();
            string weatherNote = todayWeather == WeatherType.Rainy
                ? " Trời mưa nhẹ — vườn cây đã tự thấm nước!"
                : string.Empty;
            return $"Chào buổi sáng! Ngày {GameClock.CurrentDay} ({GameClock.DisplayHour:00}:{GameClock.DisplayMinute:00}) — Đã tự động lưu.{weatherNote}";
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

        private void OpenShopPanel()
        {
            if (GameStateService == null || GameStateService.CurrentState == GameState.Paused)
            {
                return;
            }

            OpenModalPanel(m_ShopPanelUI);
        }

        private void OpenCraftingPanel()
        {
            if (GameStateService == null || GameStateService.CurrentState == GameState.Paused)
            {
                return;
            }

            OpenModalPanel(m_CraftingPanelUI);
        }

        private void OpenFishingMiniGame(FishingSpot spot)
        {
            if (GameStateService == null || GameStateService.CurrentState == GameState.Paused || m_FishingMiniGameUI == null)
            {
                return;
            }

            CloseModalPanelsExcept(m_FishingMiniGameUI);
            m_FishingMiniGameUI.OpenForSpot(spot);
            UIPanelManager?.OpenExclusiveModal(m_FishingMiniGameUI);
            m_AudioService?.PlaySfx(SoundCueId.FishSplash);
        }

        private void OpenNpcDialogue(string npcId)
        {
            if (GameStateService == null || GameStateService.CurrentState == GameState.Paused || m_NpcDialoguePanelUI == null)
            {
                return;
            }

            CloseModalPanelsExcept(m_NpcDialoguePanelUI);
            m_NpcDialoguePanelUI.OpenForNpc(npcId);
        }

        private void OpenMailboxPanel()
        {
            if (GameStateService == null || GameStateService.CurrentState == GameState.Paused || m_MailboxPanelUI == null)
            {
                return;
            }

            CloseModalPanelsExcept(m_MailboxPanelUI);
            m_MailboxPanelUI.OpenPanel();
        }

        private void HandleNpcFriendshipMilestone(string _, int __)
        {
            CheckAndDeliverMilestoneMail();
        }

        private void CheckAndDeliverMilestoneMail()
        {
            if (MailboxService == null) return;

            if (GameClock != null && GameClock.CurrentDay >= 2)
            {
                MailboxService.Deliver(new IslandMailEntry(
                    "mail_ba_day2",
                    "Bác Ba — Tiệm Tạp Hóa",
                    "Chúc mừng ngày mới trên đảo!",
                    "Gửi bạn ít cỏ thức ăn chăm sóc Gà và Thỏ nhé. Nhớ kiểm tra thời tiết mỗi sáng — ngày mưa cây trồng sẽ tự được tưới đấy!",
                    "res_animal_feed",
                    3));
            }

            if (m_MeadowGate != null && m_MeadowGate.IsUnlocked)
            {
                MailboxService.Deliver(new IslandMailEntry(
                    "mail_may_meadow",
                    "Bé Mây",
                    "Cây cầu Meadow Farm thật tuyệt!",
                    "Hôm nay nhìn thấy cầu gỗ sang Meadow Farm đã sửa xong! Mây gửi bạn hạt giống Bí ngô để khu vườn thêm rực rỡ nha!",
                    "seed_pumpkin",
                    1));
            }

            if (NpcService != null)
            {
                List<NpcRuntimeState> npcs = NpcService.GetAllSnapshots();
                for (int i = 0; i < npcs.Count; i++)
                {
                    if (npcs[i].FriendshipPoints >= 100)
                    {
                        MailboxService.Deliver(new IslandMailEntry(
                            "mail_friend_gift",
                            "Hội Dân Đảo Mơ",
                            "Tình bạn nở hoa!",
                            "Mọi người trên đảo rất quý sự thân thiện của bạn. Xin tặng bạn một bông Hướng dương mang lại niềm vui mỗi ngày!",
                            "crop_sunflower",
                            1));
                        break;
                    }
                }
            }
        }

        private void HandleSecondaryActionPressed()
        {
            TryRestOrEatWithSecondaryAction();
        }

        public bool TryRestOrEatWithSecondaryAction()
        {
            if (GameStateService == null || !GameStateService.IsGameplayInputAllowed)
            {
                return false;
            }

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                return false;
            }

            if (m_PlacementController != null && (m_PlacementController.IsPlacementActive || m_PlacementController.WasCancelledThisFrame))
            {
                return false;
            }

            if (InventoryService != null && m_ItemDatabase != null && EnergyService != null)
            {
                int slotIdx = InventoryService.SelectedHotbarIndex;
                InventorySlotState slot = InventoryService.GetSlot(slotIdx);
                if (!slot.IsEmpty &&
                    m_ItemDatabase.TryGetDefinition(slot.ItemId, out ItemDefinition itemDef) &&
                    itemDef.Category == ItemCategory.Food)
                {
                    if (EnergyService.CurrentEnergy >= EnergyService.MaxEnergy)
                    {
                        SecondaryActionFeedback?.Invoke("Năng lượng đã đầy (100/100)!", true);
                        return false;
                    }

                    if (InventoryService.RemoveFromSlot(slotIdx, 1).Succeeded)
                    {
                        int restorePts = string.Equals(itemDef.ItemId, "food_veggie_salad", System.StringComparison.Ordinal) ? 50 : 35;
                        int gained = EnergyService.Restore(restorePts);
                        m_AudioService?.PlaySfx(SoundCueId.Harvest);
                        m_WorldVfxController?.EmitBurst(GetPlayerPosition(), new Color(0.55f, 0.90f, 0.55f, 0.95f), 8);
                        SecondaryActionFeedback?.Invoke($"Đã thưởng thức {itemDef.DisplayName} (+{gained} NL)!", true);
                        return true;
                    }
                }
            }

            if (EnergyService != null)
            {
                Vector2 playerPos = GetPlayerPosition();
                PlacedFurniture[] placed = FindObjectsByType<PlacedFurniture>(FindObjectsInactive.Exclude);
                PlacedFurniture nearestSeat = null;
                float bestSq = 1.85f * 1.85f;
                for (int i = 0; i < placed.Length; i++)
                {
                    if (placed[i] == null || !placed[i].IsSeat) continue;
                    float sq = ((Vector2)placed[i].transform.position - playerPos).sqrMagnitude;
                    if (sq <= bestSq)
                    {
                        bestSq = sq;
                        nearestSeat = placed[i];
                    }
                }

                if (nearestSeat != null)
                {
                    int gained = EnergyService.Restore(15);
                    if (m_PlayerMotor != null)
                    {
                        m_PlayerMotor.GetComponent<PlayerActionVisualController>()?.EnterRestPose(nearestSeat.transform.position);
                    }
                    m_AudioService?.PlaySfx(SoundCueId.NpcChime);
                    string msg = gained > 0
                        ? $"Nghỉ ngơi bên {nearestSeat.DisplayName} (+{gained} NL)."
                        : $"Bạn đang thư giãn bên {nearestSeat.DisplayName}!";
                    SecondaryActionFeedback?.Invoke(msg, true);
                    return true;
                }
            }

            return false;
        }

        private void ToggleQuestJournal()
        {
            HandleToggleQuestPressed();
        }

        private void HandleToggleInventoryPressed()
        {
            ToggleModalPanel(m_InventoryPanelUI);
        }

        private void HandleToggleQuestPressed()
        {
            ToggleModalPanel(m_QuestJournalUI);
        }

        private void HandleToggleMapPressed()
        {
            ToggleModalPanel(m_MapPanelUI);
        }

        private void ToggleModalPanel(IManagedPanel panel)
        {
            if (panel == null || GameStateService == null || GameStateService.CurrentState == GameState.Paused)
            {
                return;
            }

            if (panel.IsOpen)
            {
                UIPanelManager?.ClosePanel(panel);
                if (panel.IsOpen)
                {
                    panel.Close();
                }
                return;
            }

            OpenModalPanel(panel);
        }

        private void OpenModalPanel(IManagedPanel panel)
        {
            if (panel == null)
            {
                return;
            }

            CloseModalPanelsExcept(panel as MonoBehaviour);
            if (UIPanelManager != null)
            {
                UIPanelManager.OpenExclusiveModal(panel);
            }
            else
            {
                panel.Open();
            }

            m_AudioService?.PlaySfx(SoundCueId.UiClick);
        }

        private void OpenSettingsFromPause()
        {
            if (m_SettingsPanelUI == null)
            {
                return;
            }

            if (UIPanelManager != null)
            {
                UIPanelManager.PushOverlay(m_SettingsPanelUI);
            }
            else
            {
                m_SettingsPanelUI.Open();
            }
        }

        private void ReplayTutorialFromPause()
        {
            m_TutorialController?.RestartTutorial();
        }

        private void ReturnToMainMenu()
        {
            SceneFlowController.LoadMainMenu();
        }

        private void HandlePauseOrClosePressed()
        {
            if (m_SettingsPanelUI != null && m_SettingsPanelUI.IsOpen)
            {
                UIPanelManager?.ClosePanel(m_SettingsPanelUI);
                if (m_SettingsPanelUI.IsOpen)
                {
                    m_SettingsPanelUI.Close();
                }
                return;
            }

            if (UIPanelManager != null && UIPanelManager.CloseTopPanel())
            {
                CloseModalPanelsExcept(null);
                return;
            }

            if (m_InventoryPanelUI != null && m_InventoryPanelUI.IsOpen)
            {
                m_InventoryPanelUI.Close();
                return;
            }

            if (m_ShopPanelUI != null && m_ShopPanelUI.IsOpen)
            {
                m_ShopPanelUI.Close();
                return;
            }

            if (m_QuestJournalUI != null && m_QuestJournalUI.IsOpen)
            {
                m_QuestJournalUI.Close();
                return;
            }

            if (m_MapPanelUI != null && m_MapPanelUI.IsOpen)
            {
                m_MapPanelUI.Close();
                return;
            }

            if (m_CraftingPanelUI != null && m_CraftingPanelUI.IsOpen)
            {
                m_CraftingPanelUI.Close();
                return;
            }

            if (m_FishingMiniGameUI != null && m_FishingMiniGameUI.IsOpen)
            {
                m_FishingMiniGameUI.Close();
                return;
            }

            if (m_NpcDialoguePanelUI != null && m_NpcDialoguePanelUI.IsOpen)
            {
                m_NpcDialoguePanelUI.Close();
                return;
            }

            if (m_MailboxPanelUI != null && m_MailboxPanelUI.IsOpen)
            {
                m_MailboxPanelUI.Close();
                return;
            }

            if (m_PlacementController != null && m_PlacementController.CancelActivePlacement(notifyFeedback: true))
            {
                return;
            }

            GameStateService?.TogglePause();
            m_AudioService?.PlaySfx(SoundCueId.UiClick);
        }

        private void CloseModalPanelsExcept(MonoBehaviour keepPanel)
        {
            if (m_InventoryPanelUI != null && m_InventoryPanelUI != keepPanel && m_InventoryPanelUI.IsOpen)
            {
                m_InventoryPanelUI.Close();
            }

            if (m_ShopPanelUI != null && m_ShopPanelUI != keepPanel && m_ShopPanelUI.IsOpen)
            {
                m_ShopPanelUI.Close();
            }

            if (m_QuestJournalUI != null && m_QuestJournalUI != keepPanel && m_QuestJournalUI.IsOpen)
            {
                m_QuestJournalUI.Close();
            }

            if (m_MapPanelUI != null && m_MapPanelUI != keepPanel && m_MapPanelUI.IsOpen)
            {
                m_MapPanelUI.Close();
            }

            if (m_SettingsPanelUI != null && m_SettingsPanelUI != keepPanel && m_SettingsPanelUI.IsOpen)
            {
                m_SettingsPanelUI.Close();
            }

            if (m_CraftingPanelUI != null && m_CraftingPanelUI != keepPanel && m_CraftingPanelUI.IsOpen)
            {
                m_CraftingPanelUI.Close();
            }

            if (m_FishingMiniGameUI != null && m_FishingMiniGameUI != keepPanel && m_FishingMiniGameUI.IsOpen)
            {
                m_FishingMiniGameUI.Close();
            }

            if (m_NpcDialoguePanelUI != null && m_NpcDialoguePanelUI != keepPanel && m_NpcDialoguePanelUI.IsOpen)
            {
                m_NpcDialoguePanelUI.Close();
            }

            if (m_MailboxPanelUI != null && m_MailboxPanelUI != keepPanel && m_MailboxPanelUI.IsOpen)
            {
                m_MailboxPanelUI.Close();
            }
        }
    }
}
