using System;
using System.IO;
using DreamIsland.Economy;
using DreamIsland.Editor;
using DreamIsland.Farming;
using DreamIsland.Inventory;
using DreamIsland.Player;
using DreamIsland.Save;
using DreamIsland.Social;
using DreamIsland.TimeSystem;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace DreamIsland.Tests.EditMode
{
    public class CozyLivingDomainTests
    {
        private string _tempDir;

        [SetUp]
        public void SetUp()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "DreamIsland_CozyEditTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
        }

        [TearDown]
        public void TearDown()
        {
            if (!string.IsNullOrEmpty(_tempDir) && Directory.Exists(_tempDir))
            {
                Directory.Delete(_tempDir, recursive: true);
            }
        }

        [Test]
        public void WeatherService_GuaranteesSunnyDaysOneAndTwo_AndWatersPlotsWhenRainy()
        {
            var weather = new WeatherService(seed: 123);
            Assert.AreEqual(WeatherType.Sunny, weather.AdvanceDay(1));
            Assert.AreEqual(WeatherType.Sunny, weather.AdvanceDay(2));

            CropDatabase cropDb = AssetDatabase.LoadAssetAtPath<CropDatabase>(M3SceneAndAssetBuilder.CropDatabasePath);
            ItemDatabase itemDb = AssetDatabase.LoadAssetAtPath<ItemDatabase>(M2SceneAndAssetBuilder.ItemDatabasePath);
            Assert.IsNotNull(cropDb);
            Assert.IsNotNull(itemDb);

            var inv = new InventoryService(itemDb, 12, 6);
            inv.TryAddExact("seed_carrot", 2);
            var c1 = new Vector2Int(1, 1);
            var c2 = new Vector2Int(2, 1);
            var c3 = new Vector2Int(3, 1);
            var farming = new FarmingService(cropDb, inv, new[] { c1, c2, c3 });

            Assert.IsTrue(farming.TryTill(c1).Succeeded);
            Assert.IsTrue(farming.TryTill(c2).Succeeded);
            Assert.IsTrue(farming.TryPlant(c2, "seed_carrot").Succeeded);

            weather.ForceNextWeather(WeatherType.Rainy);
            Assert.AreEqual(WeatherType.Rainy, weather.AdvanceDay(3));

            int watered = farming.WaterAllTilledPlots();
            Assert.AreEqual(2, watered);
            Assert.IsTrue(farming.GetPlotSnapshot(c1).IsWateredToday);
            Assert.IsTrue(farming.GetPlotSnapshot(c2).IsWateredToday);
            Assert.IsFalse(farming.GetPlotSnapshot(c3).IsWateredToday);
        }

        [Test]
        public void EnergyService_SoftConsumesNeverBlocks_AndRestoresCleanly()
        {
            var energy = new EnergyService(maxEnergy: 100, initialEnergy: 30);
            Assert.IsTrue(energy.ConsumeSoft(20));
            Assert.AreEqual(10, energy.CurrentEnergy);

            // Clamps smoothly at 0 without throwing or negative energy
            Assert.IsTrue(energy.ConsumeSoft(25));
            Assert.AreEqual(0, energy.CurrentEnergy);
            Assert.IsFalse(energy.ConsumeSoft(2));

            Assert.AreEqual(35, energy.Restore(35));
            Assert.AreEqual(35, energy.CurrentEnergy);

            energy.RestoreFull();
            Assert.AreEqual(100, energy.CurrentEnergy);
        }

        [Test]
        public void NpcService_TalkAndGiftLimits_AwardCorrectPoints_AndResetNextDay()
        {
            NpcDatabase npcDb = AssetDatabase.LoadAssetAtPath<NpcDatabase>(CozyLivingBuilder.NpcDatabasePath);
            ItemDatabase itemDb = AssetDatabase.LoadAssetAtPath<ItemDatabase>(M2SceneAndAssetBuilder.ItemDatabasePath);
            Assert.IsNotNull(npcDb);
            Assert.IsNotNull(itemDb);

            var inv = new InventoryService(itemDb, 12, 6);
            inv.TryAddExact("tool_axe", 1);
            inv.TryAddExact("crop_carrot", 1);
            inv.TryAddExact("crop_pumpkin", 1);

            var npcs = new NpcService(npcDb, itemDb, inv);

            NpcTalkResult t1 = npcs.Talk("npc_ba", 8.5f, WeatherType.Sunny);
            Assert.IsTrue(t1.GrantedTalkBonus);
            Assert.AreEqual(10, t1.FriendshipPoints);

            // Second talk same day does not double-grant points
            NpcTalkResult t2 = npcs.Talk("npc_ba", 14.0f, WeatherType.Sunny);
            Assert.IsFalse(t2.GrantedTalkBonus);
            Assert.AreEqual(10, t2.FriendshipPoints);

            // Tool cannot be gifted
            Assert.IsFalse(npcs.TryGiveSelectedGift("npc_ba", 0).Succeeded);

            // Normal item grants +25
            NpcGiftResult g1 = npcs.TryGiveSelectedGift("npc_ba", 1);
            Assert.IsTrue(g1.Succeeded);
            Assert.IsFalse(g1.IsFavorite);
            Assert.AreEqual(35, g1.TotalPoints);

            // Second gift same day blocked
            Assert.IsFalse(npcs.TryGiveSelectedGift("npc_ba", 2).Succeeded);
            Assert.AreEqual(1, inv.GetItemCount("crop_pumpkin"));

            // Next day resets daily talk & gift limits; pumpkin is Bác Ba's favorite (+40)
            npcs.AdvanceDay();
            NpcGiftResult gFav = npcs.TryGiveSelectedGift("npc_ba", 2);
            Assert.IsTrue(gFav.Succeeded);
            Assert.IsTrue(gFav.IsFavorite);
            Assert.AreEqual(75, gFav.TotalPoints);
        }

        [Test]
        public void MailboxAndSaveService_SingleClaimAndSaveLoadRoundTrip_PreserveCozyState()
        {
            NpcDatabase npcDb = AssetDatabase.LoadAssetAtPath<NpcDatabase>(CozyLivingBuilder.NpcDatabasePath);
            ItemDatabase itemDb = AssetDatabase.LoadAssetAtPath<ItemDatabase>(M2SceneAndAssetBuilder.ItemDatabasePath);
            Assert.IsNotNull(npcDb);
            Assert.IsNotNull(itemDb);

            var inv = new InventoryService(itemDb, 12, 6);
            inv.TryAddExact("crop_sunflower", 1);
            var clock = new GameClock(startDay: 3, startHour: 14f, endOfDayHour: 24, secondsPerGameDay: 60f);
            var weather = new WeatherService(seed: 10, initialWeather: WeatherType.Rainy);
            var energy = new EnergyService(100, 42);
            var npcSvc = new NpcService(npcDb, itemDb, inv);
            npcSvc.Talk("npc_may", 14f, WeatherType.Rainy);
            npcSvc.TryGiveSelectedGift("npc_may", 0); // +40 fav -> 50

            var mailbox = new MailboxService(inv);
            Assert.AreEqual(1, mailbox.UnreadCount);
            Assert.IsTrue(mailbox.TryClaimAttachment("mail_welcome_day1", out _));
            Assert.IsFalse(mailbox.TryClaimAttachment("mail_welcome_day1", out _));
            Assert.AreEqual(1, inv.GetItemCount("seed_sunflower"));
            Assert.AreEqual(0, mailbox.UnreadCount);

            string savePath = Path.Combine(_tempDir, "cozy_save.json");
            var repo = new JsonSaveRepository(savePath);
            Vector2 pos = new Vector2(1.5f, -2.5f);
            var save = new SaveService(repo, inv, () => pos, p => pos = p, clock);
            save.BindCozyLivingServices(weather, energy, npcSvc, mailbox);
            Assert.IsTrue(save.SaveGame(out string saveMsg), saveMsg);

            // Mutate before loading
            weather.LoadWeather(WeatherType.Sunny);
            energy.LoadEnergy(100);
            npcSvc.LoadStates(Array.Empty<NpcRuntimeState>());
            mailbox.LoadState(Array.Empty<string>(), Array.Empty<string>());

            Assert.IsTrue(save.LoadGame(out string loadMsg), loadMsg);
            Assert.AreEqual(WeatherType.Rainy, weather.CurrentWeather);
            Assert.AreEqual(42, energy.CurrentEnergy);
            NpcRuntimeState mayLoaded = npcSvc.GetSnapshot("npc_may");
            Assert.AreEqual(50, mayLoaded.FriendshipPoints);
            Assert.IsTrue(mayLoaded.TalkedToday);
            Assert.IsTrue(mayLoaded.GiftedToday);
            Assert.IsTrue(mailbox.IsRead("mail_welcome_day1"));
            Assert.IsTrue(mailbox.IsGiftClaimed("mail_welcome_day1"));
        }
    }
}
