using System;
using DreamIsland.Inventory;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DreamIsland.UI
{
    /// <summary>
    /// Reusable UI slot widget shared by both HotbarUI and InventoryPanelUI.
    /// </summary>
    public sealed class SlotViewUI : MonoBehaviour
    {
        private static readonly Color NormalFrameColor = new Color(1f, 1f, 1f, 1f);
        private static readonly Color SelectedFrameColor = new Color(0.95f, 0.78f, 0.34f, 1f);
        private static readonly Color SwapSourceColor = new Color(0.54f, 0.85f, 0.62f, 1f);

        [SerializeField] private int m_SlotIndex;
        [SerializeField] private Button m_Button;
        [SerializeField] private Image m_FrameImage;
        [SerializeField] private Image m_SelectionHighlight;
        [SerializeField] private Image m_IconImage;
        [SerializeField] private TMP_Text m_CountLabel;
        [SerializeField] private TMP_Text m_KeyLabel;

        public int SlotIndex => m_SlotIndex;

        public event Action<int> Clicked;

        public void Configure(
            int slotIndex,
            Button button,
            Image frameImage,
            Image selectionHighlight,
            Image iconImage,
            TMP_Text countLabel,
            TMP_Text keyLabel)
        {
            UnbindButton();
            m_SlotIndex = slotIndex;
            m_Button = button;
            m_FrameImage = frameImage;
            m_SelectionHighlight = selectionHighlight;
            m_IconImage = iconImage;
            m_CountLabel = countLabel;
            m_KeyLabel = keyLabel;
            BindButton();
        }

        private void OnEnable()
        {
            BindButton();
        }

        private void OnDisable()
        {
            UnbindButton();
        }

        public void Render(
            InventorySlotState slot,
            ItemDefinition definition,
            bool isSelected,
            bool isSwapSource,
            string keyText)
        {
            bool hasItem = !slot.IsEmpty && definition != null;

            if (m_IconImage != null)
            {
                if (hasItem && definition.Icon != null)
                {
                    m_IconImage.sprite = definition.Icon;
                    m_IconImage.enabled = true;
                    m_IconImage.color = Color.white;
                }
                else
                {
                    m_IconImage.sprite = null;
                    m_IconImage.enabled = false;
                }
            }

            if (m_CountLabel != null)
            {
                if (hasItem && slot.Count > 1)
                {
                    m_CountLabel.text = slot.Count.ToString();
                    m_CountLabel.gameObject.SetActive(true);
                }
                else
                {
                    m_CountLabel.text = string.Empty;
                    m_CountLabel.gameObject.SetActive(false);
                }
            }

            if (m_KeyLabel != null)
            {
                bool showKey = !string.IsNullOrEmpty(keyText);
                m_KeyLabel.gameObject.SetActive(showKey);
                if (showKey)
                {
                    m_KeyLabel.text = keyText;
                }
            }

            if (m_SelectionHighlight != null)
            {
                m_SelectionHighlight.gameObject.SetActive(isSelected || isSwapSource);
                m_SelectionHighlight.color = isSwapSource ? SwapSourceColor : SelectedFrameColor;
            }

            if (m_FrameImage != null)
            {
                m_FrameImage.color = isSwapSource
                    ? SwapSourceColor
                    : (isSelected ? SelectedFrameColor : NormalFrameColor);
            }
        }

        private void BindButton()
        {
            if (m_Button != null)
            {
                m_Button.onClick.RemoveListener(OnClicked);
                m_Button.onClick.AddListener(OnClicked);
            }
        }

        private void UnbindButton()
        {
            if (m_Button != null)
            {
                m_Button.onClick.RemoveListener(OnClicked);
            }
        }

        private void OnClicked()
        {
            Clicked?.Invoke(m_SlotIndex);
        }
    }
}
