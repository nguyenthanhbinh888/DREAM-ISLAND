using System;
using System.Collections.Generic;
using System.IO;
using DreamIsland.Editor;
using DreamIsland.Inventory;
using DreamIsland.Save;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace DreamIsland.Tests.EditMode
{
    public class M2DomainTests
    {
        private string _tempSaveDir;

        [SetUp]
        public void SetUp()
        {
            _tempSaveDir = Path.Combine(Path.GetTempPath(), "DreamIsland_M2Tests_" + Guid.NewGuid().ToString("N"));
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
        public void ItemDatabase_HasUniqueIds_AndAllRequiredM2Definitions()
        {
            ItemDatabase db = AssetDatabase.LoadAssetAtPath<ItemDatabase>(M2SceneAndAssetBuilder.ItemDatabasePath);
            Assert.IsNotNull(db, "ItemDatabase asset must exist.");

            List<string> errors = db.Validate();
            Assert.That(errors, Is.Empty, string.Join("\n", errors));

            string[] requiredIds =
            {
                "tool_axe", "tool_pickaxe", "tool_hoe", "tool_watering_can",
                "res_wood", "res_stone",
                "seed_carrot", "seed_tomato", "seed_strawberry",
                "crop_carrot", "crop_tomato", "crop_strawberry"
            };
            foreach (string id in requiredIds)
            {
                Assert.IsTrue(db.TryGetDefinition(id, out ItemDefinition def), $"Missing ItemDefinition '{id}'.");
                Assert.IsNotNull(def.Icon, $"Item '{id}' must have an Icon sprite.");
                Assert.IsFalse(string.IsNullOrWhiteSpace(def.DisplayName));
            }
        }

        [Test]
        public void QA021_InventoryService_RespectsMaxStack_AndSpillsCleanlyAcrossSlots()
        {
            var catalog = new InMemoryItemCatalog();
            catalog.Register("res_wood", maxStack: 5);
            var inv = new InventoryService(catalog, slotCount: 4, hotbarSize: 2);

            InventoryTransactionResult r1 = inv.AddItem("res_wood", 8);
            Assert.IsTrue(r1.Succeeded);
            Assert.That(r1.AppliedAmount, Is.EqualTo(8));
            Assert.That(r1.RemainderAmount, Is.EqualTo(0));

            Assert.That(inv.GetSlot(0).Count, Is.EqualTo(5));
            Assert.That(inv.GetSlot(1).Count, Is.EqualTo(3));
            Assert.That(inv.GetItemCount("res_wood"), Is.EqualTo(8));
        }

        [Test]
        public void QA022_InventoryService_FullInventory_ReturnsRemainder_AndTryAddExactProtectsResources()
        {
            var catalog = new InMemoryItemCatalog();
            catalog.Register("res_wood", maxStack: 4);
            var inv = new InventoryService(catalog, slotCount: 2, hotbarSize: 2);

            inv.AddItem("res_wood", 6); // slot0 = 4, slot1 = 2 (capacity left = 2)

            Assert.IsFalse(inv.CanAddExact("res_wood", 3));
            InventoryTransactionResult exactFail = inv.TryAddExact("res_wood", 3);
            Assert.IsFalse(exactFail.Succeeded);
            Assert.That(exactFail.FailureReason, Is.EqualTo(InventoryFailureReason.InventoryFull));
            Assert.That(inv.GetItemCount("res_wood"), Is.EqualTo(6));

            InventoryTransactionResult partial = inv.AddItem("res_wood", 5);
            Assert.IsFalse(partial.Succeeded);
            Assert.That(partial.AppliedAmount, Is.EqualTo(2));
            Assert.That(partial.RemainderAmount, Is.EqualTo(3));
            Assert.That(inv.GetItemCount("res_wood"), Is.EqualTo(8));
        }

        [Test]
        public void QA023_InventoryService_RemoveItem_IsAtomicAndNeverNegative()
        {
            var catalog = new InMemoryItemCatalog();
            catalog.Register("res_stone", maxStack: 10);
            var inv = new InventoryService(catalog, slotCount: 3, hotbarSize: 2);

            inv.AddItem("res_stone", 4);
            InventoryTransactionResult fail = inv.RemoveItem("res_stone", 5);

            Assert.IsFalse(fail.Succeeded);
            Assert.That(fail.FailureReason, Is.EqualTo(InventoryFailureReason.InsufficientItems));
            Assert.That(inv.GetItemCount("res_stone"), Is.EqualTo(4));

            InventoryTransactionResult ok = inv.RemoveItem("res_stone", 3);
            Assert.IsTrue(ok.Succeeded);
            Assert.That(inv.GetItemCount("res_stone"), Is.EqualTo(1));
        }

        [Test]
        public void InventoryService_SwapOrMergeSlots_CombinesOverflowAndSwapsDistinct()
        {
            var catalog = new InMemoryItemCatalog();
            catalog.Register("res_wood", maxStack: 5);
            catalog.Register("res_stone", maxStack: 5);
            var inv = new InventoryService(catalog, slotCount: 4, hotbarSize: 4);

            inv.AddItem("res_wood", 4);
            inv.AddItem("res_stone", 2); // slot 1 = stone(2)
            inv.AddItem("res_wood", 1); // tops up slot 0 -> wood(5)
            inv.AddItem("res_wood", 3); // slot 2 = wood(3)

            // Move stone(2) from slot 1 to slot 3 (empty)
            Assert.IsTrue(inv.SwapOrMergeSlots(1, 3));
            Assert.That(inv.GetSlot(3).ItemId, Is.EqualTo("res_stone"));
            Assert.IsTrue(inv.GetSlot(1).IsEmpty);

            // Split/swap wood(5) & wood(3): slot0 full -> swaps or top-up cleanly
            inv.RemoveFromSlot(0, 2); // slot0 = wood(3)
            Assert.IsTrue(inv.SwapOrMergeSlots(2, 0)); // wood(3) into wood(3) maxStack 5 -> slot0=5, slot2=1
            Assert.That(inv.GetSlot(0).Count, Is.EqualTo(5));
            Assert.That(inv.GetSlot(2).Count, Is.EqualTo(1));
        }

        [Test]
        public void QA080_QA086_SaveService_SerializesPlainJson_RestoresState_AndHandlesCorruptOrUnknownItems()
        {
            var catalog = new InMemoryItemCatalog();
            catalog.Register("tool_axe", maxStack: 1, ItemCategory.Tool, ToolType.Axe);
            catalog.Register("res_wood", maxStack: 99, ItemCategory.Resource);

            string saveFile = Path.Combine(_tempSaveDir, "test_save.json");
            var repo = new JsonSaveRepository(saveFile);

            Vector2 livePos = new Vector2(4.25f, -2.5f);
            var sourceInv = new InventoryService(catalog, slotCount: 6, hotbarSize: 6);
            sourceInv.AddItem("tool_axe", 1);
            sourceInv.AddItem("res_wood", 12);
            sourceInv.SelectHotbarSlot(1);

            var saveSvc = new SaveService(repo, sourceInv, () => livePos, p => livePos = p);
            Assert.IsTrue(saveSvc.SaveGame(out string saveMsg), saveMsg);
            Assert.IsTrue(File.Exists(saveFile));

            string rawJson = File.ReadAllText(saveFile);
            Assert.That(rawJson, Does.Contain("\"schemaVersion\": 1"));
            Assert.That(rawJson, Does.Not.Contain("instanceID"));

            // Inject an obsolete/unknown item into saved JSON to test recovery
            GameSaveData injected = JsonUtility.FromJson<GameSaveData>(rawJson);
            injected.inventorySlots.Add(new InventorySlotSaveData { slotIndex = 5, itemId = "removed_legacy_item", count = 3 });
            File.WriteAllText(saveFile, JsonUtility.ToJson(injected, true));

            Vector2 loadedPos = Vector2.zero;
            var targetInv = new InventoryService(catalog, slotCount: 6, hotbarSize: 6);
            var loadSvc = new SaveService(repo, targetInv, () => loadedPos, p => loadedPos = p);

            Assert.IsTrue(loadSvc.LoadGame(out string loadMsg), loadMsg);
            Assert.That(loadedPos.x, Is.EqualTo(4.25f).Within(0.001f));
            Assert.That(loadedPos.y, Is.EqualTo(-2.5f).Within(0.001f));
            Assert.That(targetInv.SelectedHotbarIndex, Is.EqualTo(1));
            Assert.That(targetInv.GetItemCount("tool_axe"), Is.EqualTo(1));
            Assert.That(targetInv.GetItemCount("res_wood"), Is.EqualTo(12));
            Assert.IsTrue(targetInv.GetSlot(5).IsEmpty);

            // Corrupt JSON must fail safely without throwing
            File.WriteAllText(saveFile, "{corrupt json!!!");
            Assert.IsFalse(loadSvc.LoadGame(out string corruptErr));
            Assert.IsFalse(string.IsNullOrEmpty(corruptErr));
        }
    }
}
