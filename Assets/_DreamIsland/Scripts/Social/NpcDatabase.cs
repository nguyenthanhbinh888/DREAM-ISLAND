using System;
using System.Collections.Generic;
using UnityEngine;

namespace DreamIsland.Social
{
    public readonly struct NpcCatalogInfo
    {
        public string NpcId { get; }
        public string DisplayName { get; }
        public string RoleTitle { get; }
        public string[] FavoriteItemIds { get; }
        public string MorningLine { get; }
        public string AfternoonLine { get; }
        public string EveningLine { get; }
        public string RainyLine { get; }
        public string GiftLikeLine { get; }
        public string GiftThanksLine { get; }

        public NpcCatalogInfo(
            string npcId,
            string displayName,
            string roleTitle,
            string[] favoriteItemIds,
            string morningLine,
            string afternoonLine,
            string eveningLine,
            string rainyLine,
            string giftLikeLine,
            string giftThanksLine)
        {
            NpcId = npcId ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
            RoleTitle = roleTitle ?? string.Empty;
            FavoriteItemIds = favoriteItemIds ?? Array.Empty<string>();
            MorningLine = morningLine ?? string.Empty;
            AfternoonLine = afternoonLine ?? string.Empty;
            EveningLine = eveningLine ?? string.Empty;
            RainyLine = rainyLine ?? string.Empty;
            GiftLikeLine = giftLikeLine ?? string.Empty;
            GiftThanksLine = giftThanksLine ?? string.Empty;
        }

        public bool IsFavoriteItem(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId) || FavoriteItemIds == null) return false;
            for (int i = 0; i < FavoriteItemIds.Length; i++)
            {
                if (string.Equals(FavoriteItemIds[i], itemId, StringComparison.Ordinal)) return true;
            }
            return false;
        }
    }

    public interface INpcCatalog
    {
        IReadOnlyList<NpcCatalogInfo> GetNpcs();
        bool TryGetNpc(string npcId, out NpcCatalogInfo info);
    }

    public sealed class InMemoryNpcCatalog : INpcCatalog
    {
        private readonly List<NpcCatalogInfo> _ordered = new List<NpcCatalogInfo>();
        private readonly Dictionary<string, NpcCatalogInfo> _lookup = new Dictionary<string, NpcCatalogInfo>(StringComparer.Ordinal);

        public void Register(NpcCatalogInfo info)
        {
            if (string.IsNullOrWhiteSpace(info.NpcId)) throw new ArgumentException("NpcId required.");
            _lookup[info.NpcId] = info;
            for (int i = 0; i < _ordered.Count; i++)
            {
                if (string.Equals(_ordered[i].NpcId, info.NpcId, StringComparison.Ordinal))
                {
                    _ordered[i] = info;
                    return;
                }
            }
            _ordered.Add(info);
        }

        public IReadOnlyList<NpcCatalogInfo> GetNpcs() => _ordered;
        public bool TryGetNpc(string npcId, out NpcCatalogInfo info)
        {
            if (string.IsNullOrWhiteSpace(npcId)) { info = default; return false; }
            return _lookup.TryGetValue(npcId, out info);
        }
    }

    /// <summary>
    /// Central catalog asset storing island villagers and validating sprite/ID uniqueness.
    /// </summary>
    [CreateAssetMenu(fileName = "NpcDatabase", menuName = "Dream Island/Data/NPC Database")]
    public sealed class NpcDatabase : ScriptableObject, INpcCatalog
    {
        [SerializeField] private List<NpcDefinition> m_Npcs = new List<NpcDefinition>();

        private List<NpcCatalogInfo> _cached;
        private Dictionary<string, NpcCatalogInfo> _lookup;

        public IReadOnlyList<NpcDefinition> Npcs => m_Npcs;

        public void SetNpcs(IEnumerable<NpcDefinition> npcs)
        {
            m_Npcs.Clear();
            if (npcs != null)
            {
                foreach (NpcDefinition n in npcs)
                {
                    if (n != null) m_Npcs.Add(n);
                }
            }
            RebuildCache();
        }

        public IReadOnlyList<NpcCatalogInfo> GetNpcs()
        {
            EnsureCache();
            return _cached;
        }

        public bool TryGetNpc(string npcId, out NpcCatalogInfo info)
        {
            if (string.IsNullOrWhiteSpace(npcId)) { info = default; return false; }
            EnsureCache();
            return _lookup.TryGetValue(npcId, out info);
        }

        public bool TryGetDefinition(string npcId, out NpcDefinition def)
        {
            for (int i = 0; i < m_Npcs.Count; i++)
            {
                if (m_Npcs[i] != null && string.Equals(m_Npcs[i].NpcId, npcId, StringComparison.Ordinal))
                {
                    def = m_Npcs[i];
                    return true;
                }
            }
            def = null;
            return false;
        }

        public List<string> Validate()
        {
            var errors = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < m_Npcs.Count; i++)
            {
                NpcDefinition n = m_Npcs[i];
                if (n == null) { errors.Add($"Null NpcDefinition at {i}"); continue; }
                if (string.IsNullOrWhiteSpace(n.NpcId) || !seen.Add(n.NpcId)) errors.Add($"Duplicate/invalid NpcId '{n.NpcId}'.");
                if (n.Portrait == null) errors.Add($"NPC '{n.NpcId}' missing Portrait sprite.");
            }
            return errors;
        }

        private void EnsureCache()
        {
            if (_cached == null || _lookup == null || _cached.Count != m_Npcs.Count) RebuildCache();
        }

        private void RebuildCache()
        {
            _cached = new List<NpcCatalogInfo>(m_Npcs.Count);
            _lookup = new Dictionary<string, NpcCatalogInfo>(StringComparer.Ordinal);
            for (int i = 0; i < m_Npcs.Count; i++)
            {
                NpcDefinition n = m_Npcs[i];
                if (n == null || string.IsNullOrWhiteSpace(n.NpcId)) continue;
                var info = new NpcCatalogInfo(
                    n.NpcId,
                    n.DisplayName,
                    n.RoleTitle,
                    n.FavoriteItemIds,
                    n.MorningLine,
                    n.AfternoonLine,
                    n.EveningLine,
                    n.RainyLine,
                    n.GiftLikeLine,
                    n.GiftThanksLine);
                _cached.Add(info);
                _lookup[info.NpcId] = info;
            }
        }
    }
}
