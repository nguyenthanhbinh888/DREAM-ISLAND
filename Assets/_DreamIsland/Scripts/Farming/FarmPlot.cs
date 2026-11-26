using DreamIsland.Interaction;
using DreamIsland.Inventory;
using DreamIsland.Player;
using DreamIsland.World;
using UnityEngine;

namespace DreamIsland.Farming
{
    /// <summary>
    /// Scene presentation adapter for one farmable tile cell backed by FarmingService.
    /// </summary>
    public sealed class FarmPlot : MonoBehaviour, IToolTarget, IInteractable
    {
        [SerializeField] private Vector2Int m_Cell;
        [SerializeField] private int m_Priority = 1;
        [SerializeField] private SpriteRenderer m_SoilRenderer;
        [SerializeField] private SpriteRenderer m_CropRenderer;
        [SerializeField] private Sprite m_ArableSprite;
        [SerializeField] private Sprite m_TilledDrySprite;
        [SerializeField] private Sprite m_TilledWateredSprite;

        private FarmingService _farming;
        private CropDatabase _cropDatabase;

        public Vector2Int Cell => m_Cell;
        public string DisplayName => "Ô đất trồng";
        public ToolType RequiredTool => ToolType.Hoe;
        public int Priority => m_Priority;
        public Transform TargetTransform => transform;

        public string InteractionId => $"farm_plot_{m_Cell.x}_{m_Cell.y}";
        public Transform InteractionTransform => transform;

        public string PromptText
        {
            get
            {
                if (_farming == null) return "Ô đất trồng";
                CropPlotState state = _farming.GetPlotSnapshot(m_Cell);
                if (state == null) return "Ô đất trồng";

                return state.Stage switch
                {
                    PlotStage.Empty => "Cuốc đất (dùng Cuốc đất [3])",
                    PlotStage.Tilled => "Gieo hạt (chọn Hạt giống [5])",
                    PlotStage.Planted or PlotStage.Growing => state.IsWateredToday
                        ? "Cây đang lớn (đã tưới hôm nay)"
                        : "Tưới nước (dùng Bình tưới [4])",
                    PlotStage.Mature => "Thu hoạch [E / Chuột trái]",
                    _ => "Ô đất trồng"
                };
            }
        }

        public void Configure(
            Vector2Int cell,
            SpriteRenderer soilRenderer,
            SpriteRenderer cropRenderer,
            Sprite arableSprite,
            Sprite tilledDrySprite,
            Sprite tilledWateredSprite)
        {
            m_Cell = cell;
            m_SoilRenderer = soilRenderer;
            m_CropRenderer = cropRenderer;
            m_ArableSprite = arableSprite;
            m_TilledDrySprite = tilledDrySprite;
            m_TilledWateredSprite = tilledWateredSprite;
        }

        public void SetDependencies(FarmingService farming, CropDatabase cropDatabase)
        {
            _farming = farming;
            _cropDatabase = cropDatabase;
            RefreshVisual();
        }

        public void RefreshVisual()
        {
            if (_farming == null)
            {
                if (m_SoilRenderer != null && m_ArableSprite != null) m_SoilRenderer.sprite = m_ArableSprite;
                if (m_CropRenderer != null) m_CropRenderer.enabled = false;
                return;
            }

            CropPlotState state = _farming.GetPlotSnapshot(m_Cell);
            if (state == null)
            {
                return;
            }

            if (m_SoilRenderer != null)
            {
                m_SoilRenderer.sprite = state.Stage == PlotStage.Empty
                    ? m_ArableSprite
                    : (state.IsWateredToday ? m_TilledWateredSprite : m_TilledDrySprite);
            }

            if (m_CropRenderer != null)
            {
                bool hasCrop = (state.Stage == PlotStage.Planted ||
                                state.Stage == PlotStage.Growing ||
                                state.Stage == PlotStage.Mature) &&
                               _cropDatabase != null &&
                               _cropDatabase.TryGetDefinition(state.CropId, out CropDefinition def);

                if (hasCrop)
                {
                    _cropDatabase.TryGetDefinition(state.CropId, out CropDefinition cropDef);
                    m_CropRenderer.sprite = cropDef.ResolveStageSprite(state.Stage, state.DaysGrown);
                    m_CropRenderer.enabled = m_CropRenderer.sprite != null;
                }
                else
                {
                    m_CropRenderer.sprite = null;
                    m_CropRenderer.enabled = false;
                }
            }
        }

        public bool CanInteract(InteractionContext context, out string blockedReason)
        {
            blockedReason = string.Empty;
            return _farming != null;
        }

        public InteractionResult Interact(InteractionContext context)
        {
            if (_farming == null)
            {
                return InteractionResult.Failure("Hệ thống nông trại chưa sẵn sàng.");
            }

            PlayerToolController toolController = context.Instigator != null
                ? context.Instigator.GetComponent<PlayerToolController>()
                : null;

            if (toolController != null)
            {
                bool ok = toolController.TryUseToolOnTarget(this);
                return ok ? InteractionResult.Success(string.Empty) : InteractionResult.Failure(string.Empty);
            }

            PlotActionResult harvest = _farming.TryHarvest(m_Cell);
            return harvest.Succeeded
                ? InteractionResult.Success(harvest.Message)
                : InteractionResult.Failure(harvest.Message);
        }

        public ToolInteractionResult ApplyTool(ToolType tool, GameObject user)
        {
            if (_farming == null)
            {
                return ToolInteractionResult.Fail("Hệ thống nông trại chưa sẵn sàng.");
            }

            CropPlotState state = _farming.GetPlotSnapshot(m_Cell);
            if (state != null && state.Stage == PlotStage.Mature)
            {
                PlotActionResult harvestRes = _farming.TryHarvest(m_Cell);
                return harvestRes.Succeeded
                    ? ToolInteractionResult.Success(harvestRes.Message)
                    : ToolInteractionResult.Fail(harvestRes.Message);
            }

            PlayerToolController toolController = user != null ? user.GetComponent<PlayerToolController>() : null;
            if (toolController != null && toolController.EquippedItemCategory == ItemCategory.Seed)
            {
                PlotActionResult plantRes = _farming.TryPlant(
                    m_Cell,
                    toolController.EquippedItemId,
                    toolController.EquippedSlotIndex);
                return plantRes.Succeeded
                    ? ToolInteractionResult.Success(plantRes.Message)
                    : ToolInteractionResult.Fail(plantRes.Message);
            }

            if (tool == ToolType.Hoe)
            {
                PlotActionResult tillRes = _farming.TryTill(m_Cell);
                return tillRes.Succeeded
                    ? ToolInteractionResult.Success(tillRes.Message)
                    : ToolInteractionResult.Fail(tillRes.Message);
            }

            if (tool == ToolType.WateringCan)
            {
                PlotActionResult waterRes = _farming.TryWater(m_Cell);
                return waterRes.Succeeded
                    ? ToolInteractionResult.Success(waterRes.Message)
                    : ToolInteractionResult.Fail(waterRes.Message);
            }

            return ToolInteractionResult.Fail("Hãy chọn Cuốc đất [3], Hạt giống [5] hoặc Bình tưới [4]!");
        }
    }
}
