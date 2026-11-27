using System;
using System.Collections.Generic;
using DreamIsland.Core;

namespace DreamIsland.UI
{
    /// <summary>
    /// Coordinates non-overlapping modal and stacked overlay panels (`Esc` closes topmost panel first).
    /// </summary>
    public sealed class UIPanelManager
    {
        private readonly List<IManagedPanel> _stack = new List<IManagedPanel>(4);
        private GameStateService _gameStateService;

        public IManagedPanel TopPanel
        {
            get
            {
                PruneClosed();
                return _stack.Count > 0 ? _stack[_stack.Count - 1] : null;
            }
        }

        public int OpenCount
        {
            get
            {
                PruneClosed();
                return _stack.Count;
            }
        }

        public event Action StackChanged;

        public UIPanelManager(GameStateService gameStateService = null)
        {
            _gameStateService = gameStateService;
        }

        public void SetGameStateService(GameStateService gameStateService)
        {
            _gameStateService = gameStateService;
        }

        public bool Contains(IManagedPanel panel)
        {
            PruneClosed();
            return panel != null && _stack.Contains(panel);
        }

        public void OpenExclusiveModal(IManagedPanel panel)
        {
            if (panel == null)
            {
                return;
            }

            PruneClosed();
            for (int i = _stack.Count - 1; i >= 0; i--)
            {
                IManagedPanel existing = _stack[i];
                if (!ReferenceEquals(existing, panel))
                {
                    _stack.RemoveAt(i);
                    existing.Close();
                }
            }

            if (!_stack.Contains(panel))
            {
                _stack.Add(panel);
            }

            if (!panel.IsOpen)
            {
                panel.Open();
            }

            SyncGameStateForStack();
            StackChanged?.Invoke();
        }

        public void PushOverlay(IManagedPanel panel)
        {
            if (panel == null)
            {
                return;
            }

            PruneClosed();
            _stack.Remove(panel);
            _stack.Add(panel);

            if (!panel.IsOpen)
            {
                panel.Open();
            }

            SyncGameStateForStack();
            StackChanged?.Invoke();
        }

        public void ClosePanel(IManagedPanel panel)
        {
            if (panel == null)
            {
                return;
            }

            _stack.Remove(panel);
            if (panel.IsOpen)
            {
                panel.Close();
            }

            PruneClosed();
            SyncGameStateForStack();
            StackChanged?.Invoke();
        }

        public void NotifyPanelClosedExternally(IManagedPanel panel)
        {
            if (panel == null)
            {
                return;
            }

            if (_stack.Remove(panel))
            {
                PruneClosed();
                SyncGameStateForStack();
                StackChanged?.Invoke();
            }
        }

        public bool CloseTopPanel()
        {
            PruneClosed();
            if (_stack.Count == 0)
            {
                return false;
            }

            int lastIndex = _stack.Count - 1;
            IManagedPanel top = _stack[lastIndex];
            _stack.RemoveAt(lastIndex);

            if (top != null && top.IsOpen)
            {
                top.Close();
            }

            PruneClosed();
            SyncGameStateForStack();
            StackChanged?.Invoke();
            return true;
        }

        public void CloseAll()
        {
            for (int i = _stack.Count - 1; i >= 0; i--)
            {
                IManagedPanel panel = _stack[i];
                _stack.RemoveAt(i);
                if (panel != null && panel.IsOpen)
                {
                    panel.Close();
                }
            }

            SyncGameStateForStack();
            StackChanged?.Invoke();
        }

        private void PruneClosed()
        {
            for (int i = _stack.Count - 1; i >= 0; i--)
            {
                if (_stack[i] == null || !_stack[i].IsOpen)
                {
                    _stack.RemoveAt(i);
                }
            }
        }

        private void SyncGameStateForStack()
        {
            if (_gameStateService == null)
            {
                return;
            }

            if (_gameStateService.CurrentState == GameState.MainMenu ||
                _gameStateService.CurrentState == GameState.Paused)
            {
                return;
            }

            _gameStateService.SetState(_stack.Count > 0 ? GameState.PanelOpen : GameState.Playing);
        }
    }
}
