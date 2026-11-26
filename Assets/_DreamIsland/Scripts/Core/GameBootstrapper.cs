using DreamIsland.Interaction;
using DreamIsland.Player;
using DreamIsland.UI;
using UnityEngine;

namespace DreamIsland.Core
{
    /// <summary>
    /// Scene composition root wiring GameStateService, player controllers, camera, and HUD/Pause UI.
    /// </summary>
    public sealed class GameBootstrapper : MonoBehaviour
    {
        [SerializeField] private PlayerInputController m_PlayerInput;
        [SerializeField] private PlayerMotor2D m_PlayerMotor;
        [SerializeField] private PlayerInteractor m_PlayerInteractor;
        [SerializeField] private CameraFollow2D m_CameraFollow;
        [SerializeField] private IslandBounds2D m_IslandBounds;
        [SerializeField] private InteractionPromptUI m_InteractionPromptUI;
        [SerializeField] private MessageBannerUI m_MessageBannerUI;
        [SerializeField] private PausePanelUI m_PausePanelUI;

        public GameStateService GameStateService { get; private set; }

        private void Awake()
        {
            GameStateService = new GameStateService(GameState.Playing, controlTimeScale: true);

            if (m_PlayerInput != null)
            {
                m_PlayerInput.SetGameStateService(GameStateService);
            }

            if (m_PlayerMotor != null)
            {
                m_PlayerMotor.SetGameStateService(GameStateService);
            }

            if (m_PlayerInteractor != null)
            {
                m_PlayerInteractor.SetGameStateService(GameStateService);
            }

            if (m_CameraFollow != null && m_PlayerMotor != null)
            {
                m_CameraFollow.Configure(m_PlayerMotor.transform, m_IslandBounds);
            }

            if (m_InteractionPromptUI != null)
            {
                m_InteractionPromptUI.SetGameStateService(GameStateService);
            }

            if (m_MessageBannerUI != null)
            {
                m_MessageBannerUI.SetGameStateService(GameStateService);
            }

            if (m_PausePanelUI != null)
            {
                m_PausePanelUI.SetGameStateService(GameStateService);
            }
        }

        private void OnEnable()
        {
            if (m_PlayerInput != null)
            {
                m_PlayerInput.PauseOrClosePressed -= HandlePauseOrClosePressed;
                m_PlayerInput.PauseOrClosePressed += HandlePauseOrClosePressed;
            }
        }

        private void OnDisable()
        {
            if (m_PlayerInput != null)
            {
                m_PlayerInput.PauseOrClosePressed -= HandlePauseOrClosePressed;
            }
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
        }

        public void ConfigureReferences(
            PlayerInputController playerInput,
            PlayerMotor2D playerMotor,
            PlayerInteractor playerInteractor,
            CameraFollow2D cameraFollow,
            IslandBounds2D islandBounds,
            InteractionPromptUI interactionPromptUI,
            MessageBannerUI messageBannerUI,
            PausePanelUI pausePanelUI)
        {
            m_PlayerInput = playerInput;
            m_PlayerMotor = playerMotor;
            m_PlayerInteractor = playerInteractor;
            m_CameraFollow = cameraFollow;
            m_IslandBounds = islandBounds;
            m_InteractionPromptUI = interactionPromptUI;
            m_MessageBannerUI = messageBannerUI;
            m_PausePanelUI = pausePanelUI;
        }

        private void HandlePauseOrClosePressed()
        {
            GameStateService?.TogglePause();
        }
    }
}
