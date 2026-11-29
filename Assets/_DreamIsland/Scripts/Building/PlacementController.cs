using System;
using System.Collections.Generic;
using DreamIsland.Core;
using DreamIsland.Inventory;
using DreamIsland.Player;
using DreamIsland.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace DreamIsland.Building
{
    /// <summary>
    /// Scene controller binding player input, hotbar furniture selection, Ghost preview,
    /// and PlacedFurniture scene GameObjects with PlacementService.
    /// </summary>
    public sealed class PlacementController : MonoBehaviour
    {
        [SerializeField] private FurnitureDatabase m_FurnitureDatabase;
        [SerializeField] private PlacementGhostView m_GhostView;
        [SerializeField] private Transform m_PlacedRoot;
        [SerializeField] private PlayerInputController m_InputController;
        [SerializeField] private PlayerMotor2D m_PlayerMotor;

        private readonly Dictionary<string, PlacedFurniture> _spawnedInstances = new Dictionary<string, PlacedFurniture>(StringComparer.Ordinal);
        private PlacementService _placementService;
        private GameStateService _gameStateService;
        private InventoryService _inventory;
        private ItemDatabase _itemDatabase;

        private bool _cancelledCurrentSelection;
        private bool _queuedConfirmAction;
        private int _lastCancelFrame = -1;
        private int _rotationSteps;
        private bool _useMouseCursorAim;
        private Vector2 _lastMouseScreenPos;

        public PlacementService PlacementService => _placementService;
        public FurnitureDatabase FurnitureDatabase => m_FurnitureDatabase;
        public bool IsPlacementActive => ResolveActiveFurnitureDefinition(out _, out _);
        public bool WasCancelledThisFrame => _lastCancelFrame == Time.frameCount;
        public int CurrentRotationSteps => _rotationSteps;
        public int SpawnedCount => _spawnedInstances.Count;

        public event Action<string, bool> PlacementFeedback;

        public void Configure(
            FurnitureDatabase furnitureDatabase,
            PlacementGhostView ghostView,
            Transform placedRoot,
            PlayerInputController inputController,
            PlayerMotor2D playerMotor)
        {
            m_FurnitureDatabase = furnitureDatabase;
            m_GhostView = ghostView;
            m_PlacedRoot = placedRoot;
            m_InputController = inputController;
            m_PlayerMotor = playerMotor;
        }

        public void SetDependencies(
            PlacementService placementService,
            GameStateService gameStateService,
            InventoryService inventory,
            ItemDatabase itemDatabase)
        {
            UnbindDomainEvents();
            _placementService = placementService;
            _gameStateService = gameStateService;
            _inventory = inventory;
            _itemDatabase = itemDatabase;
            BindDomainEvents();
            SyncAllPlacedVisuals();
        }

        private void OnEnable()
        {
            BindInputEvents();
            BindDomainEvents();
        }

        private void OnDisable()
        {
            UnbindInputEvents();
            UnbindDomainEvents();
        }

        private void Update()
        {
            if (_gameStateService != null && !_gameStateService.IsGameplayInputAllowed)
            {
                _queuedConfirmAction = false;
                m_GhostView?.Hide();
                return;
            }

            UpdateAimSourceFromPointer();

            if (!ResolveActiveFurnitureDefinition(out int slotIndex, out FurnitureDefinition furnDef))
            {
                _queuedConfirmAction = false;
                m_GhostView?.Hide();
                return;
            }

            Vector2Int targetCell = ResolveTargetCell();
            PlacementValidationResult previewCheck = _placementService.PreviewPlacement(
                furnDef.FurnitureId,
                targetCell,
                _rotationSteps);
            m_GhostView?.Render(furnDef, targetCell, _rotationSteps, previewCheck.IsValid);

            if (_queuedConfirmAction)
            {
                _queuedConfirmAction = false;
                if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                {
                    return;
                }

                PlacementActionResult result = _placementService.TryPlaceFromSlot(slotIndex, targetCell, _rotationSteps);
                PlacementFeedback?.Invoke(result.Message, result.Succeeded);
            }
        }

        public bool CancelActivePlacement(bool notifyFeedback = true)
        {
            if (!IsPlacementActive)
            {
                return false;
            }

            _cancelledCurrentSelection = true;
            _queuedConfirmAction = false;
            _lastCancelFrame = Time.frameCount;
            m_GhostView?.Hide();
            if (notifyFeedback)
            {
                PlacementFeedback?.Invoke("Đã hủy chế độ đặt vật phẩm.", true);
            }
            return true;
        }

        public PlacedFurniture FindSpawnedByFurnitureId(string furnitureId)
        {
            foreach (PlacedFurniture inst in _spawnedInstances.Values)
            {
                if (inst != null && string.Equals(inst.FurnitureId, furnitureId, StringComparison.Ordinal))
                {
                    return inst;
                }
            }
            return null;
        }

        public PlacedFurniture FindSpawnedAtCell(Vector2Int cell)
        {
            if (_placementService == null || !_placementService.Occupancy.TryGetAtCell(cell, out PlacedObjectState state))
            {
                return null;
            }

            return _spawnedInstances.TryGetValue(state.InstanceId, out PlacedFurniture inst) ? inst : null;
        }

        private bool ResolveActiveFurnitureDefinition(out int slotIndex, out FurnitureDefinition furnitureDef)
        {
            slotIndex = -1;
            furnitureDef = null;

            if (_cancelledCurrentSelection || _placementService == null || _inventory == null ||
                _itemDatabase == null || m_FurnitureDatabase == null)
            {
                return false;
            }

            InventorySlotState slot = _inventory.SelectedHotbarSlot;
            if (slot.IsEmpty || !_itemDatabase.TryGetDefinition(slot.ItemId, out ItemDefinition itemDef) ||
                itemDef.Category != ItemCategory.Furniture)
            {
                return false;
            }

            if (!m_FurnitureDatabase.TryGetDefinition(itemDef.ItemId, out furnitureDef))
            {
                return false;
            }

            slotIndex = slot.SlotIndex;
            return true;
        }

        private Vector2Int ResolveTargetCell()
        {
            Vector2 playerPos = m_PlayerMotor != null ? (Vector2)m_PlayerMotor.transform.position : Vector2.zero;
            Vector2 facing = m_PlayerMotor != null ? m_PlayerMotor.FacingDirection : Vector2.down;

            if (_useMouseCursorAim && Camera.main != null && Mouse.current != null)
            {
                Vector2 screenPos = Mouse.current.position.ReadValue();
                if (screenPos.x > 4f && screenPos.y > 4f && screenPos.x < Screen.width - 4f && screenPos.y < Screen.height - 4f)
                {
                    Vector3 world = Camera.main.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -Camera.main.transform.position.z));
                    Vector2 world2D = new Vector2(world.x, world.y);
                    if (Vector2.Distance(playerPos, world2D) <= 2.8f)
                    {
                        return GridCoordinateService.WorldToCell(world2D);
                    }
                }
            }

            return GridCoordinateService.GetFrontCell(playerPos, facing, reachDistance: 1.05f);
        }

        private void UpdateAimSourceFromPointer()
        {
            if (m_InputController != null && m_InputController.MoveInput.sqrMagnitude > 0.01f)
            {
                _useMouseCursorAim = false;
                return;
            }

            if (Mouse.current != null)
            {
                Vector2 curPos = Mouse.current.position.ReadValue();
                if ((curPos - _lastMouseScreenPos).sqrMagnitude > 16f &&
                    curPos.x > 4f && curPos.y > 4f)
                {
                    _lastMouseScreenPos = curPos;
                    _useMouseCursorAim = true;
                }
            }
        }

        private void BindInputEvents()
        {
            if (!isActiveAndEnabled || m_InputController == null) return;

            m_InputController.PrimaryActionPressed -= HandlePrimaryPressed;
            m_InputController.PrimaryActionPressed += HandlePrimaryPressed;
            m_InputController.SecondaryActionPressed -= HandleSecondaryPressed;
            m_InputController.SecondaryActionPressed += HandleSecondaryPressed;
            m_InputController.RotatePressed -= HandleRotatePressed;
            m_InputController.RotatePressed += HandleRotatePressed;
        }

        private void UnbindInputEvents()
        {
            if (m_InputController == null) return;

            m_InputController.PrimaryActionPressed -= HandlePrimaryPressed;
            m_InputController.SecondaryActionPressed -= HandleSecondaryPressed;
            m_InputController.RotatePressed -= HandleRotatePressed;
        }

        private void BindDomainEvents()
        {
            if (!isActiveAndEnabled) return;

            if (_inventory != null)
            {
                _inventory.SelectedHotbarSlotChanged -= HandleSelectedHotbarChanged;
                _inventory.SelectedHotbarSlotChanged += HandleSelectedHotbarChanged;
            }

            if (_placementService != null)
            {
                _placementService.ObjectPlaced -= HandleObjectPlaced;
                _placementService.ObjectPlaced += HandleObjectPlaced;
                _placementService.ObjectRemoved -= HandleObjectRemoved;
                _placementService.ObjectRemoved += HandleObjectRemoved;
                _placementService.ObjectMoved -= HandleObjectMoved;
                _placementService.ObjectMoved += HandleObjectMoved;
                _placementService.PlacedObjectsReloaded -= SyncAllPlacedVisuals;
                _placementService.PlacedObjectsReloaded += SyncAllPlacedVisuals;
            }
        }

        private void UnbindDomainEvents()
        {
            if (_inventory != null)
            {
                _inventory.SelectedHotbarSlotChanged -= HandleSelectedHotbarChanged;
            }

            if (_placementService != null)
            {
                _placementService.ObjectPlaced -= HandleObjectPlaced;
                _placementService.ObjectRemoved -= HandleObjectRemoved;
                _placementService.ObjectMoved -= HandleObjectMoved;
                _placementService.PlacedObjectsReloaded -= SyncAllPlacedVisuals;
            }
        }

        private void HandleSelectedHotbarChanged(int _)
        {
            _cancelledCurrentSelection = false;
            _rotationSteps = 0;
        }

        private void HandlePrimaryPressed()
        {
            if (_gameStateService != null && !_gameStateService.IsGameplayInputAllowed) return;
            if (!IsPlacementActive) return;
            _queuedConfirmAction = true;
        }

        private void HandleSecondaryPressed()
        {
            if (_gameStateService != null && !_gameStateService.IsGameplayInputAllowed) return;
            CancelActivePlacement(notifyFeedback: true);
        }

        private void HandleRotatePressed()
        {
            if (_gameStateService != null && !_gameStateService.IsGameplayInputAllowed) return;
            if (!ResolveActiveFurnitureDefinition(out _, out FurnitureDefinition furnDef)) return;

            if (!furnDef.CanRotate)
            {
                PlacementFeedback?.Invoke($"{furnDef.DisplayName} không hỗ trợ xoay.", false);
                return;
            }

            _rotationSteps = PlacedObjectState.NormalizeRotationSteps(_rotationSteps + 1);
            PlacementFeedback?.Invoke($"Đã xoay {furnDef.DisplayName} ({_rotationSteps * 90}°)", true);
        }

        private void HandleObjectPlaced(PlacedObjectState state)
        {
            SpawnOrUpdateVisual(state);
        }

        private void HandleObjectMoved(PlacedObjectState state)
        {
            SpawnOrUpdateVisual(state);
        }

        private void HandleObjectRemoved(PlacedObjectState state)
        {
            if (state != null && _spawnedInstances.TryGetValue(state.InstanceId, out PlacedFurniture inst))
            {
                _spawnedInstances.Remove(state.InstanceId);
                if (inst != null)
                {
                    Destroy(inst.gameObject);
                }
            }
        }

        private PlacementActionResult HandleInteractRemove(string instanceId)
        {
            if (_placementService == null)
            {
                return PlacementActionResult.Fail(PlacementFailureReason.InvalidFurniture, "Hệ thống đặt đồ chưa sẵn sàng.");
            }

            PlacementActionResult result = _placementService.TryRemoveById(instanceId);
            PlacementFeedback?.Invoke(result.Message, result.Succeeded);
            return result;
        }

        private void SyncAllPlacedVisuals()
        {
            foreach (PlacedFurniture existing in _spawnedInstances.Values)
            {
                if (existing != null) Destroy(existing.gameObject);
            }
            _spawnedInstances.Clear();

            if (_placementService == null) return;

            List<PlacedObjectState> states = _placementService.GetAllSnapshots();
            for (int i = 0; i < states.Count; i++)
            {
                SpawnOrUpdateVisual(states[i]);
            }
        }

        private void SpawnOrUpdateVisual(PlacedObjectState state)
        {
            if (state == null || m_FurnitureDatabase == null ||
                !m_FurnitureDatabase.TryGetDefinition(state.FurnitureId, out FurnitureDefinition def) ||
                def.WorldPrefab == null)
            {
                return;
            }

            if (!_spawnedInstances.TryGetValue(state.InstanceId, out PlacedFurniture instance) || instance == null)
            {
                GameObject go = Instantiate(def.WorldPrefab, m_PlacedRoot);
                go.name = $"{def.FurnitureId}_{state.InstanceId}";
                instance = go.GetComponent<PlacedFurniture>();
                if (instance == null)
                {
                    Destroy(go);
                    return;
                }
                _spawnedInstances[state.InstanceId] = instance;
            }

            instance.BindRuntimeState(state, def, HandleInteractRemove);
        }
    }
}
