using System;
using DreamIsland.Core;
using DreamIsland.Interaction;
using DreamIsland.TimeSystem;
using UnityEngine;

namespace DreamIsland.Social
{
    /// <summary>
    /// Cozy island villager presentation, gentle wander AI, sprite animation, and [E] dialogue interactable.
    /// </summary>
    public sealed class IslandNpcController : MonoBehaviour, IInteractable
    {
        [SerializeField] private string m_NpcId = string.Empty;
        [SerializeField] private NpcDefinition m_Definition;
        [SerializeField] private Vector2 m_HomeCenter = Vector2.zero;
        [SerializeField] private Vector2 m_WanderHalfExtents = new Vector2(1.4f, 0.9f);
        [SerializeField] private SpriteRenderer m_SpriteRenderer;
        [SerializeField] private LayerMask m_BlockingMask;
        [SerializeField] private int m_Priority = 2;

        private NpcService _npcService;
        private GameClock _gameClock;
        private GameStateService _gameStateService;
        private Action<string> _openDialogueCallback;
        private System.Random _rng;
        private Vector2 _targetPos;
        private float _waitTimer = 1.2f;
        private float _animTimer;
        private int _frameIndex;
        private bool _isMoving;

        public string NpcId => !string.IsNullOrEmpty(m_NpcId) ? m_NpcId : (m_Definition != null ? m_Definition.NpcId : string.Empty);
        public string InteractionId => NpcId;
        public int Priority => m_Priority;
        public Transform InteractionTransform => transform;

        public string PromptText
        {
            get
            {
                string label = m_Definition != null && !string.IsNullOrWhiteSpace(m_Definition.DisplayName)
                    ? m_Definition.DisplayName
                    : "Dân đảo";
                return $"Trò chuyện với {label} [E]";
            }
        }

        public void Configure(
            NpcDefinition definition,
            Vector2 homeCenter,
            Vector2 wanderHalfExtents,
            SpriteRenderer spriteRenderer,
            LayerMask blockingMask)
        {
            m_Definition = definition;
            m_NpcId = definition != null ? definition.NpcId : string.Empty;
            m_HomeCenter = homeCenter;
            m_WanderHalfExtents = wanderHalfExtents;
            m_SpriteRenderer = spriteRenderer;
            m_BlockingMask = blockingMask;
            transform.position = new Vector3(homeCenter.x, homeCenter.y, 0f);
            _targetPos = homeCenter;

            if (m_SpriteRenderer != null && m_Definition != null && m_Definition.Portrait != null)
            {
                m_SpriteRenderer.sprite = m_Definition.Portrait;
            }
        }

        public void SetDependencies(
            NpcService npcService,
            GameClock gameClock,
            GameStateService gameStateService,
            Action<string> openDialogueCallback)
        {
            _npcService = npcService;
            _gameClock = gameClock;
            _gameStateService = gameStateService;
            _openDialogueCallback = openDialogueCallback;
            _rng = new System.Random((NpcId ?? name).GetHashCode() ^ 99);
        }

        private void Awake()
        {
            if (m_SpriteRenderer == null) m_SpriteRenderer = GetComponent<SpriteRenderer>();
            if (m_BlockingMask.value == 0)
            {
                m_BlockingMask = LayerMask.GetMask("Obstacles", "WorldBounds", "Player");
            }
            _targetPos = transform.position;
        }

        private void Update()
        {
            if (_gameStateService != null && !_gameStateService.IsGameplayInputAllowed)
            {
                return;
            }

            StepWander(Time.deltaTime);
            StepSpriteAnimation(Time.deltaTime);
        }

        public bool CanInteract(InteractionContext context, out string blockedReason)
        {
            if (_npcService == null || _openDialogueCallback == null)
            {
                blockedReason = "Dân đảo đang bận lúc này.";
                return false;
            }

            blockedReason = string.Empty;
            return true;
        }

        public InteractionResult Interact(InteractionContext context)
        {
            if (_openDialogueCallback == null || string.IsNullOrEmpty(NpcId))
            {
                return InteractionResult.Failure("Không thể trò chuyện lúc này.");
            }

            _waitTimer = 3.0f;
            _isMoving = false;
            _openDialogueCallback.Invoke(NpcId);
            return InteractionResult.Success();
        }

        private void StepWander(float dt)
        {
            if (dt <= 0f || m_Definition == null) return;

            if (_waitTimer > 0f)
            {
                _isMoving = false;
                _waitTimer -= dt;
                if (_waitTimer <= 0f)
                {
                    PickNewTarget();
                }
                return;
            }

            Vector2 current = transform.position;
            Vector2 toTarget = _targetPos - current;
            float dist = toTarget.magnitude;
            if (dist <= 0.08f)
            {
                _isMoving = false;
                _waitTimer = 2.0f + (_rng != null ? (float)_rng.NextDouble() * 1.8f : 0.8f);
                return;
            }

            Vector2 dir = toTarget / dist;
            float step = m_Definition.MoveSpeed * dt;
            Vector2 next = current + dir * Mathf.Min(step, dist);

            Collider2D hit = Physics2D.OverlapCircle(next, 0.25f, m_BlockingMask);
            if (hit != null && hit.gameObject != gameObject)
            {
                _isMoving = false;
                _waitTimer = 1.0f;
                return;
            }

            transform.position = new Vector3(next.x, next.y, 0f);
            _isMoving = true;
            if (m_SpriteRenderer != null && Mathf.Abs(dir.x) > 0.05f)
            {
                m_SpriteRenderer.flipX = dir.x < 0f;
            }
        }

        private void PickNewTarget()
        {
            if (_rng == null) _rng = new System.Random((NpcId ?? name).GetHashCode());
            float rx = (float)(_rng.NextDouble() * 2.0 - 1.0) * Mathf.Max(0.25f, m_WanderHalfExtents.x);
            float ry = (float)(_rng.NextDouble() * 2.0 - 1.0) * Mathf.Max(0.25f, m_WanderHalfExtents.y);
            _targetPos = m_HomeCenter + new Vector2(rx, ry);
        }

        private void StepSpriteAnimation(float dt)
        {
            if (m_SpriteRenderer == null || m_Definition == null || m_Definition.Frames == null || m_Definition.Frames.Length == 0)
            {
                return;
            }

            if (!_isMoving)
            {
                m_SpriteRenderer.sprite = m_Definition.Frames[0];
                return;
            }

            _animTimer += dt;
            if (_animTimer >= 0.18f)
            {
                _animTimer = 0f;
                _frameIndex = (_frameIndex + 1) % m_Definition.Frames.Length;
                m_SpriteRenderer.sprite = m_Definition.Frames[_frameIndex];
            }
        }
    }
}
