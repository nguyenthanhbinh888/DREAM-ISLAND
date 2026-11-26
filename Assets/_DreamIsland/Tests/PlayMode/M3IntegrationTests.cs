using System;
using System.Collections;
using System.IO;
using DreamIsland.Core;
using DreamIsland.Farming;
using DreamIsland.Inventory;
using DreamIsland.Player;
using DreamIsland.Save;
using DreamIsland.UI;
using DreamIsland.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DreamIsland.Tests.PlayMode
{
    public class M3IntegrationTests
    {
        private readonly InputTestFixture _input = new InputTestFixture();
        private Keyboard _keyboard;
        private Mouse _mouse;

        private string _tempSaveDir;
        private GameBootstrapper _bootstrapper;
        private PlayerMotor2D _motor;
        private HudClockView _hudClock;
        private ToastFeedbackUI _toastUi;
        private TileHighlightView _tileHighlight;
        private BedInteractable _bed;

        [UnitySetUp]
        public IEnumerator UnitySetUp()
        {
            _tempSaveDir = Path.Combine(Path.GetTempPath(), "DreamIsland_M3PlayMode_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempSaveDir);

            _input.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();

            AsyncOperation op = SceneManager.LoadSceneAsync("Assets/_DreamIsland/Scenes/Game.unity", LoadSceneMode.Single);
            while (!op.isDone)
            {
                yield return null;
            }

            yield return null;

            _bootstrapper = UnityEngine.Object.FindAnyObjectByType<GameBootstrapper>();
            _bootstrapper.OverrideSaveRepository(new JsonSaveRepository(Path.Combine(_tempSaveDir, "m3_playmode_save.json")));

            _motor = UnityEngine.Object.FindAnyObjectByType<PlayerMotor2D>();
            _hudClock = UnityEngine.Object.FindAnyObjectByType<HudClockView>(FindObjectsInactive.Include);
            _toastUi = UnityEngine.Object.FindAnyObjectByType<ToastFeedbackUI>(FindObjectsInactive.Include);
            _tileHighlight = UnityEngine.Object.FindAnyObjectByType<TileHighlightView>(FindObjectsInactive.Include);
            _bed = UnityEngine.Object.FindAnyObjectByType<BedInteractable>(FindObjectsInactive.Include);
        }

        [UnityTearDown]
        public IEnumerator UnityTearDown()
        {
            Time.timeScale = 1f;
            _input.TearDown();
            if (!string.IsNullOrEmpty(_tempSaveDir) && Directory.Exists(_tempSaveDir))
            {
                Directory.Delete(_tempSaveDir, recursive: true);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator QA030_AC026_HoeOnGrassOutsideFarm_ShowsInvalidTerrainFeedback_AndHighlightsCell()
        {
            // Place player at spawn facing Down toward open dirt path (non-arable)
            yield return PositionPlayer(new Vector2(0f, -1.0f), _keyboard.sKey);

            // Select Slot 3 (Hoe) -> wait through LateUpdate so TileHighlightView updates for equipped Hoe
            _input.PressAndRelease(_keyboard.digit3Key);
            yield return null;
            yield return null;

            Assert.IsTrue(_tileHighlight.IsVisible);

            _input.PressAndRelease(_mouse.leftButton);
            yield return new WaitForSeconds(0.1f);

            Assert.IsTrue(_toastUi.IsVisible);
            Assert.That(_toastUi.CurrentMessage, Does.Contain("không thể trồng trọt"));
        }

        [UnityTest]
        public IEnumerator QA031_to_QA036_AC022_EndToEndFarming_TillPlantWaterSleepHarvest_AndSaveLoad()
        {
            Assert.IsNotNull(_bootstrapper.FarmingService);
            Assert.IsNotNull(_bootstrapper.GameClock);
            Assert.IsNotNull(_bed);
            Assert.That(_hudClock.DisplayedText, Does.Contain("Ngày 1"));

            var targetCell = new Vector2Int(1, 0); // World center (1.5, 0.5)
            InventoryService inv = _bootstrapper.InventoryService;
            FarmingService farming = _bootstrapper.FarmingService;

            // 1. Position at (0.6, 0.5) facing Right toward plot (1, 0)
            yield return PositionPlayer(new Vector2(0.55f, 0.5f), _keyboard.dKey);
            Assert.IsTrue(_tileHighlight.IsVisible);
            Assert.That(_tileHighlight.HighlightedCell, Is.EqualTo(targetCell));

            // 2. Till with Hoe (Hotbar Slot 3)
            _input.PressAndRelease(_keyboard.digit3Key);
            yield return null;
            _input.PressAndRelease(_mouse.leftButton);
            yield return new WaitForSeconds(0.25f);
            Assert.That(farming.GetPlotSnapshot(targetCell).Stage, Is.EqualTo(PlotStage.Tilled));

            // 3. Plant Carrot Seed (Hotbar Slot 5) -> deducts 1 seed (3 -> 2)
            _input.PressAndRelease(_keyboard.digit5Key);
            yield return null;
            _input.PressAndRelease(_mouse.leftButton);
            yield return new WaitForSeconds(0.25f);
            Assert.That(farming.GetPlotSnapshot(targetCell).Stage, Is.EqualTo(PlotStage.Planted));
            Assert.That(inv.GetItemCount("seed_carrot"), Is.EqualTo(2));

            // 4. Water with Watering Can (Hotbar Slot 4)
            _input.PressAndRelease(_keyboard.digit4Key);
            yield return null;
            _input.PressAndRelease(_mouse.leftButton);
            yield return new WaitForSeconds(0.25f);
            Assert.IsTrue(farming.GetPlotSnapshot(targetCell).IsWateredToday);

            // 5. Sleep at Bed (1.55, 3.20) -> Day 2, Crop grows 1/2, water cleared, Auto-Saved
            yield return SleepAtBed();
            Assert.That(_bootstrapper.GameClock.CurrentDay, Is.EqualTo(2));
            Assert.That(_hudClock.DisplayedText, Does.Contain("Ngày 2"));
            Assert.That(farming.GetPlotSnapshot(targetCell).Stage, Is.EqualTo(PlotStage.Growing));
            Assert.IsFalse(farming.GetPlotSnapshot(targetCell).IsWateredToday);
            Assert.IsTrue(File.Exists(_bootstrapper.SaveService.SavePath), "Sleeping must auto-save.");

            // 6. Save/Load crop mid-growth verification (QA-036)
            // Copy Day 2 save snapshot before sleeping to Day 3 (because Sleep auto-saves Day 3 to active slot)
            Assert.IsTrue(_bootstrapper.SaveService.SaveGame(out _));
            string day2BackupPath = Path.Combine(_tempSaveDir, "day2_backup.json");
            File.Copy(_bootstrapper.SaveService.SavePath, day2BackupPath, overwrite: true);
            yield return PositionPlayer(new Vector2(0.55f, 0.5f), _keyboard.dKey);

            // Water day 2 -> advance to Day 3 (Mature!)
            _input.PressAndRelease(_keyboard.digit4Key);
            yield return null;
            _input.PressAndRelease(_mouse.leftButton);
            yield return new WaitForSeconds(0.25f);

            yield return SleepAtBed();
            Assert.That(_bootstrapper.GameClock.CurrentDay, Is.EqualTo(3));
            Assert.That(_hudClock.DisplayedText, Does.Contain("Ngày 3"));
            Assert.That(farming.GetPlotSnapshot(targetCell).Stage, Is.EqualTo(PlotStage.Mature));

            // Restore Day 2 snapshot to active slot and reload -> verifies crop, clock & HUD rewind cleanly to Day 2 Growing
            File.Copy(day2BackupPath, _bootstrapper.SaveService.SavePath, overwrite: true);
            Assert.IsTrue(_bootstrapper.SaveService.LoadGame(out _));
            yield return null;
            Assert.That(_bootstrapper.GameClock.CurrentDay, Is.EqualTo(2));
            Assert.That(_hudClock.DisplayedText, Does.Contain("Ngày 2"));
            Assert.That(farming.GetPlotSnapshot(targetCell).Stage, Is.EqualTo(PlotStage.Growing));

            // Re-water Day 2 -> Sleep to Day 3 Mature -> Harvest strictly once!
            yield return PositionPlayer(new Vector2(0.55f, 0.5f), _keyboard.dKey);
            _input.PressAndRelease(_keyboard.digit4Key);
            yield return null;
            _input.PressAndRelease(_mouse.leftButton);
            yield return new WaitForSeconds(0.25f);

            yield return SleepAtBed();
            Assert.That(farming.GetPlotSnapshot(targetCell).Stage, Is.EqualTo(PlotStage.Mature));

            // Harvest via E key + rapid second click -> strictly +1 Cà rốt
            yield return PositionPlayer(new Vector2(0.55f, 0.5f), _keyboard.dKey);
            _input.PressAndRelease(_keyboard.eKey);
            _input.PressAndRelease(_mouse.leftButton);
            yield return new WaitForSeconds(0.25f);

            Assert.That(inv.GetItemCount("crop_carrot"), Is.EqualTo(1));
            Assert.That(farming.GetPlotSnapshot(targetCell).Stage, Is.EqualTo(PlotStage.Empty));
            Assert.IsTrue(_toastUi.IsVisible);
            Assert.That(_toastUi.CurrentMessage, Does.Contain("Cà rốt"));
        }

        private IEnumerator SleepAtBed()
        {
            Vector2 bedApproach = new Vector2(_bed.transform.position.x, _bed.transform.position.y - 0.75f);
            yield return PositionPlayer(bedApproach, _keyboard.wKey);
            _input.PressAndRelease(_keyboard.eKey);
            yield return null;
        }

        private IEnumerator PositionPlayer(Vector2 worldPos, UnityEngine.InputSystem.Controls.KeyControl tapDirectionKey)
        {
            var rb = _motor.GetComponent<Rigidbody2D>();
            rb.linearVelocity = Vector2.zero;
            rb.position = worldPos;
            _motor.transform.position = new Vector3(worldPos.x, worldPos.y, 0f);
            Physics2D.SyncTransforms();
            yield return new WaitForFixedUpdate();
            yield return null;

            _input.Press(tapDirectionKey);
            yield return new WaitForSeconds(0.04f);
            _input.Release(tapDirectionKey);
            yield return new WaitForFixedUpdate();
            yield return null;
        }
    }
}
