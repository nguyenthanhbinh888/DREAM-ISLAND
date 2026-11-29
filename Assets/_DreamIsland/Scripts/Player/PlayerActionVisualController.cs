using System.Collections;
using DreamIsland.Inventory;
using UnityEngine;

namespace DreamIsland.Player
{
    /// <summary>
    /// Lightweight visual feedback for Player tool swings (rotated hand sprite + squash hop)
    /// and cozy seat resting pose indicator.
    /// </summary>
    public sealed class PlayerActionVisualController : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer m_ToolHandRenderer;
        [SerializeField] private SpriteRenderer m_RestHeartRenderer;
        [SerializeField] private float m_SwingDuration = 0.24f;

        private PlayerMotor2D _motor;
        private PlayerToolController _toolController;
        private ItemDatabase _itemDatabase;
        private InventoryService _inventory;
        private Coroutine _swingCoroutine;
        private bool _isResting;

        public bool IsSwingingTool => _swingCoroutine != null;
        public bool IsResting => _isResting;

        public void Configure(SpriteRenderer toolHandRenderer, SpriteRenderer restHeartRenderer)
        {
            m_ToolHandRenderer = toolHandRenderer;
            m_RestHeartRenderer = restHeartRenderer;
            HideHandTool();
            HideRestHeart();
        }

        public void SetDependencies(
            PlayerMotor2D motor,
            PlayerToolController toolController,
            ItemDatabase itemDatabase,
            InventoryService inventory)
        {
            Unbind();
            _motor = motor;
            _toolController = toolController;
            _itemDatabase = itemDatabase;
            _inventory = inventory;
            Bind();
        }

        private void Awake()
        {
            HideHandTool();
            HideRestHeart();
        }

        private void OnEnable() => Bind();
        private void OnDisable()
        {
            Unbind();
            StopSwingImmediate();
            ClearRestPose();
        }

        private void Update()
        {
            if (_isResting)
            {
                if (_motor != null && _motor.IsMoving)
                {
                    ClearRestPose();
                    return;
                }

                if (m_RestHeartRenderer != null)
                {
                    float bob = Mathf.Sin(Time.time * 3.2f) * 0.08f;
                    m_RestHeartRenderer.transform.localPosition = new Vector3(0f, 1.18f + bob, 0f);
                }
            }
        }

        public void EnterRestPose(Vector3 seatWorldPosition)
        {
            _isResting = true;
            if (m_RestHeartRenderer != null)
            {
                m_RestHeartRenderer.enabled = true;
                m_RestHeartRenderer.transform.localPosition = new Vector3(0f, 1.18f, 0f);
            }
            transform.localScale = new Vector3(1.04f, 0.94f, 1f);
        }

        public void ClearRestPose()
        {
            _isResting = false;
            HideRestHeart();
            if (_swingCoroutine == null)
            {
                transform.localScale = Vector3.one;
            }
        }

        public void TriggerToolSwing(ToolType toolType)
        {
            ClearRestPose();
            Sprite toolSprite = ResolveEquippedOrToolSprite(toolType);
            if (!gameObject.activeInHierarchy) return;

            if (_swingCoroutine != null)
            {
                StopCoroutine(_swingCoroutine);
            }
            _swingCoroutine = StartCoroutine(PlaySwingRoutine(toolSprite));
        }

        private IEnumerator PlaySwingRoutine(Sprite sprite)
        {
            Vector2 dir = _motor != null ? _motor.FacingDirection : Vector2.down;
            if (dir.sqrMagnitude < 0.01f) dir = Vector2.down;
            dir.Normalize();

            if (m_ToolHandRenderer != null && sprite != null)
            {
                m_ToolHandRenderer.sprite = sprite;
                m_ToolHandRenderer.enabled = true;
                m_ToolHandRenderer.flipX = dir.x < 0f;
                m_ToolHandRenderer.transform.localPosition = new Vector3(dir.x * 0.42f, 0.28f + dir.y * 0.30f, 0f);
            }

            float sign = dir.x < 0f ? 1f : -1f;
            float elapsed = 0f;
            float duration = Mathf.Max(0.12f, m_SwingDuration);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                if (m_ToolHandRenderer != null && m_ToolHandRenderer.enabled)
                {
                    float angle = Mathf.Lerp(-38f * sign, 52f * sign, t);
                    m_ToolHandRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
                }

                float squash = Mathf.Sin(t * Mathf.PI) * 0.08f;
                transform.localScale = new Vector3(1f + squash, 1f - squash, 1f);
                yield return null;
            }

            StopSwingImmediate();
        }

        private Sprite ResolveEquippedOrToolSprite(ToolType toolType)
        {
            if (_inventory != null && _itemDatabase != null)
            {
                InventorySlotState slot = _inventory.SelectedHotbarSlot;
                if (!slot.IsEmpty && _itemDatabase.TryGetDefinition(slot.ItemId, out ItemDefinition slotDef) && slotDef.Icon != null)
                {
                    return slotDef.Icon;
                }
            }

            if (_itemDatabase != null && toolType != ToolType.None)
            {
                ItemDefinition toolDef = _itemDatabase.FindToolDefinition(toolType);
                if (toolDef != null) return toolDef.Icon;
            }

            return null;
        }

        private void StopSwingImmediate()
        {
            if (_swingCoroutine != null)
            {
                StopCoroutine(_swingCoroutine);
                _swingCoroutine = null;
            }

            HideHandTool();
            if (!_isResting)
            {
                transform.localScale = Vector3.one;
            }
        }

        private void HideHandTool()
        {
            if (m_ToolHandRenderer != null)
            {
                m_ToolHandRenderer.enabled = false;
                m_ToolHandRenderer.transform.localRotation = Quaternion.identity;
            }
        }

        private void HideRestHeart()
        {
            if (m_RestHeartRenderer != null)
            {
                m_RestHeartRenderer.enabled = false;
            }
        }

        private void Bind()
        {
            if (!isActiveAndEnabled || _toolController == null) return;
            _toolController.ToolSwingTriggered -= HandleToolSwingTriggered;
            _toolController.ToolSwingTriggered += HandleToolSwingTriggered;
        }

        private void Unbind()
        {
            if (_toolController != null)
            {
                _toolController.ToolSwingTriggered -= HandleToolSwingTriggered;
            }
        }

        private void HandleToolSwingTriggered(ToolType tool, bool _)
        {
            TriggerToolSwing(tool);
        }
    }
}
