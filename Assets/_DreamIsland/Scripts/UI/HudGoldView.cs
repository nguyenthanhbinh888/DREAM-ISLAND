using DreamIsland.Economy;
using TMPro;
using UnityEngine;

namespace DreamIsland.UI
{
    /// <summary>
    /// Top-left HUD badge rendering live player Gold synchronized with EconomyService.
    /// </summary>
    public sealed class HudGoldView : MonoBehaviour
    {
        [SerializeField] private GameObject m_GoldRoot;
        [SerializeField] private TMP_Text m_GoldLabel;

        private EconomyService _economyService;

        public string DisplayedGoldText => m_GoldLabel != null ? m_GoldLabel.text : string.Empty;

        public void Configure(GameObject goldRoot, TMP_Text goldLabel)
        {
            m_GoldRoot = goldRoot;
            m_GoldLabel = goldLabel;
            RefreshView(_economyService != null ? _economyService.Gold : EconomyService.DefaultStartingGold);
        }

        public void SetDependencies(EconomyService economyService)
        {
            UnbindEvents();
            _economyService = economyService;
            BindEvents();
            RefreshView(_economyService != null ? _economyService.Gold : EconomyService.DefaultStartingGold);
        }

        private void OnEnable()
        {
            BindEvents();
            RefreshView(_economyService != null ? _economyService.Gold : EconomyService.DefaultStartingGold);
        }

        private void OnDisable()
        {
            UnbindEvents();
        }

        private void BindEvents()
        {
            if (!isActiveAndEnabled || _economyService == null)
            {
                return;
            }

            _economyService.CurrencyChanged -= RefreshView;
            _economyService.CurrencyChanged += RefreshView;
        }

        private void UnbindEvents()
        {
            if (_economyService != null)
            {
                _economyService.CurrencyChanged -= RefreshView;
            }
        }

        private void RefreshView(int gold)
        {
            if (m_GoldRoot != null && !m_GoldRoot.activeSelf)
            {
                m_GoldRoot.SetActive(true);
            }

            if (m_GoldLabel != null)
            {
                m_GoldLabel.text = $"{gold} G";
            }
        }
    }
}
