using System;
using System.Collections;
using System.IO;
using DreamIsland.Audio;
using DreamIsland.Core;
using DreamIsland.Player;
using DreamIsland.Save;
using DreamIsland.TimeSystem;
using DreamIsland.UI;
using DreamIsland.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace DreamIsland.Tests.PlayMode
{
    public class M7IntegrationTests
    {
        private readonly InputTestFixture _input = new InputTestFixture();
        private Keyboard _keyboard;
        private string _tempDir;

        [UnitySetUp]
        public IEnumerator UnitySetUp()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "DreamIsland_M7PlayTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
            SceneFlowController.DefaultSavePathOverride = Path.Combine(_tempDir, "playtest_save.json");
            SceneFlowController.ConsumeLaunchMode();

            _input.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator UnityTearDown()
        {
            Time.timeScale = 1f;
            SceneFlowController.DefaultSavePathOverride = null;
            SceneFlowController.ConsumeLaunchMode();
            SettingsService.SetSharedForTests(null);
            _input.TearDown();

            if (!string.IsNullOrEmpty(_tempDir) && Directory.Exists(_tempDir))
            {
                Directory.Delete(_tempDir, recursive: true);
            }

            yield return null;
        }

        private IEnumerator LoadMainMenuScene()
        {
            AsyncOperation op = SceneManager.LoadSceneAsync(SceneFlowController.MainMenuScenePath, LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;
        }

        private IEnumerator LoadGameScene()
        {
            AsyncOperation op = SceneManager.LoadSceneAsync(SceneFlowController.GameScenePath, LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator MainMenu_ContinueDisabledWithoutSave_AndConfirmNewGameClearsOldSave()
        {
            var settingsService = new SettingsService(new JsonSettingsRepository(Path.Combine(_tempDir, "settings.json")), false);
            SettingsService.SetSharedForTests(settingsService);

            yield return LoadMainMenuScene();

            var menuUi = UnityEngine.Object.FindAnyObjectByType<MainMenuUI>();
            Assert.IsNotNull(menuUi);

            var saveRepo = new JsonSaveRepository(SceneFlowController.DefaultSavePathOverride);
            menuUi.OverrideSaveRepository(saveRepo);

            string requestedScene = null;
            menuUi.OverrideSceneLoader(s => requestedScene = s);
            yield return null;

            Assert.IsFalse(menuUi.IsContinueInteractable);

            Assert.IsTrue(saveRepo.TrySave(new GameSaveData { currentDay = 3, gold = 199, hasGold = true }, out _));
            menuUi.RefreshContinueButton();
            yield return null;

            Assert.IsTrue(menuUi.IsContinueInteractable);

            Button newGameBtn = GameObject.Find("NewGameButton").GetComponent<Button>();
            newGameBtn.onClick.Invoke();
            yield return null;

            Assert.IsTrue(menuUi.IsConfirmPanelOpen);
            Assert.IsNull(requestedScene);

            Button yesBtn = GameObject.Find("ConfirmYesButton").GetComponent<Button>();
            yesBtn.onClick.Invoke();
            yield return null;

            Assert.IsFalse(saveRepo.Exists());
            Assert.AreEqual(SceneFlowController.GameSceneName, requestedScene);
            Assert.AreEqual(GameLaunchMode.NewGame, SceneFlowController.ConsumeLaunchMode());
        }

        [UnityTest]
        public IEnumerator MainMenu_SettingsAndCredits_UpdateAudioVolumesAndPersist()
        {
            string settingsPath = Path.Combine(_tempDir, "settings_persist.json");
            var settingsService = new SettingsService(new JsonSettingsRepository(settingsPath), false);
            SettingsService.SetSharedForTests(settingsService);

            yield return LoadMainMenuScene();

            var menuUi = UnityEngine.Object.FindAnyObjectByType<MainMenuUI>();
            var audioService = UnityEngine.Object.FindAnyObjectByType<AudioService>();
            var settingsPanel = UnityEngine.Object.FindAnyObjectByType<SettingsPanelUI>(FindObjectsInactive.Include);
            var creditsPanel = UnityEngine.Object.FindAnyObjectByType<CreditsPanelUI>(FindObjectsInactive.Include);
            Assert.IsNotNull(menuUi);
            Assert.IsNotNull(audioService);
            Assert.IsNotNull(settingsPanel);
            Assert.IsNotNull(creditsPanel);

            menuUi.OverrideSceneLoader(_ => { });

            GameObject.Find("CreditsButton").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.IsTrue(creditsPanel.IsOpen);

            _input.Press(_keyboard.escapeKey);
            yield return null;
            _input.Release(_keyboard.escapeKey);
            yield return null;
            Assert.IsFalse(creditsPanel.IsOpen);

            GameObject.Find("SettingsButton").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.IsTrue(settingsPanel.IsOpen);

            Transform settingsWin = settingsPanel.transform.Find("OverlayRoot/SettingsWindow");
            Slider master = settingsWin.Find("MasterRow/Slider").GetComponent<Slider>();
            Slider music = settingsWin.Find("MusicRow/Slider").GetComponent<Slider>();
            Slider sfx = settingsWin.Find("SfxRow/Slider").GetComponent<Slider>();

            master.value = 0.5f;
            music.value = 0.4f;
            sfx.value = 0.6f;
            yield return null;

            Assert.That(audioService.CurrentMusicVolume, Is.EqualTo(0.20f).Within(0.01f));
            Assert.That(audioService.CurrentSfxVolume, Is.EqualTo(0.30f).Within(0.01f));

            settingsWin.Find("SaveButton").GetComponent<Button>().onClick.Invoke();
            yield return null;

            var verifyReload = new SettingsService(new JsonSettingsRepository(settingsPath), false);
            Assert.That(verifyReload.Current.masterVolume, Is.EqualTo(0.5f).Within(0.01f));
            Assert.That(verifyReload.Current.musicVolume, Is.EqualTo(0.4f).Within(0.01f));
            Assert.That(verifyReload.Current.sfxVolume, Is.EqualTo(0.6f).Within(0.01f));
        }

        [UnityTest]
        public IEnumerator MainMenu_Continue_LoadsGameAndRestoresSavedProgress()
        {
            var settingsService = new SettingsService(new JsonSettingsRepository(Path.Combine(_tempDir, "settings.json")), false);
            SettingsService.SetSharedForTests(settingsService);

            var saveRepo = new JsonSaveRepository(SceneFlowController.DefaultSavePathOverride);
            Assert.IsTrue(saveRepo.TrySave(new GameSaveData
            {
                currentDay = 5,
                currentHour = 14f,
                gold = 275,
                hasGold = true,
                playerPosX = 3.25f,
                playerPosY = 1.5f,
                tutorialDismissed = true
            }, out _));

            yield return LoadMainMenuScene();

            var menuUi = UnityEngine.Object.FindAnyObjectByType<MainMenuUI>();
            menuUi.OverrideSaveRepository(saveRepo);
            menuUi.RefreshContinueButton();
            yield return null;

            Assert.IsTrue(menuUi.IsContinueInteractable);
            GameObject.Find("ContinueButton").GetComponent<Button>().onClick.Invoke();

            // Wait for Game scene async transition
            float waitTime = 0f;
            while (SceneManager.GetActiveScene().name != SceneFlowController.GameSceneName && waitTime < 5f)
            {
                waitTime += Time.unscaledDeltaTime;
                yield return null;
            }
            yield return null;
            yield return null;

            Assert.AreEqual(SceneFlowController.GameSceneName, SceneManager.GetActiveScene().name);
            var bootstrapper = UnityEngine.Object.FindAnyObjectByType<GameBootstrapper>();
            Assert.IsNotNull(bootstrapper);
            Assert.AreEqual(5, bootstrapper.GameClock.CurrentDay);
            Assert.AreEqual(275, bootstrapper.EconomyService.Gold);
            Assert.That(bootstrapper.DayNightLighting.CurrentIntensity, Is.GreaterThan(0.95f));
            Assert.IsTrue(bootstrapper.TutorialController.IsDismissed);
            Assert.IsFalse(bootstrapper.TutorialController.IsCardVisible);
        }

        [UnityTest]
        public IEnumerator GameScene_MapToggle_And_PauseSettingsEscapeStack_WorkCleanly()
        {
            yield return LoadGameScene();

            var bootstrapper = UnityEngine.Object.FindAnyObjectByType<GameBootstrapper>();
            var motor = UnityEngine.Object.FindAnyObjectByType<PlayerMotor2D>();
            Assert.IsNotNull(bootstrapper);
            Assert.IsNotNull(bootstrapper.MapPanelUI);
            Assert.IsNotNull(bootstrapper.SettingsPanelUI);

            // Toggle Map via M key
            _input.Press(_keyboard.mKey);
            yield return null;
            _input.Release(_keyboard.mKey);
            yield return null;

            Assert.IsTrue(bootstrapper.MapPanelUI.IsOpen);
            Assert.AreEqual(GameState.PanelOpen, bootstrapper.GameStateService.CurrentState);

            Vector3 startPos = motor.transform.position;
            _input.Press(_keyboard.dKey);
            yield return new WaitForSeconds(0.10f);
            _input.Release(_keyboard.dKey);
            yield return null;
            Assert.That((motor.transform.position - startPos).magnitude, Is.LessThan(0.05f));

            _input.Press(_keyboard.mKey);
            yield return null;
            _input.Release(_keyboard.mKey);
            yield return null;

            Assert.IsFalse(bootstrapper.MapPanelUI.IsOpen);
            Assert.AreEqual(GameState.Playing, bootstrapper.GameStateService.CurrentState);

            // Pause -> Settings -> Esc pops Settings back to Pause -> Esc resumes Playing
            _input.Press(_keyboard.escapeKey);
            yield return null;
            _input.Release(_keyboard.escapeKey);
            yield return null;

            Assert.AreEqual(GameState.Paused, bootstrapper.GameStateService.CurrentState);
            var pausePanel = UnityEngine.Object.FindAnyObjectByType<PausePanelUI>(FindObjectsInactive.Include);
            Assert.IsTrue(pausePanel.IsOpen);

            pausePanel.transform.Find("Overlay/PauseBox/SettingsButton").GetComponent<Button>().onClick.Invoke();
            yield return null;

            Assert.IsTrue(bootstrapper.SettingsPanelUI.IsOpen);
            Assert.AreEqual(GameState.Paused, bootstrapper.GameStateService.CurrentState);

            _input.Press(_keyboard.escapeKey);
            yield return null;
            _input.Release(_keyboard.escapeKey);
            yield return null;

            Assert.IsFalse(bootstrapper.SettingsPanelUI.IsOpen);
            Assert.IsTrue(pausePanel.IsOpen);
            Assert.AreEqual(GameState.Paused, bootstrapper.GameStateService.CurrentState);

            _input.Press(_keyboard.escapeKey);
            yield return null;
            _input.Release(_keyboard.escapeKey);
            yield return null;

            Assert.IsFalse(pausePanel.IsOpen);
            Assert.AreEqual(GameState.Playing, bootstrapper.GameStateService.CurrentState);
        }

        [UnityTest]
        public IEnumerator GameScene_LightingVfx_And_TutorialNonBlockingSkipReplayWork()
        {
            yield return LoadGameScene();

            var bootstrapper = UnityEngine.Object.FindAnyObjectByType<GameBootstrapper>();
            var motor = UnityEngine.Object.FindAnyObjectByType<PlayerMotor2D>();
            Assert.IsNotNull(bootstrapper.DayNightLighting);
            Assert.IsNotNull(bootstrapper.WorldVfxController);
            Assert.IsNotNull(bootstrapper.TutorialController);

            // Tutorial starts visible & non-blocking
            Assert.IsTrue(bootstrapper.TutorialController.IsCardVisible);
            Assert.AreEqual(0, bootstrapper.TutorialController.CurrentStepIndex);

            Vector3 beforeMove = motor.transform.position;
            _input.Press(_keyboard.wKey);
            yield return new WaitForSeconds(0.25f);
            _input.Release(_keyboard.wKey);
            yield return null;

            Assert.That((motor.transform.position - beforeMove).magnitude, Is.GreaterThan(0.6f));
            Assert.AreEqual(1, bootstrapper.TutorialController.CurrentStepIndex);

            bootstrapper.TutorialController.AdvanceStep();
            Assert.AreEqual(2, bootstrapper.TutorialController.CurrentStepIndex);

            bootstrapper.TutorialController.transform.Find("CardBox/SkipButton").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.IsTrue(bootstrapper.TutorialController.IsDismissed);
            Assert.IsFalse(bootstrapper.TutorialController.IsCardVisible);

            // DayNight lighting reacts to dusk/night hour
            float noonIntensity = bootstrapper.DayNightLighting.CurrentIntensity;
            bootstrapper.GameClock.LoadState(1, 21f);
            yield return null;
            Assert.Less(bootstrapper.DayNightLighting.CurrentIntensity, noonIntensity);

            // WorldVfx emits burst on plot till
            int beforeVfx = bootstrapper.WorldVfxController.EmittedBurstCount;
            var allPlots = bootstrapper.FarmingService.GetAllPlotSnapshots();
            Assert.IsNotEmpty(allPlots);
            Assert.IsTrue(bootstrapper.FarmingService.TryTill(allPlots[0].Cell).Succeeded);
            Assert.Greater(bootstrapper.WorldVfxController.EmittedBurstCount, beforeVfx);

            // Replay Tutorial from Pause
            _input.Press(_keyboard.escapeKey);
            yield return null;
            _input.Release(_keyboard.escapeKey);
            yield return null;

            var pausePanel = UnityEngine.Object.FindAnyObjectByType<PausePanelUI>(FindObjectsInactive.Include);
            pausePanel.transform.Find("Overlay/PauseBox/TutorialButton").GetComponent<Button>().onClick.Invoke();
            yield return null;

            Assert.AreEqual(GameState.Playing, bootstrapper.GameStateService.CurrentState);
            Assert.IsFalse(bootstrapper.TutorialController.IsDismissed);
            Assert.IsTrue(bootstrapper.TutorialController.IsCardVisible);
            Assert.AreEqual(0, bootstrapper.TutorialController.CurrentStepIndex);
        }
    }
}
