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
using DreamIsland.TimeSystem;
using DreamIsland.UI;
using DreamIsland.World;
using System.Collections.Generic;
using UnityEngine;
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

        private ISaveRepository _saveRepositoryOverride;
        private ResourceNode[] _resourceNodes = System.Array.Empty<ResourceNode>();
        private FishingSpot[] _fishingSpots = System.Array.Empty<FishingSpot>();
        private AnimalController[] _animals = System.Array.Empty<AnimalController>();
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
        public SaveService SaveService { get; private set; }
        public SettingsPanelUI SettingsPanelUI => m_SettingsPanelUI;
        public MapPanelUI MapPanelUI => m_MapPanelUI;
        public TutorialController TutorialController => m_TutorialController;
        public AudioService AudioService => m_AudioService;
        public DayNightLighting2D DayNightLighting => m_DayNightLighting;
        public WorldVfxController WorldVfxController => m_WorldVfxController;
        public FishingMiniGameUI FishingMiniGameUI => m_FishingMiniGameUI;
        public CraftingPanelUI CraftingPanelUI => m_CraftingPanelUI;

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

            WireDependencies();
        }

        private void Start()
        {
            GameLaunchMode launchMode = SceneFlowController.ConsumeLaunchMode();
            if (launchMode == GameLaunchMode.Continue && SaveService != null && SaveService.HasSaveFile)
            {
                SaveService.LoadGame(out _);
                m_DayNightLighting?.RefreshLighting();
                m_PausePanelUI?.SetSaveService(SaveService);
                m_MapPanelUI?.RefreshView();
            }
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
            m_BedInteractable?.SetSleepCallback(PerformSleepAndAutoSave);
            m_ShopStand?.SetOpenShopCallback(OpenShopPanel);
            m_CraftingStation?.SetOpenCraftingCallback(OpenCraftingPanel);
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
            m_HudClockView?.SetDependencies(GameClock, GameStateService);
            m_TileHighlightView?.SetDependencies(GameStateService, FarmingService);
            m_HudGoldView?.SetDependencies(EconomyService);
            m_HudQuestHintView?.SetDependencies(QuestService, ToggleQuestJournal);
            m_ShopPanelUI?.SetDependencies(ShopService, EconomyService, InventoryService, m_ItemDatabase, GameStateService);
            m_QuestJournalUI?.SetDependencies(QuestService, m_QuestDatabase, m_ItemDatabase, GameStateService);
            m_FishingMiniGameUI?.SetDependencies(FishingService, GameStateService, GameClock, m_AudioService);
            m_CraftingPanelUI?.SetDependencies(CraftingService, m_CraftingDatabase, InventoryService, m_ItemDatabase, GameStateService, m_AudioService);
            m_SettingsPanelUI?.SetDependencies(SettingsService.Shared, GameStateService, m_AudioService);
            m_MapPanelUI?.SetDependencies(
                m_PlayerMotor != null ? m_PlayerMotor.transform : null,
                m_MeadowGate,
                m_IslandBounds,
                GameStateService,
                m_AudioService);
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
            FarmingService?.AdvanceDay();
            AnimalService?.AdvanceDay();
            ShopService?.ResetDailyStock();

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
        }
    }
}
