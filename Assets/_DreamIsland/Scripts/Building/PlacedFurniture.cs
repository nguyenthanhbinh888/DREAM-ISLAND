using System;
using DreamIsland.Interaction;
using DreamIsland.World;
using UnityEngine;

namespace DreamIsland.Building
{
    /// <summary>
    /// World representation of a placed Furniture/Decoration instance supporting collision and [E] removal/refund.
    /// </summary>
    public sealed class PlacedFurniture : MonoBehaviour, IInteractable
    {
        [SerializeField] private string m_FurnitureId = string.Empty;
        [SerializeField] private SpriteRenderer m_SpriteRenderer;
        [SerializeField] private Collider2D m_SolidCollider;
        [SerializeField] private Collider2D m_InteractTrigger;

        private Func<string, PlacementActionResult> _removeCallback;

        public string InstanceId { get; private set; } = string.Empty;
        public string FurnitureId => m_FurnitureId;
        public string DisplayName { get; private set; } = "Đồ trang trí";
        public Vector2Int OriginCell { get; private set; }
        public int RotationSteps { get; private set; }
        public bool IsSeat => string.Equals(m_FurnitureId, "furn_chair", StringComparison.Ordinal) ||
                              string.Equals(m_FurnitureId, "furn_stone_bench", StringComparison.Ordinal);

        public string InteractionId => string.IsNullOrEmpty(InstanceId) ? m_FurnitureId : InstanceId;
        public string PromptText => $"Thu hồi {DisplayName} [E]";
        public int Priority => 1;
        public Transform InteractionTransform => transform;

        public void ConfigurePrefab(
            string furnitureId,
            SpriteRenderer spriteRenderer,
            Collider2D solidCollider,
            Collider2D interactTrigger)
        {
            m_FurnitureId = furnitureId ?? string.Empty;
            m_SpriteRenderer = spriteRenderer;
            m_SolidCollider = solidCollider;
            m_InteractTrigger = interactTrigger;
        }

        public void BindRuntimeState(
            PlacedObjectState state,
            FurnitureDefinition def,
            Func<string, PlacementActionResult> removeCallback)
        {
            InstanceId = state.InstanceId;
            m_FurnitureId = state.FurnitureId;
            OriginCell = state.OriginCell;
            RotationSteps = state.RotationSteps;
            DisplayName = def != null ? def.DisplayName : state.FurnitureId;
            _removeCallback = removeCallback;

            ApplyPlacementTransform(def);
        }

        public bool CanInteract(InteractionContext context, out string blockedReason)
        {
            if (_removeCallback == null || string.IsNullOrEmpty(InstanceId))
            {
                blockedReason = "Không thể tháo vật phẩm lúc này.";
                return false;
            }

            blockedReason = string.Empty;
            return true;
        }

        public InteractionResult Interact(InteractionContext context)
        {
            if (_removeCallback == null)
            {
                return InteractionResult.Failure("Không thể tháo vật phẩm.");
            }

            PlacementActionResult result = _removeCallback.Invoke(InstanceId);
            return result.Succeeded
                ? InteractionResult.Success(result.Message)
                : InteractionResult.Failure(result.Message);
        }

        private void ApplyPlacementTransform(FurnitureDefinition def)
        {
            Vector2Int baseFootprint = def != null ? def.FootprintSize : Vector2Int.one;
            Vector2Int rotatedSize = PlacedObjectState.GetRotatedFootprint(baseFootprint, RotationSteps);
            Vector3 originCenter = GridCoordinateService.CellToWorldCenter(OriginCell);
            transform.position = originCenter + new Vector3(
                (rotatedSize.x - 1) * 0.5f,
                (rotatedSize.y - 1) * 0.5f,
                0f);

            bool hasRot = def == null || def.CanRotate;
            int normRot = hasRot ? PlacedObjectState.NormalizeRotationSteps(RotationSteps) : 0;

            if (m_SpriteRenderer != null)
            {
                if (def != null && def.PreviewSprite != null)
                {
                    m_SpriteRenderer.sprite = def.PreviewSprite;
                }

                // Multi-cell elongated furniture (like 2x1 bench) rotates 90 deg; 1x1 rotatable furniture cycles angle/flip cleanly
                if (baseFootprint.x != baseFootprint.y)
                {
                    m_SpriteRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, (normRot % 2) * 90f);
                    m_SpriteRenderer.flipX = normRot >= 2;
                }
                else
                {
                    m_SpriteRenderer.transform.localRotation = Quaternion.identity;
                    m_SpriteRenderer.flipX = normRot == 1 || normRot == 2;
                }
            }

            if (m_SolidCollider is BoxCollider2D box)
            {
                box.size = new Vector2(rotatedSize.x - 0.16f, rotatedSize.y - 0.18f);
            }

            if (m_InteractTrigger is BoxCollider2D trig)
            {
                trig.size = new Vector2(rotatedSize.x + 0.30f, rotatedSize.y + 0.30f);
            }
        }
    }
}
