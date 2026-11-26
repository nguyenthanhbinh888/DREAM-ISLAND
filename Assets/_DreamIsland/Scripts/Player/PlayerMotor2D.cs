using DreamIsland.Core;
using UnityEngine;

namespace DreamIsland.Player
{
    /// <summary>
    /// Physics2D-based 8-directional top-down character motor.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PlayerMotor2D : MonoBehaviour
    {
        [SerializeField] private float m_MoveSpeed = 5f;
        [SerializeField] private PlayerInputController m_InputController;

        private Rigidbody2D _rigidbody;
        private GameStateService _gameStateService;

        public Vector2 CurrentMoveInput { get; private set; }
        public Vector2 FacingDirection { get; private set; } = Vector2.down;
        public bool IsMoving => CurrentMoveInput.sqrMagnitude >= MovementMath.InputDeadzone * MovementMath.InputDeadzone;
        public float MoveSpeed => m_MoveSpeed;

        private void Awake()
        {
            _rigidbody = GetComponent<Rigidbody2D>();
            _rigidbody.gravityScale = 0f;
            _rigidbody.freezeRotation = true;
            _rigidbody.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            _rigidbody.interpolation = RigidbodyInterpolation2D.Interpolate;

            if (m_InputController == null)
            {
                m_InputController = GetComponent<PlayerInputController>();
            }
        }

        public void SetGameStateService(GameStateService gameStateService)
        {
            if (_gameStateService != null)
            {
                _gameStateService.StateChanged -= OnGameStateChanged;
            }

            _gameStateService = gameStateService;
            if (_gameStateService != null)
            {
                _gameStateService.StateChanged += OnGameStateChanged;
                ApplyGameplayInputLockState();
            }
        }

        private void OnDestroy()
        {
            if (_gameStateService != null)
            {
                _gameStateService.StateChanged -= OnGameStateChanged;
            }
        }

        private void OnGameStateChanged(GameState _, GameState __)
        {
            ApplyGameplayInputLockState();
        }

        private void ApplyGameplayInputLockState()
        {
            if (_gameStateService == null || _gameStateService.IsGameplayInputAllowed)
            {
                return;
            }

            CurrentMoveInput = Vector2.zero;
            if (_rigidbody != null)
            {
                _rigidbody.linearVelocity = Vector2.zero;
            }
        }

        public void SetMoveSpeed(float speed)
        {
            m_MoveSpeed = Mathf.Max(0.1f, speed);
        }

        private void Update()
        {
            if (_gameStateService != null && !_gameStateService.IsGameplayInputAllowed)
            {
                CurrentMoveInput = Vector2.zero;
                return;
            }

            Vector2 raw = m_InputController != null ? m_InputController.MoveInput : Vector2.zero;
            CurrentMoveInput = MovementMath.NormalizeMoveInput(raw);
            FacingDirection = MovementMath.ResolveFacingDirection(CurrentMoveInput, FacingDirection);
        }

        private void FixedUpdate()
        {
            if (_rigidbody == null)
            {
                return;
            }

            if (_gameStateService != null && !_gameStateService.IsGameplayInputAllowed)
            {
                _rigidbody.linearVelocity = Vector2.zero;
                return;
            }

            _rigidbody.linearVelocity = CurrentMoveInput * m_MoveSpeed;
        }
    }
}
