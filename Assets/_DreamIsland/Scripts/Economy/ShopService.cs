using System;
using System.Collections.Generic;
using DreamIsland.Inventory;

namespace DreamIsland.Economy
{
    public enum ShopTransactionFailure
    {
        None = 0,
        InvalidItem = 1,
        InvalidQuantity = 2,
        InsufficientGold = 3,
        InsufficientStock = 4,
        InventoryFull = 5,
        NotSellable = 6,
        InsufficientItems = 7
    }

    public readonly struct ShopTransactionResult
    {
        public bool Succeeded { get; }
        public ShopTransactionFailure FailureReason { get; }
        public string ItemId { get; }
        public int Quantity { get; }
        public int GoldDelta { get; }
        public string Message { get; }

        private ShopTransactionResult(
            bool succeeded,
            ShopTransactionFailure reason,
            string itemId,
            int quantity,
            int goldDelta,
            string message)
        {
            Succeeded = succeeded;
            FailureReason = reason;
            ItemId = itemId ?? string.Empty;
            Quantity = quantity;
            GoldDelta = goldDelta;
            Message = message ?? string.Empty;
        }

        public static ShopTransactionResult Success(string itemId, int quantity, int goldDelta, string message)
        {
            return new ShopTransactionResult(true, ShopTransactionFailure.None, itemId, quantity, goldDelta, message);
        }

        public static ShopTransactionResult Fail(ShopTransactionFailure reason, string itemId, int quantity, string message)
        {
            return new ShopTransactionResult(false, reason, itemId, quantity, 0, message);
        }
    }

    /// <summary>
    /// Atomic buy/sell orchestrator validating Gold, Stock, and Inventory atomically before committing.
    /// </summary>
    public sealed class ShopService
    {
        private readonly IShopCatalog _shopCatalog;
        private readonly IItemCatalog _itemCatalog;
        private readonly InventoryService _inventory;
        private readonly EconomyService _economy;
        private readonly Dictionary<string, int> _remainingStock = new Dictionary<string, int>(StringComparer.Ordinal);

        public event Action<string, int, int> ItemBought;
        public event Action<string, int, int> ItemSold;
        public event Action StockChanged;

        public ShopService(
            IShopCatalog shopCatalog,
            IItemCatalog itemCatalog,
            InventoryService inventory,
            EconomyService economy)
        {
            _shopCatalog = shopCatalog ?? throw new ArgumentNullException(nameof(shopCatalog));
            _itemCatalog = itemCatalog ?? throw new ArgumentNullException(nameof(itemCatalog));
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            _economy = economy ?? throw new ArgumentNullException(nameof(economy));

            ResetDailyStock();
        }

        public IReadOnlyList<ShopListingInfo> GetListings() => _shopCatalog.GetListings();

        public int GetRemainingStock(string itemId)
        {
            if (!_shopCatalog.TryGetListing(itemId, out ShopListingInfo listing))
            {
                return 0;
            }

            if (listing.HasUnlimitedStock)
            {
                return -1;
            }

            return _remainingStock.TryGetValue(itemId, out int stock) ? stock : 0;
        }

        public void ResetDailyStock()
        {
            _remainingStock.Clear();
            IReadOnlyList<ShopListingInfo> listings = _shopCatalog.GetListings();
            for (int i = 0; i < listings.Count; i++)
            {
                ShopListingInfo listing = listings[i];
                if (!listing.HasUnlimitedStock)
                {
                    _remainingStock[listing.ItemId] = listing.MaxStock;
                }
            }

            StockChanged?.Invoke();
        }

        public ShopTransactionResult Buy(string itemId, int quantity = 1)
        {
            if (quantity <= 0)
            {
                return ShopTransactionResult.Fail(ShopTransactionFailure.InvalidQuantity, itemId, quantity, "Số lượng mua không hợp lệ.");
            }

            if (!_shopCatalog.TryGetListing(itemId, out ShopListingInfo listing) ||
                !_itemCatalog.TryGetItemInfo(itemId, out ItemCatalogInfo itemInfo))
            {
                return ShopTransactionResult.Fail(ShopTransactionFailure.InvalidItem, itemId, quantity, "Vật phẩm không có trong cửa hàng.");
            }

            if (!listing.HasUnlimitedStock)
            {
                int currentStock = GetRemainingStock(itemId);
                if (currentStock < quantity)
                {
                    return ShopTransactionResult.Fail(
                        ShopTransactionFailure.InsufficientStock,
                        itemId,
                        quantity,
                        $"{itemInfo.DisplayName} đã hết hàng!");
                }
            }

            long totalCostLong = (long)listing.BuyPrice * quantity;
            if (totalCostLong <= 0 || totalCostLong > int.MaxValue)
            {
                return ShopTransactionResult.Fail(ShopTransactionFailure.InvalidQuantity, itemId, quantity, "Giá trị giao dịch không hợp lệ.");
            }

            int totalCost = (int)totalCostLong;
            if (!_economy.CanAfford(totalCost))
            {
                return ShopTransactionResult.Fail(
                    ShopTransactionFailure.InsufficientGold,
                    itemId,
                    quantity,
                    $"Không đủ Gold! Cần {totalCost} G (hiện có {_economy.Gold} G).");
            }

            if (!_inventory.CanAddExact(itemId, quantity))
            {
                return ShopTransactionResult.Fail(
                    ShopTransactionFailure.InventoryFull,
                    itemId,
                    quantity,
                    "Túi đồ đã đầy! Không thể nhận thêm vật phẩm.");
            }

            if (!_economy.TrySpendGold(totalCost))
            {
                return ShopTransactionResult.Fail(ShopTransactionFailure.InsufficientGold, itemId, quantity, "Không đủ Gold!");
            }

            InventoryTransactionResult addResult = _inventory.TryAddExact(itemId, quantity);
            if (!addResult.Succeeded)
            {
                // Atomic rollback
                _economy.TryAddGold(totalCost);
                return ShopTransactionResult.Fail(
                    ShopTransactionFailure.InventoryFull,
                    itemId,
                    quantity,
                    "Túi đồ đã đầy! Giao dịch đã được hoàn tác.");
            }

            if (!listing.HasUnlimitedStock)
            {
                _remainingStock[itemId] = Math.Max(0, GetRemainingStock(itemId) - quantity);
                StockChanged?.Invoke();
            }

            ItemBought?.Invoke(itemId, quantity, totalCost);
            return ShopTransactionResult.Success(itemId, quantity, -totalCost, $"Đã mua {quantity}x {itemInfo.DisplayName} (-{totalCost} G)");
        }

        public ShopTransactionResult SellFromSlot(int slotIndex, int quantity = 1)
        {
            if (quantity <= 0)
            {
                return ShopTransactionResult.Fail(ShopTransactionFailure.InvalidQuantity, string.Empty, quantity, "Số lượng bán không hợp lệ.");
            }

            InventorySlotState slot = _inventory.GetSlot(slotIndex);
            if (slot.IsEmpty)
            {
                return ShopTransactionResult.Fail(ShopTransactionFailure.InsufficientItems, string.Empty, quantity, "Ô túi đồ trống.");
            }

            if (!_itemCatalog.TryGetItemInfo(slot.ItemId, out ItemCatalogInfo itemInfo))
            {
                return ShopTransactionResult.Fail(ShopTransactionFailure.InvalidItem, slot.ItemId, quantity, "Vật phẩm không hợp lệ.");
            }

            if (!itemInfo.IsSellable || itemInfo.SellPrice <= 0)
            {
                return ShopTransactionResult.Fail(
                    ShopTransactionFailure.NotSellable,
                    slot.ItemId,
                    quantity,
                    $"{itemInfo.DisplayName} không thể bán!");
            }

            if (slot.Count < quantity)
            {
                return ShopTransactionResult.Fail(
                    ShopTransactionFailure.InsufficientItems,
                    slot.ItemId,
                    quantity,
                    $"Không đủ {itemInfo.DisplayName} để bán!");
            }

            long earnedLong = (long)itemInfo.SellPrice * quantity;
            int totalEarned = earnedLong >= int.MaxValue ? int.MaxValue : (int)earnedLong;

            InventoryTransactionResult removeResult = _inventory.RemoveFromSlot(slotIndex, quantity);
            if (!removeResult.Succeeded)
            {
                return ShopTransactionResult.Fail(
                    ShopTransactionFailure.InsufficientItems,
                    slot.ItemId,
                    quantity,
                    $"Không đủ {itemInfo.DisplayName} để bán!");
            }

            _economy.TryAddGold(totalEarned);
            ItemSold?.Invoke(slot.ItemId, quantity, totalEarned);
            return ShopTransactionResult.Success(slot.ItemId, quantity, totalEarned, $"Đã bán {quantity}x {itemInfo.DisplayName} (+{totalEarned} G)");
        }

        public ShopTransactionResult SellItem(string itemId, int quantity = 1)
        {
            if (quantity <= 0)
            {
                return ShopTransactionResult.Fail(ShopTransactionFailure.InvalidQuantity, itemId, quantity, "Số lượng bán không hợp lệ.");
            }

            if (!_itemCatalog.TryGetItemInfo(itemId, out ItemCatalogInfo itemInfo))
            {
                return ShopTransactionResult.Fail(ShopTransactionFailure.InvalidItem, itemId, quantity, "Vật phẩm không hợp lệ.");
            }

            if (!itemInfo.IsSellable || itemInfo.SellPrice <= 0)
            {
                return ShopTransactionResult.Fail(ShopTransactionFailure.NotSellable, itemId, quantity, $"{itemInfo.DisplayName} không thể bán!");
            }

            if (_inventory.GetItemCount(itemId) < quantity)
            {
                return ShopTransactionResult.Fail(ShopTransactionFailure.InsufficientItems, itemId, quantity, $"Không đủ {itemInfo.DisplayName} để bán!");
            }

            long earnedLong = (long)itemInfo.SellPrice * quantity;
            int totalEarned = earnedLong >= int.MaxValue ? int.MaxValue : (int)earnedLong;

            InventoryTransactionResult removeResult = _inventory.RemoveItem(itemId, quantity);
            if (!removeResult.Succeeded)
            {
                return ShopTransactionResult.Fail(ShopTransactionFailure.InsufficientItems, itemId, quantity, $"Không đủ {itemInfo.DisplayName} để bán!");
            }

            _economy.TryAddGold(totalEarned);
            ItemSold?.Invoke(itemId, quantity, totalEarned);
            return ShopTransactionResult.Success(itemId, quantity, totalEarned, $"Đã bán {quantity}x {itemInfo.DisplayName} (+{totalEarned} G)");
        }
    }
}
