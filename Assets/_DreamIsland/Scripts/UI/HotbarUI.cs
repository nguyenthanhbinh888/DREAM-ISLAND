using System;
using System.Collections.Generic;
using DreamIsland.Core;
using DreamIsland.Inventory;
using UnityEngine;
using UnityEngine.UI;

namespace DreamIsland.UI
{
    /// <summary>
    /// Bottom HUD Hotbar presenting slots 0..5 of InventoryService and active selection.
    /// </summary>
    public sealed class HotbarUI : MonoBehaviour
    {
        [SerializeField] private GameObject m_HotbarRoot;
        [SerializeField] private SlotViewUI[] m_SlotViews = Array.Empty<SlotViewUI>();
        [SerializeField] private Button m_BagButton;

        private InventoryService _inventory;
        private ItemDatabase _itemDatabase;
        private GameStateService _gameStateService;
        private InventoryPanelUI _inventoryPanel;

        public int SlotViewCount => m_SlotViews != null ? m_SlotViews.Length : 0;

        public void Configure(GameObject hotbarRoot, SlotViewUI[] slotViews, Button bagButton)
        {
            UnbindUi();
            m_HotbarRoot = hotbarRoot;
            m_SlotViews = slotViews ?? Array.Empty<SlotViewUI>();
            m_BagButton = bagButton;
            BindUi();
            RefreshAll();
        }

        public void SetDependencies(
            InventoryService inventory,
            ItemDatabase itemDatabase,
            GameStateService gameStateService,
            InventoryPanelUI inventoryPanel)
        {
            UnbindDomain();
            _inventory = inventory;
            _itemDatabase = itemDatabase;
            _gameStateService = gameStateService;
            _inventoryPanel = inventoryPanel;
            BindDomain();
            RefreshAll();
        }

        private void OnEnable()
        {
            BindUi();
            BindDomain();
            RefreshAll();
        }

        private void OnDisable()
        {
            UnbindUi();
            UnbindDomain();
        }

        public void RefreshAll()
        {
            if (m_HotbarRoot != null)
            {
                bool show = _gameStateService == null || _gameStateService.CurrentState != GameState.MainMenu;
                m_HotbarRoot.SetActive(show);
            }

            if (m_SlotViews == null)
            {
                return;
            }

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

                bool selected = _inventory != null && _inventory.SelectedHotbarIndex == i;
                view.Render(slot, def, selected, false, (i + 1).ToString());
            }
        }

        private void BindUi()
        {
            if (m_SlotViews != null)
            {
                for (int i = 0; i < m_SlotViews.Length; i++)
                {
                    if (m_SlotViews[i] != null)
                    {
                        m_SlotViews[i].Clicked -= OnSlotClicked;
                        m_SlotViews[i].Clicked += OnSlotClicked;
                    }
                }
            }

            if (m_BagButton != null)
            {
                m_BagButton.onClick.RemoveListener(OnBagClicked);
                m_BagButton.onClick.AddListener(OnBagClicked);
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
                        m_SlotViews[i].Clicked -= OnSlotClicked;
                    }
                }
            }

            if (m_BagButton != null)
            {
                m_BagButton.onClick.RemoveListener(OnBagClicked);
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
                _inventory.SelectedHotbarSlotChanged -= OnSelectedHotbarChanged;
                _inventory.SelectedHotbarSlotChanged += OnSelectedHotbarChanged;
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
                _inventory.SelectedHotbarSlotChanged -= OnSelectedHotbarChanged;
            }

            if (_gameStateService != null)
            {
                _gameStateService.StateChanged -= OnGameStateChanged;
            }
        }

        private void OnInventoryChanged(IReadOnlyList<int> _) => RefreshAll();
        private void OnSelectedHotbarChanged(int _) => RefreshAll();
        private void OnGameStateChanged(GameState _, GameState __) => RefreshAll();

        private void OnSlotClicked(int slotIndex)
        {
            if (_gameStateService != null && !_gameStateService.IsGameplayInputAllowed)
            {
                return;
            }

            _inventory?.SelectHotbarSlot(slotIndex);
        }

        private void OnBagClicked()
        {
            if (_gameStateService != null && _gameStateService.CurrentState == GameState.Paused)
            {
                return;
            }

            _inventoryPanel?.Toggle();
        }
    }
}
