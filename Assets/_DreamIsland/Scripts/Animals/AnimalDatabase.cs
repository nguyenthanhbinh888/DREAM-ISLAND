using System;
using System.Collections.Generic;
using DreamIsland.Inventory;
using UnityEngine;

namespace DreamIsland.Animals
{
    public readonly struct AnimalCatalogInfo
    {
        public string AnimalId { get; }
        public string DisplayName { get; }
        public AnimalSpecies Species { get; }
        public string FeedItemId { get; }
        public string ProductItemId { get; }
        public int ProductAmount { get; }

        public AnimalCatalogInfo(
            string animalId,
            string displayName,
            AnimalSpecies species,
            string feedItemId,
            string productItemId,
            int productAmount)
        {
            AnimalId = animalId ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
            Species = species;
            FeedItemId = feedItemId ?? string.Empty;
            ProductItemId = productItemId ?? string.Empty;
            ProductAmount = Math.Max(1, productAmount);
        }
    }

    public interface IAnimalCatalog
    {
        IReadOnlyList<AnimalCatalogInfo> GetAnimals();
        bool TryGetAnimal(string animalId, out AnimalCatalogInfo info);
    }

    public sealed class InMemoryAnimalCatalog : IAnimalCatalog
    {
        private readonly List<AnimalCatalogInfo> _ordered = new List<AnimalCatalogInfo>();
        private readonly Dictionary<string, AnimalCatalogInfo> _lookup = new Dictionary<string, AnimalCatalogInfo>(StringComparer.Ordinal);

        public void Register(AnimalCatalogInfo info)
        {
            if (string.IsNullOrWhiteSpace(info.AnimalId)) throw new ArgumentException("AnimalId required.");
            _lookup[info.AnimalId] = info;
            for (int i = 0; i < _ordered.Count; i++)
            {
                if (string.Equals(_ordered[i].AnimalId, info.AnimalId, StringComparison.Ordinal))
                {
                    _ordered[i] = info;
                    return;
                }
            }
            _ordered.Add(info);
        }

        public IReadOnlyList<AnimalCatalogInfo> GetAnimals() => _ordered;
        public bool TryGetAnimal(string animalId, out AnimalCatalogInfo info)
        {
            if (string.IsNullOrWhiteSpace(animalId)) { info = default; return false; }
            return _lookup.TryGetValue(animalId, out info);
        }
    }

    /// <summary>
    /// Central catalog asset listing island AnimalDefinitions and validating item links.
    /// </summary>
    [CreateAssetMenu(fileName = "AnimalDatabase", menuName = "Dream Island/Data/Animal Database")]
    public sealed class AnimalDatabase : ScriptableObject, IAnimalCatalog
    {
        [SerializeField] private List<AnimalDefinition> m_Animals = new List<AnimalDefinition>();

        private List<AnimalCatalogInfo> _cached;
        private Dictionary<string, AnimalCatalogInfo> _lookup;

        public IReadOnlyList<AnimalDefinition> Animals => m_Animals;

        public void SetAnimals(IEnumerable<AnimalDefinition> animals)
        {
            m_Animals.Clear();
            if (animals != null)
            {
                foreach (AnimalDefinition a in animals)
                {
                    if (a != null) m_Animals.Add(a);
                }
            }
            RebuildCache();
        }

        public IReadOnlyList<AnimalCatalogInfo> GetAnimals()
        {
            EnsureCache();
            return _cached;
        }

        public bool TryGetAnimal(string animalId, out AnimalCatalogInfo info)
        {
            if (string.IsNullOrWhiteSpace(animalId)) { info = default; return false; }
            EnsureCache();
            return _lookup.TryGetValue(animalId, out info);
        }

        public bool TryGetDefinition(string animalId, out AnimalDefinition def)
        {
            for (int i = 0; i < m_Animals.Count; i++)
            {
                if (m_Animals[i] != null && string.Equals(m_Animals[i].AnimalId, animalId, StringComparison.Ordinal))
                {
                    def = m_Animals[i];
                    return true;
                }
            }
            def = null;
            return false;
        }

        public List<string> Validate(ItemDatabase itemDatabase)
        {
            var errors = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < m_Animals.Count; i++)
            {
                AnimalDefinition a = m_Animals[i];
                if (a == null) { errors.Add($"Null AnimalDefinition at {i}"); continue; }
                if (string.IsNullOrWhiteSpace(a.AnimalId) || !seen.Add(a.AnimalId))
                {
                    errors.Add($"Invalid or duplicate AnimalId '{a.AnimalId}'.");
                }
                if (a.Frames == null || a.Frames.Length == 0 || a.Frames[0] == null)
                {
                    errors.Add($"Animal '{a.AnimalId}' has no sprites.");
                }
                if (itemDatabase != null)
                {
                    if (!itemDatabase.ContainsItem(a.FeedItemId))
                    {
                        errors.Add($"Animal '{a.AnimalId}' feed '{a.FeedItemId}' missing in ItemDatabase.");
                    }
                    if (!itemDatabase.ContainsItem(a.ProductItemId))
                    {
                        errors.Add($"Animal '{a.AnimalId}' product '{a.ProductItemId}' missing in ItemDatabase.");
                    }
                }
            }
            return errors;
        }

        private void EnsureCache()
        {
            if (_cached == null || _lookup == null || _cached.Count != m_Animals.Count) RebuildCache();
        }

        private void RebuildCache()
        {
            _cached = new List<AnimalCatalogInfo>(m_Animals.Count);
            _lookup = new Dictionary<string, AnimalCatalogInfo>(StringComparer.Ordinal);
            for (int i = 0; i < m_Animals.Count; i++)
            {
                AnimalDefinition a = m_Animals[i];
                if (a == null || string.IsNullOrWhiteSpace(a.AnimalId)) continue;
                var info = new AnimalCatalogInfo(a.AnimalId, a.DisplayName, a.Species, a.FeedItemId, a.ProductItemId, a.ProductAmount);
                _cached.Add(info);
                _lookup[info.AnimalId] = info;
            }
        }
    }
}
