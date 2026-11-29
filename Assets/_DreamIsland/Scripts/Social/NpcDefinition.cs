using System;
using UnityEngine;

namespace DreamIsland.Social
{
    /// <summary>
    /// Immutable-at-runtime ScriptableObject defining an island villager, portrait/sprites, favorite gifts, and cozy dialogue lines.
    /// </summary>
    [CreateAssetMenu(fileName = "Npc_", menuName = "Dream Island/Data/NPC Definition")]
    public sealed class NpcDefinition : ScriptableObject
    {
        [SerializeField] private string m_NpcId = string.Empty;
        [SerializeField] private string m_DisplayName = string.Empty;
        [SerializeField] private string m_RoleTitle = string.Empty;
        [SerializeField] private string[] m_FavoriteItemIds = Array.Empty<string>();
        [SerializeField, TextArea(2, 3)] private string m_MorningLine = string.Empty;
        [SerializeField, TextArea(2, 3)] private string m_AfternoonLine = string.Empty;
        [SerializeField, TextArea(2, 3)] private string m_EveningLine = string.Empty;
        [SerializeField, TextArea(2, 3)] private string m_RainyLine = string.Empty;
        [SerializeField, TextArea(2, 3)] private string m_GiftLikeLine = string.Empty;
        [SerializeField, TextArea(2, 3)] private string m_GiftThanksLine = string.Empty;
        [SerializeField] private float m_MoveSpeed = 0.85f;
        [SerializeField] private Sprite[] m_Frames = Array.Empty<Sprite>();

        public string NpcId => m_NpcId;
        public string DisplayName => m_DisplayName;
        public string RoleTitle => m_RoleTitle;
        public string[] FavoriteItemIds => m_FavoriteItemIds;
        public string MorningLine => m_MorningLine;
        public string AfternoonLine => m_AfternoonLine;
        public string EveningLine => m_EveningLine;
        public string RainyLine => m_RainyLine;
        public string GiftLikeLine => m_GiftLikeLine;
        public string GiftThanksLine => m_GiftThanksLine;
        public float MoveSpeed => Mathf.Max(0.2f, m_MoveSpeed);
        public Sprite[] Frames => m_Frames;
        public Sprite Portrait => m_Frames != null && m_Frames.Length > 0 ? m_Frames[0] : null;

        public void Configure(
            string npcId,
            string displayName,
            string roleTitle,
            string[] favoriteItemIds,
            string morningLine,
            string afternoonLine,
            string eveningLine,
            string rainyLine,
            string giftLikeLine,
            string giftThanksLine,
            float moveSpeed,
            Sprite[] frames)
        {
            m_NpcId = npcId != null ? npcId.Trim() : string.Empty;
            m_DisplayName = displayName ?? string.Empty;
            m_RoleTitle = roleTitle ?? string.Empty;
            m_FavoriteItemIds = favoriteItemIds ?? Array.Empty<string>();
            m_MorningLine = morningLine ?? string.Empty;
            m_AfternoonLine = afternoonLine ?? string.Empty;
            m_EveningLine = eveningLine ?? string.Empty;
            m_RainyLine = rainyLine ?? string.Empty;
            m_GiftLikeLine = giftLikeLine ?? string.Empty;
            m_GiftThanksLine = giftThanksLine ?? string.Empty;
            m_MoveSpeed = Mathf.Max(0.2f, moveSpeed);
            m_Frames = frames ?? Array.Empty<Sprite>();
        }
    }
}
