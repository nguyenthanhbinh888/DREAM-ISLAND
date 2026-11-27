using System;
using DreamIsland.Inventory;

namespace DreamIsland.Crafting
{
    public enum CraftFailureReason
    {
        None = 0,
        UnknownRecipe = 1,
        InsufficientIngredients = 2,
        InventoryFull = 3
    }

    public readonly struct CraftResult
    {
        public bool Succeeded { get; }
        public CraftFailureReason FailureReason { get; }
        public string RecipeId { get; }
        public string OutputItemId { get; }
        public int OutputAmount { get; }
        public string Message { get; }

        private CraftResult(
            bool succeeded,
            CraftFailureReason reason,
            string recipeId,
            string outputItemId,
            int outputAmount,
            string message)
        {
            Succeeded = succeeded;
            FailureReason = reason;
            RecipeId = recipeId ?? string.Empty;
            OutputItemId = outputItemId ?? string.Empty;
            OutputAmount = outputAmount;
            Message = message ?? string.Empty;
        }

        public static CraftResult Success(string recipeId, string outputItemId, int outputAmount, string message)
        {
            return new CraftResult(true, CraftFailureReason.None, recipeId, outputItemId, outputAmount, message);
        }

        public static CraftResult Fail(CraftFailureReason reason, string recipeId, string message)
        {
            return new CraftResult(false, reason, recipeId, string.Empty, 0, message);
        }
    }

    /// <summary>
    /// Atomic domain crafting orchestrator checking ingredients & post-deduction capacity before committing.
    /// </summary>
    public sealed class CraftingService
    {
        private readonly ICraftingCatalog _catalog;
        private readonly IItemCatalog _itemCatalog;
        private readonly InventoryService _inventory;

        public event Action<string, string, int> ItemCrafted;

        public CraftingService(ICraftingCatalog catalog, IItemCatalog itemCatalog, InventoryService inventory)
        {
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _itemCatalog = itemCatalog ?? throw new ArgumentNullException(nameof(itemCatalog));
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
        }

        public bool CanCraft(string recipeId, out CraftFailureReason reason, out string message)
        {
            if (!_catalog.TryGetRecipe(recipeId, out RecipeCatalogInfo recipe))
            {
                reason = CraftFailureReason.UnknownRecipe;
                message = "Công thức không tồn tại.";
                return false;
            }

            if (recipe.Ingredients == null || recipe.Ingredients.Length == 0)
            {
                reason = CraftFailureReason.UnknownRecipe;
                message = "Công thức chưa có nguyên liệu.";
                return false;
            }

            for (int i = 0; i < recipe.Ingredients.Length; i++)
            {
                RecipeIngredient ing = recipe.Ingredients[i];
                if (_inventory.GetItemCount(ing.itemId) < ing.amount)
                {
                    reason = CraftFailureReason.InsufficientIngredients;
                    message = "Không đủ nguyên liệu để chế tạo!";
                    return false;
                }
            }

            if (!CanFitOutputAfterDeduction(recipe))
            {
                reason = CraftFailureReason.InventoryFull;
                message = "Túi đồ đã đầy, không thể nhận vật phẩm chế tạo!";
                return false;
            }

            reason = CraftFailureReason.None;
            message = string.Empty;
            return true;
        }

        public CraftResult TryCraft(string recipeId)
        {
            if (!_catalog.TryGetRecipe(recipeId, out RecipeCatalogInfo recipe))
            {
                return CraftResult.Fail(CraftFailureReason.UnknownRecipe, recipeId, "Công thức không hợp lệ.");
            }

            if (!CanCraft(recipeId, out CraftFailureReason reason, out string errorMsg))
            {
                return CraftResult.Fail(reason, recipeId, errorMsg);
            }

            for (int i = 0; i < recipe.Ingredients.Length; i++)
            {
                RecipeIngredient ing = recipe.Ingredients[i];
                InventoryTransactionResult removeRes = _inventory.RemoveItem(ing.itemId, ing.amount);
                if (!removeRes.Succeeded)
                {
                    return CraftResult.Fail(CraftFailureReason.InsufficientIngredients, recipeId, "Không đủ nguyên liệu.");
                }
            }

            InventoryTransactionResult addRes = _inventory.TryAddExact(recipe.OutputItemId, recipe.OutputAmount);
            if (!addRes.Succeeded)
            {
                // Rollback deducted ingredients cleanly on unexpected failure
                for (int i = 0; i < recipe.Ingredients.Length; i++)
                {
                    _inventory.TryAddExact(recipe.Ingredients[i].itemId, recipe.Ingredients[i].amount);
                }
                return CraftResult.Fail(CraftFailureReason.InventoryFull, recipeId, "Túi đồ đầy!");
            }

            string okMsg = $"Đã chế tạo thành công {recipe.DisplayName} x{recipe.OutputAmount}!";
            ItemCrafted?.Invoke(recipe.RecipeId, recipe.OutputItemId, recipe.OutputAmount);
            return CraftResult.Success(recipe.RecipeId, recipe.OutputItemId, recipe.OutputAmount, okMsg);
        }

        private bool CanFitOutputAfterDeduction(RecipeCatalogInfo recipe)
        {
            InventorySlotState[] snapshot = _inventory.GetSlotsSnapshot();
            var simIds = new string[snapshot.Length];
            var simCounts = new int[snapshot.Length];

            for (int i = 0; i < snapshot.Length; i++)
            {
                simIds[i] = snapshot[i].IsEmpty ? string.Empty : snapshot[i].ItemId;
                simCounts[i] = snapshot[i].Count;
            }

            for (int r = 0; r < recipe.Ingredients.Length; r++)
            {
                RecipeIngredient ing = recipe.Ingredients[r];
                int remainingToRemove = ing.amount;
                for (int i = 0; i < simIds.Length && remainingToRemove > 0; i++)
                {
                    if (string.Equals(simIds[i], ing.itemId, StringComparison.Ordinal) && simCounts[i] > 0)
                    {
                        int take = Math.Min(simCounts[i], remainingToRemove);
                        simCounts[i] -= take;
                        remainingToRemove -= take;
                        if (simCounts[i] <= 0)
                        {
                            simIds[i] = string.Empty;
                            simCounts[i] = 0;
                        }
                    }
                }
            }

            int outputMaxStack = _itemCatalog.TryGetItemInfo(recipe.OutputItemId, out ItemCatalogInfo outInfo)
                ? outInfo.MaxStack
                : 99;
            int remainingToAdd = recipe.OutputAmount;

            for (int i = 0; i < simIds.Length && remainingToAdd > 0; i++)
            {
                if (string.Equals(simIds[i], recipe.OutputItemId, StringComparison.Ordinal) && simCounts[i] < outputMaxStack)
                {
                    int add = Math.Min(outputMaxStack - simCounts[i], remainingToAdd);
                    simCounts[i] += add;
                    remainingToAdd -= add;
                }
            }

            for (int i = 0; i < simIds.Length && remainingToAdd > 0; i++)
            {
                if (string.IsNullOrEmpty(simIds[i]) || simCounts[i] <= 0)
                {
                    int add = Math.Min(outputMaxStack, remainingToAdd);
                    simIds[i] = recipe.OutputItemId;
                    simCounts[i] = add;
                    remainingToAdd -= add;
                }
            }

            return remainingToAdd == 0;
        }
    }
}
