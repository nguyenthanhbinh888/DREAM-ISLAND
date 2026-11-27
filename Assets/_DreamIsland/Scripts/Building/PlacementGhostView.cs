using DreamIsland.World;
using UnityEngine;

namespace DreamIsland.Building
{
    /// <summary>
    /// World-space translucent preview sprite tinted green (valid) or red (invalid) during decoration placement.
    /// </summary>
    public sealed class PlacementGhostView : MonoBehaviour
    {
        public static readonly Color ValidTint = new Color(0.32f, 0.88f, 0.45f, 0.68f);
        public static readonly Color InvalidTint = new Color(0.92f, 0.30f, 0.28f, 0.68f);

        [SerializeField] private SpriteRenderer m_Renderer;

        public bool IsVisible => m_Renderer != null && m_Renderer.enabled;
        public Vector2Int CurrentCell { get; private set; }
        public int CurrentRotationSteps { get; private set; }
        public bool IsValidPlacement { get; private set; }
        public Color CurrentColor => m_Renderer != null ? m_Renderer.color : Color.clear;

        public void Configure(SpriteRenderer spriteRenderer)
        {
            m_Renderer = spriteRenderer;
            Hide();
        }

        private void Awake()
        {
            if (m_Renderer == null)
            {
                m_Renderer = GetComponent<SpriteRenderer>();
            }
        }

        public void Render(FurnitureDefinition def, Vector2Int originCell, int rotationSteps, bool isValid)
        {
            if (m_Renderer == null || def == null)
            {
                Hide();
                return;
            }

            Vector2Int baseFootprint = def.FootprintSize;
            int normRot = def.CanRotate ? PlacedObjectState.NormalizeRotationSteps(rotationSteps) : 0;
            Vector2Int rotatedSize = PlacedObjectState.GetRotatedFootprint(baseFootprint, normRot);

            CurrentCell = originCell;
            CurrentRotationSteps = normRot;
            IsValidPlacement = isValid;

            Vector3 originCenter = GridCoordinateService.CellToWorldCenter(originCell);
            transform.position = originCenter + new Vector3(
                (rotatedSize.x - 1) * 0.5f,
                (rotatedSize.y - 1) * 0.5f,
                0f);

            m_Renderer.sprite = def.PreviewSprite;
            m_Renderer.color = isValid ? ValidTint : InvalidTint;

            if (baseFootprint.x != baseFootprint.y)
            {
                m_Renderer.transform.localRotation = Quaternion.Euler(0f, 0f, (normRot % 2) * 90f);
                m_Renderer.flipX = normRot >= 2;
            }
            else
            {
                m_Renderer.transform.localRotation = Quaternion.identity;
                m_Renderer.flipX = normRot == 1 || normRot == 2;
            }

            m_Renderer.enabled = true;
        }

        public void Hide()
        {
            IsValidPlacement = false;
            if (m_Renderer != null)
            {
                m_Renderer.enabled = false;
            }
        }
    }
}
