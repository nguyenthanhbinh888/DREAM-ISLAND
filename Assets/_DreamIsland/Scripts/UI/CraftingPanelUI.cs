using System;
using System.Collections.Generic;
using System.Text;
using DreamIsland.Audio;
using DreamIsland.Core;
using DreamIsland.Crafting;
using DreamIsland.Inventory;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DreamIsland.UI
{
    /// <summary>
    /// Crafting Station panel displaying recipes, ingredient counts, and atomic Craft execution.
    /// </summary>
    public sealed class CraftingPanelUI : MonoBehaviour, IManagedPanel
    {
        private static readonly Color SuccessColor = new Color(0.16f, 0.45f, 0.22f, 1f);
        private static readonly Color ErrorColor = new Color(0.72f, 0.21f, 0.20f, 1f);

        [SerializeField] private GameObject m_PanelRoot;
        [SerializeField] private TMP_Text m_StatusLabel;
        [SerializeField] private Button m_CloseButton;
        [SerializeField] private RecipeRowViewUI[] m_RecipeRows = Array.Empty<RecipeRowViewUI>();

        private CraftingService _craftingService;
        private CraftingDatabase _craftingDatabase;
        private InventoryService _inventory;
        private ItemDatabase _itemDatabase;
        private GameStateService _gameStateService;
        private AudioService _audioService;

        public string PanelId => "crafting";
        public bool IsOpen => m_PanelRoot != null && m_PanelRoot.activeSelf;

        public event Action<string, bool> CraftingFeedback;
        public event Action Closed;

        public void Configure(
            GameObject panelRoot,
            TMP_Text statusLabel,
            Button closeButton,
            RecipeRowViewUI[] recipeRows)
        {
            UnbindUi();
            m_PanelRoot = panelRoot;
            m_StatusLabel = statusLabel;
            m_CloseButton = closeButton;
            m_RecipeRows = recipeRows ?? Array.Empty<RecipeRowViewUI>();
            BindUi();

            if (m_PanelRoot != null)
            {
                m_PanelRoot.SetActive(false);
            }
        }

        public void SetDependencies(
            CraftingService craftingService,
            CraftingDatabase craftingDatabase,
            InventoryService inventory,
            ItemDatabase itemDatabase,
            GameStateService gameStateService,
            AudioService audioService = null)
        {
            UnbindDomain();
            _craftingService = craftingService;
            _craftingDatabase = craftingDatabase;
            _inventory = inventory;
            _itemDatabase = itemDatabase;
            _gameStateService = gameStateService;
            _audioService = audioService;
            BindDomain();
            RefreshView();
        }

        private void OnEnable()
        {
            BindUi();
            BindDomain();
            RefreshView();
        }

        private void OnDisable()
        {
            UnbindUi();
            UnbindDomain();
        }

        public void Open()
        {
            if (_gameStateService != null && _gameStateService.CurrentState == GameState.Paused)
            {
                return;
            }

            if (m_PanelRoot != null)
            {
                m_PanelRoot.SetActive(true);
                m_PanelRoot.transform.SetAsLastSibling();
            }

            if (m_StatusLabel != null)
            {
                m_StatusLabel.text = "Chọn công thức bạn muốn chế tạo.";
                m_StatusLabel.color = new Color(0.28f, 0.23f, 0.19f, 1f);
            }

            _gameStateService?.SetState(GameState.PanelOpen);
            RefreshView();
        }

        public void Close()
        {
            bool wasOpen = IsOpen;
            if (m_PanelRoot != null)
            {
                m_PanelRoot.SetActive(false);
            }

            if (_gameStateService != null && _gameStateService.CurrentState == GameState.PanelOpen)
            {
                _gameStateService.SetState(GameState.Playing);
            }

            if (wasOpen)
            {
                Closed?.Invoke();
            }
        }

        public RecipeRowViewUI FindRow(string recipeId)
        {
            for (int i = 0; i < m_RecipeRows.Length; i++)
            {
                if (m_RecipeRows[i] != null && m_RecipeRows[i].IsVisible &&
                    string.Equals(m_RecipeRows[i].RecipeId, recipeId, StringComparison.Ordinal))
                {
                    return m_RecipeRows[i];
                }
            }
            return null;
        }

        public CraftResult CraftRecipe(string recipeId)
        {
            if (_craftingService == null)
            {
                return CraftResult.Fail(CraftFailureReason.UnknownRecipe, recipeId, "Hệ thống chế tạo chưa sẵn sàng.");
            }

            CraftResult res = _craftingService.TryCraft(recipeId);
            if (m_StatusLabel != null)
            {
                m_StatusLabel.text = res.Message;
                m_StatusLabel.color = res.Succeeded ? SuccessColor : ErrorColor;
            }

            _audioService?.PlaySfx(res.Succeeded ? SoundCueId.CraftComplete : SoundCueId.UiClick);
            CraftingFeedback?.Invoke(res.Message, res.Succeeded);
            RefreshView();
            return res;
        }

        public void RefreshView()
        {
            if (m_RecipeRows == null || m_RecipeRows.Length == 0)
            {
                return;
            }

            IReadOnlyList<RecipeCatalogInfo> recipes = _craftingDatabase != null
                ? _craftingDatabase.GetRecipes()
                : Array.Empty<RecipeCatalogInfo>();

            var sb = new StringBuilder();
            for (int i = 0; i < m_RecipeRows.Length; i++)
            {
                RecipeRowViewUI row = m_RecipeRows[i];
                if (row == null) continue;

                if (i >= recipes.Count)
                {
                    row.Hide();
                    continue;
                }

                RecipeCatalogInfo r = recipes[i];
                Sprite outIcon = null;
                if (_itemDatabase != null && _itemDatabase.TryGetDefinition(r.OutputItemId, out ItemDefinition outDef))
                {
                    outIcon = outDef.Icon;
                }

                sb.Clear();
                for (int k = 0; k < r.Ingredients.Length; k++)
                {
                    RecipeIngredient ing = r.Ingredients[k];
                    string ingName = ing.itemId;
                    if (_itemDatabase != null && _itemDatabase.TryGetDefinition(ing.itemId, out ItemDefinition ingDef))
                    {
                        ingName = ingDef.DisplayName;
                    }
                    int owned = _inventory != null ? _inventory.GetItemCount(ing.itemId) : 0;
                    if (k > 0) sb.Append("  •  ");
                    sb.Append($"{ingName}: {owned}/{ing.amount}");
                }

                bool canCraft = _craftingService != null && _craftingService.CanCraft(r.RecipeId, out _, out _);
                string capturedId = r.RecipeId;
                row.Render(r.RecipeId, outIcon, $"{r.DisplayName} (x{r.OutputAmount})", sb.ToString(), canCraft, () => CraftRecipe(capturedId));
            }
        }

        private void BindUi()
        {
            if (m_CloseButton != null)
            {
                m_CloseButton.onClick.RemoveListener(HandleCloseClicked);
                m_CloseButton.onClick.AddListener(HandleCloseClicked);
            }
        }

        private void UnbindUi()
        {
            if (m_CloseButton != null)
            {
                m_CloseButton.onClick.RemoveListener(HandleCloseClicked);
            }
        }

        private void BindDomain()
        {
            if (!isActiveAndEnabled) return;
            if (_inventory != null)
            {
                _inventory.InventoryChanged -= HandleInventoryChanged;
                _inventory.InventoryChanged += HandleInventoryChanged;
            }
        }

        private void UnbindDomain()
        {
            if (_inventory != null)
            {
                _inventory.InventoryChanged -= HandleInventoryChanged;
            }
        }

        private void HandleInventoryChanged(IReadOnlyList<int> _) => RefreshView();

        private void HandleCloseClicked()
        {
            _audioService?.PlaySfx(SoundCueId.UiClick);
            Close();
        }
    }
}
