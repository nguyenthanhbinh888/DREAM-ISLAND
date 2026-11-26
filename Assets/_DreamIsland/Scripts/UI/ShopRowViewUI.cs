using System;
using DreamIsland.Inventory;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DreamIsland.UI
{
    /// <summary>
    /// Reusable UI row inside ShopPanelUI for either a purchasable listing or a sellable inventory slot.
    /// </summary>
    public sealed class ShopRowViewUI : MonoBehaviour
    {
        [SerializeField] private GameObject m_RowRoot;
        [SerializeField] private Image m_IconImage;
        [SerializeField] private TMP_Text m_NameLabel;
        [SerializeField] private TMP_Text m_DetailLabel;
        [SerializeField] private Button m_ActionButton;
        [SerializeField] private TMP_Text m_ButtonLabel;

        private Action _onClicked;

        public string ItemId { get; private set; } = string.Empty;
        public Button ActionButton => m_ActionButton;
        public bool IsVisible => m_RowRoot != null && m_RowRoot.activeSelf;

        public void Configure(
            GameObject rowRoot,
            Image iconImage,
            TMP_Text nameLabel,
            TMP_Text detailLabel,
            Button actionButton,
            TMP_Text buttonLabel)
        {
            UnbindUi();
            m_RowRoot = rowRoot;
            m_IconImage = iconImage;
            m_NameLabel = nameLabel;
            m_DetailLabel = detailLabel;
            m_ActionButton = actionButton;
            m_ButtonLabel = buttonLabel;
            BindUi();
        }

        private void OnEnable()
        {
            BindUi();
        }

        private void OnDisable()
        {
            UnbindUi();
        }

        public void RenderBuy(ItemDefinition itemDef, int buyPrice, int remainingStock, Action onClick)
        {
            ItemId = itemDef != null ? itemDef.ItemId : string.Empty;
            _onClicked = onClick;

            if (m_RowRoot != null) m_RowRoot.SetActive(itemDef != null);
            if (itemDef == null) return;

            ApplyIcon(itemDef.Icon);
            if (m_NameLabel != null) m_NameLabel.text = itemDef.DisplayName;
            if (m_DetailLabel != null)
            {
                m_DetailLabel.text = remainingStock >= 0
                    ? $"Giá: {buyPrice} G  |  Còn {remainingStock}"
                    : $"Giá: {buyPrice} G";
            }

            if (m_ButtonLabel != null) m_ButtonLabel.text = "Mua";
            if (m_ActionButton != null) m_ActionButton.interactable = remainingStock != 0;
        }

        public void RenderSell(InventorySlotState slot, ItemDefinition itemDef, Action onClick)
        {
            ItemId = itemDef != null ? itemDef.ItemId : string.Empty;
            _onClicked = onClick;

            bool visible = !slot.IsEmpty && itemDef != null && itemDef.IsSellable && itemDef.SellPrice > 0;
            if (m_RowRoot != null) m_RowRoot.SetActive(visible);
            if (!visible) return;

            ApplyIcon(itemDef.Icon);
            if (m_NameLabel != null) m_NameLabel.text = $"{itemDef.DisplayName} x{slot.Count}";
            if (m_DetailLabel != null) m_DetailLabel.text = $"Bán: +{itemDef.SellPrice} G / cái";
            if (m_ButtonLabel != null) m_ButtonLabel.text = "Bán 1";
            if (m_ActionButton != null) m_ActionButton.interactable = true;
        }

        public void Hide()
        {
            ItemId = string.Empty;
            _onClicked = null;
            if (m_RowRoot != null)
            {
                m_RowRoot.SetActive(false);
            }
        }

        private void ApplyIcon(Sprite sprite)
        {
            if (m_IconImage == null) return;
            m_IconImage.sprite = sprite;
            m_IconImage.enabled = sprite != null;
            m_IconImage.color = sprite != null ? Color.white : new Color(1f, 1f, 1f, 0f);
        }

        private void BindUi()
        {
            if (m_ActionButton != null)
            {
                m_ActionButton.onClick.RemoveListener(HandleClicked);
                m_ActionButton.onClick.AddListener(HandleClicked);
            }
        }

        private void UnbindUi()
        {
            if (m_ActionButton != null)
            {
                m_ActionButton.onClick.RemoveListener(HandleClicked);
            }
        }

        private void HandleClicked()
        {
            _onClicked?.Invoke();
        }
    }
}
