using System;
using DreamIsland.Core;
using DreamIsland.Interaction;
using UnityEngine;

namespace DreamIsland.Animals
{
    /// <summary>
    /// Cozy wandering animal presentation & interactable wrapper synced with AnimalService.
    /// Moves cleanly inside a bounded home pen without intersecting Water or Obstacles.
    /// </summary>
    public sealed class AnimalController : MonoBehaviour, IInteractable
    {
        [SerializeField] private string m_InstanceId = string.Empty;
        [SerializeField] private string m_AnimalId = "animal_chicken";
        [SerializeField] private AnimalDefinition m_Definition;
        [SerializeField] private Vector2 m_HomeCenter = Vector2.zero;
        [SerializeField] private Vector2 m_WanderHalfExtents = new Vector2(1.5f, 1.0f);
        [SerializeField] private SpriteRenderer m_SpriteRenderer;
        [SerializeField] private LayerMask m_BlockingMask;
        [SerializeField] private int m_Priority = 2;

        private AnimalService _animalService;
        private GameStateService _gameStateService;
        private System.Random _rng;
        private Vector2 _targetPos;
        private float _waitTimer = 1.0f;
        private float _animTimer;
        private int _frameIndex;
        private bool _isMoving;

        public string InstanceId => m_InstanceId;
        public string AnimalId => m_AnimalId;

        public string InteractionId => m_InstanceId;
        public int Priority => m_Priority;
        public Transform InteractionTransform => transform;

        public string PromptText
        {
            get
            {
                string label = m_Definition != null ? m_Definition.DisplayName : "Vật nuôi";
                AnimalRuntimeState state = _animalService != null ? _animalService.GetSnapshot(m_InstanceId) : null;
                if (state != null && state.HasReadyProduct)
                {
                    return $"Thu sản phẩm từ {label} [E]";
                }
                if (state != null && state.FedToday)
                {
                    return $"Vuốt ve {label} [E]";
                }
                return $"Chăm sóc / Cho {label} ăn [E]";
            }
        }

        public event Action<string, bool> AnimalFeedback;

        public void Configure(
            string instanceId,
            AnimalDefinition definition,
            Vector2 homeCenter,
            Vector2 wanderHalfExtents,
            SpriteRenderer spriteRenderer,
            LayerMask blockingMask)
        {
            m_InstanceId = instanceId;
            m_Definition = definition;
            m_AnimalId = definition != null ? definition.AnimalId : string.Empty;
            m_HomeCenter = homeCenter;
            m_WanderHalfExtents = wanderHalfExtents;
            m_SpriteRenderer = spriteRenderer;
            m_BlockingMask = blockingMask;
            transform.position = new Vector3(homeCenter.x, homeCenter.y, 0f);
            _targetPos = homeCenter;
        }

        public void SetDependencies(AnimalService animalService, GameStateService gameStateService)
        {
            Unbind();
            _animalService = animalService;
            _gameStateService = gameStateService;
            _rng = new System.Random((m_InstanceId ?? name).GetHashCode() ^ 42);
            _animalService?.RegisterAnimal(m_InstanceId, m_AnimalId, transform.position);
            Bind();
            SyncFromService();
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

        private void OnEnable() => Bind();
        private void OnDisable() => Unbind();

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
            if (_animalService == null)
            {
                blockedReason = "Hệ thống vật nuôi chưa sẵn sàng.";
                return false;
            }

            blockedReason = string.Empty;
            return true;
        }

        public InteractionResult Interact(InteractionContext context)
        {
            if (_animalService == null)
            {
                return InteractionResult.Failure("Vật nuôi chưa sẵn sàng.");
            }

            AnimalActionResult res = _animalService.Interact(m_InstanceId);
            AnimalFeedback?.Invoke(res.Message, res.Succeeded);
            return res.Succeeded ? InteractionResult.Success(res.Message) : InteractionResult.Failure(res.Message);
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
                _waitTimer = 1.6f + (_rng != null ? (float)_rng.NextDouble() * 1.4f : 0.5f);
                return;
            }

            Vector2 dir = toTarget / dist;
            float step = m_Definition.MoveSpeed * dt;
            Vector2 next = current + dir * Mathf.Min(step, dist);

            Collider2D hit = Physics2D.OverlapCircle(next, 0.24f, m_BlockingMask);
            if (hit != null && hit.gameObject != gameObject)
            {
                _isMoving = false;
                _waitTimer = 0.8f;
                return;
            }

            transform.position = new Vector3(next.x, next.y, 0f);
            _isMoving = true;
            if (m_SpriteRenderer != null && Mathf.Abs(dir.x) > 0.05f)
            {
                m_SpriteRenderer.flipX = dir.x < 0f;
            }

            _animalService?.UpdatePosition(m_InstanceId, next);
        }

        private void PickNewTarget()
        {
            if (_rng == null) _rng = new System.Random((m_InstanceId ?? name).GetHashCode());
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
            if (_animTimer >= 0.16f)
            {
                _animTimer = 0f;
                _frameIndex = (_frameIndex + 1) % m_Definition.Frames.Length;
                m_SpriteRenderer.sprite = m_Definition.Frames[_frameIndex];
            }
        }

        private void Bind()
        {
            if (!isActiveAndEnabled || _animalService == null) return;
            _animalService.AnimalsReloaded -= SyncFromService;
            _animalService.AnimalsReloaded += SyncFromService;
        }

        private void Unbind()
        {
            if (_animalService != null)
            {
                _animalService.AnimalsReloaded -= SyncFromService;
            }
        }

        private void SyncFromService()
        {
            AnimalRuntimeState state = _animalService != null ? _animalService.GetSnapshot(m_InstanceId) : null;
            if (state != null)
            {
                transform.position = new Vector3(state.Position.x, state.Position.y, 0f);
                _targetPos = state.Position;
                _waitTimer = 0.8f;
            }
        }
    }
}
