using System;
using System.Collections.Generic;
using DreamIsland.Core;
using DreamIsland.Player;
using UnityEngine;

namespace DreamIsland.Interaction
{
    /// <summary>
    /// Scans nearby interactables, exposes current best target, and executes interaction safely.
    /// </summary>
    public sealed class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private float m_InteractRange = 1.6f;
        [SerializeField] private float m_InteractCooldown = 0.15f;
        [SerializeField] private LayerMask m_InteractableLayerMask = ~0;
        [SerializeField] private LayerMask m_ObstacleLayerMask = 0;
        [SerializeField] private PlayerMotor2D m_Motor;
        [SerializeField] private PlayerInputController m_InputController;

        private readonly List<Collider2D> _overlapResults = new List<Collider2D>(16);
        private readonly List<IInteractable> _discoveredInteractables = new List<IInteractable>(16);
        private readonly List<InteractionCandidate> _candidates = new List<InteractionCandidate>(16);

        private ContactFilter2D _interactableFilter;
        private GameStateService _gameStateService;
        private float _lastInteractTime = -10f;

        public IInteractable CurrentTarget { get; private set; }

        public event Action<IInteractable> TargetChanged;
        public event Action<string, bool> InteractionFeedback;

        private void Awake()
        {
            if (m_Motor == null) m_Motor = GetComponent<PlayerMotor2D>();
            if (m_InputController == null) m_InputController = GetComponent<PlayerInputController>();
            ConfigureFilter();
        }

        private void OnEnable()
        {
            ConfigureFilter();
            if (m_InputController != null)
            {
                m_InputController.InteractPressed += HandleInteractPressed;
            }
        }

        private void OnDisable()
        {
            if (m_InputController != null)
            {
                m_InputController.InteractPressed -= HandleInteractPressed;
            }

            SetCurrentTarget(null);
        }

        public void SetGameStateService(GameStateService gameStateService)
        {
            _gameStateService = gameStateService;
        }

        public void ConfigureLayers(LayerMask interactableMask, LayerMask obstacleMask)
        {
            m_InteractableLayerMask = interactableMask;
            m_ObstacleLayerMask = obstacleMask;
            ConfigureFilter();
        }

        private void ConfigureFilter()
        {
            _interactableFilter = new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = m_InteractableLayerMask,
                useTriggers = true
            };
        }

        private void Update()
        {
            if (_gameStateService != null && !_gameStateService.IsGameplayInputAllowed)
            {
                SetCurrentTarget(null);
                return;
            }

            RefreshTarget();
        }

        public void RefreshTarget()
        {
            Vector2 origin = transform.position;
            Vector2 facing = m_Motor != null ? m_Motor.FacingDirection : Vector2.down;

            _overlapResults.Clear();
            _discoveredInteractables.Clear();
            _candidates.Clear();

            Physics2D.OverlapCircle(origin, m_InteractRange, _interactableFilter, _overlapResults);

            for (int i = 0; i < _overlapResults.Count; i++)
            {
                Collider2D col = _overlapResults[i];
                if (col == null || col.gameObject == gameObject)
                {
                    continue;
                }

                IInteractable interactable = col.GetComponentInParent<IInteractable>();
                if (interactable == null || _discoveredInteractables.Contains(interactable))
                {
                    continue;
                }

                Transform targetTransform = interactable.InteractionTransform != null
                    ? interactable.InteractionTransform
                    : col.transform;
                Vector2 targetPos = targetTransform.position;

                bool clearSight = HasClearLineOfSight(origin, targetPos, targetTransform);
                int idx = _discoveredInteractables.Count;
                _discoveredInteractables.Add(interactable);
                _candidates.Add(new InteractionCandidate(idx, targetPos, interactable.Priority, clearSight));
            }

            int bestIndex = InteractionTargetSelector.SelectBestCandidateIndex(
                origin,
                facing,
                m_InteractRange,
                _candidates);

            SetCurrentTarget(bestIndex >= 0 ? _discoveredInteractables[bestIndex] : null);
        }

        public bool TryInteract()
        {
            if (_gameStateService != null && !_gameStateService.IsGameplayInputAllowed)
            {
                return false;
            }

            if (Time.time - _lastInteractTime < m_InteractCooldown)
            {
                return false;
            }

            RefreshTarget();
            if (CurrentTarget == null)
            {
                return false;
            }

            _lastInteractTime = Time.time;

            Vector2 facing = m_Motor != null ? m_Motor.FacingDirection : Vector2.down;
            var context = new InteractionContext(gameObject, transform.position, facing);

            if (!CurrentTarget.CanInteract(context, out string blockedReason))
            {
                if (!string.IsNullOrEmpty(blockedReason))
                {
                    InteractionFeedback?.Invoke(blockedReason, false);
                }

                return false;
            }

            InteractionResult result = CurrentTarget.Interact(context);
            if (!string.IsNullOrEmpty(result.Message))
            {
                InteractionFeedback?.Invoke(result.Message, result.Succeeded);
            }

            return result.Succeeded;
        }

        private void HandleInteractPressed()
        {
            TryInteract();
        }

        private bool HasClearLineOfSight(Vector2 origin, Vector2 targetPos, Transform targetRoot)
        {
            if (m_ObstacleLayerMask == 0)
            {
                return true;
            }

            RaycastHit2D hit = Physics2D.Linecast(origin, targetPos, m_ObstacleLayerMask);
            if (hit.collider == null)
            {
                return true;
            }

            return hit.collider.transform == targetRoot || hit.collider.transform.IsChildOf(targetRoot);
        }

        private void SetCurrentTarget(IInteractable next)
        {
            if (ReferenceEquals(CurrentTarget, next))
            {
                return;
            }

            CurrentTarget = next;
            TargetChanged?.Invoke(CurrentTarget);
        }
    }
}
