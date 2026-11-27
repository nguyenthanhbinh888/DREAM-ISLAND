using System;
using DreamIsland.Save;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DreamIsland.Core
{
    public enum GameLaunchMode
    {
        NewGame = 0,
        Continue = 1
    }

    /// <summary>
    /// Coordinates cross-scene transitions between MainMenu.unity and Game.unity cleanly.
    /// </summary>
    public static class SceneFlowController
    {
        public const string MainMenuScenePath = "Assets/_DreamIsland/Scenes/MainMenu.unity";
        public const string GameScenePath = "Assets/_DreamIsland/Scenes/Game.unity";
        public const string MainMenuSceneName = "MainMenu";
        public const string GameSceneName = "Game";

        public static GameLaunchMode PendingLaunchMode { get; private set; } = GameLaunchMode.NewGame;
        public static string DefaultSavePathOverride { get; set; }

        public static event Action<string> SceneLoadRequested;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            PendingLaunchMode = GameLaunchMode.NewGame;
            DefaultSavePathOverride = null;
            SceneLoadRequested = null;
        }

        public static void SetPendingLaunchMode(GameLaunchMode mode)
        {
            PendingLaunchMode = mode;
        }

        public static GameLaunchMode ConsumeLaunchMode()
        {
            GameLaunchMode mode = PendingLaunchMode;
            PendingLaunchMode = GameLaunchMode.NewGame;
            return mode;
        }

        public static void StartNewGame(
            ISaveRepository saveRepository = null,
            bool clearSaveIfRequested = true,
            Action<string> sceneLoader = null)
        {
            Time.timeScale = 1f;
            if (clearSaveIfRequested && saveRepository != null && saveRepository.Exists())
            {
                saveRepository.TryDelete(out _);
            }

            PendingLaunchMode = GameLaunchMode.NewGame;
            LoadTargetScene(GameSceneName, sceneLoader);
        }

        public static bool TryContinueGame(
            ISaveRepository saveRepository,
            Action<string> sceneLoader = null)
        {
            if (saveRepository == null || !saveRepository.Exists())
            {
                return false;
            }

            Time.timeScale = 1f;
            PendingLaunchMode = GameLaunchMode.Continue;
            LoadTargetScene(GameSceneName, sceneLoader);
            return true;
        }

        public static void LoadMainMenu(Action<string> sceneLoader = null)
        {
            Time.timeScale = 1f;
            PendingLaunchMode = GameLaunchMode.NewGame;
            LoadTargetScene(MainMenuSceneName, sceneLoader);
        }

        public static void QuitGame()
        {
            Time.timeScale = 1f;
            Application.Quit();
        }

        private static void LoadTargetScene(string sceneName, Action<string> sceneLoader)
        {
            SceneLoadRequested?.Invoke(sceneName);
            if (sceneLoader != null)
            {
                sceneLoader(sceneName);
                return;
            }

            SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
        }
    }
}
