using System;
using System.Collections.Generic;
using DreamIsland.Core;
using DreamIsland.Inventory;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DreamIsland.UI
{
    /// <summary>
    /// Full 24-slot Inventory panel supporting inspection, slot swap/merge, and UI state locking.
    /// </summary>
    public sealed class InventoryPanelUI : MonoBehaviour, IManagedPanel
    {
        [SerializeField] private GameObject m_PanelRoot;
        [SerializeField] private SlotViewUI[] m_SlotViews = Array.Empty<SlotViewUI>();
        [SerializeField] private TMP_Text m_ItemNameLabel;
        [SerializeField] private TMP_Text m_ItemDescLabel;
        [SerializeField] private TMP_Text m_ItemMetaLabel;
        [SerializeField] private Button m_CloseButton;

        private InventoryService _inventory;
        private ItemDatabase _itemDatabase;
        private GameStateService _gameStateService;
        private int _inspectedSlotIndex;
        private int _swapSourceIndex = -1;

        public string PanelId => "inventory";
        public bool IsOpen => m_PanelRoot != null && m_PanelRoot.activeSelf;
        public int SlotViewCount => m_SlotViews != null ? m_SlotViews.Length : 0;

        public void Configure(
            GameObject panelRoot,
            SlotViewUI[] slotViews,
            TMP_Text itemNameLabel,
            TMP_Text itemDescLabel,
            TMP_Text itemMetaLabel,
            Button closeButton)
        {
            UnbindUi();
            m_PanelRoot = panelRoot;
            m_SlotViews = slotViews ?? Array.Empty<SlotViewUI>();
            m_ItemNameLabel = itemNameLabel;
            m_ItemDescLabel = itemDescLabel;
            m_ItemMetaLabel = itemMetaLabel;
            m_CloseButton = closeButton;
            BindUi();

            if (m_PanelRoot != null)
            {
                m_PanelRoot.SetActive(false);
            }
        }

        public void SetDependencies(
            InventoryService inventory,
            ItemDatabase itemDatabase,
            GameStateService gameStateService)
        {
            UnbindDomain();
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

        public void Toggle()
        {
            if (IsOpen)
            {
                Close();
            }
            else
            {
                Open();
            }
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

            _swapSourceIndex = -1;
            _inspectedSlotIndex = _inventory != null ? _inventory.SelectedHotbarIndex : 0;
            _gameStateService?.SetState(GameState.PanelOpen);
            RefreshView();
        }

        public void Close()
        {
            if (!IsOpen && _swapSourceIndex < 0)
            {
                return;
            }

            _swapSourceIndex = -1;
            if (m_PanelRoot != null)
            {
                m_PanelRoot.SetActive(false);
            }

            if (_gameStateService != null && _gameStateService.CurrentState == GameState.PanelOpen)
            {
                _gameStateService.SetState(GameState.Playing);
            }
        }

        public void RefreshView()
        {
            if (m_SlotViews != null)
            {
                for (int i = 0; i < m_SlotViews.Length; i++)
                {
                    SlotViewUI view = m_SlotViews[i];
                    if (view == null)
                    {
                        continue;
                    }

                    InventorySlotState slot = _inventory != null ? _inventory.GetSlot(i) : InventorySlotState.Empty(i);
                    ItemDefinition def = null;
                    if (_itemDatabase != null && !slot.IsEmpty)
                    {
                        _itemDatabase.TryGetDefinition(slot.ItemId, out def);
                    }

                    string keyHint = i < 6 ? (i + 1).ToString() : string.Empty;
                    bool isSelected = i == _inspectedSlotIndex;
                    bool isSwapSource = i == _swapSourceIndex;
                    view.Render(slot, def, isSelected, isSwapSource, keyHint);
                }
            }

            RefreshInspectorPanel();
        }

        private void RefreshInspectorPanel()
        {
            if (m_ItemNameLabel == null || m_ItemDescLabel == null || m_ItemMetaLabel == null)
            {
                return;
            }

            if (_inventory == null || _itemDatabase == null)
            {
                m_ItemNameLabel.text = "Túi đồ";
                m_ItemDescLabel.text = "Chọn một ô để xem chi tiết hoặc bấm 2 ô để đổi chỗ.";
                m_ItemMetaLabel.text = string.Empty;
                return;
            }

            InventorySlotState slot = _inventory.GetSlot(_inspectedSlotIndex);
            if (slot.IsEmpty || !_itemDatabase.TryGetDefinition(slot.ItemId, out ItemDefinition def))
            {
                m_ItemNameLabel.text = "Ô trống";
                m_ItemDescLabel.text = _swapSourceIndex >= 0
                    ? "Bấm vào ô này để chuyển vật phẩm đang chọn tới đây."
                    : "Bấm vào ô có vật phẩm để xem thông tin hoặc sắp xếp lại túi đồ.";
                m_ItemMetaLabel.text = string.Empty;
                return;
            }

            m_ItemNameLabel.text = $"{def.DisplayName} (x{slot.Count})";
            m_ItemDescLabel.text = def.Description;
            m_ItemMetaLabel.text = def.IsSellable
                ? $"Loại: {FormatCategory(def.Category)}  |  Giá bán: {def.SellPrice} Gold"
                : $"Loại: {FormatCategory(def.Category)}  |  Không thể bán";
        }

        private void HandleSlotClicked(int slotIndex)
        {
            if (_inventory == null || !IsOpen)
            {
                return;
            }

            _inspectedSlotIndex = slotIndex;

            if (_swapSourceIndex < 0)
            {
                if (!_inventory.GetSlot(slotIndex).IsEmpty)
                {
                    _swapSourceIndex = slotIndex;
                }
            }
            else if (_swapSourceIndex == slotIndex)
            {
                _swapSourceIndex = -1;
            }
            else
            {
                _inventory.SwapOrMergeSlots(_swapSourceIndex, slotIndex);
                _swapSourceIndex = -1;
            }

            RefreshView();
        }

        private void BindUi()
        {
            if (m_SlotViews != null)
            {
                for (int i = 0; i < m_SlotViews.Length; i++)
                {
                    if (m_SlotViews[i] != null)
                    {
                        m_SlotViews[i].Clicked -= HandleSlotClicked;
                        m_SlotViews[i].Clicked += HandleSlotClicked;
                    }
                }
            }

            if (m_CloseButton != null)
            {
                m_CloseButton.onClick.RemoveListener(Close);
                m_CloseButton.onClick.AddListener(Close);
            }
        }

        private void UnbindUi()
        {
            if (m_SlotViews != null)
            {
                for (int i = 0; i < m_SlotViews.Length; i++)
                {
                    if (m_SlotViews[i] != null)
                    {
                        m_SlotViews[i].Clicked -= HandleSlotClicked;
                    }
                }
            }

            if (m_CloseButton != null)
            {
                m_CloseButton.onClick.RemoveListener(Close);
            }
        }

        private void BindDomain()
        {
            if (!isActiveAndEnabled)
            {
                return;
            }

            if (_inventory != null)
            {
                _inventory.InventoryChanged -= OnInventoryChanged;
                _inventory.InventoryChanged += OnInventoryChanged;
            }

            if (_gameStateService != null)
            {
                _gameStateService.StateChanged -= OnGameStateChanged;
                _gameStateService.StateChanged += OnGameStateChanged;
            }
        }

        private void UnbindDomain()
        {
            if (_inventory != null)
            {
                _inventory.InventoryChanged -= OnInventoryChanged;
            }

            if (_gameStateService != null)
            {
                _gameStateService.StateChanged -= OnGameStateChanged;
            }
        }

        private void OnInventoryChanged(IReadOnlyList<int> _) => RefreshView();

        private void OnGameStateChanged(GameState _, GameState newState)
        {
            if (newState == GameState.Paused && IsOpen)
            {
                _swapSourceIndex = -1;
                if (m_PanelRoot != null)
                {
                    m_PanelRoot.SetActive(false);
                }
            }
        }

        private static string FormatCategory(ItemCategory category)
        {
            return category switch
            {
                ItemCategory.Tool => "Công cụ",
                ItemCategory.Resource => "Tài nguyên",
                ItemCategory.Seed => "Hạt giống",
                ItemCategory.Crop => "Nông sản",
                ItemCategory.Fish => "Cá",
                ItemCategory.Furniture => "Trang trí",
                ItemCategory.Food => "Món ăn",
                ItemCategory.Quest => "Nhiệm vụ",
                _ => category.ToString()
            };
        }
    }
}
