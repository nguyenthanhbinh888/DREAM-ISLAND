using DreamIsland.Audio;
using DreamIsland.Core;
using DreamIsland.Economy;
using DreamIsland.Farming;
using DreamIsland.Quest;
using DreamIsland.TimeSystem;
using DreamIsland.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DreamIsland.UI
{
    public enum TutorialStep
    {
        Move = 0,
        Gather = 1,
        Farm = 2,
        ShopAndQuest = 3,
        SleepAndExplore = 4,
        Completed = 5
    }

    /// <summary>
    /// Non-blocking 5-step cozy onboarding guide that auto-advances on real actions and supports Skip / Replay.
    /// </summary>
    public sealed class TutorialController : MonoBehaviour
    {
        private static readonly (string title, string body)[] StepCopy =
        {
            ("Hướng dẫn (1/5) — Di chuyển", "Dùng [WASD] hoặc phím mũi tên để đi dạo. Tiến lại gần và nhấn [E] để đọc bảng chỉ dẫn."),
            ("Hướng dẫn (2/5) — Thu thập tài nguyên", "Chọn Rìu [1] hoặc Cuốc chim [2], nhấn [Chuột trái] vào Cây gỗ / Tảng đá để khai thác."),
            ("Hướng dẫn (3/5) — Nông trại", "Chọn Cuốc [3] để xới ô đất, chọn Hạt giống [5/6] để gieo và dùng Bình tưới [4]."),
            ("Hướng dẫn (4/5) — Cửa hàng, Chế tạo & Dân đảo", "Gặp Quầy hàng mua bán, mở Hòm thư & trò chuyện Bác Ba / Bé Mây [E], hoặc dùng Bàn chế tạo và phím [J]/[I]."),
            ("Hướng dẫn (5/5) — Nghỉ ngơi, Câu cá & Đảo 2", "Về giường [E] ngủ qua ngày mới, [Chuột phải] ăn/nghỉ bên ghế hồi năng lượng, nhấn [M] xem Bản đồ & sửa cầu sang Meadow Farm!")
        };

        [SerializeField] private GameObject m_CardRoot;
        [SerializeField] private TMP_Text m_TitleLabel;
        [SerializeField] private TMP_Text m_BodyLabel;
        [SerializeField] private Button m_NextButton;
        [SerializeField] private TMP_Text m_NextButtonLabel;
        [SerializeField] private Button m_SkipButton;

        private GameStateService _gameStateService;
        private Transform _playerTransform;
        private ResourceNode[] _resourceNodes = System.Array.Empty<ResourceNode>();
        private FarmingService _farmingService;
        private ShopService _shopService;
        private QuestService _questService;
        private GameClock _gameClock;
        private AreaGate _meadowGate;
        private AudioService _audioService;

        private Vector3 _initialPlayerPos;
        private bool _hasInitialPos;

        public TutorialStep CurrentStep { get; private set; } = TutorialStep.Move;
        public int CurrentStepIndex => (int)CurrentStep;
        public bool IsDismissed { get; private set; }
        public bool IsCardVisible => m_CardRoot != null && m_CardRoot.activeSelf;

        public void Configure(
            GameObject cardRoot,
            TMP_Text titleLabel,
            TMP_Text bodyLabel,
            Button nextButton,
            TMP_Text nextButtonLabel,
            Button skipButton)
        {
            UnbindUi();
            m_CardRoot = cardRoot;
            m_TitleLabel = titleLabel;
            m_BodyLabel = bodyLabel;
            m_NextButton = nextButton;
            m_NextButtonLabel = nextButtonLabel;
            m_SkipButton = skipButton;
            BindUi();
            RefreshView();
        }

        public void SetDependencies(
            GameStateService gameStateService,
            Transform playerTransform,
            ResourceNode[] resourceNodes,
            FarmingService farmingService,
            ShopService shopService,
            QuestService questService,
            GameClock gameClock,
            AreaGate meadowGate,
            AudioService audioService = null)
        {
            UnbindDomain();
            _gameStateService = gameStateService;
            _playerTransform = playerTransform;
            _resourceNodes = resourceNodes ?? System.Array.Empty<ResourceNode>();
            _farmingService = farmingService;
            _shopService = shopService;
            _questService = questService;
            _gameClock = gameClock;
            _meadowGate = meadowGate;
            _audioService = audioService;

            if (_playerTransform != null)
            {
                _initialPlayerPos = _playerTransform.position;
                _hasInitialPos = true;
            }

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
            if (IsDismissed || CurrentStep != TutorialStep.Move || _playerTransform == null)
            {
                return;
            }

            if (_gameStateService != null && _gameStateService.CurrentState != GameState.Playing)
            {
                return;
            }

            if (!_hasInitialPos)
            {
                _initialPlayerPos = _playerTransform.position;
                _hasInitialPos = true;
                return;
            }

            if ((_playerTransform.position - _initialPlayerPos).sqrMagnitude >= 0.6f * 0.6f)
            {
                AdvanceToAtLeast(TutorialStep.Gather);
            }
        }

        public void AdvanceStep()
        {
            if (IsDismissed)
            {
                return;
            }

            int next = (int)CurrentStep + 1;
            if (next >= (int)TutorialStep.Completed)
            {
                SkipTutorial();
                return;
            }

            CurrentStep = (TutorialStep)next;
            RefreshView();
        }

        public void SkipTutorial()
        {
            CurrentStep = TutorialStep.Completed;
            IsDismissed = true;
            RefreshView();
        }

        public void RestartTutorial()
        {
            CurrentStep = TutorialStep.Move;
            IsDismissed = false;
            if (_playerTransform != null)
            {
                _initialPlayerPos = _playerTransform.position;
                _hasInitialPos = true;
            }

            RefreshView();
        }

        public void LoadDismissedState(bool dismissed)
        {
            IsDismissed = dismissed;
            if (dismissed)
            {
                CurrentStep = TutorialStep.Completed;
            }
            else if (CurrentStep == TutorialStep.Completed)
            {
                CurrentStep = TutorialStep.Move;
            }

            RefreshView();
        }

        public void RefreshView()
        {
            bool allowShow = !IsDismissed &&
                             CurrentStep < TutorialStep.Completed &&
                             (_gameStateService == null || _gameStateService.CurrentState == GameState.Playing);

            if (m_CardRoot != null)
            {
                m_CardRoot.SetActive(allowShow);
            }

            if (!allowShow)
            {
                return;
            }

            int idx = Mathf.Clamp((int)CurrentStep, 0, StepCopy.Length - 1);
            if (m_TitleLabel != null)
            {
                m_TitleLabel.text = StepCopy[idx].title;
            }

            if (m_BodyLabel != null)
            {
                m_BodyLabel.text = StepCopy[idx].body;
            }

            if (m_NextButtonLabel != null)
            {
                m_NextButtonLabel.text = idx >= StepCopy.Length - 1 ? "Hoàn tất" : "Tiếp theo";
            }
        }

        private void AdvanceToAtLeast(TutorialStep targetStep)
        {
            if (IsDismissed || CurrentStep >= targetStep)
            {
                return;
            }

            if (targetStep >= TutorialStep.Completed)
            {
                SkipTutorial();
                return;
            }

            CurrentStep = targetStep;
            RefreshView();
        }

        private void BindUi()
        {
            if (m_NextButton != null)
            {
                m_NextButton.onClick.RemoveListener(HandleNextClicked);
                m_NextButton.onClick.AddListener(HandleNextClicked);
            }

            if (m_SkipButton != null)
            {
                m_SkipButton.onClick.RemoveListener(HandleSkipClicked);
                m_SkipButton.onClick.AddListener(HandleSkipClicked);
            }
        }

        private void UnbindUi()
        {
            if (m_NextButton != null) m_NextButton.onClick.RemoveListener(HandleNextClicked);
            if (m_SkipButton != null) m_SkipButton.onClick.RemoveListener(HandleSkipClicked);
        }

        private void BindDomain()
        {
            if (!isActiveAndEnabled)
            {
                return;
            }

            if (_gameStateService != null)
            {
                _gameStateService.StateChanged -= HandleGameStateChanged;
                _gameStateService.StateChanged += HandleGameStateChanged;
            }

            if (_resourceNodes != null)
            {
                for (int i = 0; i < _resourceNodes.Length; i++)
                {
                    if (_resourceNodes[i] != null)
                    {
                        _resourceNodes[i].NodeDepleted -= HandleNodeDepleted;
                        _resourceNodes[i].NodeDepleted += HandleNodeDepleted;
                    }
                }
            }

            if (_farmingService != null)
            {
                _farmingService.PlotTilled -= HandleFarmStep;
                _farmingService.PlotTilled += HandleFarmStep;
                _farmingService.PlotWatered -= HandleFarmStep;
                _farmingService.PlotWatered += HandleFarmStep;
                _farmingService.CropHarvested -= HandleHarvestStep;
                _farmingService.CropHarvested += HandleHarvestStep;
            }

            if (_shopService != null)
            {
                _shopService.ItemBought -= HandleShopStep;
                _shopService.ItemBought += HandleShopStep;
                _shopService.ItemSold -= HandleShopStep;
                _shopService.ItemSold += HandleShopStep;
            }

            if (_questService != null)
            {
                _questService.QuestClaimed -= HandleQuestClaimStep;
                _questService.QuestClaimed += HandleQuestClaimStep;
            }

            if (_gameClock != null)
            {
                _gameClock.DayStarted -= HandleDayStarted;
                _gameClock.DayStarted += HandleDayStarted;
            }

            if (_meadowGate != null)
            {
                _meadowGate.AreaUnlocked -= HandleAreaUnlocked;
                _meadowGate.AreaUnlocked += HandleAreaUnlocked;
            }
        }

        private void UnbindDomain()
        {
            if (_gameStateService != null)
            {
                _gameStateService.StateChanged -= HandleGameStateChanged;
            }

            if (_resourceNodes != null)
            {
                for (int i = 0; i < _resourceNodes.Length; i++)
                {
                    if (_resourceNodes[i] != null)
                    {
                        _resourceNodes[i].NodeDepleted -= HandleNodeDepleted;
                    }
                }
            }

            if (_farmingService != null)
            {
                _farmingService.PlotTilled -= HandleFarmStep;
                _farmingService.PlotWatered -= HandleFarmStep;
                _farmingService.CropHarvested -= HandleHarvestStep;
            }

            if (_shopService != null)
            {
                _shopService.ItemBought -= HandleShopStep;
                _shopService.ItemSold -= HandleShopStep;
            }

            if (_questService != null)
            {
                _questService.QuestClaimed -= HandleQuestClaimStep;
            }

            if (_gameClock != null)
            {
                _gameClock.DayStarted -= HandleDayStarted;
            }

            if (_meadowGate != null)
            {
                _meadowGate.AreaUnlocked -= HandleAreaUnlocked;
            }
        }

        private void HandleGameStateChanged(GameState _, GameState __) => RefreshView();

        private void HandleNextClicked()
        {
            _audioService?.PlaySfx(SoundCueId.UiClick);
            AdvanceStep();
        }

        private void HandleSkipClicked()
        {
            _audioService?.PlaySfx(SoundCueId.UiClick);
            SkipTutorial();
        }

        private void HandleNodeDepleted(ResourceNode _) => AdvanceToAtLeast(TutorialStep.Farm);
        private void HandleFarmStep(Vector2Int _) => AdvanceToAtLeast(TutorialStep.ShopAndQuest);
        private void HandleHarvestStep(string _, int __) => AdvanceToAtLeast(TutorialStep.ShopAndQuest);
        private void HandleShopStep(string _, int __, int ___) => AdvanceToAtLeast(TutorialStep.SleepAndExplore);
        private void HandleQuestClaimStep(string _, string __) => AdvanceToAtLeast(TutorialStep.SleepAndExplore);
        private void HandleDayStarted(int _) => AdvanceToAtLeast(TutorialStep.Completed);
        private void HandleAreaUnlocked(string _) => AdvanceToAtLeast(TutorialStep.Completed);
    }
}
