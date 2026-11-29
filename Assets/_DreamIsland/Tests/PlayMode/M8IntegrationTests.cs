using System;
using System.Collections;
using System.IO;
using DreamIsland.Core;
using DreamIsland.Farming;
using DreamIsland.Save;
using DreamIsland.TimeSystem;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using NUnit.Framework;

namespace DreamIsland.Tests.PlayMode
{
    public class M8IntegrationTests
    {
        private string _tempDir;

        [UnitySetUp]
        public IEnumerator UnitySetUp()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "DreamIsland_M8PlayTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
            SceneFlowController.DefaultSavePathOverride = Path.Combine(_tempDir, "m8_cross_session.json");
            SceneFlowController.ConsumeLaunchMode();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator UnityTearDown()
        {
            Time.timeScale = 1f;
            SceneFlowController.DefaultSavePathOverride = null;
            SceneFlowController.ConsumeLaunchMode();
            if (!string.IsNullOrEmpty(_tempDir) && Directory.Exists(_tempDir))
            {
                Directory.Delete(_tempDir, recursive: true);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator QA082_QA084_CrossSessionContinue_AndBackupRecovery_PreserveFullProgression()
        {
            // Session 1: Load clean Game.unity, farm/earn gold/unlock weather, save twice so .bak exists
            SceneFlowController.SetPendingLaunchMode(GameLaunchMode.NewGame);
            AsyncOperation op1 = SceneManager.LoadSceneAsync(SceneFlowController.GameScenePath, LoadSceneMode.Single);
            while (!op1.isDone) yield return null;
            yield return null;

            var boot1 = UnityEngine.Object.FindAnyObjectByType<GameBootstrapper>();
            Assert.IsNotNull(boot1);

            boot1.EconomyService.TryAddGold(85); // 135 G
            boot1.FarmingService.TryTill(new Vector2Int(1, 1));
            boot1.FarmingService.TryPlant(new Vector2Int(1, 1), "seed_carrot");
            Assert.IsTrue(boot1.SaveService.SaveGame(out _)); // Save #1 (no .bak yet)

            // 2nd save rotates Save #1 into .bak
            boot1.EconomyService.TryAddGold(20); // 155 G
            Assert.IsTrue(boot1.SaveService.SaveGame(out _));

            // Simulate primary save corruption before Session 2 Continue
            File.WriteAllText(SceneFlowController.DefaultSavePathOverride, "{CORRUPTED_PRIMARY_FILE");

            // Session 2: Reload Game.unity fresh in Continue mode (recovers .bak automatically)
            SceneFlowController.SetPendingLaunchMode(GameLaunchMode.Continue);
            AsyncOperation op2 = SceneManager.LoadSceneAsync(SceneFlowController.GameScenePath, LoadSceneMode.Single);
            while (!op2.isDone) yield return null;
            yield return null;

            var boot2 = UnityEngine.Object.FindAnyObjectByType<GameBootstrapper>();
            Assert.IsNotNull(boot2);
            Assert.AreEqual(135, boot2.EconomyService.Gold, "Cross-session Continue should restore valid .bak gold (135 G).");
            Assert.AreEqual(PlotStage.Planted, boot2.FarmingService.GetPlotSnapshot(new Vector2Int(1, 1)).Stage);
        }
    }
}
