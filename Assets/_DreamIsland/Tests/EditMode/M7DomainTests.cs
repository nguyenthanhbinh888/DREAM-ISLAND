using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DreamIsland.Audio;
using DreamIsland.Core;
using DreamIsland.Editor;
using DreamIsland.Save;
using DreamIsland.TimeSystem;
using DreamIsland.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace DreamIsland.Tests.EditMode
{
    public class M7DomainTests
    {
        private string _tempDir;

        [SetUp]
        public void SetUp()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "DreamIsland_M7EditTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
            SceneFlowController.DefaultSavePathOverride = null;
            SceneFlowController.ConsumeLaunchMode();
        }

        [TearDown]
        public void TearDown()
        {
            SceneFlowController.DefaultSavePathOverride = null;
            SceneFlowController.ConsumeLaunchMode();
            if (!string.IsNullOrEmpty(_tempDir) && Directory.Exists(_tempDir))
            {
                Directory.Delete(_tempDir, recursive: true);
            }
        }

        [Test]
        public void SettingsService_SavesLoadsAndResetsCleanly()
        {
            string path = Path.Combine(_tempDir, "settings.json");
            var repo = new JsonSettingsRepository(path);
            var service = new DreamIsland.Core.SettingsService(repo, applyUnitySystemCalls: false);

            service.ApplyAudio(0.6f, 0.5f, 0.4f, persist: true);
            service.ApplyDisplay(2, true, persist: true);

            Assert.That(service.EffectiveMusicVolume, Is.EqualTo(0.30f).Within(0.001f));
            Assert.That(service.EffectiveSfxVolume, Is.EqualTo(0.24f).Within(0.001f));

            var reloaded = new DreamIsland.Core.SettingsService(new JsonSettingsRepository(path), applyUnitySystemCalls: false);
            Assert.That(reloaded.Current.masterVolume, Is.EqualTo(0.6f).Within(0.001f));
            Assert.That(reloaded.Current.musicVolume, Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(reloaded.Current.sfxVolume, Is.EqualTo(0.4f).Within(0.001f));
            Assert.That(reloaded.Current.resolutionIndex, Is.EqualTo(2));
            Assert.IsTrue(reloaded.Current.fullscreen);

            reloaded.ResetToDefaults(persist: true);
            var afterReset = new DreamIsland.Core.SettingsService(new JsonSettingsRepository(path), applyUnitySystemCalls: false);
            Assert.That(afterReset.Current.masterVolume, Is.EqualTo(0.85f).Within(0.001f));
            Assert.That(afterReset.Current.resolutionIndex, Is.EqualTo(1));
            Assert.IsFalse(afterReset.Current.fullscreen);
        }

        [Test]
        public void SceneFlowController_StartNewGameAndContinueFlowAreDeterministic()
        {
            string savePath = Path.Combine(_tempDir, "save.json");
            var repo = new JsonSaveRepository(savePath);
            string loadedScene = null;

            Assert.IsFalse(SceneFlowController.TryContinueGame(repo, s => loadedScene = s));
            Assert.IsNull(loadedScene);

            Assert.IsTrue(repo.TrySave(new GameSaveData { currentDay = 3, gold = 140 }, out _));
            Assert.IsTrue(SceneFlowController.TryContinueGame(repo, s => loadedScene = s));
            Assert.AreEqual(SceneFlowController.GameSceneName, loadedScene);
            Assert.AreEqual(GameLaunchMode.Continue, SceneFlowController.ConsumeLaunchMode());
            Assert.AreEqual(GameLaunchMode.NewGame, SceneFlowController.ConsumeLaunchMode());

            loadedScene = null;
            SceneFlowController.StartNewGame(repo, clearSaveIfRequested: true, s => loadedScene = s);
            Assert.AreEqual(SceneFlowController.GameSceneName, loadedScene);
            Assert.IsFalse(repo.Exists());
            Assert.AreEqual(GameLaunchMode.NewGame, SceneFlowController.ConsumeLaunchMode());
        }

        [Test]
        public void UIPanelManager_ClosesTopOverlayFirst_AndPreventsModalOverlap()
        {
            var gameState = new GameStateService(GameState.Playing, controlTimeScale: false);
            var manager = new UIPanelManager(gameState);

            var inv = new FakePanel("inventory");
            var map = new FakePanel("map");
            var pause = new FakePanel("pause");
            var settings = new FakePanel("settings");

            manager.OpenExclusiveModal(inv);
            Assert.IsTrue(inv.IsOpen);
            Assert.AreEqual(GameState.PanelOpen, gameState.CurrentState);

            manager.OpenExclusiveModal(map);
            Assert.IsFalse(inv.IsOpen);
            Assert.IsTrue(map.IsOpen);
            Assert.AreEqual(1, manager.OpenCount);

            Assert.IsTrue(manager.CloseTopPanel());
            Assert.IsFalse(map.IsOpen);
            Assert.AreEqual(GameState.Playing, gameState.CurrentState);

            gameState.SetState(GameState.Paused);
            manager.PushOverlay(pause);
            manager.PushOverlay(settings);
            Assert.AreEqual(2, manager.OpenCount);

            Assert.IsTrue(manager.CloseTopPanel());
            Assert.IsFalse(settings.IsOpen);
            Assert.IsTrue(pause.IsOpen);
            Assert.AreEqual(GameState.Paused, gameState.CurrentState);
        }

        [Test]
        public void AudioCatalog_ContainsAllRequiredM7AudioClips()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<AudioCatalogDefinition>(M7SceneAndAssetBuilder.AudioCatalogPath);
            Assert.IsNotNull(catalog);
            Assert.IsNotNull(catalog.BgmMorning);
            Assert.IsNotNull(catalog.AmbienceShore);

            foreach (SoundCueId cue in Enum.GetValues(typeof(SoundCueId)))
            {
                Assert.IsNotNull(catalog.ResolveCue(cue), $"Missing AudioClip for {cue}");
            }
        }

        [Test]
        public void DayNightLighting2D_EvaluatesWarmDuskAndReadableNight()
        {
            DayNightLighting2D.EvaluateLighting(6f, out Color morningColor, out float morningInt);
            DayNightLighting2D.EvaluateLighting(12f, out _, out float noonInt);
            DayNightLighting2D.EvaluateLighting(18f, out Color duskColor, out float duskInt);
            DayNightLighting2D.EvaluateLighting(24f, out Color nightColor, out float nightInt);

            Assert.Greater(noonInt, morningInt);
            Assert.Less(duskInt, noonInt);
            Assert.Less(nightInt, duskInt);
            Assert.GreaterOrEqual(nightInt, 0.50f);
            Assert.Greater(duskColor.r, duskColor.b);
            Assert.Greater(nightColor.b, nightColor.r);
            Assert.Greater(morningColor.r, 0.9f);
        }

        [Test]
        public void PrimarySpritesAndAssetCredits_ReflectM7FinalArtStatus()
        {
            string[] upgradedSprites =
            {
                "Assets/_DreamIsland/Art/Characters/spr_char_player_prototype.png",
                "Assets/_DreamIsland/Art/Environment/spr_tile_island_prototype.png",
                "Assets/_DreamIsland/Art/Environment/spr_world_cottage_prototype.png",
                "Assets/_DreamIsland/Art/Environment/spr_world_tree_prototype.png",
                "Assets/_DreamIsland/Art/Environment/spr_world_signpost_prototype.png"
            };

            foreach (string path in upgradedSprites)
            {
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                Assert.IsNotNull(importer, $"Missing importer at {path}");
                Assert.AreEqual(DreamIslandProjectSetup.PixelsPerUnit, importer.spritePixelsPerUnit, $"Bad PPU on {path}");
                Assert.AreEqual(FilterMode.Point, importer.filterMode, $"Bad FilterMode on {path}");
                Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression, $"Bad Compression on {path}");

                Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
                Assert.IsNotEmpty(sprites, $"No Sprite sub-assets generated for {path}");
            }

            string creditsPath = Path.Combine(Application.dataPath, "..", "Documentation", "ASSET_CREDITS.md");
            string creditsText = File.ReadAllText(creditsPath);
            Assert.IsFalse(creditsText.Contains("[PROTOTYPE]"), "ASSET_CREDITS.md still contains [PROTOTYPE] marker.");
            Assert.IsFalse(creditsText.Contains("| `PENDING` |"), "ASSET_CREDITS.md still contains PENDING entries.");
        }

        private sealed class FakePanel : IManagedPanel
        {
            public string PanelId { get; }
            public bool IsOpen { get; private set; }

            public FakePanel(string panelId)
            {
                PanelId = panelId;
            }

            public void Open() => IsOpen = true;
            public void Close() => IsOpen = false;
        }
    }
}
