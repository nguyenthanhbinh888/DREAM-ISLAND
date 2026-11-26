using System;
using System.Collections.Generic;
using System.IO;
using DreamIsland.Editor;
using DreamIsland.Farming;
using DreamIsland.Inventory;
using DreamIsland.Save;
using DreamIsland.TimeSystem;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace DreamIsland.Tests.EditMode
{
    public class M3DomainTests
    {
        private string _tempSaveDir;

        [SetUp]
        public void SetUp()
        {
            _tempSaveDir = Path.Combine(Path.GetTempPath(), "DreamIsland_M3Tests_" + Guid.NewGuid().ToString("N"));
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
        public void CropDatabase_HasThreeRequiredM3CropsWithValidStageSprites()
        {
            ItemDatabase itemDb = AssetDatabase.LoadAssetAtPath<ItemDatabase>(M2SceneAndAssetBuilder.ItemDatabasePath);
            CropDatabase cropDb = AssetDatabase.LoadAssetAtPath<CropDatabase>(M3SceneAndAssetBuilder.CropDatabasePath);

            Assert.IsNotNull(itemDb);
            Assert.IsNotNull(cropDb);

            List<string> errors = cropDb.Validate(itemDb);
            Assert.That(errors, Is.Empty, string.Join("\n", errors));

            string[] requiredCrops = { "crop_carrot", "crop_tomato", "crop_strawberry" };
            foreach (string cropId in requiredCrops)
            {
                Assert.IsTrue(cropDb.TryGetDefinition(cropId, out CropDefinition def), $"Missing {cropId}");
                Assert.That(def.StageSprites.Length, Is.GreaterThanOrEqualTo(4));
            }
        }

        [Test]
        public void GameClock_AdvancesTime_StopsAtEndOfDay_AndResetsOnSleep()
        {
            var clock = new GameClock(startDay: 1, startHour: 6f, endOfDayHour: 24, secondsPerGameDay: 180f);

            // 90s out of 180s = half of 18-hour span (6:00 -> 15:00)
            clock.AdvanceSeconds(90f);
            Assert.That(clock.CurrentDay, Is.EqualTo(1));
            Assert.That(clock.DisplayHour, Is.EqualTo(15));
            Assert.That(clock.DisplayMinute, Is.EqualTo(0));

            clock.AdvanceSeconds(500f);
            Assert.IsTrue(clock.IsEndOfDay);
            Assert.That(clock.DisplayHour, Is.EqualTo(24));

            clock.SleepToNextDay();
            Assert.That(clock.CurrentDay, Is.EqualTo(2));
            Assert.That(clock.DisplayHour, Is.EqualTo(6));
            Assert.That(clock.DisplayMinute, Is.EqualTo(0));
            Assert.IsFalse(clock.IsEndOfDay);
        }

        [Test]
        public void QA030_QA031_FarmingService_RejectsInvalidAndUntilledPlots_AndDeductsOneSeed()
        {
            var (inv, farming) = CreateTestFarmingContext();
            var arableCell = new Vector2Int(1, 0);
            var invalidCell = new Vector2Int(99, 99);

            // Invalid cell
            PlotActionResult invalidTill = farming.TryTill(invalidCell);
            Assert.IsFalse(invalidTill.Succeeded);
            Assert.That(invalidTill.FailureReason, Is.EqualTo(PlotFailureReason.NotArable));

            PlotActionResult invalidPlant = farming.TryPlant(invalidCell, "seed_carrot");
            Assert.IsFalse(invalidPlant.Succeeded);
            Assert.That(invalidPlant.FailureReason, Is.EqualTo(PlotFailureReason.NotArable));

            // Arable cell not tilled yet must fail without deducting seed
            PlotActionResult untilledPlant = farming.TryPlant(arableCell, "seed_carrot");
            Assert.IsFalse(untilledPlant.Succeeded);
            Assert.That(untilledPlant.FailureReason, Is.EqualTo(PlotFailureReason.NotTilled));
            Assert.That(inv.GetItemCount("seed_carrot"), Is.EqualTo(3));

            // Till -> Plant deducts strictly 1 seed
            Assert.IsTrue(farming.TryTill(arableCell).Succeeded);
            Assert.IsTrue(farming.TryPlant(arableCell, "seed_carrot").Succeeded);
            Assert.That(inv.GetItemCount("seed_carrot"), Is.EqualTo(2));
            Assert.That(farming.GetPlotSnapshot(arableCell).Stage, Is.EqualTo(PlotStage.Planted));
        }

        [Test]
        public void QA032_QA033_FarmingService_GrowsOnlyWhenWatered_AndClearsWaterDaily()
        {
            var (_, farming) = CreateTestFarmingContext();
            var cell = new Vector2Int(1, 0);

            farming.TryTill(cell);
            farming.TryPlant(cell, "seed_carrot"); // growthDays = 2

            // Day without watering must not grow
            farming.AdvanceDay();
            CropPlotState day2Dry = farming.GetPlotSnapshot(cell);
            Assert.That(day2Dry.DaysGrown, Is.EqualTo(0));
            Assert.That(day2Dry.Stage, Is.EqualTo(PlotStage.Planted));

            // Water Day 2 -> Sleep -> Growing (1/2) and water cleared
            Assert.IsTrue(farming.TryWater(cell).Succeeded);
            Assert.IsTrue(farming.GetPlotSnapshot(cell).IsWateredToday);

            farming.AdvanceDay();
            CropPlotState day3State = farming.GetPlotSnapshot(cell);
            Assert.That(day3State.DaysGrown, Is.EqualTo(1));
            Assert.That(day3State.Stage, Is.EqualTo(PlotStage.Growing));
            Assert.IsFalse(day3State.IsWateredToday);

            // Water Day 3 -> Sleep -> Mature (2/2)
            Assert.IsTrue(farming.TryWater(cell).Succeeded);
            farming.AdvanceDay();
            CropPlotState day4State = farming.GetPlotSnapshot(cell);
            Assert.That(day4State.DaysGrown, Is.EqualTo(2));
            Assert.That(day4State.Stage, Is.EqualTo(PlotStage.Mature));
        }

        [Test]
        public void QA034_QA035_FarmingService_HarvestsOnceOnlyWhenMature_AndProtectsFullInventory()
        {
            var (inv, farming) = CreateTestFarmingContext();
            var cell = new Vector2Int(1, 0);

            farming.TryTill(cell);
            farming.TryPlant(cell, "seed_carrot");

            // Not mature cannot harvest
            PlotActionResult earlyHarvest = farming.TryHarvest(cell);
            Assert.IsFalse(earlyHarvest.Succeeded);
            Assert.That(earlyHarvest.FailureReason, Is.EqualTo(PlotFailureReason.NotMature));

            for (int d = 0; d < 2; d++)
            {
                farming.TryWater(cell);
                farming.AdvanceDay();
            }
            Assert.That(farming.GetPlotSnapshot(cell).Stage, Is.EqualTo(PlotStage.Mature));

            // Fill remaining inventory slots so carrot cannot fit
            for (int i = 0; i < inv.SlotCount; i++)
            {
                if (inv.GetSlot(i).IsEmpty)
                {
                    inv.AddItem("res_wood", 99);
                }
            }

            PlotActionResult blockedHarvest = farming.TryHarvest(cell);
            Assert.IsFalse(blockedHarvest.Succeeded);
            Assert.That(blockedHarvest.FailureReason, Is.EqualTo(PlotFailureReason.InventoryFull));
            Assert.That(farming.GetPlotSnapshot(cell).Stage, Is.EqualTo(PlotStage.Mature));

            // Free 1 slot -> Harvest succeeds once and double-harvest fails cleanly
            inv.RemoveFromSlot(inv.SlotCount - 1, 99);
            PlotActionResult harvest = farming.TryHarvest(cell);
            Assert.IsTrue(harvest.Succeeded);
            Assert.That(inv.GetItemCount("crop_carrot"), Is.EqualTo(1));
            Assert.That(farming.GetPlotSnapshot(cell).Stage, Is.EqualTo(PlotStage.Empty));

            PlotActionResult doubleHarvest = farming.TryHarvest(cell);
            Assert.IsFalse(doubleHarvest.Succeeded);
            Assert.That(inv.GetItemCount("crop_carrot"), Is.EqualTo(1));
        }

        [Test]
        public void QA036_SaveService_PersistsAndRestoresGameClockAndCropPlotStates()
        {
            var (invA, farmingA) = CreateTestFarmingContext();
            var clockA = new GameClock(startDay: 1, startHour: 6f, endOfDayHour: 24, secondsPerGameDay: 180f);

            var cellA = new Vector2Int(1, 0);
            var cellB = new Vector2Int(2, 0);

            farmingA.TryTill(cellA);
            farmingA.TryPlant(cellA, "seed_tomato"); // 3d
            farmingA.TryWater(cellA);
            farmingA.AdvanceDay();
            farmingA.TryWater(cellA);
            clockA.SleepToNextDay();
            clockA.AdvanceSeconds(60f); // Day 2, 12:00

            farmingA.TryTill(cellB);

            string saveFile = Path.Combine(_tempSaveDir, "m3_save.json");
            var repo = new JsonSaveRepository(saveFile);
            Vector2 posA = new Vector2(1.5f, 0.5f);
            var saveSvc = new SaveService(repo, invA, () => posA, p => posA = p, clockA, farmingA);

            Assert.IsTrue(saveSvc.SaveGame(out string msg), msg);

            // Load into clean B instances
            var (invB, farmingB) = CreateTestFarmingContext();
            var clockB = new GameClock();
            Vector2 posB = Vector2.zero;
            var loadSvc = new SaveService(repo, invB, () => posB, p => posB = p, clockB, farmingB);

            Assert.IsTrue(loadSvc.LoadGame(out string loadMsg), loadMsg);

            Assert.That(clockB.CurrentDay, Is.EqualTo(clockA.CurrentDay));
            Assert.That(clockB.DisplayHour, Is.EqualTo(clockA.DisplayHour));

            CropPlotState restoredA = farmingB.GetPlotSnapshot(cellA);
            Assert.That(restoredA.Stage, Is.EqualTo(PlotStage.Growing));
            Assert.That(restoredA.CropId, Is.EqualTo("crop_tomato"));
            Assert.That(restoredA.DaysGrown, Is.EqualTo(1));
            Assert.IsTrue(restoredA.IsWateredToday);

            CropPlotState restoredB = farmingB.GetPlotSnapshot(cellB);
            Assert.That(restoredB.Stage, Is.EqualTo(PlotStage.Tilled));
            Assert.IsFalse(restoredB.IsWateredToday);
        }

        private static (InventoryService inv, FarmingService farming) CreateTestFarmingContext()
        {
            var itemCatalog = new InMemoryItemCatalog();
            itemCatalog.Register("seed_carrot", 99, ItemCategory.Seed);
            itemCatalog.Register("seed_tomato", 99, ItemCategory.Seed);
            itemCatalog.Register("crop_carrot", 99, ItemCategory.Crop);
            itemCatalog.Register("crop_tomato", 99, ItemCategory.Crop);
            itemCatalog.Register("res_wood", 99, ItemCategory.Resource);

            var cropCatalog = new InMemoryCropCatalog();
            cropCatalog.Register(new CropCatalogInfo("crop_carrot", "Cà rốt", "seed_carrot", "crop_carrot", 1, 2, true));
            cropCatalog.Register(new CropCatalogInfo("crop_tomato", "Cà chua", "seed_tomato", "crop_tomato", 1, 3, true));

            var inv = new InventoryService(itemCatalog, slotCount: 6, hotbarSize: 6);
            inv.AddItem("seed_carrot", 3);
            inv.AddItem("seed_tomato", 2);

            var cells = new[] { new Vector2Int(1, 0), new Vector2Int(2, 0), new Vector2Int(3, 0) };
            var farming = new FarmingService(cropCatalog, inv, cells);
            return (inv, farming);
        }
    }
}
