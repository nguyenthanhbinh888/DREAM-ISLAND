using System;
using DreamIsland.Interaction;
using DreamIsland.Inventory;
using DreamIsland.World;
using UnityEngine;

namespace DreamIsland.Fishing
{
    /// <summary>
    /// World water spot near docks/ponds allowing fishing via [E] or FishingRod tool use.
    /// </summary>
    public sealed class FishingSpot : MonoBehaviour, IInteractable, IToolTarget
    {
        [SerializeField] private string m_SpotId = "spot_home_dock";
        [SerializeField] private string m_LocationTag = "shore";
        [SerializeField] private string m_DisplayName = "Điểm câu cá";
        [SerializeField] private int m_Priority = 3;

        private FishingService _fishingService;
        private Action<FishingSpot> _openMiniGameCallback;

        public string SpotId => m_SpotId;
        public string LocationTag => string.IsNullOrWhiteSpace(m_LocationTag) ? "shore" : m_LocationTag;

        // IInteractable
        public string InteractionId => string.IsNullOrEmpty(m_SpotId) ? name : m_SpotId;
        public string PromptText => _fishingService != null && _fishingService.HasFishingRod()
            ? $"Câu cá tại {m_DisplayName} [E]"
            : $"{m_DisplayName} (Cần Cần câu cá — mua ở Shop hoặc Chế tạo)";
        public int Priority => m_Priority;
        public Transform InteractionTransform => transform;

        // IToolTarget
        public string DisplayName => m_DisplayName;
        public ToolType RequiredTool => ToolType.FishingRod;
        public Transform TargetTransform => transform;

        public event Action<string, bool> FishingFeedback;

        public void Configure(string spotId, string locationTag, string displayName)
        {
            m_SpotId = spotId;
            m_LocationTag = locationTag;
            m_DisplayName = displayName;
        }

        public void SetDependencies(FishingService fishingService, Action<FishingSpot> openMiniGameCallback)
        {
            _fishingService = fishingService;
            _openMiniGameCallback = openMiniGameCallback;
        }

        public bool CanInteract(InteractionContext context, out string blockedReason)
        {
            if (_fishingService == null)
            {
                blockedReason = "Khu vực câu cá chưa sẵn sàng.";
                return false;
            }

            blockedReason = string.Empty;
            return true;
        }

        public InteractionResult Interact(InteractionContext context)
        {
            if (_fishingService == null || !_fishingService.HasFishingRod())
            {
                const string msg = "Bạn chưa có Cần câu cá! Hãy mua tại Quầy hàng hoặc chế tạo ở Bàn chế tạo.";
                FishingFeedback?.Invoke(msg, false);
                return InteractionResult.Failure(msg);
            }

            _openMiniGameCallback?.Invoke(this);
            return InteractionResult.Success($"Bắt đầu câu cá tại {m_DisplayName}...");
        }

        public ToolInteractionResult ApplyTool(ToolType tool, GameObject user)
        {
            if (tool != ToolType.FishingRod)
            {
                const string msg = "Hãy trang bị Cần câu cá để câu tại đây!";
                FishingFeedback?.Invoke(msg, false);
                return ToolInteractionResult.Fail(msg);
            }

            if (_fishingService == null || !_fishingService.HasFishingRod())
            {
                return ToolInteractionResult.Fail("Cần có Cần câu cá trong túi đồ.");
            }

            _openMiniGameCallback?.Invoke(this);
            return ToolInteractionResult.Success($"Thả câu tại {m_DisplayName}!");
        }
    }
}
