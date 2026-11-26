using System;
using System.Collections.Generic;
using DreamIsland.Quest;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DreamIsland.UI
{
    /// <summary>
    /// Compact top-right HUD widget summarizing the current active/claimable quest objective.
    /// </summary>
    public sealed class HudQuestHintView : MonoBehaviour
    {
        [SerializeField] private GameObject m_HintRoot;
        [SerializeField] private TMP_Text m_TitleLabel;
        [SerializeField] private TMP_Text m_ProgressLabel;
        [SerializeField] private Button m_OpenJournalButton;

        private QuestService _questService;
        private Action _openJournalCallback;

        public string DisplayedTitle => m_TitleLabel != null ? m_TitleLabel.text : string.Empty;
        public string DisplayedProgress => m_ProgressLabel != null ? m_ProgressLabel.text : string.Empty;

        public void Configure(
            GameObject hintRoot,
            TMP_Text titleLabel,
            TMP_Text progressLabel,
            Button openJournalButton)
        {
            UnbindUi();
            m_HintRoot = hintRoot;
            m_TitleLabel = titleLabel;
            m_ProgressLabel = progressLabel;
            m_OpenJournalButton = openJournalButton;
            BindUi();
            RefreshView();
        }

        public void SetDependencies(QuestService questService, Action openJournalCallback)
        {
            UnbindDomain();
            _questService = questService;
            _openJournalCallback = openJournalCallback;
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

        private void BindUi()
        {
            if (m_OpenJournalButton != null)
            {
                m_OpenJournalButton.onClick.RemoveListener(HandleOpenClicked);
                m_OpenJournalButton.onClick.AddListener(HandleOpenClicked);
            }
        }

        private void UnbindUi()
        {
            if (m_OpenJournalButton != null)
            {
                m_OpenJournalButton.onClick.RemoveListener(HandleOpenClicked);
            }
        }

        private void BindDomain()
        {
            if (!isActiveAndEnabled || _questService == null)
            {
                return;
            }

            _questService.QuestProgressChanged -= RefreshView;
            _questService.QuestProgressChanged += RefreshView;
        }

        private void UnbindDomain()
        {
            if (_questService != null)
            {
                _questService.QuestProgressChanged -= RefreshView;
            }
        }

        private void HandleOpenClicked()
        {
            _openJournalCallback?.Invoke();
        }

        public void RefreshView()
        {
            if (_questService == null)
            {
                if (m_TitleLabel != null) m_TitleLabel.text = "Nhiệm vụ [J]";
                if (m_ProgressLabel != null) m_ProgressLabel.text = "Đang tải...";
                return;
            }

            QuestRuntimeState focus = _questService.GetPrimaryFocusQuest(out QuestCatalogInfo info);
            if (focus == null)
            {
                if (m_TitleLabel != null) m_TitleLabel.text = "Nhiệm vụ [J]";
                if (m_ProgressLabel != null) m_ProgressLabel.text = "Đã hoàn thành tất cả nhiệm vụ!";
                return;
            }

            if (m_HintRoot != null && !m_HintRoot.activeSelf)
            {
                m_HintRoot.SetActive(true);
            }

            if (m_TitleLabel != null)
            {
                m_TitleLabel.text = $"{info.Title} [J]";
            }

            if (m_ProgressLabel != null)
            {
                if (focus.Status == QuestStatus.ReadyToClaim)
                {
                    m_ProgressLabel.text = "Sẵn sàng nhận thưởng! Nhấn [J]";
                    return;
                }

                var parts = new List<string>(info.Objectives.Length);
                for (int i = 0; i < info.Objectives.Length; i++)
                {
                    int cur = i < focus.ProgressCounts.Length ? focus.ProgressCounts[i] : 0;
                    parts.Add($"{info.Objectives[i].description} ({cur}/{info.Objectives[i].requiredCount})");
                }

                m_ProgressLabel.text = string.Join(" | ", parts);
            }
        }
    }
}
