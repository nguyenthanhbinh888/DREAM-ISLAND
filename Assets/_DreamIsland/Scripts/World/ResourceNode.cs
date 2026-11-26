using System;
using System.Collections;
using DreamIsland.Interaction;
using DreamIsland.Inventory;
using DreamIsland.Player;
using UnityEngine;

namespace DreamIsland.World
{
    /// <summary>
    /// Harvestable world resource (Tree, Rock) with tool requirement, durability, atomic loot grant,
    /// double-reward protection, and timed/daily respawn.
    /// </summary>
    public sealed class ResourceNode : MonoBehaviour, IToolTarget, IInteractable
    {
        [Header("Definition")]
        [SerializeField] private string m_NodeId = string.Empty;
        [SerializeField] private string m_DisplayName = "Cây gỗ";
        [SerializeField] private ToolType m_RequiredTool = ToolType.Axe;
        [SerializeField] private int m_MaxDurability = 3;
        [SerializeField] private string m_DropItemId = "res_wood";
        [SerializeField] private int m_DropAmount = 2;
        [SerializeField] private float m_RespawnSeconds = 25f;
        [SerializeField] private int m_Priority = 1;

        [Header("Scene References")]
        [SerializeField] private SpriteRenderer m_SpriteRenderer;
        [SerializeField] private Sprite m_ActiveSprite;
        [SerializeField] private Sprite m_DepletedSprite;
        [SerializeField] private Collider2D m_SolidCollider;
        [SerializeField] private Collider2D m_InteractTrigger;

        private InventoryService _inventory;
        private IItemCatalog _catalog;
        private int _currentDurability;
        private bool _isDepleted;
        private float _respawnAtTime = -1f;
        private Vector3 _initialScale = Vector3.one;
        private Coroutine _hitPunchCoroutine;

        public string NodeId => m_NodeId;
        public string DisplayName => m_DisplayName;
        public ToolType RequiredTool => m_RequiredTool;
        public int Priority => m_Priority;
        public Transform TargetTransform => transform;
        public int MaxDurability => Mathf.Max(1, m_MaxDurability);
        public int CurrentDurability => _currentDurability;
        public bool IsDepleted => _isDepleted;
        public int DepletionSequence { get; private set; }
        public string DropItemId => m_DropItemId;
        public int DropAmount => Mathf.Max(1, m_DropAmount);

        // IInteractable
        public string InteractionId => string.IsNullOrEmpty(m_NodeId) ? name : m_NodeId;
        public Transform InteractionTransform => transform;
        public string PromptText => _isDepleted
            ? $"{m_DisplayName} đang hồi phục"
            : $"Khai thác {m_DisplayName} ({GetRequiredToolLabel()}) [Chuột trái / E]";

        public event Action<ResourceNode> NodeDepleted;
        public event Action<ResourceNode> NodeRespawned;

        private void Awake()
        {
            _initialScale = transform.localScale;
            _currentDurability = MaxDurability;
            if (m_SpriteRenderer == null)
            {
                m_SpriteRenderer = GetComponent<SpriteRenderer>();
            }
        }

        private void Update()
        {
            if (_isDepleted && m_RespawnSeconds > 0f && _respawnAtTime > 0f && Time.time >= _respawnAtTime)
            {
                RespawnImmediate();
            }
        }

        public void SetDependencies(InventoryService inventory, IItemCatalog catalog)
        {
            _inventory = inventory;
            _catalog = catalog;
        }

        public void Configure(
            string nodeId,
            string displayName,
            ToolType requiredTool,
            int maxDurability,
            string dropItemId,
            int dropAmount,
            float respawnSeconds,
            Sprite activeSprite,
            Sprite depletedSprite,
            SpriteRenderer spriteRenderer,
            Collider2D solidCollider,
            Collider2D interactTrigger)
        {
            m_NodeId = nodeId ?? string.Empty;
            m_DisplayName = string.IsNullOrEmpty(displayName) ? "Tài nguyên" : displayName;
            m_RequiredTool = requiredTool;
            m_MaxDurability = Mathf.Max(1, maxDurability);
            m_DropItemId = dropItemId ?? string.Empty;
            m_DropAmount = Mathf.Max(1, dropAmount);
            m_RespawnSeconds = Mathf.Max(0f, respawnSeconds);
            m_ActiveSprite = activeSprite;
            m_DepletedSprite = depletedSprite;
            m_SpriteRenderer = spriteRenderer;
            m_SolidCollider = solidCollider;
            m_InteractTrigger = interactTrigger;

            _currentDurability = MaxDurability;
            ApplyVisualState(depleted: false);
        }

        public bool CanInteract(InteractionContext context, out string blockedReason)
        {
            blockedReason = _isDepleted ? $"{m_DisplayName} đang hồi phục." : string.Empty;
            return !_isDepleted;
        }

        public InteractionResult Interact(InteractionContext context)
        {
            if (_isDepleted)
            {
                return InteractionResult.Failure($"{m_DisplayName} đang hồi phục.");
            }

            PlayerToolController toolController = context.Instigator != null
                ? context.Instigator.GetComponent<PlayerToolController>()
                : null;

            if (toolController != null)
            {
                // Route through PlayerToolController so Hotbar selection, cooldown, and ToastFeedbackUI are unified.
                bool ok = toolController.TryUseToolOnTarget(this);
                return ok ? InteractionResult.Success(string.Empty) : InteractionResult.Failure(string.Empty);
            }

            ToolInteractionResult fallback = ApplyTool(ToolType.None, context.Instigator);
            return fallback.Succeeded
                ? InteractionResult.Success(fallback.Message)
                : InteractionResult.Failure(fallback.Message);
        }

        public ToolInteractionResult ApplyTool(ToolType tool, GameObject user)
        {
            if (_isDepleted)
            {
                return ToolInteractionResult.Fail($"{m_DisplayName} đang hồi phục.");
            }

            if (tool != m_RequiredTool)
            {
                return ToolInteractionResult.Fail($"Cần {GetRequiredToolLabel()} để khai thác {m_DisplayName}!");
            }

            int nextDurability = _currentDurability - 1;
            if (nextDurability <= 0 && _inventory != null && !_inventory.CanAddExact(m_DropItemId, DropAmount))
            {
                return ToolInteractionResult.Fail($"Túi đồ đã đầy! Không thể nhận {GetDropDisplayName()}.");
            }

            _currentDurability = Mathf.Max(0, nextDurability);
            TriggerHitFeedback();

            if (_currentDurability > 0)
            {
                return ToolInteractionResult.Success($"{m_DisplayName} ({_currentDurability}/{MaxDurability})");
            }

            // Guard against double-reward BEFORE committing loot or VFX.
            _isDepleted = true;

            if (_inventory != null)
            {
                InventoryTransactionResult grant = _inventory.TryAddExact(m_DropItemId, DropAmount);
                if (!grant.Succeeded)
                {
                    _isDepleted = false;
                    _currentDurability = 1;
                    return ToolInteractionResult.Fail($"Túi đồ đã đầy! Không thể nhận {GetDropDisplayName()}.");
                }
            }

            _respawnAtTime = m_RespawnSeconds > 0f ? Time.time + m_RespawnSeconds : -1f;
            DepletionSequence++;
            ApplyVisualState(depleted: true);
            NodeDepleted?.Invoke(this);

            return ToolInteractionResult.Success($"+{DropAmount} {GetDropDisplayName()}");
        }

        public void RespawnImmediate()
        {
            _isDepleted = false;
            _respawnAtTime = -1f;
            _currentDurability = MaxDurability;
            ApplyVisualState(depleted: false);
            NodeRespawned?.Invoke(this);
        }

        private void ApplyVisualState(bool depleted)
        {
            if (m_SpriteRenderer != null)
            {
                Sprite target = depleted ? m_DepletedSprite : m_ActiveSprite;
                if (target != null)
                {
                    m_SpriteRenderer.sprite = target;
                }
            }

            if (m_SolidCollider != null)
            {
                m_SolidCollider.enabled = !depleted;
            }
        }

        private void TriggerHitFeedback()
        {
            if (!gameObject.activeInHierarchy)
            {
                return;
            }

            if (_hitPunchCoroutine != null)
            {
                StopCoroutine(_hitPunchCoroutine);
            }

            _hitPunchCoroutine = StartCoroutine(PlayHitPunch());
        }

        private IEnumerator PlayHitPunch()
        {
            transform.localScale = new Vector3(_initialScale.x * 1.08f, _initialScale.y * 0.92f, _initialScale.z);
            yield return new WaitForSeconds(0.08f);
            transform.localScale = _initialScale;
            _hitPunchCoroutine = null;
        }

        private string GetDropDisplayName()
        {
            if (_catalog != null && _catalog.TryGetItemInfo(m_DropItemId, out ItemCatalogInfo info) && !string.IsNullOrEmpty(info.DisplayName))
            {
                return info.DisplayName;
            }

            return m_DropItemId;
        }

        private string GetRequiredToolLabel()
        {
            return m_RequiredTool switch
            {
                ToolType.Axe => "Rìu gỗ",
                ToolType.Pickaxe => "Cuốc chim",
                ToolType.Hoe => "Cuốc đất",
                ToolType.WateringCan => "Bình tưới",
                ToolType.FishingRod => "Cần câu",
                _ => "Công cụ"
            };
        }
    }
}
