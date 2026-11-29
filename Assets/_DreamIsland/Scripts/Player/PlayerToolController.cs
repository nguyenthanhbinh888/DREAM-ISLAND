using System;
using System.Collections.Generic;
using DreamIsland.Core;
using DreamIsland.Interaction;
using DreamIsland.Inventory;
using DreamIsland.World;
using UnityEngine;
using UnityEngine.EventSystems;

namespace DreamIsland.Player
{
    /// <summary>
    /// Bridges Hotbar selection, active Tool resolution, and primary world tool actions cleanly.
    /// </summary>
    public sealed class PlayerToolController : MonoBehaviour
    {
        [SerializeField] private float m_ToolRange = 1.75f;
        [SerializeField] private float m_ToolUseCooldown = 0.20f;
        [SerializeField] private LayerMask m_TargetLayerMask = ~0;
        [SerializeField] private LayerMask m_ObstacleLayerMask = 0;
        [SerializeField] private PlayerMotor2D m_Motor;
        [SerializeField] private PlayerInputController m_InputController;

        private readonly List<Collider2D> _overlapResults = new List<Collider2D>(16);
        private readonly List<IToolTarget> _discoveredTargets = new List<IToolTarget>(16);
        private readonly List<InteractionCandidate> _candidates = new List<InteractionCandidate>(16);

        private ContactFilter2D _targetFilter;
        private GameStateService _gameStateService;
        private InventoryService _inventory;
        private ItemDatabase _itemDatabase;
        private EnergyService _energyService;
        private float _lastToolUseTime = -10f;
        private bool _queuedPrimaryAction;

        public ToolType EquippedTool => ResolveEquippedTool();

        public event Action<string, bool> ToolFeedback;
        public event Action<ToolType, bool> ToolSwingTriggered;

        private void Awake()
        {
            if (m_Motor == null) m_Motor = GetComponent<PlayerMotor2D>();
            if (m_InputController == null) m_InputController = GetComponent<PlayerInputController>();
            ConfigureFilter();
        }

        private void Update()
        {
            if (!_queuedPrimaryAction)
            {
                return;
            }

            _queuedPrimaryAction = false;
            if (_gameStateService != null && !_gameStateService.IsGameplayInputAllowed)
            {
                return;
            }

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            TryUseEquippedTool();
        }

        private void OnEnable()
        {
            ConfigureFilter();
            if (m_InputController != null)
            {
                m_InputController.HotbarSlotSelected += HandleHotbarSlotSelected;
                m_InputController.HotbarScrolled += HandleHotbarScrolled;
                m_InputController.PrimaryActionPressed += HandlePrimaryActionPressed;
            }
        }

        private void OnDisable()
        {
            if (m_InputController != null)
            {
                m_InputController.HotbarSlotSelected -= HandleHotbarSlotSelected;
                m_InputController.HotbarScrolled -= HandleHotbarScrolled;
                m_InputController.PrimaryActionPressed -= HandlePrimaryActionPressed;
            }
        }

        public void ConfigureLayers(LayerMask targetMask, LayerMask obstacleMask)
        {
            m_TargetLayerMask = targetMask;
            m_ObstacleLayerMask = obstacleMask;
            ConfigureFilter();
        }

        public void SetDependencies(
            GameStateService gameStateService,
            InventoryService inventoryService,
            ItemDatabase itemDatabase)
        {
            _gameStateService = gameStateService;
            _inventory = inventoryService;
            _itemDatabase = itemDatabase;
        }

        public void SetEnergyService(EnergyService energyService)
        {
            _energyService = energyService;
        }

        public bool TryUseEquippedTool()
        {
            if (_gameStateService != null && !_gameStateService.IsGameplayInputAllowed)
            {
                return false;
            }

            if (Time.unscaledTime - _lastToolUseTime < m_ToolUseCooldown)
            {
                return false;
            }

            Vector2 origin = transform.position;
            Vector2 facing = m_Motor != null ? m_Motor.FacingDirection : Vector2.down;

            IToolTarget target = WorldTargetQuery.FindBestTarget(
                origin,
                facing,
                m_ToolRange,
                _targetFilter,
                m_ObstacleLayerMask,
                gameObject,
                _overlapResults,
                _discoveredTargets,
                _candidates,
                t => t.TargetTransform,
                t => t.Priority);

            ToolType activeTool = ResolveEquippedTool();
            if (EquippedItemCategory == ItemCategory.Furniture)
            {
                return false;
            }

            if (target == null)
            {
                if (activeTool == ToolType.Hoe ||
                    activeTool == ToolType.WateringCan ||
                    EquippedItemCategory == ItemCategory.Seed)
                {
                    ToolFeedback?.Invoke("Đất này không thể trồng trọt! Hãy tới khu vườn ở Home Cove.", false);
                }
                else if (activeTool == ToolType.None)
                {
                    ToolFeedback?.Invoke("Hãy chọn công cụ trên Hotbar (phím 1–6).", false);
                }

                return false;
            }

            return TryUseToolOnTarget(target);
        }

        public bool TryUseToolOnTarget(IToolTarget target)
        {
            if (target == null)
            {
                return false;
            }

            if (_gameStateService != null && !_gameStateService.IsGameplayInputAllowed)
            {
                return false;
            }

            if (Time.unscaledTime - _lastToolUseTime < m_ToolUseCooldown)
            {
                return false;
            }

            _lastToolUseTime = Time.unscaledTime;

            ToolType activeTool = ResolveEquippedTool();
            ToolInteractionResult result = target.ApplyTool(activeTool, gameObject);
            ToolSwingTriggered?.Invoke(activeTool, result.Succeeded);
            if (result.Succeeded)
            {
                // Soft non-punitive energy cost (DEC-002: never blocks tool actions at 0 energy)
                _energyService?.ConsumeSoft(2);
            }
            if (!string.IsNullOrEmpty(result.Message))
            {
                ToolFeedback?.Invoke(result.Message, result.Succeeded);
            }

            return result.Succeeded;
        }

        public int EquippedSlotIndex => _inventory != null ? _inventory.SelectedHotbarIndex : -1;
        public string EquippedItemId => TryGetEquippedDefinition(out ItemDefinition def) ? def.ItemId : string.Empty;
        public ItemCategory EquippedItemCategory => TryGetEquippedDefinition(out ItemDefinition def) ? def.Category : ItemCategory.Resource;

        private bool TryGetEquippedDefinition(out ItemDefinition definition)
        {
            if (_inventory == null || _itemDatabase == null)
            {
                definition = null;
                return false;
            }

            InventorySlotState slot = _inventory.SelectedHotbarSlot;
            if (slot.IsEmpty || !_itemDatabase.TryGetDefinition(slot.ItemId, out definition))
            {
                definition = null;
                return false;
            }

            return true;
        }

        private ToolType ResolveEquippedTool()
        {
            return TryGetEquippedDefinition(out ItemDefinition def) && def.Category == ItemCategory.Tool
                ? def.ToolType
                : ToolType.None;
        }

        private void HandleHotbarSlotSelected(int hotbarIndex)
        {
            if (_gameStateService != null && !_gameStateService.IsGameplayInputAllowed)
            {
                return;
            }

            _inventory?.SelectHotbarSlot(hotbarIndex);
        }

        private void HandleHotbarScrolled(int delta)
        {
            if (_gameStateService != null && !_gameStateService.IsGameplayInputAllowed)
            {
                return;
            }

            _inventory?.CycleHotbarSlot(delta);
        }

        private void HandlePrimaryActionPressed()
        {
            if (_gameStateService != null && !_gameStateService.IsGameplayInputAllowed)
            {
                return;
            }

            _queuedPrimaryAction = true;
        }

        private void ConfigureFilter()
        {
            _targetFilter = new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = m_TargetLayerMask,
                useTriggers = true
            };
        }
    }
}
