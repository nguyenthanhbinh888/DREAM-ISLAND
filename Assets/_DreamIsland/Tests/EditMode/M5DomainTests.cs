using System;
using System.Collections.Generic;
using System.IO;
using DreamIsland.Building;
using DreamIsland.Economy;
using DreamIsland.Editor;
using DreamIsland.Inventory;
using DreamIsland.Save;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace DreamIsland.Tests.EditMode
{
    public class M5DomainTests
    {
        private string _tempSaveDir;

        [SetUp]
        public void SetUp()
        {
            _tempSaveDir = Path.Combine(Path.GetTempPath(), "DreamIsland_M5Tests_" + Guid.NewGuid().ToString("N"));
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
        public void FurnitureDatabase_And_ShopCatalog_HaveSixValidMvpItems()
        {
            ItemDatabase itemDb = AssetDatabase.LoadAssetAtPath<ItemDatabase>(M2SceneAndAssetBuilder.ItemDatabasePath);
            ShopCatalogDefinition shopCatalog = AssetDatabase.LoadAssetAtPath<ShopCatalogDefinition>(M4SceneAndAssetBuilder.ShopCatalogPath);
            FurnitureDatabase furnDb = AssetDatabase.LoadAssetAtPath<FurnitureDatabase>(M5SceneAndAssetBuilder.FurnitureDatabasePath);

            Assert.IsNotNull(itemDb);
            Assert.IsNotNull(shopCatalog);
            Assert.IsNotNull(furnDb);

            Assert.That(furnDb.Validate(itemDb, shopCatalog), Is.Empty);
            Assert.That(furnDb.Furniture.Count, Is.GreaterThanOrEqualTo(6));

            string[] requiredIds =
            {
                "furn_chair", "furn_table", "furn_flower_pot",
                "furn_garden_lamp", "furn_wooden_fence", "furn_stone_bench"
            };
            foreach (string id in requiredIds)
            {
                Assert.IsTrue(furnDb.TryGetDefinition(id, out FurnitureDefinition def), $"Missing {id}");
                Assert.IsNotNull(def.PreviewSprite);
                Assert.IsNotNull(def.WorldPrefab);
                Assert.IsTrue(itemDb.TryGetDefinition(id, out ItemDefinition itemDef));
                Assert.That(itemDef.Category, Is.EqualTo(ItemCategory.Furniture));
            }
        }

        [Test]
        public void QA051_QA052_PlacementValidator_RejectsBounds_ForbiddenTerrain_Occupied_AndPlayer()
        {
            var itemCatalog = CreateCatalog(out InMemoryFurnitureCatalog furnCatalog);
            var inv = new InventoryService(itemCatalog, slotCount: 6, hotbarSize: 6);
            inv.AddItem("furn_chair", 2);
            inv.AddItem("furn_stone_bench", 2);

            var occupancy = new GridOccupancyService();
            var env = new InMemoryPlacementEnvironment(new Vector2Int(0, 0), new Vector2Int(10, 10));
            env.SetForbiddenCell(new Vector2Int(1, 1), true);
            env.SetPlayerCell(new Vector2Int(3, 3));

            var validator = new PlacementValidator(furnCatalog, occupancy, env);
            var placement = new PlacementService(furnCatalog, occupancy, validator, inv);

            // QA-052: Out of bounds
            PlacementActionResult oob = placement.TryPlaceFromSlot(0, new Vector2Int(-1, 2), 0);
            Assert.IsFalse(oob.Succeeded);
            Assert.That(oob.FailureReason, Is.EqualTo(PlacementFailureReason.OutOfBounds));

            // QA-052: Forbidden / water terrain
            PlacementActionResult blocked = placement.TryPlaceFromSlot(0, new Vector2Int(1, 1), 0);
            Assert.IsFalse(blocked.Succeeded);
            Assert.That(blocked.FailureReason, Is.EqualTo(PlacementFailureReason.BlockedTerrain));

            // QA-052: Overlaps Player
            PlacementActionResult onPlayer = placement.TryPlaceFromSlot(0, new Vector2Int(3, 3), 0);
            Assert.IsFalse(onPlayer.Succeeded);
            Assert.That(onPlayer.FailureReason, Is.EqualTo(PlacementFailureReason.CollidesWithPlayer));
            Assert.That(inv.GetItemCount("furn_chair"), Is.EqualTo(2));

            // Valid placement at (2, 2) -> deducts strictly 1
            PlacementActionResult okChair = placement.TryPlaceFromSlot(0, new Vector2Int(2, 2), 0);
            Assert.IsTrue(okChair.Succeeded);
            Assert.That(inv.GetItemCount("furn_chair"), Is.EqualTo(1));

            // QA-051: Placing second object on occupied (2, 2) fails without deducting item
            PlacementActionResult occupied = placement.TryPlaceFromSlot(0, new Vector2Int(2, 2), 0);
            Assert.IsFalse(occupied.Succeeded);
            Assert.That(occupied.FailureReason, Is.EqualTo(PlacementFailureReason.CellOccupied));
            Assert.That(inv.GetItemCount("furn_chair"), Is.EqualTo(1));

            // Multi-tile 2x1 bench at (4,2) occupies (4,2) and (5,2); rotated (1x2) at (7,2) occupies (7,2) and (7,3)
            Assert.IsTrue(placement.TryPlaceFromSlot(1, new Vector2Int(4, 2), rotationSteps: 0).Succeeded);
            Assert.IsTrue(occupancy.IsCellOccupied(new Vector2Int(4, 2)));
            Assert.IsTrue(occupancy.IsCellOccupied(new Vector2Int(5, 2)));
            Assert.IsFalse(occupancy.IsCellOccupied(new Vector2Int(4, 3)));

            Assert.IsTrue(placement.TryPlaceFromSlot(1, new Vector2Int(7, 2), rotationSteps: 1).Succeeded);
            Assert.IsTrue(occupancy.IsCellOccupied(new Vector2Int(7, 2)));
            Assert.IsTrue(occupancy.IsCellOccupied(new Vector2Int(7, 3)));
            Assert.IsFalse(occupancy.IsCellOccupied(new Vector2Int(8, 2)));
        }

        [Test]
        public void QA053_QA054_QA055_PlacementService_MoveAndRemoveRefund_ProtectsFullInventory()
        {
            var itemCatalog = CreateCatalog(out InMemoryFurnitureCatalog furnCatalog);
            var inv = new InventoryService(itemCatalog, slotCount: 2, hotbarSize: 2);
            inv.AddItem("furn_chair", 1);

            var occupancy = new GridOccupancyService();
            var env = new InMemoryPlacementEnvironment(new Vector2Int(0, 0), new Vector2Int(8, 8));
            env.SetForbiddenCell(new Vector2Int(6, 6), true);

            var placement = new PlacementService(furnCatalog, occupancy, new PlacementValidator(furnCatalog, occupancy, env), inv);

            PlacementActionResult placed = placement.TryPlaceFromSlot(0, new Vector2Int(2, 2), 0);
            Assert.IsTrue(placed.Succeeded);
            Assert.That(inv.GetItemCount("furn_chair"), Is.EqualTo(0));
            string id = placed.PlacedState.InstanceId;

            // Move to valid cell (4, 4)
            Assert.IsTrue(placement.TryMoveById(id, new Vector2Int(4, 4), 1).Succeeded);
            Assert.IsFalse(occupancy.IsCellOccupied(new Vector2Int(2, 2)));
            Assert.IsTrue(occupancy.IsCellOccupied(new Vector2Int(4, 4)));

            // Move to blocked cell (6, 6) rolls back / keeps (4, 4)
            Assert.IsFalse(placement.TryMoveById(id, new Vector2Int(6, 6), 0).Succeeded);
            Assert.IsTrue(occupancy.IsCellOccupied(new Vector2Int(4, 4)));

            // Full inventory protects against refund item loss
            inv.AddItem("res_wood", 99);
            inv.AddItem("res_stone", 99);
            PlacementActionResult fullRefund = placement.TryRemoveById(id);
            Assert.IsFalse(fullRefund.Succeeded);
            Assert.That(fullRefund.FailureReason, Is.EqualTo(PlacementFailureReason.InventoryFullOnRefund));
            Assert.IsTrue(occupancy.IsCellOccupied(new Vector2Int(4, 4)));

            // Free slot -> Remove succeeds and refunds +1 furn_chair atomically
            inv.RemoveFromSlot(1, 99);
            PlacementActionResult removed = placement.TryRemoveAtCell(new Vector2Int(4, 4));
            Assert.IsTrue(removed.Succeeded);
            Assert.IsFalse(occupancy.IsCellOccupied(new Vector2Int(4, 4)));
            Assert.That(inv.GetItemCount("furn_chair"), Is.EqualTo(1));
        }

        [Test]
        public void QA056_SaveService_PersistsPlacedObjects_Rotation_AndUnlockedAreas()
        {
            var itemCatalog = CreateCatalog(out InMemoryFurnitureCatalog furnCatalog);
            var invA = new InventoryService(itemCatalog, slotCount: 6, hotbarSize: 6);
            invA.AddItem("furn_chair", 1);
            invA.AddItem("furn_stone_bench", 1);

            var occA = new GridOccupancyService();
            var env = new InMemoryPlacementEnvironment(new Vector2Int(0, 0), new Vector2Int(20, 10));
            var placeA = new PlacementService(furnCatalog, occA, new PlacementValidator(furnCatalog, occA, env), invA);

            Assert.IsTrue(placeA.TryPlaceFromSlot(0, new Vector2Int(2, 3), 2).Succeeded);
            Assert.IsTrue(placeA.TryPlaceFromSlot(1, new Vector2Int(15, 2), 1).Succeeded); // rotated 1x2 bench

            bool meadowUnlockedA = true;
            string savePath = Path.Combine(_tempSaveDir, "m5_save.json");
            var repo = new JsonSaveRepository(savePath);
            var saveA = new SaveService(
                repo,
                invA,
                () => Vector2.zero,
                _ => { },
                placementService: placeA,
                getUnlockedAreas: () => meadowUnlockedA ? new[] { "meadow_farm" } : Array.Empty<string>());

            Assert.IsTrue(saveA.SaveGame(out _));

            // Reload into clean session B
            var invB = new InventoryService(itemCatalog, slotCount: 6, hotbarSize: 6);
            var occB = new GridOccupancyService();
            var placeB = new PlacementService(furnCatalog, occB, new PlacementValidator(furnCatalog, occB, env), invB);
            bool meadowUnlockedB = false;

            var saveB = new SaveService(
                repo,
                invB,
                () => Vector2.zero,
                _ => { },
                placementService: placeB,
                restoreUnlockedAreas: areas =>
                {
                    foreach (string a in areas)
                    {
                        if (a == "meadow_farm") meadowUnlockedB = true;
                    }
                });

            Assert.IsTrue(saveB.LoadGame(out _));
            Assert.IsTrue(meadowUnlockedB);
            Assert.That(occB.Count, Is.EqualTo(2));
            Assert.IsTrue(occB.TryGetAtCell(new Vector2Int(2, 3), out PlacedObjectState chairB));
            Assert.That(chairB.FurnitureId, Is.EqualTo("furn_chair"));
            Assert.That(chairB.RotationSteps, Is.EqualTo(2));
            Assert.IsTrue(occB.IsCellOccupied(new Vector2Int(15, 2)));
            Assert.IsTrue(occB.IsCellOccupied(new Vector2Int(15, 3)));
        }

        private static InMemoryItemCatalog CreateCatalog(out InMemoryFurnitureCatalog furnCatalog)
        {
            var items = new InMemoryItemCatalog();
            items.Register(new ItemCatalogInfo("res_wood", "Gỗ", ItemCategory.Resource, ToolType.None, 99, 0, 2, true));
            items.Register(new ItemCatalogInfo("res_stone", "Đá", ItemCategory.Resource, ToolType.None, 99, 0, 2, true));
            items.Register(new ItemCatalogInfo("furn_chair", "Ghế gỗ", ItemCategory.Furniture, ToolType.None, 99, 15, 7, true));
            items.Register(new ItemCatalogInfo("furn_stone_bench", "Ghế đá", ItemCategory.Furniture, ToolType.None, 99, 45, 22, true));

            furnCatalog = new InMemoryFurnitureCatalog();
            furnCatalog.Register(new FurnitureCatalogInfo("furn_chair", "Ghế gỗ", new Vector2Int(1, 1), true, 15, 7));
            furnCatalog.Register(new FurnitureCatalogInfo("furn_stone_bench", "Ghế đá", new Vector2Int(2, 1), true, 45, 22));
            return items;
        }
    }
}
