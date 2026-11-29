using System;
using System.Collections.Generic;
using DreamIsland.Inventory;
using DreamIsland.TimeSystem;
using UnityEngine;

namespace DreamIsland.Social
{
    public sealed class NpcRuntimeState
    {
        public string NpcId { get; }
        public int FriendshipPoints { get; set; }
        public bool TalkedToday { get; set; }
        public bool GiftedToday { get; set; }

        public int HeartLevel => Mathf.Clamp(FriendshipPoints / 100, 0, 5);

        public NpcRuntimeState(string npcId)
        {
            NpcId = npcId ?? string.Empty;
        }

        public NpcRuntimeState Clone()
        {
            return new NpcRuntimeState(NpcId)
            {
                FriendshipPoints = FriendshipPoints,
                TalkedToday = TalkedToday,
                GiftedToday = GiftedToday
            };
        }
    }

    public readonly struct NpcTalkResult
    {
        public string NpcId { get; }
        public string DisplayName { get; }
        public string RoleTitle { get; }
        public string Line { get; }
        public int FriendshipPoints { get; }
        public int HeartLevel { get; }
        public bool GrantedTalkBonus { get; }

        public NpcTalkResult(
            string npcId,
            string displayName,
            string roleTitle,
            string line,
            int points,
            int hearts,
            bool grantedTalkBonus)
        {
            NpcId = npcId;
            DisplayName = displayName;
            RoleTitle = roleTitle;
            Line = line;
            FriendshipPoints = points;
            HeartLevel = hearts;
            GrantedTalkBonus = grantedTalkBonus;
        }
    }

    public readonly struct NpcGiftResult
    {
        public bool Succeeded { get; }
        public bool IsFavorite { get; }
        public int PointsAdded { get; }
        public int TotalPoints { get; }
        public int HeartLevel { get; }
        public string ReplyLine { get; }
        public string ToastMessage { get; }

        private NpcGiftResult(
            bool succeeded,
            bool isFavorite,
            int pointsAdded,
            int totalPoints,
            int heartLevel,
            string replyLine,
            string toastMessage)
        {
            Succeeded = succeeded;
            IsFavorite = isFavorite;
            PointsAdded = pointsAdded;
            TotalPoints = totalPoints;
            HeartLevel = heartLevel;
            ReplyLine = replyLine ?? string.Empty;
            ToastMessage = toastMessage ?? string.Empty;
        }

        public static NpcGiftResult Success(bool isFav, int added, int total, int hearts, string reply, string toast)
        {
            return new NpcGiftResult(true, isFav, added, total, hearts, reply, toast);
        }

        public static NpcGiftResult Fail(string toast)
        {
            return new NpcGiftResult(false, false, 0, 0, 0, toast, toast);
        }
    }

    /// <summary>
    /// Pure domain villager social, daily chat, friendship points, and gift-giving orchestrator.
    /// </summary>
    public sealed class NpcService
    {
        public const int MaxFriendshipPoints = 500;
        public const int TalkDailyPoints = 10;
        public const int NormalGiftPoints = 25;
        public const int FavoriteGiftPoints = 40;

        private readonly INpcCatalog _catalog;
        private readonly IItemCatalog _itemCatalog;
        private readonly InventoryService _inventory;
        private readonly Dictionary<string, NpcRuntimeState> _states = new Dictionary<string, NpcRuntimeState>(StringComparer.Ordinal);

        public event Action<string, int> FriendshipChanged;
        public event Action<string, string, int> GiftReceived;

        public NpcService(INpcCatalog catalog, IItemCatalog itemCatalog, InventoryService inventory)
        {
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _itemCatalog = itemCatalog ?? throw new ArgumentNullException(nameof(itemCatalog));
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            InitializeFreshStates();
        }

        public void InitializeFreshStates()
        {
            _states.Clear();
            IReadOnlyList<NpcCatalogInfo> npcs = _catalog.GetNpcs();
            for (int i = 0; i < npcs.Count; i++)
            {
                _states[npcs[i].NpcId] = new NpcRuntimeState(npcs[i].NpcId);
            }
        }

        public NpcRuntimeState GetSnapshot(string npcId)
        {
            return !string.IsNullOrWhiteSpace(npcId) && _states.TryGetValue(npcId, out NpcRuntimeState s)
                ? s.Clone()
                : null;
        }

        public List<NpcRuntimeState> GetAllSnapshots()
        {
            var list = new List<NpcRuntimeState>(_states.Count);
            foreach (NpcRuntimeState s in _states.Values) list.Add(s.Clone());
            return list;
        }

        public NpcTalkResult Talk(string npcId, float hourFloat, WeatherType weather)
        {
            if (!_catalog.TryGetNpc(npcId, out NpcCatalogInfo info))
            {
                return new NpcTalkResult(npcId, "Dân đảo", string.Empty, "Xin chào!", 0, 0, false);
            }

            if (!_states.TryGetValue(npcId, out NpcRuntimeState state))
            {
                state = new NpcRuntimeState(npcId);
                _states[npcId] = state;
            }

            bool bonus = false;
            if (!state.TalkedToday)
            {
                state.TalkedToday = true;
                state.FriendshipPoints = Math.Min(MaxFriendshipPoints, state.FriendshipPoints + TalkDailyPoints);
                bonus = true;
                FriendshipChanged?.Invoke(npcId, state.FriendshipPoints);
            }

            string line = SelectDialogueLine(info, hourFloat, weather);
            return new NpcTalkResult(npcId, info.DisplayName, info.RoleTitle, line, state.FriendshipPoints, state.HeartLevel, bonus);
        }

        public NpcGiftResult TryGiveSelectedGift(string npcId, int slotIndex)
        {
            if (!_catalog.TryGetNpc(npcId, out NpcCatalogInfo info))
            {
                return NpcGiftResult.Fail("Không tìm thấy dân đảo.");
            }

            if (!_states.TryGetValue(npcId, out NpcRuntimeState state))
            {
                state = new NpcRuntimeState(npcId);
                _states[npcId] = state;
            }

            if (state.GiftedToday)
            {
                return NpcGiftResult.Fail($"Hôm nay bạn đã tặng quà cho {info.DisplayName} rồi!");
            }

            InventorySlotState slot = _inventory.GetSlot(slotIndex);
            if (slot.IsEmpty || !_itemCatalog.TryGetItemInfo(slot.ItemId, out ItemCatalogInfo itemInfo))
            {
                return NpcGiftResult.Fail("Hãy chọn một vật phẩm (nông sản, cá, món ăn...) trên Hotbar để tặng!");
            }

            if (itemInfo.Category == ItemCategory.Tool)
            {
                return NpcGiftResult.Fail("Không thể tặng công cụ cá nhân!");
            }

            InventoryTransactionResult removeRes = _inventory.RemoveFromSlot(slotIndex, 1);
            if (!removeRes.Succeeded)
            {
                return NpcGiftResult.Fail("Không đủ vật phẩm để tặng!");
            }

            bool isFav = info.IsFavoriteItem(itemInfo.ItemId);
            int pts = isFav ? FavoriteGiftPoints : NormalGiftPoints;
            state.GiftedToday = true;
            state.FriendshipPoints = Math.Min(MaxFriendshipPoints, state.FriendshipPoints + pts);

            string reply = isFav && !string.IsNullOrWhiteSpace(info.GiftLikeLine)
                ? info.GiftLikeLine
                : info.GiftThanksLine;
            string toast = isFav
                ? $"{info.DisplayName} rất thích {itemInfo.DisplayName}! (+{pts} ♥)"
                : $"Đã tặng {itemInfo.DisplayName} cho {info.DisplayName} (+{pts} ♥).";

            FriendshipChanged?.Invoke(npcId, state.FriendshipPoints);
            GiftReceived?.Invoke(npcId, itemInfo.ItemId, pts);
            return NpcGiftResult.Success(isFav, pts, state.FriendshipPoints, state.HeartLevel, reply, toast);
        }

        public void AdvanceDay()
        {
            foreach (NpcRuntimeState s in _states.Values)
            {
                s.TalkedToday = false;
                s.GiftedToday = false;
            }
        }

        public void LoadStates(IEnumerable<NpcRuntimeState> saved)
        {
            InitializeFreshStates();
            if (saved == null) return;

            foreach (NpcRuntimeState incoming in saved)
            {
                if (incoming == null || string.IsNullOrWhiteSpace(incoming.NpcId)) continue;
                if (!_states.TryGetValue(incoming.NpcId, out NpcRuntimeState target))
                {
                    target = new NpcRuntimeState(incoming.NpcId);
                    _states[incoming.NpcId] = target;
                }

                target.FriendshipPoints = Mathf.Clamp(incoming.FriendshipPoints, 0, MaxFriendshipPoints);
                target.TalkedToday = incoming.TalkedToday;
                target.GiftedToday = incoming.GiftedToday;
            }
        }

        private static string SelectDialogueLine(NpcCatalogInfo info, float hourFloat, WeatherType weather)
        {
            if (weather == WeatherType.Rainy && !string.IsNullOrWhiteSpace(info.RainyLine))
            {
                return info.RainyLine;
            }

            if (hourFloat < 11.5f && !string.IsNullOrWhiteSpace(info.MorningLine))
            {
                return info.MorningLine;
            }

            if (hourFloat < 17.5f && !string.IsNullOrWhiteSpace(info.AfternoonLine))
            {
                return info.AfternoonLine;
            }

            return !string.IsNullOrWhiteSpace(info.EveningLine) ? info.EveningLine : info.MorningLine;
        }
    }
}
