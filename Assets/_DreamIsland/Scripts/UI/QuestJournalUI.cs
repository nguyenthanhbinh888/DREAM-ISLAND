using System;
using System.Collections.Generic;
using DreamIsland.Core;
using DreamIsland.Inventory;
using DreamIsland.Quest;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DreamIsland.UI
{
    /// <summary>
    /// Quest Journal panel (`J`) displaying objectives & rewards and forwarding Claims to QuestService.
    /// </summary>
    public sealed class QuestJournalUI : MonoBehaviour, IManagedPanel
    {
        [SerializeField] private GameObject m_PanelRoot;
        [SerializeField] private TMP_Text m_StatusLabel;
        [SerializeField] private Button m_CloseButton;
        [SerializeField] private QuestRowViewUI[] m_QuestRows = Array.Empty<QuestRowViewUI>();

        private QuestService _questService;
        private QuestDatabase _questDatabase;
        private ItemDatabase _itemDatabase;
        private GameStateService _gameStateService;

        public string PanelId => "quests";
        public bool IsOpen => m_PanelRoot != null && m_PanelRoot.activeSelf;
        public string LastStatusMessage { get; private set; } = string.Empty;

        public void Configure(
            GameObject panelRoot,
            TMP_Text statusLabel,
            Button closeButton,
            QuestRowViewUI[] questRows)
        {
            UnbindUi();
            m_PanelRoot = panelRoot;
            m_StatusLabel = statusLabel;
            m_CloseButton = closeButton;
            m_QuestRows = questRows ?? Array.Empty<QuestRowViewUI>();
            BindUi();

            if (m_PanelRoot != null)
            {
                m_PanelRoot.SetActive(false);
            }
        }

        public void SetDependencies(
            QuestService questService,
            QuestDatabase questDatabase,
            ItemDatabase itemDatabase,
            GameStateService gameStateService)
        {
            UnbindDomain();
            _questService = questService;
            _questDatabase = questDatabase;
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
            if (IsOpen) Close();
            else Open();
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

            SetStatus("Hoàn thành mục tiêu và nhấn [Nhận thưởng] để nhận Gold & vật phẩm.");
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

        public QuestRowViewUI FindRow(string questId)
        {
            for (int i = 0; i < m_QuestRows.Length; i++)
            {
                if (m_QuestRows[i] != null && string.Equals(m_QuestRows[i].QuestId, questId, StringComparison.Ordinal))
                {
                    return m_QuestRows[i];
                }
            }
            return null;
        }

        public QuestClaimResult Claim(string questId)
        {
            if (_questService == null)
            {
                return QuestClaimResult.Fail(QuestClaimFailure.UnknownQuest, questId, "Hệ thống nhiệm vụ chưa sẵn sàng.");
            }

            QuestClaimResult result = _questService.ClaimReward(questId);
            SetStatus(result.Message);
            RefreshView();
            return result;
        }

        public void RefreshView()
        {
            if (m_QuestRows == null) return;

            IReadOnlyList<QuestCatalogInfo> quests = _questDatabase != null
                ? _questDatabase.GetQuests()
                : Array.Empty<QuestCatalogInfo>();

            for (int i = 0; i < m_QuestRows.Length; i++)
            {
                QuestRowViewUI row = m_QuestRows[i];
                if (row == null) continue;

                if (i < quests.Count)
                {
                    QuestCatalogInfo info = quests[i];
                    QuestRuntimeState state = _questService != null ? _questService.GetQuestSnapshot(info.QuestId) : null;
                    string capturedId = info.QuestId;
                    row.Render(info, state, _itemDatabase, () => Claim(capturedId));
                }
                else
                {
                    row.Hide();
                }
            }
        }

        private void SetStatus(string message)
        {
            LastStatusMessage = message ?? string.Empty;
            if (m_StatusLabel != null)
            {
                m_StatusLabel.text = LastStatusMessage;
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
    }
}
