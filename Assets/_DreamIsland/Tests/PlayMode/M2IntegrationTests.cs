using System;
using System.Collections;
using System.IO;
using DreamIsland.Core;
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
    public class M2IntegrationTests
    {
        private readonly InputTestFixture _input = new InputTestFixture();
        private Keyboard _keyboard;
        private Mouse _mouse;

        private string _tempSaveDir;
        private GameBootstrapper _bootstrapper;
        private PlayerMotor2D _motor;
        private PlayerToolController _toolController;
        private HotbarUI _hotbarUi;
        private InventoryPanelUI _inventoryUi;
        private ToastFeedbackUI _toastUi;
        private PausePanelUI _pauseUi;
        private ResourceNode _treeNode;
        private ResourceNode _rockNode;

        [UnitySetUp]
        public IEnumerator UnitySetUp()
        {
            _tempSaveDir = Path.Combine(Path.GetTempPath(), "DreamIsland_PlayMode_" + Guid.NewGuid().ToString("N"));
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
            _bootstrapper.OverrideSaveRepository(new JsonSaveRepository(Path.Combine(_tempSaveDir, "playmode_save.json")));

            _motor = UnityEngine.Object.FindAnyObjectByType<PlayerMotor2D>();
            _toolController = UnityEngine.Object.FindAnyObjectByType<PlayerToolController>();
            _hotbarUi = UnityEngine.Object.FindAnyObjectByType<HotbarUI>(FindObjectsInactive.Include);
            _inventoryUi = UnityEngine.Object.FindAnyObjectByType<InventoryPanelUI>(FindObjectsInactive.Include);
            _toastUi = UnityEngine.Object.FindAnyObjectByType<ToastFeedbackUI>(FindObjectsInactive.Include);
            _pauseUi = UnityEngine.Object.FindAnyObjectByType<PausePanelUI>(FindObjectsInactive.Include);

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
        public IEnumerator QA020_AC020_HarvestTreeAndRock_WithMatchingTool_AddsWoodAndStone()
        {
            Assert.IsNotNull(_treeNode);
            Assert.IsNotNull(_rockNode);

            // Move player adjacent to TreeNode and face it
            yield return PositionPlayerNextTo(_treeNode.transform.position, new Vector3(-0.95f, 0f, 0f), _keyboard.dKey);

            // Select Slot 1 (Axe)
            _input.PressAndRelease(_keyboard.digit1Key);
            yield return null;
            Assert.That(_toolController.EquippedTool, Is.EqualTo(ToolType.Axe));

            // Hit 3 times via Left Mouse (cooldown = 0.20s)
            for (int hit = 0; hit < 3; hit++)
            {
                _input.PressAndRelease(_mouse.leftButton);
                yield return new WaitForSeconds(0.25f);
            }

            Assert.IsTrue(_treeNode.IsDepleted, "TreeNode should deplete after 3 Axe hits.");
            Assert.That(_bootstrapper.InventoryService.GetItemCount("res_wood"), Is.EqualTo(2));
            Assert.IsTrue(_toastUi.IsVisible);
            Assert.That(_toastUi.CurrentMessage, Does.Contain("Gỗ"));

            // Move player adjacent to RockNode and face it
            yield return PositionPlayerNextTo(_rockNode.transform.position, new Vector3(-0.95f, 0f, 0f), _keyboard.dKey);

            // Select Slot 2 (Pickaxe)
            _input.PressAndRelease(_keyboard.digit2Key);
            yield return null;
            Assert.That(_toolController.EquippedTool, Is.EqualTo(ToolType.Pickaxe));

            for (int hit = 0; hit < 3; hit++)
            {
                _input.PressAndRelease(_mouse.leftButton);
                yield return new WaitForSeconds(0.25f);
            }

            Assert.IsTrue(_rockNode.IsDepleted, "RockNode should deplete after 3 Pickaxe hits.");
            Assert.That(_bootstrapper.InventoryService.GetItemCount("res_stone"), Is.EqualTo(2));
            Assert.That(_toastUi.CurrentMessage, Does.Contain("Đá"));
        }

        [UnityTest]
        public IEnumerator QA025_AC021_AC026_WrongTool_DoesNotDamageNode_AndShowsToastFeedback()
        {
            yield return PositionPlayerNextTo(_treeNode.transform.position, new Vector3(-0.95f, 0f, 0f), _keyboard.dKey);

            // Select Slot 2 (Pickaxe) against TreeNode (requires Axe)
            _input.PressAndRelease(_keyboard.digit2Key);
            yield return null;
            Assert.That(_toolController.EquippedTool, Is.EqualTo(ToolType.Pickaxe));

            int initialHp = _treeNode.CurrentDurability;
            _input.PressAndRelease(_mouse.leftButton);
            yield return new WaitForSeconds(0.1f);

            Assert.That(_treeNode.CurrentDurability, Is.EqualTo(initialHp));
            Assert.IsFalse(_treeNode.IsDepleted);
            Assert.That(_bootstrapper.InventoryService.GetItemCount("res_wood"), Is.EqualTo(0));
            Assert.IsTrue(_toastUi.IsVisible);
            Assert.That(_toastUi.CurrentMessage, Does.Contain("Rìu gỗ"));
        }

        [UnityTest]
        public IEnumerator QA022_QA024_AC021_FullInventoryProtectsResource_AndPreventsDoubleReward()
        {
            yield return PositionPlayerNextTo(_treeNode.transform.position, new Vector3(-0.95f, 0f, 0f), _keyboard.dKey);

            // Select Axe (slot 0) and fill all remaining empty slots with max-stack res_stone
            _input.PressAndRelease(_keyboard.digit1Key);
            yield return null;

            InventoryService inv = _bootstrapper.InventoryService;
            for (int i = 0; i < inv.SlotCount; i++)
            {
                if (inv.GetSlot(i).IsEmpty)
                {
                    inv.AddItem("res_stone", 99);
                }
            }
            Assert.IsFalse(inv.CanAddExact("res_wood", _treeNode.DropAmount));

            // Hit twice -> down to 1 HP; 3rd hit must fail because inventory is full
            for (int hit = 0; hit < 3; hit++)
            {
                _input.PressAndRelease(_mouse.leftButton);
                yield return new WaitForSeconds(0.25f);
            }

            Assert.IsFalse(_treeNode.IsDepleted, "ResourceNode must stay intact when inventory cannot hold drop.");
            Assert.That(_treeNode.CurrentDurability, Is.EqualTo(1));
            Assert.That(inv.GetItemCount("res_wood"), Is.EqualTo(0));
            Assert.IsTrue(_toastUi.IsVisible);
            Assert.That(_toastUi.CurrentMessage, Does.Contain("đầy"));

            // Free 1 slot, then trigger rapid double hit/interact inside same frame -> reward granted strictly ONCE
            inv.RemoveFromSlot(inv.SlotCount - 1, 99);
            _input.PressAndRelease(_mouse.leftButton);
            _input.PressAndRelease(_keyboard.eKey);
            yield return new WaitForSeconds(0.1f);

            Assert.IsTrue(_treeNode.IsDepleted);
            Assert.That(inv.GetItemCount("res_wood"), Is.EqualTo(_treeNode.DropAmount));
        }

        [UnityTest]
        public IEnumerator QA071_QA072_QA073_AC040_InventoryPanelToggles_LocksInput_SwapsSlots_AndEscClosesFirst()
        {
            InventoryService inv = _bootstrapper.InventoryService;
            Assert.IsFalse(_inventoryUi.IsOpen);
            Assert.That(_hotbarUi.SlotViewCount, Is.EqualTo(6));
            Assert.That(_inventoryUi.SlotViewCount, Is.EqualTo(24));

            Vector3 startPos = _motor.transform.position;

            // Press I to open Inventory Panel
            _input.PressAndRelease(_keyboard.iKey);
            yield return null;

            Assert.IsTrue(_inventoryUi.IsOpen);
            Assert.That(_bootstrapper.GameStateService.CurrentState, Is.EqualTo(GameState.PanelOpen));
            Assert.That(Time.timeScale, Is.EqualTo(1f));

            // Attempt movement and hotbar change while PanelOpen -> must be locked
            _input.Press(_keyboard.wKey);
            _input.PressAndRelease(_keyboard.digit3Key);
            yield return new WaitForSeconds(0.15f);
            _input.Release(_keyboard.wKey);
            yield return null;

            Assert.That(_motor.transform.position, Is.EqualTo(startPos));
            Assert.That(inv.SelectedHotbarIndex, Is.EqualTo(0));

            // Swap slot 0 (tool_axe) and slot 1 (tool_pickaxe)
            string beforeSlot0 = inv.GetSlot(0).ItemId;
            string beforeSlot1 = inv.GetSlot(1).ItemId;
            Assert.IsTrue(inv.SwapOrMergeSlots(0, 1));
            Assert.That(inv.GetSlot(0).ItemId, Is.EqualTo(beforeSlot1));
            Assert.That(inv.GetSlot(1).ItemId, Is.EqualTo(beforeSlot0));

            // Esc must close InventoryPanel BEFORE opening PausePanel (QA-072)
            _input.PressAndRelease(_keyboard.escapeKey);
            yield return null;

            Assert.IsFalse(_inventoryUi.IsOpen);
            Assert.IsFalse(_pauseUi.IsOpen);
            Assert.That(_bootstrapper.GameStateService.CurrentState, Is.EqualTo(GameState.Playing));

            // Next Esc opens PausePanel
            _input.PressAndRelease(_keyboard.escapeKey);
            yield return null;
            Assert.IsTrue(_pauseUi.IsOpen);
            Assert.That(_bootstrapper.GameStateService.CurrentState, Is.EqualTo(GameState.Paused));
        }

        [UnityTest]
        public IEnumerator QA080_QA086_SaveAndLoadRestoresPlayerPositionAndInventory()
        {
            InventoryService inv = _bootstrapper.InventoryService;
            var rb = _motor.GetComponent<Rigidbody2D>();

            rb.linearVelocity = Vector2.zero;
            rb.position = new Vector2(3.25f, 1.40f);
            _motor.transform.position = new Vector3(3.25f, 1.40f, 0f);
            Physics2D.SyncTransforms();
            yield return new WaitForFixedUpdate();
            yield return null;

            inv.AddItem("res_wood", 7);
            inv.SelectHotbarSlot(3);

            Assert.IsTrue(_bootstrapper.SaveService.SaveGame(out string saveMsg), saveMsg);
            Assert.IsTrue(File.Exists(_bootstrapper.SaveService.SavePath));

            // Mutate runtime state completely before loading
            rb.position = new Vector2(-4f, -4f);
            _motor.transform.position = new Vector3(-4f, -4f, 0f);
            Physics2D.SyncTransforms();
            inv.Clear();
            inv.SelectHotbarSlot(0);
            yield return new WaitForFixedUpdate();
            yield return null;

            Assert.IsTrue(_bootstrapper.SaveService.LoadGame(out string loadMsg), loadMsg);
            yield return new WaitForFixedUpdate();
            yield return null;

            Assert.That(_motor.transform.position.x, Is.EqualTo(3.25f).Within(0.05f));
            Assert.That(_motor.transform.position.y, Is.EqualTo(1.40f).Within(0.05f));
            Assert.That(inv.GetItemCount("res_wood"), Is.EqualTo(7));
            Assert.That(inv.SelectedHotbarIndex, Is.EqualTo(3));
        }

        private IEnumerator PositionPlayerNextTo(Vector3 targetPos, Vector3 offset, UnityEngine.InputSystem.Controls.KeyControl tapDirectionKey)
        {
            var rb = _motor.GetComponent<Rigidbody2D>();
            Vector3 desired = targetPos + offset;
            rb.linearVelocity = Vector2.zero;
            rb.position = new Vector2(desired.x, desired.y);
            _motor.transform.position = desired;
            Physics2D.SyncTransforms();
            yield return new WaitForFixedUpdate();
            yield return null;

            // Brief tap toward target so FacingDirection points straight at it
            _input.Press(tapDirectionKey);
            yield return new WaitForSeconds(0.04f);
            _input.Release(tapDirectionKey);
            yield return new WaitForFixedUpdate();
            yield return null;
        }
    }
}
