using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DreamIsland.UI
{
    /// <summary>
    /// Single recipe row inside CraftingPanelUI displaying output icon, ingredient costs, and Craft button.
    /// </summary>
    public sealed class RecipeRowViewUI : MonoBehaviour
    {
        [SerializeField] private GameObject m_RowRoot;
        [SerializeField] private Image m_OutputIcon;
        [SerializeField] private TMP_Text m_TitleLabel;
        [SerializeField] private TMP_Text m_IngredientsLabel;
        [SerializeField] private Button m_CraftButton;

        public string RecipeId { get; private set; } = string.Empty;
        public bool IsVisible => m_RowRoot != null && m_RowRoot.activeSelf;

        private Action _onCraft;

        public void Configure(
            GameObject rowRoot,
            Image outputIcon,
            TMP_Text titleLabel,
            TMP_Text ingredientsLabel,
            Button craftButton)
        {
            m_RowRoot = rowRoot;
            m_OutputIcon = outputIcon;
            m_TitleLabel = titleLabel;
            m_IngredientsLabel = ingredientsLabel;
            m_CraftButton = craftButton;
            BindUi();
        }

        public void Render(
            string recipeId,
            Sprite outputIcon,
            string title,
            string ingredientsSummary,
            bool canCraft,
            Action onCraft)
        {
            RecipeId = recipeId ?? string.Empty;
            _onCraft = onCraft;

            if (m_RowRoot != null) m_RowRoot.SetActive(true);
            if (m_OutputIcon != null)
            {
                m_OutputIcon.sprite = outputIcon;
                m_OutputIcon.enabled = outputIcon != null;
            }
            if (m_TitleLabel != null) m_TitleLabel.text = title;
            if (m_IngredientsLabel != null) m_IngredientsLabel.text = ingredientsSummary;
            if (m_CraftButton != null) m_CraftButton.interactable = canCraft;
        }

        public void Hide()
        {
            RecipeId = string.Empty;
            _onCraft = null;
            if (m_RowRoot != null) m_RowRoot.SetActive(false);
        }

        private void OnEnable() => BindUi();
        private void OnDisable() => UnbindUi();

        private void BindUi()
        {
            if (m_CraftButton != null)
            {
                m_CraftButton.onClick.RemoveListener(HandleCraftClicked);
                m_CraftButton.onClick.AddListener(HandleCraftClicked);
            }
        }

        private void UnbindUi()
        {
            if (m_CraftButton != null)
            {
                m_CraftButton.onClick.RemoveListener(HandleCraftClicked);
            }
        }

        private void HandleCraftClicked()
        {
            _onCraft?.Invoke();
        }
    }
}
