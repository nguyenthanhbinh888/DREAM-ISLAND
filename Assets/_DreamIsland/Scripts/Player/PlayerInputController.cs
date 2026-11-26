using System;
using DreamIsland.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DreamIsland.Player
{
    /// <summary>
    /// Reads centralized InputActionAsset bindings and respects GameStateService input locks.
    /// </summary>
    public sealed class PlayerInputController : MonoBehaviour
    {
        [SerializeField] private InputActionAsset m_InputActions;

        private GameStateService _gameStateService;
        private InputActionMap _playerMap;
        private InputAction _moveAction;
        private InputAction _interactAction;
        private InputAction _primaryAction;
        private InputAction _secondaryAction;
        private InputAction _rotateAction;
        private InputAction _scrollHotbarAction;
        private InputAction _toggleInventoryAction;
        private InputAction _toggleQuestAction;
        private InputAction _toggleMapAction;
        private InputAction _pauseOrCloseAction;
        private InputAction[] _hotbarActions;

        public Vector2 MoveInput
        {
            get
            {
                if (!IsGameplayAllowed() || _moveAction == null)
                {
                    return Vector2.zero;
                }

                return MovementMath.NormalizeMoveInput(_moveAction.ReadValue<Vector2>());
            }
        }

        public event Action InteractPressed;
        public event Action PrimaryActionPressed;
        public event Action SecondaryActionPressed;
        public event Action RotatePressed;
        public event Action<int> HotbarSlotSelected;
        public event Action<int> HotbarScrolled;
        public event Action ToggleInventoryPressed;
        public event Action ToggleQuestPressed;
        public event Action ToggleMapPressed;
        public event Action PauseOrClosePressed;

        public void SetGameStateService(GameStateService gameStateService)
        {
            _gameStateService = gameStateService;
        }

        public void SetInputActions(InputActionAsset inputActions)
        {
            if (isActiveAndEnabled)
            {
                UnbindActions();
            }

            m_InputActions = inputActions;

            if (isActiveAndEnabled)
            {
                BindActions();
            }
        }

        private void OnEnable()
        {
            BindActions();
        }

        private void OnDisable()
        {
            UnbindActions();
        }

        private bool IsGameplayAllowed()
        {
            return _gameStateService == null || _gameStateService.IsGameplayInputAllowed;
        }

        private void BindActions()
        {
            if (m_InputActions == null)
            {
                return;
            }

            _playerMap = m_InputActions.FindActionMap("Player", false);
            if (_playerMap == null)
            {
                Debug.LogWarning("[PlayerInputController] 'Player' action map not found.", this);
                return;
            }

            _moveAction = _playerMap.FindAction("Move", false);
            _interactAction = _playerMap.FindAction("Interact", false);
            _primaryAction = _playerMap.FindAction("PrimaryAction", false);
            _secondaryAction = _playerMap.FindAction("SecondaryAction", false);
            _rotateAction = _playerMap.FindAction("Rotate", false);
            _scrollHotbarAction = _playerMap.FindAction("ScrollHotbar", false);
            _toggleInventoryAction = _playerMap.FindAction("ToggleInventory", false);
            _toggleQuestAction = _playerMap.FindAction("ToggleQuest", false);
            _toggleMapAction = _playerMap.FindAction("ToggleMap", false);
            _pauseOrCloseAction = _playerMap.FindAction("PauseOrClose", false);

            _hotbarActions = new InputAction[6];
            for (int i = 0; i < 6; i++)
            {
                _hotbarActions[i] = _playerMap.FindAction($"Hotbar{i + 1}", false);
            }

            if (_interactAction != null) _interactAction.performed += OnInteractPerformed;
            if (_primaryAction != null) _primaryAction.performed += OnPrimaryPerformed;
            if (_secondaryAction != null) _secondaryAction.performed += OnSecondaryPerformed;
            if (_rotateAction != null) _rotateAction.performed += OnRotatePerformed;
            if (_scrollHotbarAction != null) _scrollHotbarAction.performed += OnScrollHotbarPerformed;
            if (_toggleInventoryAction != null) _toggleInventoryAction.performed += OnInventoryPerformed;
            if (_toggleQuestAction != null) _toggleQuestAction.performed += OnQuestPerformed;
            if (_toggleMapAction != null) _toggleMapAction.performed += OnMapPerformed;
            if (_pauseOrCloseAction != null) _pauseOrCloseAction.performed += OnPausePerformed;

            if (_hotbarActions[0] != null) _hotbarActions[0].performed += OnHotbar1;
            if (_hotbarActions[1] != null) _hotbarActions[1].performed += OnHotbar2;
            if (_hotbarActions[2] != null) _hotbarActions[2].performed += OnHotbar3;
            if (_hotbarActions[3] != null) _hotbarActions[3].performed += OnHotbar4;
            if (_hotbarActions[4] != null) _hotbarActions[4].performed += OnHotbar5;
            if (_hotbarActions[5] != null) _hotbarActions[5].performed += OnHotbar6;

            _playerMap.Enable();
        }

        private void UnbindActions()
        {
            if (_interactAction != null) _interactAction.performed -= OnInteractPerformed;
            if (_primaryAction != null) _primaryAction.performed -= OnPrimaryPerformed;
            if (_secondaryAction != null) _secondaryAction.performed -= OnSecondaryPerformed;
            if (_rotateAction != null) _rotateAction.performed -= OnRotatePerformed;
            if (_scrollHotbarAction != null) _scrollHotbarAction.performed -= OnScrollHotbarPerformed;
            if (_toggleInventoryAction != null) _toggleInventoryAction.performed -= OnInventoryPerformed;
            if (_toggleQuestAction != null) _toggleQuestAction.performed -= OnQuestPerformed;
            if (_toggleMapAction != null) _toggleMapAction.performed -= OnMapPerformed;
            if (_pauseOrCloseAction != null) _pauseOrCloseAction.performed -= OnPausePerformed;

            if (_hotbarActions != null)
            {
                if (_hotbarActions[0] != null) _hotbarActions[0].performed -= OnHotbar1;
                if (_hotbarActions[1] != null) _hotbarActions[1].performed -= OnHotbar2;
                if (_hotbarActions[2] != null) _hotbarActions[2].performed -= OnHotbar3;
                if (_hotbarActions[3] != null) _hotbarActions[3].performed -= OnHotbar4;
                if (_hotbarActions[4] != null) _hotbarActions[4].performed -= OnHotbar5;
                if (_hotbarActions[5] != null) _hotbarActions[5].performed -= OnHotbar6;
            }

            _playerMap?.Disable();
            _playerMap = null;
        }

        private void OnInteractPerformed(InputAction.CallbackContext ctx)
        {
            if (IsGameplayAllowed()) InteractPressed?.Invoke();
        }

        private void OnPrimaryPerformed(InputAction.CallbackContext ctx)
        {
            if (IsGameplayAllowed()) PrimaryActionPressed?.Invoke();
        }

        private void OnSecondaryPerformed(InputAction.CallbackContext ctx)
        {
            if (IsGameplayAllowed()) SecondaryActionPressed?.Invoke();
        }

        private void OnRotatePerformed(InputAction.CallbackContext ctx)
        {
            if (IsGameplayAllowed()) RotatePressed?.Invoke();
        }

        private void OnScrollHotbarPerformed(InputAction.CallbackContext ctx)
        {
            if (!IsGameplayAllowed())
            {
                return;
            }

            float y = ctx.ReadValue<Vector2>().y;
            if (Mathf.Abs(y) > 0.01f)
            {
                HotbarScrolled?.Invoke(y > 0f ? -1 : 1);
            }
        }

        private void OnInventoryPerformed(InputAction.CallbackContext ctx)
        {
            if (_gameStateService == null || _gameStateService.CurrentState != GameState.Paused)
            {
                ToggleInventoryPressed?.Invoke();
            }
        }

        private void OnQuestPerformed(InputAction.CallbackContext ctx)
        {
            if (_gameStateService == null || _gameStateService.CurrentState != GameState.Paused)
            {
                ToggleQuestPressed?.Invoke();
            }
        }

        private void OnMapPerformed(InputAction.CallbackContext ctx)
        {
            if (_gameStateService == null || _gameStateService.CurrentState != GameState.Paused)
            {
                ToggleMapPressed?.Invoke();
            }
        }

        private void OnPausePerformed(InputAction.CallbackContext ctx)
        {
            PauseOrClosePressed?.Invoke();
        }

        private void OnHotbar1(InputAction.CallbackContext ctx) { if (IsGameplayAllowed()) HotbarSlotSelected?.Invoke(0); }
        private void OnHotbar2(InputAction.CallbackContext ctx) { if (IsGameplayAllowed()) HotbarSlotSelected?.Invoke(1); }
        private void OnHotbar3(InputAction.CallbackContext ctx) { if (IsGameplayAllowed()) HotbarSlotSelected?.Invoke(2); }
        private void OnHotbar4(InputAction.CallbackContext ctx) { if (IsGameplayAllowed()) HotbarSlotSelected?.Invoke(3); }
        private void OnHotbar5(InputAction.CallbackContext ctx) { if (IsGameplayAllowed()) HotbarSlotSelected?.Invoke(4); }
        private void OnHotbar6(InputAction.CallbackContext ctx) { if (IsGameplayAllowed()) HotbarSlotSelected?.Invoke(5); }
    }
}
