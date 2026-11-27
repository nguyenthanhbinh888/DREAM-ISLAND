using System;
using DreamIsland.Audio;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DreamIsland.UI
{
    /// <summary>
    /// Credits & asset attribution panel accessible from Main Menu.
    /// </summary>
    public sealed class CreditsPanelUI : MonoBehaviour, IManagedPanel
    {
        [SerializeField] private GameObject m_PanelRoot;
        [SerializeField] private TMP_Text m_TitleLabel;
        [SerializeField] private TMP_Text m_BodyLabel;
        [SerializeField] private Button m_CloseButton;

        private AudioService _audioService;

        public string PanelId => "credits";
        public bool IsOpen => m_PanelRoot != null && m_PanelRoot.activeSelf;

        public event Action Closed;

        public void Configure(
            GameObject panelRoot,
            TMP_Text titleLabel,
            TMP_Text bodyLabel,
            Button closeButton)
        {
            UnbindUi();
            m_PanelRoot = panelRoot;
            m_TitleLabel = titleLabel;
            m_BodyLabel = bodyLabel;
            m_CloseButton = closeButton;
            BindUi();

            if (m_PanelRoot != null)
            {
                m_PanelRoot.SetActive(false);
            }
        }

        public void SetAudioService(AudioService audioService)
        {
            _audioService = audioService;
        }

        private void OnEnable()
        {
            BindUi();
        }

        private void OnDisable()
        {
            UnbindUi();
        }

        public void Open()
        {
            if (m_PanelRoot != null)
            {
                m_PanelRoot.SetActive(true);
                m_PanelRoot.transform.SetAsLastSibling();
            }
        }

        public void Close()
        {
            bool wasOpen = IsOpen;
            if (m_PanelRoot != null)
            {
                m_PanelRoot.SetActive(false);
            }

            if (wasOpen)
            {
                Closed?.Invoke();
            }
        }

        private void BindUi()
        {
            if (m_CloseButton != null)
            {
                m_CloseButton.onClick.RemoveListener(HandleCloseClicked);
                m_CloseButton.onClick.AddListener(HandleCloseClicked);
            }
        }

        private void UnbindUi()
        {
            if (m_CloseButton != null)
            {
                m_CloseButton.onClick.RemoveListener(HandleCloseClicked);
            }
        }

        private void HandleCloseClicked()
        {
            _audioService?.PlaySfx(SoundCueId.UiClick);
            Close();
        }
    }
}
