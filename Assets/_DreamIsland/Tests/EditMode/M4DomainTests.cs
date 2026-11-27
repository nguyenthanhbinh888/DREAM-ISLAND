using System;
using System.Collections.Generic;
using System.IO;
using DreamIsland.Economy;
using DreamIsland.Editor;
using DreamIsland.Farming;
using DreamIsland.Inventory;
using DreamIsland.Quest;
using DreamIsland.Save;
using DreamIsland.TimeSystem;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace DreamIsland.Tests.EditMode
{
    public class M4DomainTests
    {
        private string _tempSaveDir;

        [SetUp]
        public void SetUp()
        {
            _tempSaveDir = Path.Combine(Path.GetTempPath(), "DreamIsland_M4Tests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempSaveDir);
        }

        [TearDown]
        public void TearDown()
        {
            if (!string.IsNullOrEmpty(_tempSaveDir) && Directory.Exists(_tempSaveDir))
            {
                Directory.Delete(_tempSaveDir, recursive: true);
            }
        }

        [Test]
        public void ShopCatalog_And_QuestDatabase_AreValidWithSixOrderedQuests()
        {
            ItemDatabase itemDb = AssetDatabase.LoadAssetAtPath<ItemDatabase>(M2SceneAndAssetBuilder.ItemDatabasePath);
            ShopCatalogDefinition shopCatalog = AssetDatabase.LoadAssetAtPath<ShopCatalogDefinition>(M4SceneAndAssetBuilder.ShopCatalogPath);
            QuestDatabase questDb = AssetDatabase.LoadAssetAtPath<QuestDatabase>(M4SceneAndAssetBuilder.QuestDatabasePath);

            Assert.IsNotNull(itemDb);
            Assert.IsNotNull(shopCatalog);
            Assert.IsNotNull(questDb);

            Assert.That(shopCatalog.Validate(itemDb), Is.Empty);
            Assert.That(questDb.Validate(itemDb), Is.Empty);
            Assert.That(questDb.Quests.Count, Is.GreaterThanOrEqualTo(6));

            string[] expectedQuestIds =
            {
                "q01_gather_resources",
                "q02_prepare_and_plant",
                "q03_water_and_harvest",
                "q04_market_trade",
                "q05_decorate_island",
                "q06_unlock_meadow"
            };

            for (int i = 0; i < expectedQuestIds.Length; i++)
            {
                Assert.That(questDb.Quests[i].QuestId, Is.EqualTo(expectedQuestIds[i]));
            }
        }

        [Test]
        public void QA044_EconomyService_StartsAt50Gold_NeverNegative_AndFiresEventAfterCommit()
        {
            var economy = new EconomyService();
            Assert.That(economy.Gold, Is.EqualTo(50));

            int observedEventGold = -1;
            int eventCount = 0;
            economy.CurrencyChanged += g =>
            {
                observedEventGold = economy.Gold; // must already match committed state
                Assert.That(g, Is.EqualTo(observedEventGold));
                eventCount++;
            };

            Assert.IsFalse(economy.TrySpendGold(60));
            Assert.IsFalse(economy.TrySpendGold(0));
            Assert.IsFalse(economy.TrySpendGold(-10));
            Assert.That(economy.Gold, Is.EqualTo(50));
            Assert.That(eventCount, Is.EqualTo(0));

            Assert.IsTrue(economy.TrySpendGold(20));
            Assert.That(economy.Gold, Is.EqualTo(30));
            Assert.That(observedEventGold, Is.EqualTo(30));
            Assert.That(eventCount, Is.EqualTo(1));

            Assert.IsFalse(economy.TryAddGold(0));
            Assert.IsFalse(economy.TryAddGold(-5));
            Assert.IsTrue(economy.TryAddGold(45));
            Assert.That(economy.Gold, Is.EqualTo(75));
            Assert.That(eventCount, Is.EqualTo(2));
        }

        [Test]
        public void QA040_to_QA044_ShopService_BuyAndSell_AreAtomicAcrossGoldStockAndInventory()
        {
            var itemCatalog = CreateStandardItemCatalog();
            var inv = new InventoryService(itemCatalog, slotCount: 2, hotbarSize: 2);
            var economy = new EconomyService(25);
            var shopCatalog = new InMemoryShopCatalog();
            shopCatalog.Register("seed_carrot", 5, maxStock: -1);
            shopCatalog.Register("seed_tomato", 10, maxStock: 2);

            var shop = new ShopService(shopCatalog, itemCatalog, inv, economy);

            // QA-040: Sufficient gold succeeds atomically
            ShopTransactionResult buyCarrot = shop.Buy("seed_carrot", 2);
            Assert.IsTrue(buyCarrot.Succeeded);
            Assert.That(economy.Gold, Is.EqualTo(15));
            Assert.That(inv.GetItemCount("seed_carrot"), Is.EqualTo(2));

            // Insufficient stock rejects without deducting Gold (ROADMAP test requirement)
            Assert.IsTrue(shop.Buy("seed_tomato", 1).Succeeded); // stock 2 -> 1, gold 15 -> 5
            Assert.That(economy.Gold, Is.EqualTo(5));
            ShopTransactionResult overStock = shop.Buy("seed_tomato", 2);
            Assert.IsFalse(overStock.Succeeded);
            Assert.That(overStock.FailureReason, Is.EqualTo(ShopTransactionFailure.InsufficientStock));
            Assert.That(economy.Gold, Is.EqualTo(5));
            Assert.That(shop.GetRemainingStock("seed_tomato"), Is.EqualTo(1));

            // QA-041: Insufficient gold rejects cleanly
            ShopTransactionResult tooPoor = shop.Buy("seed_tomato", 1);
            Assert.IsFalse(tooPoor.Succeeded);
            Assert.That(tooPoor.FailureReason, Is.EqualTo(ShopTransactionFailure.InsufficientGold));
            Assert.That(economy.Gold, Is.EqualTo(5));
            Assert.That(inv.GetItemCount("seed_tomato"), Is.EqualTo(1));

            // QA-043: Full inventory blocks buy even with plenty of Gold
            economy.TryAddGold(100);
            Assert.IsTrue(inv.AddItem("seed_tomato", 98).Succeeded); // fills slot 1 to maxStack (99), slot 0 holds seed_carrot
            int goldBeforeFull = economy.Gold;
            ShopTransactionResult fullBuy = shop.Buy("seed_tomato", 1);
            Assert.IsFalse(fullBuy.Succeeded);
            Assert.That(fullBuy.FailureReason, Is.EqualTo(ShopTransactionFailure.InventoryFull));
            Assert.That(economy.Gold, Is.EqualTo(goldBeforeFull));
            Assert.That(shop.GetRemainingStock("seed_tomato"), Is.EqualTo(1));

            // QA-042 & QA-044: Sell item grants Gold & refuses non-sellable tools
            inv.Clear();
            inv.AddItem("tool_axe", 1);
            inv.AddItem("crop_carrot", 2);

            ShopTransactionResult sellTool = shop.SellItem("tool_axe", 1);
            Assert.IsFalse(sellTool.Succeeded);
            Assert.That(sellTool.FailureReason, Is.EqualTo(ShopTransactionFailure.NotSellable));
            Assert.That(inv.GetItemCount("tool_axe"), Is.EqualTo(1));

            int goldBeforeSell = economy.Gold;
            ShopTransactionResult sellCrop = shop.SellItem("crop_carrot", 2);
            Assert.IsTrue(sellCrop.Succeeded);
            Assert.That(inv.GetItemCount("crop_carrot"), Is.EqualTo(0));
            Assert.That(economy.Gold, Is.EqualTo(goldBeforeSell + 30));
        }

        [Test]
        public void QA060_QA061_QA062_QuestService_DeduplicatesEvents_ProtectsInventory_AndBlocksDoubleClaim()
        {
            var itemCatalog = CreateStandardItemCatalog();
            var inv = new InventoryService(itemCatalog, slotCount: 2, hotbarSize: 2);
            var economy = new EconomyService(50);
            var questCatalog = BuildStandardSixQuestsCatalog();
            var questService = new QuestService(questCatalog, economy, inv, itemCatalog);

            // QA-060 + QA-061: Deduplicate identical eventId
            Assert.IsTrue(questService.RecordEvent(QuestObjectiveType.GatherItem, "res_wood", 1, "gather_tree_1_1"));
            Assert.IsFalse(questService.RecordEvent(QuestObjectiveType.GatherItem, "res_wood", 1, "gather_tree_1_1"));
            Assert.That(questService.GetQuestSnapshot("q01_gather_resources").ProgressCounts[0], Is.EqualTo(1));

            // Finish Q01 objectives
            Assert.IsTrue(questService.RecordEvent(QuestObjectiveType.GatherItem, "res_wood", 1, "gather_tree_1_2"));
            Assert.IsTrue(questService.RecordEvent(QuestObjectiveType.GatherItem, "res_stone", 2, "gather_rock_1_1"));
            Assert.That(questService.GetQuestSnapshot("q01_gather_resources").Status, Is.EqualTo(QuestStatus.ReadyToClaim));

            // Full inventory protects item reward atomically
            inv.AddItem("res_wood", 99);
            inv.AddItem("res_stone", 99);
            QuestClaimResult fullClaim = questService.ClaimReward("q01_gather_resources");
            Assert.IsFalse(fullClaim.Succeeded);
            Assert.That(fullClaim.FailureReason, Is.EqualTo(QuestClaimFailure.InventoryFull));
            Assert.That(questService.GetQuestSnapshot("q01_gather_resources").Status, Is.EqualTo(QuestStatus.ReadyToClaim));
            Assert.That(economy.Gold, Is.EqualTo(50));

            // Clear slot, claim once (QA-062), then verify second claim blocked
            inv.RemoveFromSlot(1, 99);
            QuestClaimResult claimOnce = questService.ClaimReward("q01_gather_resources");
            Assert.IsTrue(claimOnce.Succeeded);
            Assert.That(economy.Gold, Is.EqualTo(75));
            Assert.That(inv.GetItemCount("seed_carrot"), Is.EqualTo(2));
            Assert.That(questService.GetQuestSnapshot("q01_gather_resources").Status, Is.EqualTo(QuestStatus.Claimed));
            Assert.That(questService.GetQuestSnapshot("q02_prepare_and_plant").Status, Is.EqualTo(QuestStatus.Active));

            QuestClaimResult claimTwice = questService.ClaimReward("q01_gather_resources");
            Assert.IsFalse(claimTwice.Succeeded);
            Assert.That(claimTwice.FailureReason, Is.EqualTo(QuestClaimFailure.AlreadyClaimed));
            Assert.That(economy.Gold, Is.EqualTo(75));
            Assert.That(inv.GetItemCount("seed_carrot"), Is.EqualTo(2));
        }

        [Test]
        public void QA063_QA064_FullSixQuestChain_AndSaveLoadPersistence_WorkWithoutSoftLock()
        {
            var itemCatalog = CreateStandardItemCatalog();
            var invA = new InventoryService(itemCatalog, slotCount: 12, hotbarSize: 6);
            var economyA = new EconomyService(50);
            var questCatalog = BuildStandardSixQuestsCatalog();
            var questsA = new QuestService(questCatalog, economyA, invA, itemCatalog);
            var clockA = new GameClock();
            var cropCatalog = new InMemoryCropCatalog();
            var farmingA = new FarmingService(cropCatalog, invA, new[] { new Vector2Int(1, 0) });

            string savePath = Path.Combine(_tempSaveDir, "m4_quest_save.json");
            var repo = new JsonSaveRepository(savePath);
            var saveA = new SaveService(repo, invA, () => Vector2.zero, _ => { }, clockA, farmingA, economyA, questsA);

            // Q01 -> Q02
            questsA.RecordEvent(QuestObjectiveType.GatherItem, "res_wood", 2, "q01_w");
            questsA.RecordEvent(QuestObjectiveType.GatherItem, "res_stone", 2, "q01_s");
            Assert.IsTrue(questsA.ClaimReward("q01_gather_resources").Succeeded); // Gold 75
            questsA.RecordEvent(QuestObjectiveType.TillPlot, "", 1, "q02_t");
            questsA.RecordEvent(QuestObjectiveType.PlantSeed, "crop_carrot", 1, "q02_p");
            Assert.IsTrue(questsA.ClaimReward("q02_prepare_and_plant").Succeeded); // Gold 95

            // Partially advance Q03, save mid-chain (QA-063)
            questsA.RecordEvent(QuestObjectiveType.WaterPlot, "", 1, "q03_w");
            Assert.That(questsA.GetQuestSnapshot("q03_water_and_harvest").ProgressCounts[0], Is.EqualTo(1));
            Assert.IsTrue(saveA.SaveGame(out _));

            // Finish remaining Q03..Q06 on session A
            questsA.RecordEvent(QuestObjectiveType.HarvestCrop, "crop_carrot", 1, "q03_h");
            Assert.IsTrue(questsA.ClaimReward("q03_water_and_harvest").Succeeded); // Gold 125
            questsA.RecordEvent(QuestObjectiveType.SellItem, "crop_carrot", 1, "q04_s");
            questsA.RecordEvent(QuestObjectiveType.BuyItem, "seed_tomato", 1, "q04_b");
            Assert.IsTrue(questsA.ClaimReward("q04_market_trade").Succeeded); // Gold 165
            questsA.RecordEvent(QuestObjectiveType.PlaceDecoration, "furn_chair", 1, "q05_d");
            Assert.IsTrue(questsA.ClaimReward("q05_decorate_island").Succeeded); // Gold 215
            questsA.RecordEvent(QuestObjectiveType.UnlockArea, "meadow_farm", 1, "q06_u");
            Assert.IsTrue(questsA.ClaimReward("q06_unlock_meadow").Succeeded); // Gold 315

            // Load mid-chain snapshot into fresh session B -> restores exact Gold, Quest states, and dedup keys
            var invB = new InventoryService(itemCatalog, slotCount: 12, hotbarSize: 6);
            var economyB = new EconomyService(0);
            var questsB = new QuestService(questCatalog, economyB, invB, itemCatalog);
            var clockB = new GameClock();
            var farmingB = new FarmingService(cropCatalog, invB, new[] { new Vector2Int(1, 0) });
            var saveB = new SaveService(repo, invB, () => Vector2.zero, _ => { }, clockB, farmingB, economyB, questsB);

            Assert.IsTrue(saveB.LoadGame(out _));
            Assert.That(economyB.Gold, Is.EqualTo(95));
            Assert.That(questsB.GetQuestSnapshot("q01_gather_resources").Status, Is.EqualTo(QuestStatus.Claimed));
            Assert.That(questsB.GetQuestSnapshot("q02_prepare_and_plant").Status, Is.EqualTo(QuestStatus.Claimed));
            QuestRuntimeState q3B = questsB.GetQuestSnapshot("q03_water_and_harvest");
            Assert.That(q3B.Status, Is.EqualTo(QuestStatus.Active));
            Assert.That(q3B.ProgressCounts[0], Is.EqualTo(1));
            Assert.That(q3B.ProgressCounts[1], Is.EqualTo(0));
            Assert.That(questsB.GetQuestSnapshot("q04_market_trade").Status, Is.EqualTo(QuestStatus.Locked));

            // Dedup preserved across load: replaying "q03_w" must not double-count
            Assert.IsFalse(questsB.RecordEvent(QuestObjectiveType.WaterPlot, "", 1, "q03_w"));
        }

        private static InMemoryItemCatalog CreateStandardItemCatalog()
        {
            var c = new InMemoryItemCatalog();
            c.Register(new ItemCatalogInfo("tool_axe", "Rìu gỗ", ItemCategory.Tool, ToolType.Axe, 1, 0, 0, false));
            c.Register(new ItemCatalogInfo("res_wood", "Gỗ", ItemCategory.Resource, ToolType.None, 99, 0, 2, true));
            c.Register(new ItemCatalogInfo("res_stone", "Đá", ItemCategory.Resource, ToolType.None, 99, 0, 2, true));
            c.Register(new ItemCatalogInfo("seed_carrot", "Hạt cà rốt", ItemCategory.Seed, ToolType.None, 99, 5, 2, true));
            c.Register(new ItemCatalogInfo("seed_tomato", "Hạt cà chua", ItemCategory.Seed, ToolType.None, 99, 10, 5, true));
            c.Register(new ItemCatalogInfo("crop_carrot", "Cà rốt", ItemCategory.Crop, ToolType.None, 99, 0, 15, true));
            return c;
        }

        private static InMemoryQuestCatalog BuildStandardSixQuestsCatalog()
        {
            var q = new InMemoryQuestCatalog();
            q.Register(new QuestCatalogInfo("q01_gather_resources", "Bước đầu", "", "", new[]
            {
                new QuestObjectiveDefinition { description = "Gỗ", objectiveType = QuestObjectiveType.GatherItem, targetId = "res_wood", requiredCount = 2 },
                new QuestObjectiveDefinition { description = "Đá", objectiveType = QuestObjectiveType.GatherItem, targetId = "res_stone", requiredCount = 2 }
            }, 25, "seed_carrot", 2));
            q.Register(new QuestCatalogInfo("q02_prepare_and_plant", "Chuẩn bị", "", "q01_gather_resources", new[]
            {
                new QuestObjectiveDefinition { description = "Cuốc", objectiveType = QuestObjectiveType.TillPlot, targetId = "", requiredCount = 1 },
                new QuestObjectiveDefinition { description = "Gieo", objectiveType = QuestObjectiveType.PlantSeed, targetId = "", requiredCount = 1 }
            }, 20));
            q.Register(new QuestCatalogInfo("q03_water_and_harvest", "Thu hoạch", "", "q02_prepare_and_plant", new[]
            {
                new QuestObjectiveDefinition { description = "Tưới", objectiveType = QuestObjectiveType.WaterPlot, targetId = "", requiredCount = 1 },
                new QuestObjectiveDefinition { description = "Thu hoạch", objectiveType = QuestObjectiveType.HarvestCrop, targetId = "", requiredCount = 1 }
            }, 30, "seed_tomato", 1));
            q.Register(new QuestCatalogInfo("q04_market_trade", "Giao thương", "", "q03_water_and_harvest", new[]
            {
                new QuestObjectiveDefinition { description = "Bán", objectiveType = QuestObjectiveType.SellItem, targetId = "", requiredCount = 1 },
                new QuestObjectiveDefinition { description = "Mua", objectiveType = QuestObjectiveType.BuyItem, targetId = "", requiredCount = 1 }
            }, 40));
            q.Register(new QuestCatalogInfo("q05_decorate_island", "Trang trí", "", "q04_market_trade", new[]
            {
                new QuestObjectiveDefinition { description = "Đặt đồ", objectiveType = QuestObjectiveType.PlaceDecoration, targetId = "", requiredCount = 1 }
            }, 50));
            q.Register(new QuestCatalogInfo("q06_unlock_meadow", "Mở rộng", "", "q05_decorate_island", new[]
            {
                new QuestObjectiveDefinition { description = "Mở Meadow", objectiveType = QuestObjectiveType.UnlockArea, targetId = "meadow_farm", requiredCount = 1 }
            }, 100));
            return q;
        }
    }
}
