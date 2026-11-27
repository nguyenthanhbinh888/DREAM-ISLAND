using System;
using System.Collections.Generic;
using DreamIsland.Core;
using DreamIsland.Economy;
using DreamIsland.Inventory;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DreamIsland.UI
{
    /// <summary>
    /// Shop UI panel coordinating atomic Buy/Sell actions through ShopService and locking gameplay input when open.
    /// </summary>
    public sealed class ShopPanelUI : MonoBehaviour, IManagedPanel
    {
        private static readonly Color SuccessColor = new Color(0.16f, 0.45f, 0.22f, 1f);
        private static readonly Color ErrorColor = new Color(0.72f, 0.21f, 0.20f, 1f);
        private static readonly Color NeutralColor = new Color(0.28f, 0.23f, 0.19f, 1f);

        [SerializeField] private GameObject m_PanelRoot;
        [SerializeField] private TMP_Text m_GoldLabel;
        [SerializeField] private TMP_Text m_StatusLabel;
        [SerializeField] private Button m_CloseButton;
        [SerializeField] private ShopRowViewUI[] m_BuyRows = Array.Empty<ShopRowViewUI>();
        [SerializeField] private ShopRowViewUI[] m_SellRows = Array.Empty<ShopRowViewUI>();

        private ShopService _shopService;
        private EconomyService _economyService;
        private InventoryService _inventory;
        private ItemDatabase _itemDatabase;
        private GameStateService _gameStateService;

        public string PanelId => "shop";
        public bool IsOpen => m_PanelRoot != null && m_PanelRoot.activeSelf;
        public string LastStatusMessage { get; private set; } = string.Empty;

        public event Action<string, bool> TransactionFeedback;

        public void Configure(
            GameObject panelRoot,
            TMP_Text goldLabel,
            TMP_Text statusLabel,
            Button closeButton,
            ShopRowViewUI[] buyRows,
            ShopRowViewUI[] sellRows)
        {
            UnbindUi();
            m_PanelRoot = panelRoot;
            m_GoldLabel = goldLabel;
            m_StatusLabel = statusLabel;
            m_CloseButton = closeButton;
            m_BuyRows = buyRows ?? Array.Empty<ShopRowViewUI>();
            m_SellRows = sellRows ?? Array.Empty<ShopRowViewUI>();
            BindUi();

            if (m_PanelRoot != null)
            {
                m_PanelRoot.SetActive(false);
            }
        }

        public void SetDependencies(
            ShopService shopService,
            EconomyService economyService,
            InventoryService inventory,
            ItemDatabase itemDatabase,
            GameStateService gameStateService)
        {
            UnbindDomain();
            _shopService = shopService;
            _economyService = economyService;
            _inventory = inventory;
            _itemDatabase = itemDatabase;
            _gameStateService = gameStateService;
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
            }

            SetStatus("Chọn hạt giống để mua hoặc vật phẩm từ túi để bán.", null);
            _gameStateService?.SetState(GameState.PanelOpen);
            RefreshView();
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            if (m_PanelRoot != null)
            {
                m_PanelRoot.SetActive(false);
            }

            if (_gameStateService != null && _gameStateService.CurrentState == GameState.PanelOpen)
            {
                _gameStateService.SetState(GameState.Playing);
            }
        }

        public ShopRowViewUI FindBuyRow(string itemId)
        {
            for (int i = 0; i < m_BuyRows.Length; i++)
            {
                if (m_BuyRows[i] != null && m_BuyRows[i].IsVisible &&
                    string.Equals(m_BuyRows[i].ItemId, itemId, StringComparison.Ordinal))
                {
                    return m_BuyRows[i];
                }
            }
            return null;
        }

        public ShopRowViewUI FindSellRow(string itemId)
        {
            for (int i = 0; i < m_SellRows.Length; i++)
            {
                if (m_SellRows[i] != null && m_SellRows[i].IsVisible &&
                    string.Equals(m_SellRows[i].ItemId, itemId, StringComparison.Ordinal))
                {
                    return m_SellRows[i];
                }
            }
            return null;
        }

        public ShopTransactionResult BuyOne(string itemId)
        {
            if (_shopService == null)
            {
                return ShopTransactionResult.Fail(ShopTransactionFailure.InvalidItem, itemId, 1, "Cửa hàng chưa sẵn sàng.");
            }

            ShopTransactionResult result = _shopService.Buy(itemId, 1);
            SetStatus(result.Message, result.Succeeded);
            TransactionFeedback?.Invoke(result.Message, result.Succeeded);
            RefreshView();
            return result;
        }

        public ShopTransactionResult SellOneFromSlot(int slotIndex)
        {
            if (_shopService == null)
            {
                return ShopTransactionResult.Fail(ShopTransactionFailure.InvalidItem, string.Empty, 1, "Cửa hàng chưa sẵn sàng.");
            }

            ShopTransactionResult result = _shopService.SellFromSlot(slotIndex, 1);
            SetStatus(result.Message, result.Succeeded);
            TransactionFeedback?.Invoke(result.Message, result.Succeeded);
            RefreshView();
            return result;
        }

        public void RefreshView()
        {
            if (m_GoldLabel != null)
            {
                int gold = _economyService != null ? _economyService.Gold : EconomyService.DefaultStartingGold;
                m_GoldLabel.text = $"Gold hiện có: {gold} G";
            }

            RefreshBuyRows();
            RefreshSellRows();
        }

        private void RefreshBuyRows()
        {
            if (m_BuyRows == null) return;

            IReadOnlyList<ShopListingInfo> listings = _shopService != null
                ? _shopService.GetListings()
                : Array.Empty<ShopListingInfo>();

            for (int i = 0; i < m_BuyRows.Length; i++)
            {
                ShopRowViewUI row = m_BuyRows[i];
                if (row == null) continue;

                if (i < listings.Count && _itemDatabase != null &&
                    _itemDatabase.TryGetDefinition(listings[i].ItemId, out ItemDefinition itemDef))
                {
                    ShopListingInfo listing = listings[i];
                    int stock = _shopService.GetRemainingStock(listing.ItemId);
                    string capturedId = listing.ItemId;
                    row.RenderBuy(itemDef, listing.BuyPrice, stock, () => BuyOne(capturedId));
                }
                else
                {
                    row.Hide();
                }
            }
        }

        private void RefreshSellRows()
        {
            if (m_SellRows == null) return;

            var sellableSlots = new List<(InventorySlotState slot, ItemDefinition def)>(8);
            if (_inventory != null && _itemDatabase != null)
            {
                InventorySlotState[] allSlots = _inventory.GetSlotsSnapshot();
                for (int i = 0; i < allSlots.Length; i++)
                {
                    InventorySlotState slot = allSlots[i];
                    if (slot.IsEmpty) continue;
                    if (_itemDatabase.TryGetDefinition(slot.ItemId, out ItemDefinition def) &&
                        def.IsSellable && def.SellPrice > 0)
                    {
                        sellableSlots.Add((slot, def));
                    }
                }
            }

            for (int i = 0; i < m_SellRows.Length; i++)
            {
                ShopRowViewUI row = m_SellRows[i];
                if (row == null) continue;

                if (i < sellableSlots.Count)
                {
                    var entry = sellableSlots[i];
                    int slotIdx = entry.slot.SlotIndex;
                    row.RenderSell(entry.slot, entry.def, () => SellOneFromSlot(slotIdx));
                }
                else
                {
                    row.Hide();
                }
            }
        }

        private void SetStatus(string message, bool? isSuccess)
        {
            LastStatusMessage = message ?? string.Empty;
            if (m_StatusLabel != null)
            {
                m_StatusLabel.text = LastStatusMessage;
                m_StatusLabel.color = isSuccess.HasValue
                    ? (isSuccess.Value ? SuccessColor : ErrorColor)
                    : NeutralColor;
            }
        }

        private void BindUi()
        {
            if (m_CloseButton != null)
            {
                m_CloseButton.onClick.RemoveListener(Close);
                m_CloseButton.onClick.AddListener(Close);
            }
        }

        private void UnbindUi()
        {
            if (m_CloseButton != null)
            {
                m_CloseButton.onClick.RemoveListener(Close);
            }
        }

        private void BindDomain()
        {
            if (!isActiveAndEnabled) return;

            if (_economyService != null)
            {
                _economyService.CurrencyChanged -= OnGoldChanged;
                _economyService.CurrencyChanged += OnGoldChanged;
            }

            if (_inventory != null)
            {
                _inventory.InventoryChanged -= OnInventoryChanged;
                _inventory.InventoryChanged += OnInventoryChanged;
            }

            if (_shopService != null)
            {
                _shopService.StockChanged -= RefreshView;
                _shopService.StockChanged += RefreshView;
            }
        }

        private void UnbindDomain()
        {
            if (_economyService != null)
            {
                _economyService.CurrencyChanged -= OnGoldChanged;
            }

            if (_inventory != null)
            {
                _inventory.InventoryChanged -= OnInventoryChanged;
            }

            if (_shopService != null)
            {
                _shopService.StockChanged -= RefreshView;
            }
        }

        private void OnGoldChanged(int _) => RefreshView();
        private void OnInventoryChanged(IReadOnlyList<int> _) => RefreshView();
    }
}
