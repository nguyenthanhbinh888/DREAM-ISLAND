using System;
using System.Collections;
using System.IO;
using DreamIsland.Building;
using DreamIsland.Core;
using DreamIsland.Farming;
using DreamIsland.Inventory;
using DreamIsland.Player;
using DreamIsland.Social;
using DreamIsland.TimeSystem;
using DreamIsland.UI;
using DreamIsland.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DreamIsland.Tests.PlayMode
{
    public class CozyLivingIntegrationTests
    {
        private readonly InputTestFixture _input = new InputTestFixture();
        private Keyboard _keyboard;
        private string _tempDir;
        private GameBootstrapper _bootstrapper;
        private PlayerMotor2D _motor;

        [UnitySetUp]
        public IEnumerator UnitySetUp()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "DreamIsland_CozyPlayTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
            SceneFlowController.DefaultSavePathOverride = Path.Combine(_tempDir, "cozy_play_save.json");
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
        public IEnumerator NpcDialogue_InteractOpensPanel_AwardsTalkAndGiftFriendship_AndEscCloses()
        {
            IslandNpcController bacBa = GameObject.Find("Npc_BacBa")?.GetComponent<IslandNpcController>();
            Assert.IsNotNull(bacBa);
            Assert.IsNotNull(_bootstrapper.NpcDialoguePanelUI);
            Assert.IsNotNull(_bootstrapper.NpcService);

            yield return MovePlayerNear((Vector2)bacBa.transform.position - new Vector2(0f, 0.35f), _keyboard.wKey);

            _input.PressAndRelease(_keyboard.eKey);
            yield return null;

            Assert.IsTrue(_bootstrapper.NpcDialoguePanelUI.IsOpen, "Pressing [E] near Bác Ba should open NpcDialoguePanelUI.");
            Assert.AreEqual(GameState.PanelOpen, _bootstrapper.GameStateService.CurrentState);
            Assert.AreEqual(10, _bootstrapper.NpcService.GetSnapshot("npc_ba").FriendshipPoints);

            // Grant favorite pumpkin into free hotbar slot 5 and gift it
            Assert.IsTrue(_bootstrapper.InventoryService.TryAddExact("crop_pumpkin", 1).Succeeded);
            SelectHotbarItem("crop_pumpkin");

            NpcGiftResult giftRes = _bootstrapper.NpcDialoguePanelUI.GiveSelectedHotbarGift();
            yield return null;

            Assert.IsTrue(giftRes.Succeeded, giftRes.ToastMessage);
            Assert.IsTrue(giftRes.IsFavorite);
            Assert.AreEqual(50, _bootstrapper.NpcService.GetSnapshot("npc_ba").FriendshipPoints);
            Assert.AreEqual(0, _bootstrapper.InventoryService.GetItemCount("crop_pumpkin"));

            _input.PressAndRelease(_keyboard.escapeKey);
            yield return null;
            Assert.IsFalse(_bootstrapper.NpcDialoguePanelUI.IsOpen);
            Assert.AreEqual(GameState.Playing, _bootstrapper.GameStateService.CurrentState);
        }

        [UnityTest]
        public IEnumerator RainyDayOnSleep_UpdatesWeatherHud_StartsRainParticles_AndAutoWatersCrops()
        {
            FarmingService farming = _bootstrapper.FarmingService;
            WeatherService weather = _bootstrapper.WeatherService;
            CozyAtmosphereController atmosphere = UnityEngine.Object.FindAnyObjectByType<CozyAtmosphereController>();
            Assert.IsNotNull(farming);
            Assert.IsNotNull(weather);
            Assert.IsNotNull(atmosphere);
            Assert.IsNotNull(_bootstrapper.HudWeatherView);

            var plotCell = new Vector2Int(1, 1);
            Assert.IsTrue(farming.TryTill(plotCell).Succeeded);
            Assert.IsTrue(farming.TryPlant(plotCell, "seed_carrot").Succeeded);
            Assert.IsFalse(farming.GetPlotSnapshot(plotCell).IsWateredToday);

            weather.ForceNextWeather(WeatherType.Rainy);
            string morningMsg = _bootstrapper.PerformSleepAndAutoSave();
            yield return null;

            Assert.AreEqual(WeatherType.Rainy, weather.CurrentWeather);
            Assert.AreEqual("Mưa nhẹ", _bootstrapper.HudWeatherView.DisplayedWeatherText);
            Assert.IsTrue(atmosphere.IsRainActive, "CozyAtmosphere rain ParticleSystem should play during Rainy weather.");
            Assert.IsTrue(farming.GetPlotSnapshot(plotCell).IsWateredToday, "Rainy weather on sleep should auto-water tilled plots.");
            StringAssert.Contains("mưa", morningMsg.ToLowerInvariant());
        }

        [UnityTest]
        public IEnumerator FoodAndChairSecondaryAction_RestoreEnergy_WithoutBlockingLowEnergy()
        {
            EnergyService energy = _bootstrapper.EnergyService;
            InventoryService inv = _bootstrapper.InventoryService;
            Assert.IsNotNull(energy);
            Assert.IsNotNull(_bootstrapper.HudEnergyView);

            energy.ConsumeSoft(80);
            yield return null;
            Assert.AreEqual(20, energy.CurrentEnergy);
            Assert.AreEqual("NL: 20/100", _bootstrapper.HudEnergyView.DisplayedEnergyText);

            // Eat Fish Skewer (+35 Energy)
            Assert.IsTrue(inv.TryAddExact("food_fish_skewer", 1).Succeeded);
            SelectHotbarItem("food_fish_skewer");
            Assert.IsTrue(_bootstrapper.TryRestOrEatWithSecondaryAction());
            yield return null;

            Assert.AreEqual(55, energy.CurrentEnergy);
            Assert.AreEqual(0, inv.GetItemCount("food_fish_skewer"));
            Assert.AreEqual("NL: 55/100", _bootstrapper.HudEnergyView.DisplayedEnergyText);

            // Place Chair and rest near it (+15 Energy), while [E] still cleanly removes/refunds chair
            Assert.IsTrue(inv.TryAddExact("furn_chair", 1).Succeeded);
            int chairSlot = FindHotbarSlot("furn_chair");
            Assert.GreaterOrEqual(chairSlot, 0);
            var chairCell = new Vector2Int(-2, -1);
            Assert.IsTrue(_bootstrapper.PlacementService.TryPlaceFromSlot(chairSlot, chairCell, 0).Succeeded);
            yield return null;

            Vector2 chairCenter = GridCoordinateService.CellToWorldCenter(chairCell);
            yield return MovePlayerNear(chairCenter - new Vector2(0f, 0.9f), _keyboard.wKey);

            // Switch to empty/tool slot before resting so no food triggers
            inv.SelectHotbarSlot(0);
            Assert.IsTrue(_bootstrapper.TryRestOrEatWithSecondaryAction());
            yield return null;
            Assert.AreEqual(70, energy.CurrentEnergy);

            // Press [E] to verify M5 furniture removal compatibility
            _input.PressAndRelease(_keyboard.eKey);
            yield return null;
            Assert.AreEqual(1, inv.GetItemCount("furn_chair"));
        }

        [UnityTest]
        public IEnumerator Mailbox_ClaimsWelcomeSeedOnce_AndGardenLampLightsAtEvening()
        {
            CozyMailboxInteractable mailbox = UnityEngine.Object.FindAnyObjectByType<CozyMailboxInteractable>();
            Assert.IsNotNull(mailbox);
            Assert.IsNotNull(_bootstrapper.MailboxPanelUI);

            yield return MovePlayerNear(new Vector2(-1.15f, 2.55f), _keyboard.wKey);

            _input.PressAndRelease(_keyboard.eKey);
            yield return null;
            Assert.IsTrue(_bootstrapper.MailboxPanelUI.IsOpen);

            Assert.IsTrue(_bootstrapper.MailboxPanelUI.ClaimCurrentAttachment());
            Assert.AreEqual(1, _bootstrapper.InventoryService.GetItemCount("seed_sunflower"));
            Assert.IsFalse(_bootstrapper.MailboxPanelUI.ClaimCurrentAttachment(), "Welcome letter attachment should not claim twice.");

            _input.PressAndRelease(_keyboard.escapeKey);
            yield return null;
            Assert.IsFalse(_bootstrapper.MailboxPanelUI.IsOpen);

            // Place Garden Lamp & verify Point Light2D turns on at evening (>= 17:30)
            Assert.IsTrue(_bootstrapper.InventoryService.TryAddExact("furn_garden_lamp", 1).Succeeded);
            int lampSlot = FindInventorySlot("furn_garden_lamp");
            var lampCell = new Vector2Int(-3, -2);
            Assert.IsTrue(_bootstrapper.PlacementService.TryPlaceFromSlot(lampSlot, lampCell, 0).Succeeded);
            yield return null;

            GardenLampLightController lamp = UnityEngine.Object.FindAnyObjectByType<GardenLampLightController>();
            Assert.IsNotNull(lamp);

            _bootstrapper.GameClock.LoadState(1, 10f);
            lamp.RefreshLight();
            Assert.IsFalse(lamp.IsLit, "Garden lamp should remain off at 10:00 daytime.");

            _bootstrapper.GameClock.LoadState(1, 19.5f);
            lamp.RefreshLight();
            Assert.IsTrue(lamp.IsLit, "Garden lamp Point Light2D should turn on warmly at 19:30.");
        }

        [UnityTest]
        public IEnumerator MeadowFarm_ExpandedPlotsAnimalsNodes_AndPlayerActionVisuals_WorkCleanly()
        {
            FarmingService farming = _bootstrapper.FarmingService;
            Assert.IsNotNull(farming);
            Assert.IsTrue(farming.IsArableCell(new Vector2Int(18, -1)), "Meadow Farm expanded plot (18,-1) should be arable.");
            Assert.IsTrue(farming.TryTill(new Vector2Int(18, -1)).Succeeded);

            Assert.IsNotNull(GameObject.Find("TreeNode_Meadow_01"), "Meadow Farm tree node missing.");
            Assert.IsNotNull(GameObject.Find("RockNode_Meadow_01"), "Meadow Farm rock node missing.");
            Assert.IsNotNull(GameObject.Find("chicken_meadow_1"), "Meadow Farm chicken missing.");
            Assert.IsNotNull(GameObject.Find("Signpost_Meadow"), "Meadow Farm signpost missing.");

            PlayerActionVisualController visuals = _motor.GetComponent<PlayerActionVisualController>();
            Assert.IsNotNull(visuals, "Player.prefab should include PlayerActionVisualController.");
            visuals.TriggerToolSwing(ToolType.Axe);
            yield return null;
            Assert.IsTrue(visuals.IsSwingingTool, "Tool swing visual coroutine should activate cleanly.");
        }

        [UnityTest]
        public IEnumerator HudMiniMap_TracksPlayerPin_AndOpensFullMapOnButtonClickOrShortcut()
        {
            HudMiniMapView miniMap = _bootstrapper.HudMiniMapView;
            Assert.IsNotNull(miniMap, "HudMiniMapView should be wired on GameBootstrapper.");
            Assert.IsTrue(miniMap.IsVisible);
            Assert.IsNotNull(_bootstrapper.MapPanelUI);

            Vector2 homePin = miniMap.PlayerPinAnchoredPos;
            yield return MovePlayerNear(new Vector2(18f, 2f), _keyboard.dKey);
            yield return null;

            Vector2 meadowPin = miniMap.PlayerPinAnchoredPos;
            Assert.Greater(meadowPin.x, homePin.x + 25f, "MiniMap player pin should move right when player moves to Meadow Farm.");
            StringAssert.Contains("Meadow Farm", miniMap.DisplayedAreaText);

            Assert.IsFalse(_bootstrapper.MapPanelUI.IsOpen);
            miniMap.OpenMapButton.onClick.Invoke();
            yield return null;

            Assert.IsTrue(_bootstrapper.MapPanelUI.IsOpen, "Clicking HudMiniMap icon/button must open full MapPanel [M].");
            Assert.AreEqual(GameState.PanelOpen, _bootstrapper.GameStateService.CurrentState);

            _input.PressAndRelease(_keyboard.mKey);
            yield return null;
            Assert.IsFalse(_bootstrapper.MapPanelUI.IsOpen);
            Assert.AreEqual(GameState.Playing, _bootstrapper.GameStateService.CurrentState);
        }

        private int FindHotbarSlot(string itemId)
        {
            for (int i = 0; i < _bootstrapper.InventoryService.HotbarSize; i++)
            {
                InventorySlotState slot = _bootstrapper.InventoryService.GetSlot(i);
                if (!slot.IsEmpty && string.Equals(slot.ItemId, itemId, StringComparison.Ordinal))
                {
                    return i;
                }
            }
            return -1;
        }

        private int FindInventorySlot(string itemId)
        {
            for (int i = 0; i < _bootstrapper.InventoryService.SlotCount; i++)
            {
                InventorySlotState slot = _bootstrapper.InventoryService.GetSlot(i);
                if (!slot.IsEmpty && string.Equals(slot.ItemId, itemId, StringComparison.Ordinal))
                {
                    return i;
                }
            }
            return -1;
        }

        private void SelectHotbarItem(string itemId)
        {
            int slot = FindHotbarSlot(itemId);
            Assert.GreaterOrEqual(slot, 0, $"Expected '{itemId}' in Hotbar slots 0..5.");
            Assert.IsTrue(_bootstrapper.InventoryService.SelectHotbarSlot(slot));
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
