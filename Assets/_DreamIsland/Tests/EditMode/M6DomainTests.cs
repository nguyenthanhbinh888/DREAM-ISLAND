using System;
using System.Collections.Generic;
using System.IO;
using DreamIsland.Animals;
using DreamIsland.Building;
using DreamIsland.Crafting;
using DreamIsland.Economy;
using DreamIsland.Editor;
using DreamIsland.Farming;
using DreamIsland.Fishing;
using DreamIsland.Inventory;
using DreamIsland.Quest;
using DreamIsland.Save;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace DreamIsland.Tests.EditMode
{
    public class M6DomainTests
    {
        private string _tempDir;

        [SetUp]
        public void SetUp()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "DreamIsland_M6EditTests_" + Guid.NewGuid().ToString("N"));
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
        public void FishingService_WeightedLootIsSeeded_AndProtectsFullInventory()
        {
            FishDatabase fishDb = AssetDatabase.LoadAssetAtPath<FishDatabase>(M6SceneAndAssetBuilder.FishDatabasePath);
            ItemDatabase itemDb = AssetDatabase.LoadAssetAtPath<ItemDatabase>(M2SceneAndAssetBuilder.ItemDatabasePath);
            Assert.IsNotNull(fishDb);
            Assert.IsNotNull(itemDb);

            var inv = new InventoryService(itemDb, slotCount: 2, hotbarSize: 2);
            var fishing = new FishingService(fishDb, inv, seed: 2026);

            Assert.AreEqual("fish_blue", fishing.PickWeightedFish("shore", 10f, 0.05).FishId);
            Assert.AreEqual("fish_rainbow", fishing.PickWeightedFish("shore", 10f, 0.99).FishId);

            // Miss outside green target zone -> nothing added
            FishingCatchResult miss = fishing.ResolveTimingAttempt(0.05f, 0.50f, 0.25f, "shore", 10f, 0.10);
            Assert.IsFalse(miss.Succeeded);
            Assert.AreEqual(0, inv.GetSlotsSnapshot()[0].Count);

            // Hit inside zone adds fish
            FishingCatchResult hit = fishing.ResolveTimingAttempt(0.48f, 0.50f, 0.25f, "shore", 10f, 0.10);
            Assert.IsTrue(hit.Succeeded);
            Assert.AreEqual(1, inv.GetItemCount(hit.CaughtFish.ItemId));

            // Full inventory with non-matching stacks protects against crash or silent loss
            inv.TryAddExact("res_wood", 10);
            FishingCatchResult fullFail = fishing.ResolveTimingAttempt(0.50f, 0.50f, 0.25f, "shore", 10f, 0.99);
            Assert.IsFalse(fullFail.Succeeded);
            Assert.AreEqual(0, inv.GetItemCount("fish_rainbow"));
        }

        [Test]
        public void CraftingService_TryCraftIsAtomic_AndAllowsCraftingIntoFreedSlot()
        {
            ItemDatabase itemDb = AssetDatabase.LoadAssetAtPath<ItemDatabase>(M2SceneAndAssetBuilder.ItemDatabasePath);
            CraftingDatabase craftDb = AssetDatabase.LoadAssetAtPath<CraftingDatabase>(M6SceneAndAssetBuilder.CraftingDatabasePath);
            Assert.IsNotNull(itemDb);
            Assert.IsNotNull(craftDb);

            // Exact 2-slot inventory holding exact ingredients for FishingRod (2 wood, 1 stone) -> crafts into freed slot!
            var inv = new InventoryService(itemDb, slotCount: 2, hotbarSize: 2);
            inv.TryAddExact("res_wood", 2);
            inv.TryAddExact("res_stone", 1);

            var crafting = new CraftingService(craftDb, itemDb, inv);
            CraftResult crafted = crafting.TryCraft("recipe_fishing_rod");
            Assert.IsTrue(crafted.Succeeded, crafted.Message);
            Assert.AreEqual(0, inv.GetItemCount("res_wood"));
            Assert.AreEqual(0, inv.GetItemCount("res_stone"));
            Assert.AreEqual(1, inv.GetItemCount("tool_fishing_rod"));

            // Cannot craft into full inventory when partial stack remains in BOTH ingredient slots
            var fullInv = new InventoryService(itemDb, slotCount: 2, hotbarSize: 2);
            fullInv.TryAddExact("res_wood", 5);
            fullInv.TryAddExact("res_stone", 5);
            var blockedCrafting = new CraftingService(craftDb, itemDb, fullInv);
            CraftResult blocked = blockedCrafting.TryCraft("recipe_fishing_rod");
            Assert.IsFalse(blocked.Succeeded);
            Assert.AreEqual(CraftFailureReason.InventoryFull, blocked.FailureReason);
            Assert.AreEqual(5, fullInv.GetItemCount("res_wood"));
            Assert.AreEqual(5, fullInv.GetItemCount("res_stone"));
        }

        [Test]
        public void AnimalService_ProducesOncePerDay_ResetsOnNewDay_AndSavesRestores()
        {
            ItemDatabase itemDb = AssetDatabase.LoadAssetAtPath<ItemDatabase>(M2SceneAndAssetBuilder.ItemDatabasePath);
            AnimalDatabase animalDb = AssetDatabase.LoadAssetAtPath<AnimalDatabase>(M6SceneAndAssetBuilder.AnimalDatabasePath);

            var inv = new InventoryService(itemDb, slotCount: 6, hotbarSize: 6);
            inv.TryAddExact("res_animal_feed", 3);

            var animals = new AnimalService(animalDb, inv);
            animals.RegisterAnimal("chicken_1", "animal_chicken", new Vector2(5f, -2f));

            AnimalActionResult feedRes = animals.Interact("chicken_1");
            Assert.IsTrue(feedRes.Succeeded);
            Assert.AreEqual(2, inv.GetItemCount("res_animal_feed"));
            Assert.IsTrue(animals.GetSnapshot("chicken_1").HasReadyProduct);

            AnimalActionResult collectRes = animals.Interact("chicken_1");
            Assert.IsTrue(collectRes.Succeeded);
            Assert.AreEqual(1, inv.GetItemCount("prod_egg"));
            Assert.IsTrue(animals.GetSnapshot("chicken_1").ProducedToday);

            // Repeat interact same day must NOT consume extra feed or grant duplicate egg
            animals.Interact("chicken_1");
            Assert.AreEqual(2, inv.GetItemCount("res_animal_feed"));
            Assert.AreEqual(1, inv.GetItemCount("prod_egg"));

            // Save & Load roundtrip preserves care state + position
            string savePath = Path.Combine(_tempDir, "animal_save.json");
            var repo = new JsonSaveRepository(savePath);
            Vector2 pos = Vector2.zero;
            var saveSvc = new SaveService(repo, inv, () => pos, p => pos = p);
            saveSvc.BindAnimalService(animals);
            Assert.IsTrue(saveSvc.SaveGame(out _));

            animals.AdvanceDay();
            Assert.IsFalse(animals.GetSnapshot("chicken_1").ProducedToday);
            Assert.IsFalse(animals.GetSnapshot("chicken_1").FedToday);

            Assert.IsTrue(saveSvc.LoadGame(out _));
            Assert.IsTrue(animals.GetSnapshot("chicken_1").ProducedToday);
            Assert.IsTrue(animals.GetSnapshot("chicken_1").FedToday);
        }

        [Test]
        public void M6ContentExpansion_MatchesRequiredTargets_AndAllCatalogsValid()
        {
            ItemDatabase itemDb = AssetDatabase.LoadAssetAtPath<ItemDatabase>(M2SceneAndAssetBuilder.ItemDatabasePath);
            CropDatabase cropDb = AssetDatabase.LoadAssetAtPath<CropDatabase>(M3SceneAndAssetBuilder.CropDatabasePath);
            ShopCatalogDefinition shopCatalog = AssetDatabase.LoadAssetAtPath<ShopCatalogDefinition>(M4SceneAndAssetBuilder.ShopCatalogPath);
            QuestDatabase questDb = AssetDatabase.LoadAssetAtPath<QuestDatabase>(M4SceneAndAssetBuilder.QuestDatabasePath);
            FurnitureDatabase furnDb = AssetDatabase.LoadAssetAtPath<FurnitureDatabase>(M5SceneAndAssetBuilder.FurnitureDatabasePath);
            FishDatabase fishDb = AssetDatabase.LoadAssetAtPath<FishDatabase>(M6SceneAndAssetBuilder.FishDatabasePath);
            CraftingDatabase craftDb = AssetDatabase.LoadAssetAtPath<CraftingDatabase>(M6SceneAndAssetBuilder.CraftingDatabasePath);
            AnimalDatabase animalDb = AssetDatabase.LoadAssetAtPath<AnimalDatabase>(M6SceneAndAssetBuilder.AnimalDatabasePath);

            Assert.That(itemDb.Validate(), Is.Empty);
            Assert.That(cropDb.Validate(itemDb), Is.Empty);
            Assert.That(shopCatalog.Validate(itemDb), Is.Empty);
            Assert.That(questDb.Validate(itemDb), Is.Empty);
            Assert.That(furnDb.Validate(itemDb, shopCatalog), Is.Empty);
            Assert.That(fishDb.Validate(itemDb), Is.Empty);
            Assert.That(craftDb.Validate(itemDb), Is.Empty);
            Assert.That(animalDb.Validate(itemDb), Is.Empty);

            Assert.That(cropDb.Crops.Count, Is.EqualTo(5));
            Assert.IsTrue(cropDb.TryGetDefinition("crop_sunflower", out _));
            Assert.IsTrue(cropDb.TryGetDefinition("crop_pumpkin", out _));

            Assert.That(furnDb.Furniture.Count, Is.InRange(8, 12));
            Assert.That(questDb.Quests.Count, Is.InRange(8, 10));
            Assert.That(fishDb.Fish.Count, Is.EqualTo(5));
            Assert.That(craftDb.Recipes.Count, Is.InRange(5, 8));
            Assert.That(animalDb.Animals.Count, Is.EqualTo(2));
        }
    }
}
