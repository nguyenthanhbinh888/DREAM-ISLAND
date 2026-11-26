using System;
using System.Collections.Generic;
using DreamIsland.Inventory;
using DreamIsland.Quest;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DreamIsland.UI
{
    /// <summary>
    /// Individual quest card inside QuestJournalUI showing status, objective counts, rewards, and claim action.
    /// </summary>
    public sealed class QuestRowViewUI : MonoBehaviour
    {
        private static readonly Color ActiveStatusColor = new Color(0.16f, 0.42f, 0.56f, 1f);
        private static readonly Color ReadyStatusColor = new Color(0.15f, 0.48f, 0.22f, 1f);
        private static readonly Color ClaimedStatusColor = new Color(0.45f, 0.41f, 0.36f, 1f);
        private static readonly Color LockedStatusColor = new Color(0.58f, 0.44f, 0.34f, 1f);

        [SerializeField] private GameObject m_RowRoot;
        [SerializeField] private TMP_Text m_TitleLabel;
        [SerializeField] private TMP_Text m_StatusLabel;
        [SerializeField] private TMP_Text m_BodyLabel;
        [SerializeField] private Button m_ClaimButton;
        [SerializeField] private TMP_Text m_ClaimButtonLabel;

        private Action _onClaimClicked;

        public string QuestId { get; private set; } = string.Empty;
        public Button ClaimButton => m_ClaimButton;

        public void Configure(
            GameObject rowRoot,
            TMP_Text titleLabel,
            TMP_Text statusLabel,
            TMP_Text bodyLabel,
            Button claimButton,
            TMP_Text claimButtonLabel)
        {
            UnbindUi();
            m_RowRoot = rowRoot;
            m_TitleLabel = titleLabel;
            m_StatusLabel = statusLabel;
            m_BodyLabel = bodyLabel;
            m_ClaimButton = claimButton;
            m_ClaimButtonLabel = claimButtonLabel;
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

        public void Render(
            QuestCatalogInfo info,
            QuestRuntimeState state,
            ItemDatabase itemDatabase,
            Action onClaimClicked)
        {
            QuestId = info.QuestId;
            _onClaimClicked = onClaimClicked;

            if (m_RowRoot != null) m_RowRoot.SetActive(true);
            if (m_TitleLabel != null) m_TitleLabel.text = info.Title;

            QuestStatus status = state != null ? state.Status : QuestStatus.Locked;
            if (m_StatusLabel != null)
            {
                m_StatusLabel.text = status switch
                {
                    QuestStatus.Active => "[Đang thực hiện]",
                    QuestStatus.ReadyToClaim => "[Sẵn sàng nhận thưởng!]",
                    QuestStatus.Claimed => "[Đã hoàn thành]",
                    _ => "[Chưa mở khóa]"
                };
                m_StatusLabel.color = status switch
                {
                    QuestStatus.Active => ActiveStatusColor,
                    QuestStatus.ReadyToClaim => ReadyStatusColor,
                    QuestStatus.Claimed => ClaimedStatusColor,
                    _ => LockedStatusColor
                };
            }

            if (m_BodyLabel != null)
            {
                var lines = new List<string>(info.Objectives.Length + 1);
                for (int i = 0; i < info.Objectives.Length; i++)
                {
                    int cur = state != null && i < state.ProgressCounts.Length ? state.ProgressCounts[i] : 0;
                    lines.Add($"• {info.Objectives[i].description}: {cur}/{info.Objectives[i].requiredCount}");
                }

                lines.Add($"Thưởng: {FormatRewards(info, itemDatabase)}");
                m_BodyLabel.text = string.Join("   |   ", lines);
            }

            if (m_ClaimButton != null)
            {
                m_ClaimButton.interactable = status == QuestStatus.ReadyToClaim;
            }

            if (m_ClaimButtonLabel != null)
            {
                m_ClaimButtonLabel.text = status switch
                {
                    QuestStatus.ReadyToClaim => "Nhận thưởng",
                    QuestStatus.Claimed => "Đã nhận",
                    QuestStatus.Active => "Đang làm",
                    _ => "Khóa"
                };
            }
        }

        public void Hide()
        {
            QuestId = string.Empty;
            _onClaimClicked = null;
            if (m_RowRoot != null) m_RowRoot.SetActive(false);
        }

        private static string FormatRewards(QuestCatalogInfo info, ItemDatabase itemDb)
        {
            var parts = new List<string>(2);
            if (info.RewardGold > 0) parts.Add($"+{info.RewardGold} G");
            if (!string.IsNullOrEmpty(info.RewardItemId) && info.RewardItemAmount > 0)
            {
                string name = itemDb != null && itemDb.TryGetDefinition(info.RewardItemId, out ItemDefinition def)
                    ? def.DisplayName
                    : info.RewardItemId;
                parts.Add($"+{info.RewardItemAmount} {name}");
            }

            return parts.Count > 0 ? string.Join(", ", parts) : "Không";
        }

        private void BindUi()
        {
            if (m_ClaimButton != null)
            {
                m_ClaimButton.onClick.RemoveListener(HandleClicked);
                m_ClaimButton.onClick.AddListener(HandleClicked);
            }
        }

        private void UnbindUi()
        {
            if (m_ClaimButton != null)
            {
                m_ClaimButton.onClick.RemoveListener(HandleClicked);
            }
        }

        private void HandleClicked()
        {
            _onClaimClicked?.Invoke();
        }
    }
}
