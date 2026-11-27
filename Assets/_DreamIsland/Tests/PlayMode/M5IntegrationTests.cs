using System;
using System.Collections;
using System.IO;
using DreamIsland.Building;
using DreamIsland.Core;
using DreamIsland.Economy;
using DreamIsland.Inventory;
using DreamIsland.Player;
using DreamIsland.Quest;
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
    public class M5IntegrationTests
    {
        private readonly InputTestFixture _input = new InputTestFixture();
        private Keyboard _keyboard;
        private Mouse _mouse;

        private string _tempSaveDir;
        private GameBootstrapper _bootstrapper;
        private PlayerMotor2D _motor;
        private PlacementController _placementCtrl;
        private PlacementGhostView _ghostView;
        private AreaGate _meadowGate;
        private ShopStand _shopStand;
        private ShopPanelUI _shopPanel;
        private ToastFeedbackUI _toastUi;
        private InteractionPromptUI _promptUi;

        [UnitySetUp]
        public IEnumerator UnitySetUp()
        {
            _tempSaveDir = Path.Combine(Path.GetTempPath(), "DreamIsland_M5PlayMode_" + Guid.NewGuid().ToString("N"));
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
            _bootstrapper.OverrideSaveRepository(new JsonSaveRepository(Path.Combine(_tempSaveDir, "m5_playmode_save.json")));

            _motor = UnityEngine.Object.FindAnyObjectByType<PlayerMotor2D>();
            _placementCtrl = UnityEngine.Object.FindAnyObjectByType<PlacementController>(FindObjectsInactive.Include);
            _ghostView = UnityEngine.Object.FindAnyObjectByType<PlacementGhostView>(FindObjectsInactive.Include);
            _meadowGate = UnityEngine.Object.FindAnyObjectByType<AreaGate>(FindObjectsInactive.Include);
            _shopStand = UnityEngine.Object.FindAnyObjectByType<ShopStand>(FindObjectsInactive.Include);
            _shopPanel = UnityEngine.Object.FindAnyObjectByType<ShopPanelUI>(FindObjectsInactive.Include);
            _toastUi = UnityEngine.Object.FindAnyObjectByType<ToastFeedbackUI>(FindObjectsInactive.Include);
            _promptUi = UnityEngine.Object.FindAnyObjectByType<InteractionPromptUI>(FindObjectsInactive.Include);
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
        public IEnumerator QA050_to_QA055_AC024_ShopBuyFiveFurniture_GhostPreview_Rotate_Cancel_Place_AndRemoveRefund()
        {
            Assert.IsNotNull(_placementCtrl);
            Assert.IsNotNull(_ghostView);
            Assert.IsNotNull(_shopStand);

            EconomyService economy = _bootstrapper.EconomyService;
            InventoryService inv = _bootstrapper.InventoryService;

            // Provide enough Gold via EconomyService and open ShopStand to buy 5 distinct decorations (AC-024)
            economy.TryAddGold(200);
            yield return PositionPlayer(new Vector2(_shopStand.transform.position.x, _shopStand.transform.position.y - 0.85f), _keyboard.wKey);
            _input.PressAndRelease(_keyboard.eKey);
            yield return null;
            Assert.IsTrue(_shopPanel.IsOpen);

            string[] fiveFurniture =
            {
                "furn_chair",
                "furn_table",
                "furn_flower_pot",
                "furn_garden_lamp",
                "furn_stone_bench"
            };
            foreach (string id in fiveFurniture)
            {
                ShopRowViewUI row = _shopPanel.FindBuyRow(id);
                Assert.IsNotNull(row, $"Missing shop listing for {id}");
                row.ActionButton.onClick.Invoke();
                yield return null;
                Assert.That(inv.GetItemCount(id), Is.EqualTo(1), $"Purchased {id}");
            }

            // Close shop cleanly with Esc and move all 5 furniture into Hotbar slots 0..4 for quick placement
            _input.PressAndRelease(_keyboard.escapeKey);
            yield return null;
            Assert.IsFalse(_shopPanel.IsOpen);

            int slotChair = FindSlotWithItem(inv, "furn_chair");
            inv.SwapOrMergeSlots(slotChair, 0);
            inv.SwapOrMergeSlots(FindSlotWithItem(inv, "furn_table"), 1);
            inv.SwapOrMergeSlots(FindSlotWithItem(inv, "furn_flower_pot"), 2);
            inv.SwapOrMergeSlots(FindSlotWithItem(inv, "furn_garden_lamp"), 3);
            inv.SwapOrMergeSlots(FindSlotWithItem(inv, "furn_stone_bench"), 4);

            // QA-050 & QA-052: Select Chair -> Invalid spot (facing up into Cottage obstacle from (0, 1.8)) shows RED ghost & blocks placement
            yield return PositionPlayer(new Vector2(0f, 1.8f), _keyboard.wKey);
            _input.PressAndRelease(_keyboard.digit1Key);
            yield return null;
            yield return null;

            Assert.IsTrue(_ghostView.IsVisible);
            Assert.IsFalse(_ghostView.IsValidPlacement, "Cottage obstacle cell must show invalid ghost.");
            Assert.That(_ghostView.CurrentColor, Is.EqualTo(PlacementGhostView.InvalidTint));

            _input.PressAndRelease(_mouse.leftButton);
            yield return null;
            yield return null;
            Assert.That(_bootstrapper.GridOccupancyService.Count, Is.EqualTo(0));
            Assert.That(inv.GetItemCount("furn_chair"), Is.EqualTo(1));

            // Move to clear open grass at (-2.5f, -1.5f) facing Down -> GREEN valid ghost
            yield return PositionPlayer(new Vector2(-2.5f, -1.5f), _keyboard.sKey);
            yield return null;
            Assert.IsTrue(_ghostView.IsVisible);
            Assert.IsTrue(_ghostView.IsValidPlacement);
            Assert.That(_ghostView.CurrentColor, Is.EqualTo(PlacementGhostView.ValidTint));

            // QA-053: Right-click cancels placement without losing item
            _input.PressAndRelease(_mouse.rightButton);
            yield return null;
            yield return null;
            Assert.IsFalse(_placementCtrl.IsPlacementActive);
            Assert.IsFalse(_ghostView.IsVisible);
            Assert.That(inv.GetItemCount("furn_chair"), Is.EqualTo(1));

            // Re-select slot 1 (switch off then back) and place Chair at front cell (-3, -3)
            _input.PressAndRelease(_keyboard.digit6Key);
            yield return null;
            _input.PressAndRelease(_keyboard.digit1Key);
            yield return null;
            yield return null;
            Assert.IsTrue(_ghostView.IsVisible);
            Assert.IsTrue(_ghostView.IsValidPlacement);

            Vector2Int chairCell = _ghostView.CurrentCell;
            _input.PressAndRelease(_mouse.leftButton);
            yield return null;
            yield return null;
            Assert.That(_bootstrapper.GridOccupancyService.Count, Is.EqualTo(1));
            Assert.That(_placementCtrl.SpawnedCount, Is.EqualTo(1));
            Assert.That(inv.GetItemCount("furn_chair"), Is.EqualTo(0));

            // Place Table, FlowerPot, GardenLamp, and rotated StoneBench across clear southern yard (north of y=-4 fence)
            yield return PositionPlayer(new Vector2(-1.5f, -1.3f), _keyboard.sKey);
            _input.PressAndRelease(_keyboard.digit2Key); // Table -> (-2, -3)
            yield return null;
            yield return null;
            _input.PressAndRelease(_mouse.leftButton);
            yield return null;
            yield return null;
            Assert.That(_bootstrapper.GridOccupancyService.Count, Is.EqualTo(2), "Table must place at (-2,-3).");

            yield return PositionPlayer(new Vector2(2.5f, -1.3f), _keyboard.sKey);
            _input.PressAndRelease(_keyboard.digit3Key); // FlowerPot -> (2, -3)
            yield return null;
            yield return null;
            _input.PressAndRelease(_mouse.leftButton);
            yield return null;
            yield return null;
            Assert.That(_bootstrapper.GridOccupancyService.Count, Is.EqualTo(3), "FlowerPot must place at (2,-3).");

            yield return PositionPlayer(new Vector2(3.5f, -1.3f), _keyboard.sKey);
            _input.PressAndRelease(_keyboard.digit4Key); // GardenLamp -> (3, -3)
            yield return null;
            yield return null;
            _input.PressAndRelease(_mouse.leftButton);
            yield return null;
            yield return null;
            Assert.That(_bootstrapper.GridOccupancyService.Count, Is.EqualTo(4), "GardenLamp must place at (3,-3).");

            // StoneBench (2x1 rotated via [R] -> 1x2)
            yield return PositionPlayer(new Vector2(5.5f, -0.5f), _keyboard.dKey);
            _input.PressAndRelease(_keyboard.digit5Key);
            yield return null;
            yield return null;
            _input.PressAndRelease(_keyboard.rKey);
            yield return null;
            yield return null;
            Assert.That(_placementCtrl.CurrentRotationSteps, Is.EqualTo(1));
            _input.PressAndRelease(_mouse.leftButton);
            yield return null;
            yield return null;

            Assert.That(_bootstrapper.GridOccupancyService.Count, Is.EqualTo(5), "AC-024: 5 distinct decorations placed.");
            Assert.That(_placementCtrl.SpawnedCount, Is.EqualTo(5));

            // QA-055: Approach placed Chair and press [E] to remove & refund 100% into inventory
            Vector2 chairWorld = GridCoordinateService.CellToWorldCenter(chairCell);
            yield return PositionPlayer(new Vector2(chairWorld.x, chairWorld.y + 0.90f), _keyboard.sKey);
            _input.PressAndRelease(_keyboard.eKey);
            yield return new WaitForSeconds(0.20f);

            Assert.That(_bootstrapper.GridOccupancyService.Count, Is.EqualTo(4));
            Assert.That(_placementCtrl.SpawnedCount, Is.EqualTo(4));
            Assert.That(inv.GetItemCount("furn_chair"), Is.EqualTo(1));
            Assert.IsTrue(_toastUi.IsVisible);
            Assert.That(_toastUi.CurrentMessage, Does.Contain("thu hồi"));
        }

        [UnityTest]
        public IEnumerator QA056_QA064_AreaGate_UnlockMeadowFarm_CompletesFullQuestChain_AndPersistsSaveLoad()
        {
            Assert.IsNotNull(_meadowGate);
            Assert.IsFalse(_meadowGate.IsUnlocked);

            EconomyService economy = _bootstrapper.EconomyService;
            InventoryService inv = _bootstrapper.InventoryService;
            QuestService quests = _bootstrapper.QuestService;

            // Advance Q01..Q04 cleanly -> reach Q05 Active
            quests.RecordEvent(QuestObjectiveType.GatherItem, "res_wood", 2, "t_q1_w");
            quests.RecordEvent(QuestObjectiveType.GatherItem, "res_stone", 2, "t_q1_s");
            Assert.IsTrue(quests.ClaimReward("q01_gather_resources").Succeeded);
            quests.RecordEvent(QuestObjectiveType.TillPlot, "", 1, "t_q2_t");
            quests.RecordEvent(QuestObjectiveType.PlantSeed, "crop_carrot", 1, "t_q2_p");
            Assert.IsTrue(quests.ClaimReward("q02_prepare_and_plant").Succeeded);
            quests.RecordEvent(QuestObjectiveType.WaterPlot, "", 1, "t_q3_w");
            quests.RecordEvent(QuestObjectiveType.HarvestCrop, "crop_carrot", 1, "t_q3_h");
            Assert.IsTrue(quests.ClaimReward("q03_water_and_harvest").Succeeded);
            quests.RecordEvent(QuestObjectiveType.SellItem, "crop_carrot", 1, "t_q4_s");
            quests.RecordEvent(QuestObjectiveType.BuyItem, "seed_tomato", 1, "t_q4_b");
            Assert.IsTrue(quests.ClaimReward("q04_market_trade").Succeeded);
            Assert.That(quests.GetQuestSnapshot("q05_decorate_island").Status, Is.EqualTo(QuestStatus.Active));

            // Place 1 FlowerPot -> automatically unlocks Q05 ReadyToClaim -> Claim -> Q06 Active!
            inv.AddItem("furn_flower_pot", 1);
            int potSlot = FindSlotWithItem(inv, "furn_flower_pot");
            Assert.IsTrue(_bootstrapper.PlacementService.TryPlaceFromSlot(potSlot, new Vector2Int(-2, -2), 0).Succeeded);
            Assert.That(quests.GetQuestSnapshot("q05_decorate_island").Status, Is.EqualTo(QuestStatus.ReadyToClaim));
            Assert.IsTrue(quests.ClaimReward("q05_decorate_island").Succeeded);
            Assert.That(quests.GetQuestSnapshot("q06_unlock_meadow").Status, Is.EqualTo(QuestStatus.Active));

            // Approach locked Bridge AreaGate at (9.2, -0.5) facing Right
            yield return PositionPlayer(new Vector2(9.2f, -0.5f), _keyboard.dKey);
            Assert.IsTrue(_promptUi.IsVisible);
            Assert.That(_promptUi.DisplayedText, Does.Contain("30G"));
            Assert.That(_promptUi.DisplayedText, Does.Contain("2 Gỗ"));
            Assert.That(_promptUi.DisplayedText, Does.Contain("2 Đá"));

            // Locked bridge physically blocks walking East across creek (x=10..12)
            _input.Press(_keyboard.dKey);
            yield return new WaitForSeconds(0.40f);
            _input.Release(_keyboard.dKey);
            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.That(_motor.transform.position.x, Is.LessThan(10.0f), "Locked bridge must block passage to Meadow Farm.");

            // Test failed unlock when lacking Wood/Stone
            economy.LoadGold(100);
            _input.PressAndRelease(_keyboard.eKey);
            yield return new WaitForSeconds(0.20f);
            Assert.IsFalse(_meadowGate.IsUnlocked);
            Assert.That(economy.Gold, Is.EqualTo(100));

            // Grant 2 Wood + 2 Stone -> press [E] -> unlocks Bridge + completes Q06!
            inv.AddItem("res_wood", 2);
            inv.AddItem("res_stone", 2);
            _input.PressAndRelease(_keyboard.eKey);
            yield return new WaitForSeconds(0.20f);

            Assert.IsTrue(_meadowGate.IsUnlocked);
            Assert.That(economy.Gold, Is.EqualTo(70));
            Assert.That(inv.GetItemCount("res_wood"), Is.EqualTo(0));
            Assert.That(inv.GetItemCount("res_stone"), Is.EqualTo(0));
            Assert.That(quests.GetQuestSnapshot("q06_unlock_meadow").Status, Is.EqualTo(QuestStatus.ReadyToClaim));
            Assert.IsTrue(quests.ClaimReward("q06_unlock_meadow").Succeeded); // Gold 170, Q01..Q06 ALL Claimed!

            // Walk freely across restored bridge into Meadow Farm (x >= 13.0)
            _input.Press(_keyboard.dKey);
            yield return new WaitForSeconds(1.1f);
            _input.Release(_keyboard.dKey);
            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.That(_motor.transform.position.x, Is.GreaterThan(13.0f), "Player should cross restored bridge into Meadow Farm.");

            // Place Chair inside newly unlocked Meadow Farm (cell 15, 2) -> SaveGame -> Reset -> LoadGame (QA-056)
            inv.AddItem("furn_chair", 1);
            int chairSlot = FindSlotWithItem(inv, "furn_chair");
            Assert.IsTrue(_bootstrapper.PlacementService.TryPlaceFromSlot(chairSlot, new Vector2Int(15, 2), 2).Succeeded);

            Assert.IsTrue(_bootstrapper.SaveService.SaveGame(out _));

            // Mutate runtime state (clear placed objects & re-lock Meadow gate)
            _bootstrapper.PlacementService.LoadStates(Array.Empty<PlacedObjectState>());
            _meadowGate.LoadUnlockedState(false);
            Assert.That(_placementCtrl.SpawnedCount, Is.EqualTo(0));
            Assert.IsFalse(_meadowGate.IsUnlocked);

            // Reload -> Gate unlocked & both placed decorations restored cleanly!
            Assert.IsTrue(_bootstrapper.SaveService.LoadGame(out _));
            yield return null;

            Assert.IsTrue(_meadowGate.IsUnlocked);
            Assert.That(_bootstrapper.GridOccupancyService.Count, Is.EqualTo(2));
            Assert.That(_placementCtrl.SpawnedCount, Is.EqualTo(2));
            Assert.IsNotNull(_placementCtrl.FindSpawnedAtCell(new Vector2Int(15, 2)));
            Assert.That(quests.GetQuestSnapshot("q06_unlock_meadow").Status, Is.EqualTo(QuestStatus.Claimed));
        }

        private static int FindSlotWithItem(InventoryService inv, string itemId)
        {
            for (int i = 0; i < inv.SlotCount; i++)
            {
                InventorySlotState slot = inv.GetSlot(i);
                if (!slot.IsEmpty && slot.ItemId == itemId) return i;
            }
            return -1;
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
