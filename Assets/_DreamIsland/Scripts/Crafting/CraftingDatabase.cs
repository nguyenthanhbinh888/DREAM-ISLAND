using System;
using System.Collections.Generic;
using DreamIsland.Inventory;
using UnityEngine;

namespace DreamIsland.Crafting
{
    public readonly struct RecipeCatalogInfo
    {
        public string RecipeId { get; }
        public string DisplayName { get; }
        public string Description { get; }
        public RecipeIngredient[] Ingredients { get; }
        public string OutputItemId { get; }
        public int OutputAmount { get; }

        public RecipeCatalogInfo(
            string recipeId,
            string displayName,
            string description,
            RecipeIngredient[] ingredients,
            string outputItemId,
            int outputAmount)
        {
            RecipeId = recipeId ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
            Description = description ?? string.Empty;
            Ingredients = ingredients ?? Array.Empty<RecipeIngredient>();
            OutputItemId = outputItemId ?? string.Empty;
            OutputAmount = Math.Max(1, outputAmount);
        }
    }

    public interface ICraftingCatalog
    {
        IReadOnlyList<RecipeCatalogInfo> GetRecipes();
        bool TryGetRecipe(string recipeId, out RecipeCatalogInfo info);
    }

    public sealed class InMemoryCraftingCatalog : ICraftingCatalog
    {
        private readonly List<RecipeCatalogInfo> _ordered = new List<RecipeCatalogInfo>();
        private readonly Dictionary<string, RecipeCatalogInfo> _lookup = new Dictionary<string, RecipeCatalogInfo>(StringComparer.Ordinal);

        public void Register(RecipeCatalogInfo info)
        {
            if (string.IsNullOrWhiteSpace(info.RecipeId)) throw new ArgumentException("RecipeId required.");
            if (_lookup.ContainsKey(info.RecipeId))
            {
                for (int i = 0; i < _ordered.Count; i++)
                {
                    if (string.Equals(_ordered[i].RecipeId, info.RecipeId, StringComparison.Ordinal))
                    {
                        _ordered[i] = info;
                        break;
                    }
                }
            }
            else
            {
                _ordered.Add(info);
            }

            _lookup[info.RecipeId] = info;
        }

        public IReadOnlyList<RecipeCatalogInfo> GetRecipes() => _ordered;

        public bool TryGetRecipe(string recipeId, out RecipeCatalogInfo info)
        {
            if (string.IsNullOrWhiteSpace(recipeId))
            {
                info = default;
                return false;
            }
            return _lookup.TryGetValue(recipeId, out info);
        }
    }

    /// <summary>
    /// Central catalog storing all crafting recipes and validating item links.
    /// </summary>
    [CreateAssetMenu(fileName = "CraftingDatabase", menuName = "Dream Island/Data/Crafting Database")]
    public sealed class CraftingDatabase : ScriptableObject, ICraftingCatalog
    {
        [SerializeField] private List<RecipeDefinition> m_Recipes = new List<RecipeDefinition>();

        private List<RecipeCatalogInfo> _cached;
        private Dictionary<string, RecipeCatalogInfo> _lookup;

        public IReadOnlyList<RecipeDefinition> Recipes => m_Recipes;

        public void SetRecipes(IEnumerable<RecipeDefinition> recipes)
        {
            m_Recipes.Clear();
            if (recipes != null)
            {
                foreach (RecipeDefinition r in recipes)
                {
                    if (r != null) m_Recipes.Add(r);
                }
            }
            RebuildCache();
        }

        public IReadOnlyList<RecipeCatalogInfo> GetRecipes()
        {
            EnsureCache();
            return _cached;
        }

        public bool TryGetRecipe(string recipeId, out RecipeCatalogInfo info)
        {
            if (string.IsNullOrWhiteSpace(recipeId))
            {
                info = default;
                return false;
            }
            EnsureCache();
            return _lookup.TryGetValue(recipeId, out info);
        }

        public List<string> Validate(ItemDatabase itemDatabase)
        {
            var errors = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < m_Recipes.Count; i++)
            {
                RecipeDefinition r = m_Recipes[i];
                if (r == null)
                {
                    errors.Add($"Null RecipeDefinition at index {i}.");
                    continue;
                }
                if (string.IsNullOrWhiteSpace(r.RecipeId) || !seen.Add(r.RecipeId))
                {
                    errors.Add($"Invalid or duplicate RecipeId '{r.RecipeId}'.");
                }
                if (r.Ingredients == null || r.Ingredients.Length == 0)
                {
                    errors.Add($"Recipe '{r.RecipeId}' has no ingredients.");
                }
                else if (itemDatabase != null)
                {
                    foreach (RecipeIngredient ing in r.Ingredients)
                    {
                        if (!itemDatabase.ContainsItem(ing.itemId) || ing.amount <= 0)
                        {
                            errors.Add($"Recipe '{r.RecipeId}' has invalid ingredient '{ing.itemId}' x{ing.amount}.");
                        }
                    }
                }
                if (itemDatabase != null && !itemDatabase.ContainsItem(r.OutputItemId))
                {
                    errors.Add($"Recipe '{r.RecipeId}' outputs unknown item '{r.OutputItemId}'.");
                }
            }
            return errors;
        }

        private void EnsureCache()
        {
            if (_cached == null || _lookup == null || _cached.Count != m_Recipes.Count)
            {
                RebuildCache();
            }
        }

        private void RebuildCache()
        {
            _cached = new List<RecipeCatalogInfo>(m_Recipes.Count);
            _lookup = new Dictionary<string, RecipeCatalogInfo>(StringComparer.Ordinal);
            for (int i = 0; i < m_Recipes.Count; i++)
            {
                RecipeDefinition r = m_Recipes[i];
                if (r == null || string.IsNullOrWhiteSpace(r.RecipeId)) continue;
                var info = new RecipeCatalogInfo(
                    r.RecipeId,
                    r.DisplayName,
                    r.Description,
                    r.Ingredients,
                    r.OutputItemId,
                    r.OutputAmount);
                _cached.Add(info);
                _lookup[info.RecipeId] = info;
            }
        }
    }
}
