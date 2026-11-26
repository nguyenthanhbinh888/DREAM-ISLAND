using System;
using UnityEngine;

namespace DreamIsland.Core
{
    /// <summary>
    /// Manages runtime GameState transitions, input locks, and Unity Time.timeScale.
    /// </summary>
    public sealed class GameStateService
    {
        private readonly bool _controlTimeScale;

        public GameState CurrentState { get; private set; }
        public bool IsGameplayInputAllowed => CurrentState == GameState.Playing;
        public bool IsTimePaused => CurrentState == GameState.Paused || CurrentState == GameState.MainMenu;

        public event Action<GameState, GameState> StateChanged;

        public GameStateService(GameState initialState = GameState.Playing, bool controlTimeScale = true)
        {
            _controlTimeScale = controlTimeScale;
            CurrentState = initialState;
            ApplyTimeScale();
        }

        public void SetState(GameState nextState)
        {
            if (CurrentState == nextState)
            {
                return;
            }

            GameState previous = CurrentState;
            CurrentState = nextState;
            ApplyTimeScale();
            StateChanged?.Invoke(previous, nextState);
        }

        public void TogglePause()
        {
            if (CurrentState == GameState.Playing)
            {
                SetState(GameState.Paused);
            }
            else if (CurrentState == GameState.Paused)
            {
                SetState(GameState.Playing);
            }
        }

        private void ApplyTimeScale()
        {
            if (!_controlTimeScale)
            {
                return;
            }

            Time.timeScale = IsTimePaused ? 0f : 1f;
        }
    }
}
