using System;
using System.Collections;
using System.IO;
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
    public class M4IntegrationTests
    {
        private readonly InputTestFixture _input = new InputTestFixture();
        private Keyboard _keyboard;
        private Mouse _mouse;

        private string _tempSaveDir;
        private GameBootstrapper _bootstrapper;
        private PlayerMotor2D _motor;
        private PlayerInputController _inputCtrl;
        private HudGoldView _hudGold;
        private HudQuestHintView _hudQuestHint;
        private ShopStand _shopStand;
        private ShopPanelUI _shopPanel;
        private QuestJournalUI _questJournal;
        private BedInteractable _bed;
        private ResourceNode _treeNode;
        private ResourceNode _rockNode;

        [UnitySetUp]
        public IEnumerator UnitySetUp()
        {
            _tempSaveDir = Path.Combine(Path.GetTempPath(), "DreamIsland_M4PlayMode_" + Guid.NewGuid().ToString("N"));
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
            _bootstrapper.OverrideSaveRepository(new JsonSaveRepository(Path.Combine(_tempSaveDir, "m4_playmode_save.json")));

            _motor = UnityEngine.Object.FindAnyObjectByType<PlayerMotor2D>();
            _inputCtrl = UnityEngine.Object.FindAnyObjectByType<PlayerInputController>();
            _hudGold = UnityEngine.Object.FindAnyObjectByType<HudGoldView>(FindObjectsInactive.Include);
            _hudQuestHint = UnityEngine.Object.FindAnyObjectByType<HudQuestHintView>(FindObjectsInactive.Include);
            _shopStand = UnityEngine.Object.FindAnyObjectByType<ShopStand>(FindObjectsInactive.Include);
            _shopPanel = UnityEngine.Object.FindAnyObjectByType<ShopPanelUI>(FindObjectsInactive.Include);
            _questJournal = UnityEngine.Object.FindAnyObjectByType<QuestJournalUI>(FindObjectsInactive.Include);
            _bed = UnityEngine.Object.FindAnyObjectByType<BedInteractable>(FindObjectsInactive.Include);

            ResourceNode[] nodes = UnityEngine.Object.FindObjectsByType<ResourceNode>(FindObjectsInactive.Include);
            for (int i = 0; i < nodes.Length; i++)
            {
                if (nodes[i].RequiredTool == ToolType.Axe && _treeNode == null) _treeNode = nodes[i];
                if (nodes[i].RequiredTool == ToolType.Pickaxe && _rockNode == null) _rockNode = nodes[i];
            }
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
        public IEnumerator QA040_to_QA045_AC023_ShopStandInteract_BuySellUpdatesHud_HandlesInsufficientAndFullInventory()
        {
            Assert.IsNotNull(_shopStand);
            Assert.IsNotNull(_shopPanel);
            Assert.That(_hudGold.DisplayedGoldText, Is.EqualTo("50 G"));
            Assert.That(_hudQuestHint.DisplayedTitle, Does.Contain("Bước đầu trên đảo"));

            // Approach ShopStand and open Shop UI with [E]
            Vector2 shopApproach = new Vector2(_shopStand.transform.position.x, _shopStand.transform.position.y - 0.85f);
            yield return PositionPlayer(shopApproach, _keyboard.wKey);
            _input.PressAndRelease(_keyboard.eKey);
            yield return null;

            Assert.IsTrue(_shopPanel.IsOpen, "Interacting with ShopStand must open ShopPanelUI.");
            Assert.That(_bootstrapper.GameStateService.CurrentState, Is.EqualTo(GameState.PanelOpen));

            // QA-073: Gameplay input blocked while ShopPanel is open
            _input.Press(_keyboard.dKey);
            yield return null;
            Assert.That(_inputCtrl.MoveInput, Is.EqualTo(Vector2.zero));
            _input.Release(_keyboard.dKey);
            yield return null;

            // QA-040 & QA-045: Click Buy on Carrot Seed (5 G) -> Gold 45 G, seed_carrot 3 -> 4, HUD updated
            ShopRowViewUI buyCarrotRow = _shopPanel.FindBuyRow("seed_carrot");
            Assert.IsNotNull(buyCarrotRow);
            buyCarrotRow.ActionButton.onClick.Invoke();
            yield return null;

            Assert.That(_bootstrapper.EconomyService.Gold, Is.EqualTo(45));
            Assert.That(_hudGold.DisplayedGoldText, Is.EqualTo("45 G"));
            Assert.That(_bootstrapper.InventoryService.GetItemCount("seed_carrot"), Is.EqualTo(4));
            Assert.That(_shopPanel.LastStatusMessage, Does.Contain("Hạt cà rốt"));

            // QA-043: Full inventory prevents new item type purchase without spending Gold
            InventoryService inv = _bootstrapper.InventoryService;
            for (int i = 0; i < inv.SlotCount; i++)
            {
                if (inv.GetSlot(i).IsEmpty) inv.AddItem("res_stone", 99);
            }

            ShopRowViewUI buyTomatoRow = _shopPanel.FindBuyRow("seed_tomato");
            Assert.IsNotNull(buyTomatoRow);
            buyTomatoRow.ActionButton.onClick.Invoke();
            yield return null;

            Assert.That(_bootstrapper.EconomyService.Gold, Is.EqualTo(45));
            Assert.That(_shopPanel.LastStatusMessage, Does.Contain("đầy"));

            // Free 1 slot, set Gold to 2 G, try Buy Carrot (5 G) -> fails QA-041 without negative Gold
            inv.RemoveFromSlot(inv.SlotCount - 1, 99);
            _bootstrapper.EconomyService.LoadGold(2);
            yield return null;

            buyCarrotRow.ActionButton.onClick.Invoke();
            yield return null;
            Assert.That(_bootstrapper.EconomyService.Gold, Is.EqualTo(2));
            Assert.That(_bootstrapper.InventoryService.GetItemCount("seed_carrot"), Is.EqualTo(4));
            Assert.That(_shopPanel.LastStatusMessage, Does.Contain("Không đủ Gold"));

            // QA-042 & QA-045: Add Carrot crop -> Sell 1 via UI row -> Gold 2 + 15 = 17 G
            Assert.IsTrue(inv.AddItem("crop_carrot", 1).Succeeded);
            yield return null;
            ShopRowViewUI sellCarrotRow = _shopPanel.FindSellRow("crop_carrot");
            Assert.IsNotNull(sellCarrotRow);
            sellCarrotRow.ActionButton.onClick.Invoke();
            yield return null;

            Assert.That(inv.GetItemCount("crop_carrot"), Is.EqualTo(0));
            Assert.That(_bootstrapper.EconomyService.Gold, Is.EqualTo(17));
            Assert.That(_hudGold.DisplayedGoldText, Is.EqualTo("17 G"));

            // QA-072: Escape closes ShopPanel cleanly BEFORE PausePanel
            _input.PressAndRelease(_keyboard.escapeKey);
            yield return null;
            Assert.IsFalse(_shopPanel.IsOpen);
            Assert.That(_bootstrapper.GameStateService.CurrentState, Is.EqualTo(GameState.Playing));
        }

        [UnityTest]
        public IEnumerator QA060_to_QA064_QA072_AC025_TutorialQuestChain_GatherFarmTrade_AndSaveLoad()
        {
            QuestService quests = _bootstrapper.QuestService;
            EconomyService economy = _bootstrapper.EconomyService;
            InventoryService inv = _bootstrapper.InventoryService;

            // 1. Q01: Gather 2 Wood (Axe) & 2 Stone (Pickaxe)
            yield return PositionPlayer(_treeNode.transform.position + new Vector3(-0.95f, 0f, 0f), _keyboard.dKey);
            _input.PressAndRelease(_keyboard.digit1Key);
            yield return null;
            for (int i = 0; i < 3; i++)
            {
                _input.PressAndRelease(_mouse.leftButton);
                yield return new WaitForSeconds(0.25f);
            }

            yield return PositionPlayer(_rockNode.transform.position + new Vector3(-0.95f, 0f, 0f), _keyboard.dKey);
            _input.PressAndRelease(_keyboard.digit2Key);
            yield return null;
            for (int i = 0; i < 3; i++)
            {
                _input.PressAndRelease(_mouse.leftButton);
                yield return new WaitForSeconds(0.25f);
            }

            Assert.That(quests.GetQuestSnapshot("q01_gather_resources").Status, Is.EqualTo(QuestStatus.ReadyToClaim));

            // Open QuestJournal via [J], claim Q01 once, verify Q02 active and Esc closes Journal
            _input.PressAndRelease(_keyboard.jKey);
            yield return null;
            Assert.IsTrue(_questJournal.IsOpen);
            QuestRowViewUI q1Row = _questJournal.FindRow("q01_gather_resources");
            Assert.IsNotNull(q1Row);
            q1Row.ClaimButton.onClick.Invoke();
            yield return null;

            Assert.That(economy.Gold, Is.EqualTo(75)); // 50 + 25
            Assert.That(inv.GetItemCount("seed_carrot"), Is.EqualTo(5)); // 3 + 2
            Assert.That(quests.GetQuestSnapshot("q01_gather_resources").Status, Is.EqualTo(QuestStatus.Claimed));
            Assert.That(quests.GetQuestSnapshot("q02_prepare_and_plant").Status, Is.EqualTo(QuestStatus.Active));

            // QA-062: second programmatic claim rejected cleanly
            Assert.IsFalse(quests.ClaimReward("q01_gather_resources").Succeeded);
            Assert.That(economy.Gold, Is.EqualTo(75));

            _input.PressAndRelease(_keyboard.escapeKey);
            yield return null;
            Assert.IsFalse(_questJournal.IsOpen);

            // 2. Q02: Till + Plant at FarmPlot (1,0)
            yield return PositionPlayer(new Vector2(0.55f, 0.5f), _keyboard.dKey);
            _input.PressAndRelease(_keyboard.digit3Key);
            yield return null;
            _input.PressAndRelease(_mouse.leftButton);
            yield return new WaitForSeconds(0.25f);

            _input.PressAndRelease(_keyboard.digit5Key);
            yield return null;
            _input.PressAndRelease(_mouse.leftButton);
            yield return new WaitForSeconds(0.25f);

            Assert.That(quests.GetQuestSnapshot("q02_prepare_and_plant").Status, Is.EqualTo(QuestStatus.ReadyToClaim));
            Assert.IsTrue(quests.ClaimReward("q02_prepare_and_plant").Succeeded); // Gold 95
            Assert.That(quests.GetQuestSnapshot("q03_water_and_harvest").Status, Is.EqualTo(QuestStatus.Active));

            // 3. Q03: Water Day 1 -> Sleep -> Water Day 2 -> Sleep -> Harvest Carrot
            yield return PositionPlayer(new Vector2(0.55f, 0.5f), _keyboard.dKey);
            _input.PressAndRelease(_keyboard.digit4Key);
            yield return null;
            _input.PressAndRelease(_mouse.leftButton);
            yield return new WaitForSeconds(0.25f);
            yield return SleepAtBed();

            yield return PositionPlayer(new Vector2(0.55f, 0.5f), _keyboard.dKey);
            _input.PressAndRelease(_keyboard.digit4Key);
            yield return null;
            _input.PressAndRelease(_mouse.leftButton);
            yield return new WaitForSeconds(0.25f);
            yield return SleepAtBed();

            yield return PositionPlayer(new Vector2(0.55f, 0.5f), _keyboard.dKey);
            _input.PressAndRelease(_keyboard.eKey);
            yield return new WaitForSeconds(0.25f);

            Assert.That(quests.GetQuestSnapshot("q03_water_and_harvest").Status, Is.EqualTo(QuestStatus.ReadyToClaim));
            Assert.IsTrue(quests.ClaimReward("q03_water_and_harvest").Succeeded); // Gold 125 + 1 seed_tomato
            Assert.That(quests.GetQuestSnapshot("q04_market_trade").Status, Is.EqualTo(QuestStatus.Active));

            // 4. Q04: Open ShopStand -> Sell Carrot (+15 G) & Buy Strawberry Seed (-15 G) -> Claim Q04 (+40 G = 165 G)
            Vector2 shopApproach = new Vector2(_shopStand.transform.position.x, _shopStand.transform.position.y - 0.85f);
            yield return PositionPlayer(shopApproach, _keyboard.wKey);
            _input.PressAndRelease(_keyboard.eKey);
            yield return null;

            _shopPanel.FindSellRow("crop_carrot").ActionButton.onClick.Invoke();
            yield return null;
            _shopPanel.FindBuyRow("seed_strawberry").ActionButton.onClick.Invoke();
            yield return null;

            _input.PressAndRelease(_keyboard.escapeKey);
            yield return null;

            Assert.That(quests.GetQuestSnapshot("q04_market_trade").Status, Is.EqualTo(QuestStatus.ReadyToClaim));
            Assert.IsTrue(quests.ClaimReward("q04_market_trade").Succeeded);
            Assert.That(economy.Gold, Is.EqualTo(165));
            Assert.That(_hudGold.DisplayedGoldText, Is.EqualTo("165 G"));
            Assert.That(quests.GetQuestSnapshot("q05_decorate_island").Status, Is.EqualTo(QuestStatus.Active));

            // 5. QA-063: Save/Load persists Gold & Quest progression
            Assert.IsTrue(_bootstrapper.SaveService.SaveGame(out _));
            economy.LoadGold(0);
            quests.InitializeFreshStates();
            Assert.That(_hudGold.DisplayedGoldText, Is.EqualTo("0 G"));

            Assert.IsTrue(_bootstrapper.SaveService.LoadGame(out _));
            yield return null;

            Assert.That(economy.Gold, Is.EqualTo(165));
            Assert.That(_hudGold.DisplayedGoldText, Is.EqualTo("165 G"));
            Assert.That(quests.GetQuestSnapshot("q04_market_trade").Status, Is.EqualTo(QuestStatus.Claimed));
            Assert.That(quests.GetQuestSnapshot("q05_decorate_island").Status, Is.EqualTo(QuestStatus.Active));
            Assert.That(quests.GetQuestSnapshot("q06_unlock_meadow").Status, Is.EqualTo(QuestStatus.Locked));
        }

        private IEnumerator SleepAtBed()
        {
            Vector2 bedApproach = new Vector2(_bed.transform.position.x, _bed.transform.position.y - 0.75f);
            yield return PositionPlayer(bedApproach, _keyboard.wKey);
            _input.PressAndRelease(_keyboard.eKey);
            // Allow PlayerInteractor cooldown (0.15s) to clear before next world interaction
            yield return new WaitForSeconds(0.18f);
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
