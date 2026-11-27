using System;
using UnityEngine;

namespace DreamIsland.Crafting
{
    [Serializable]
    public struct RecipeIngredient
    {
        public string itemId;
        public int amount;
    }

    /// <summary>
    /// Immutable-at-runtime ScriptableObject describing a crafting recipe.
    /// </summary>
    [CreateAssetMenu(fileName = "Recipe_", menuName = "Dream Island/Data/Recipe Definition")]
    public sealed class RecipeDefinition : ScriptableObject
    {
        [SerializeField] private string m_RecipeId = string.Empty;
        [SerializeField] private string m_DisplayName = string.Empty;
        [SerializeField, TextArea(2, 3)] private string m_Description = string.Empty;
        [SerializeField] private RecipeIngredient[] m_Ingredients = Array.Empty<RecipeIngredient>();
        [SerializeField] private string m_OutputItemId = string.Empty;
        [SerializeField] private int m_OutputAmount = 1;
        [SerializeField] private float m_CraftingDuration;

        public string RecipeId => m_RecipeId;
        public string DisplayName => m_DisplayName;
        public string Description => m_Description;
        public RecipeIngredient[] Ingredients => m_Ingredients;
        public string OutputItemId => m_OutputItemId;
        public int OutputAmount => Mathf.Max(1, m_OutputAmount);
        public float CraftingDuration => Mathf.Max(0f, m_CraftingDuration);

        public void Configure(
            string recipeId,
            string displayName,
            string description,
            RecipeIngredient[] ingredients,
            string outputItemId,
            int outputAmount,
            float craftingDuration = 0f)
        {
            m_RecipeId = recipeId != null ? recipeId.Trim() : string.Empty;
            m_DisplayName = displayName ?? string.Empty;
            m_Description = description ?? string.Empty;
            m_Ingredients = ingredients ?? Array.Empty<RecipeIngredient>();
            m_OutputItemId = outputItemId != null ? outputItemId.Trim() : string.Empty;
            m_OutputAmount = Mathf.Max(1, outputAmount);
            m_CraftingDuration = Mathf.Max(0f, craftingDuration);
        }
    }
}
