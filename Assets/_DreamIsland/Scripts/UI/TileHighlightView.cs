using DreamIsland.Core;
using DreamIsland.Farming;
using DreamIsland.Interaction;
using DreamIsland.Inventory;
using DreamIsland.Player;
using DreamIsland.World;
using UnityEngine;

namespace DreamIsland.UI
{
    /// <summary>
    /// World-space grid cursor highlighting the targeted FarmPlot or front arable status when holding farm tools/seeds.
    /// </summary>
    public sealed class TileHighlightView : MonoBehaviour
    {
        private static readonly Color ValidColor = new Color(0.37f, 0.76f, 0.41f, 0.90f);
        private static readonly Color InvalidColor = new Color(0.87f, 0.39f, 0.36f, 0.80f);

        [SerializeField] private SpriteRenderer m_Renderer;
        [SerializeField] private PlayerMotor2D m_PlayerMotor;
        [SerializeField] private PlayerInteractor m_Interactor;
        [SerializeField] private PlayerToolController m_ToolController;

        private GameStateService _gameStateService;
        private FarmingService _farmingService;

        public bool IsVisible => m_Renderer != null && m_Renderer.enabled;
        public Vector2Int HighlightedCell { get; private set; }

        public void Configure(
            SpriteRenderer renderer,
            PlayerMotor2D playerMotor,
            PlayerInteractor interactor,
            PlayerToolController toolController)
        {
            m_Renderer = renderer;
            m_PlayerMotor = playerMotor;
            m_Interactor = interactor;
            m_ToolController = toolController;
        }

        public void SetDependencies(GameStateService gameStateService, FarmingService farmingService)
        {
            _gameStateService = gameStateService;
            _farmingService = farmingService;
        }

        private void Awake()
        {
            if (m_Renderer == null)
            {
                m_Renderer = GetComponent<SpriteRenderer>();
            }
        }

        private void LateUpdate()
        {
            if (m_Renderer == null)
            {
                return;
            }

            if (_gameStateService != null && !_gameStateService.IsGameplayInputAllowed)
            {
                m_Renderer.enabled = false;
                return;
            }

            if (m_Interactor != null && m_Interactor.CurrentTarget is FarmPlot plotTarget)
            {
                HighlightedCell = plotTarget.Cell;
                transform.position = GridCoordinateService.CellToWorldCenter(plotTarget.Cell);
                m_Renderer.color = ValidColor;
                m_Renderer.enabled = true;
                return;
            }

            if (m_PlayerMotor != null && m_ToolController != null && IsFarmItemEquipped())
            {
                Vector2Int frontCell = GridCoordinateService.GetFrontCell(
                    m_PlayerMotor.transform.position,
                    m_PlayerMotor.FacingDirection);
                HighlightedCell = frontCell;
                transform.position = GridCoordinateService.CellToWorldCenter(frontCell);
                bool arable = _farmingService != null && _farmingService.IsArableCell(frontCell);
                m_Renderer.color = arable ? ValidColor : InvalidColor;
                m_Renderer.enabled = true;
                return;
            }

            m_Renderer.enabled = false;
        }

        private bool IsFarmItemEquipped()
        {
            if (m_ToolController == null)
            {
                return false;
            }

            ToolType tool = m_ToolController.EquippedTool;
            return tool == ToolType.Hoe ||
                   tool == ToolType.WateringCan ||
                   m_ToolController.EquippedItemCategory == ItemCategory.Seed;
        }
    }
}
