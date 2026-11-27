using System;
using System.Collections;
using System.IO;
using DreamIsland.Animals;
using DreamIsland.Core;
using DreamIsland.Crafting;
using DreamIsland.Farming;
using DreamIsland.Fishing;
using DreamIsland.Inventory;
using DreamIsland.Player;
using DreamIsland.Quest;
using DreamIsland.Save;
using DreamIsland.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DreamIsland.Tests.PlayMode
{
    public class M6IntegrationTests
    {
        private readonly InputTestFixture _input = new InputTestFixture();
        private Keyboard _keyboard;
        private string _tempDir;
        private GameBootstrapper _bootstrapper;
        private PlayerMotor2D _motor;

        [UnitySetUp]
        public IEnumerator UnitySetUp()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "DreamIsland_M6PlayTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
            SceneFlowController.DefaultSavePathOverride = Path.Combine(_tempDir, "m6_save.json");
            SceneFlowController.ConsumeLaunchMode();

            _input.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();

            AsyncOperation op = SceneManager.LoadSceneAsync(SceneFlowController.GameScenePath, LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;

            _bootstrapper = UnityEngine.Object.FindAnyObjectByType<GameBootstrapper>();
            _motor = UnityEngine.Object.FindAnyObjectByType<PlayerMotor2D>();
            Assert.IsNotNull(_bootstrapper);
            Assert.IsNotNull(_motor);
        }

        [UnityTearDown]
        public IEnumerator UnityTearDown()
        {
            Time.timeScale = 1f;
            SceneFlowController.DefaultSavePathOverride = null;
            SceneFlowController.ConsumeLaunchMode();
            _input.TearDown();

            if (!string.IsNullOrEmpty(_tempDir) && Directory.Exists(_tempDir))
            {
                Directory.Delete(_tempDir, recursive: true);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator FishingSpot_OpensMiniGame_CatchesFishIntoInventory_AndEmitsVfx()
        {
            FishingSpot dockSpot = GameObject.Find("FishingSpot_HomeDock")?.GetComponent<FishingSpot>();
            Assert.IsNotNull(dockSpot);
            Assert.IsNotNull(_bootstrapper.FishingMiniGameUI);
            Assert.IsNotNull(_bootstrapper.FishingService);

            yield return MovePlayerNear(new Vector2(0.5f, -6.3f), _keyboard.sKey);

            // Cannot open without rod yet
            _input.PressAndRelease(_keyboard.eKey);
            yield return new WaitForSeconds(0.22f);
            Assert.IsFalse(_bootstrapper.FishingMiniGameUI.IsOpen);

            // Grant Fishing Rod and interact
            Assert.IsTrue(_bootstrapper.InventoryService.TryAddExact("tool_fishing_rod", 1).Succeeded);
            _input.PressAndRelease(_keyboard.eKey);
            yield return null;

            Assert.IsTrue(_bootstrapper.FishingMiniGameUI.IsOpen);
            Assert.AreEqual(GameState.PanelOpen, _bootstrapper.GameStateService.CurrentState);

            int beforeVfx = _bootstrapper.WorldVfxController.EmittedBurstCount;
            FishingCatchResult catchRes = _bootstrapper.FishingMiniGameUI.AttemptCatch(0.50f);
            yield return null;

            Assert.IsTrue(catchRes.Succeeded, catchRes.Message);
            Assert.IsFalse(_bootstrapper.FishingMiniGameUI.IsOpen);
            Assert.AreEqual(GameState.Playing, _bootstrapper.GameStateService.CurrentState);
            Assert.AreEqual(1, _bootstrapper.InventoryService.GetItemCount(catchRes.CaughtFish.ItemId));
            Assert.Greater(_bootstrapper.WorldVfxController.EmittedBurstCount, beforeVfx);
        }

        [UnityTest]
        public IEnumerator CraftingStation_OpensPanel_CraftsFishingRodAtomically_AndEscCloses()
        {
            CraftingStation station = UnityEngine.Object.FindAnyObjectByType<CraftingStation>();
            Assert.IsNotNull(station);
            Assert.IsNotNull(_bootstrapper.CraftingPanelUI);

            yield return MovePlayerNear(new Vector2(station.transform.position.x, station.transform.position.y - 0.85f), _keyboard.wKey);

            _input.PressAndRelease(_keyboard.eKey);
            yield return null;

            Assert.IsTrue(_bootstrapper.CraftingPanelUI.IsOpen);
            Assert.AreEqual(GameState.PanelOpen, _bootstrapper.GameStateService.CurrentState);

            // Without materials -> fails cleanly
            CraftResult fail = _bootstrapper.CraftingPanelUI.CraftRecipe("recipe_fishing_rod");
            Assert.IsFalse(fail.Succeeded);

            // With 2 wood + 1 stone -> crafts cleanly
            _bootstrapper.InventoryService.TryAddExact("res_wood", 2);
            _bootstrapper.InventoryService.TryAddExact("res_stone", 1);
            CraftResult ok = _bootstrapper.CraftingPanelUI.CraftRecipe("recipe_fishing_rod");
            Assert.IsTrue(ok.Succeeded, ok.Message);
            Assert.AreEqual(1, _bootstrapper.InventoryService.GetItemCount("tool_fishing_rod"));
            Assert.AreEqual(0, _bootstrapper.InventoryService.GetItemCount("res_wood"));
            Assert.AreEqual(0, _bootstrapper.InventoryService.GetItemCount("res_stone"));

            _input.PressAndRelease(_keyboard.escapeKey);
            yield return null;
            Assert.IsFalse(_bootstrapper.CraftingPanelUI.IsOpen);
            Assert.AreEqual(GameState.Playing, _bootstrapper.GameStateService.CurrentState);
        }

        [UnityTest]
        public IEnumerator Animals_FeedCollect_PersistAcrossSaveLoad_AndResetOnSleep()
        {
            AnimalController chicken = GameObject.Find("chicken_home_1")?.GetComponent<AnimalController>();
            Assert.IsNotNull(chicken);

            Assert.IsTrue(_bootstrapper.InventoryService.TryAddExact("res_animal_feed", 2).Succeeded);
            yield return MovePlayerNear(new Vector2(chicken.transform.position.x, chicken.transform.position.y - 0.4f), _keyboard.wKey);

            _input.PressAndRelease(_keyboard.eKey);
            yield return new WaitForSeconds(0.22f);
            Assert.IsTrue(_bootstrapper.AnimalService.GetSnapshot("chicken_home_1").HasReadyProduct);

            _input.PressAndRelease(_keyboard.eKey);
            yield return new WaitForSeconds(0.10f);
            Assert.AreEqual(1, _bootstrapper.InventoryService.GetItemCount("prod_egg"));
            Assert.IsTrue(_bootstrapper.AnimalService.GetSnapshot("chicken_home_1").ProducedToday);

            // Save & verify persists
            Assert.IsTrue(_bootstrapper.SaveService.SaveGame(out _));
            _bootstrapper.AnimalService.AdvanceDay();
            Assert.IsFalse(_bootstrapper.AnimalService.GetSnapshot("chicken_home_1").ProducedToday);

            Assert.IsTrue(_bootstrapper.SaveService.LoadGame(out _));
            yield return null;
            Assert.IsTrue(_bootstrapper.AnimalService.GetSnapshot("chicken_home_1").ProducedToday);

            // Sleep resets animal daily cycle
            _bootstrapper.PerformSleepAndAutoSave();
            Assert.IsFalse(_bootstrapper.AnimalService.GetSnapshot("chicken_home_1").ProducedToday);
        }

        [UnityTest]
        public IEnumerator ExpandedCropsFurnitureAndShopUI_WorkTogetherCleanly()
        {
            InventoryService inv = _bootstrapper.InventoryService;
            FarmingService farming = _bootstrapper.FarmingService;
            ShopPanelUI shop = UnityEngine.Object.FindAnyObjectByType<ShopPanelUI>(FindObjectsInactive.Include);
            Assert.IsNotNull(shop);

            _bootstrapper.EconomyService.TryAddGold(300);
            shop.Open();
            yield return null;

            Assert.IsNotNull(shop.FindBuyRow("seed_sunflower"), "ShopPanel must list Sunflower seeds.");
            Assert.IsNotNull(shop.FindBuyRow("seed_pumpkin"), "ShopPanel must list Pumpkin seeds.");
            Assert.IsNotNull(shop.FindBuyRow("furn_mailbox"), "ShopPanel must list M6 furniture Mailbox.");
            Assert.IsNotNull(shop.FindBuyRow("furn_scarecrow"), "ShopPanel must list M6 furniture Scarecrow.");

            Assert.IsTrue(shop.BuyOne("seed_sunflower").Succeeded);
            Assert.IsTrue(shop.BuyOne("furn_mailbox").Succeeded);
            shop.Close();
            yield return null;

            // Sunflower grows in 4 watered days -> harvestable
            Vector2Int cell = new Vector2Int(1, 1);
            Assert.IsTrue(farming.TryTill(cell).Succeeded);
            Assert.IsTrue(farming.TryPlant(cell, "seed_sunflower").Succeeded);
            for (int day = 0; day < 4; day++)
            {
                Assert.IsTrue(farming.TryWater(cell).Succeeded);
                farming.AdvanceDay();
            }
            Assert.AreEqual(PlotStage.Mature, farming.GetPlotSnapshot(cell).Stage);
            Assert.IsTrue(farming.TryHarvest(cell).Succeeded);
            Assert.AreEqual(1, inv.GetItemCount("crop_sunflower"));

            // Place M6 Furniture Mailbox
            int mailboxSlot = -1;
            for (int i = 0; i < inv.SlotCount; i++)
            {
                if (!inv.GetSlot(i).IsEmpty && inv.GetSlot(i).ItemId == "furn_mailbox")
                {
                    mailboxSlot = i;
                    break;
                }
            }
            Assert.GreaterOrEqual(mailboxSlot, 0);
            Assert.IsTrue(_bootstrapper.PlacementService.TryPlaceFromSlot(mailboxSlot, new Vector2Int(-3, -2), 0).Succeeded);
        }

        private IEnumerator MovePlayerNear(Vector2 pos, UnityEngine.InputSystem.Controls.KeyControl tapKey)
        {
            var rb = _motor.GetComponent<Rigidbody2D>();
            rb.linearVelocity = Vector2.zero;
            rb.position = pos;
            _motor.transform.position = new Vector3(pos.x, pos.y, 0f);
            Physics2D.SyncTransforms();
            yield return null;

            _input.Press(tapKey);
            yield return new WaitForSeconds(0.04f);
            _input.Release(tapKey);
            yield return null;
        }
    }
}
