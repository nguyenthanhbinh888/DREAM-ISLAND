using System;
using System.IO;
using DreamIsland.Economy;
using DreamIsland.Inventory;
using DreamIsland.Player;
using DreamIsland.Save;
using DreamIsland.TimeSystem;
using NUnit.Framework;
using UnityEngine;

namespace DreamIsland.Tests.EditMode
{
    public class M8DomainTests
    {
        private string _tempDir;

        [SetUp]
        public void SetUp()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "DreamIsland_M8EditTests_" + Guid.NewGuid().ToString("N"));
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
        public void QA083_MissingSave_FailsGracefullyWithoutThrowing()
        {
            string missingPath = Path.Combine(_tempDir, "missing_save.json");
            var repo = new JsonSaveRepository(missingPath);

            Assert.IsFalse(repo.Exists());
            Assert.IsFalse(repo.TryLoad(out GameSaveData data, out string err));
            Assert.IsNull(data);
            Assert.IsFalse(string.IsNullOrWhiteSpace(err));
        }

        [Test]
        public void QA084_AtomicSaveCreatesBackup_AndCorruptPrimaryRecoversFromBak()
        {
            var catalog = new InMemoryItemCatalog();
            catalog.Register("tool_axe", 1, ItemCategory.Tool, ToolType.Axe);
            catalog.Register("res_wood", 99, ItemCategory.Resource);

            string savePath = Path.Combine(_tempDir, "m8_atomic.json");
            var repo = new JsonSaveRepository(savePath);
            var inv = new InventoryService(catalog, 6, 6);
            inv.TryAddExact("tool_axe", 1);
            inv.TryAddExact("res_wood", 5);
            var gold = new EconomyService(150);
            var clock = new GameClock(startDay: 3, startHour: 11f, endOfDayHour: 24, secondsPerGameDay: 60f);
            Vector2 pos = new Vector2(2.5f, -1.5f);

            var saveSvc = new SaveService(repo, inv, () => pos, p => pos = p, clock, economyService: gold);

            // 1st save creates primary save, no leftover .tmp
            Assert.IsTrue(saveSvc.SaveGame(out _));
            Assert.IsTrue(File.Exists(savePath));
            Assert.IsFalse(File.Exists(savePath + ".tmp"));

            // 2nd save atomically rotates previous valid save into .bak
            gold.TryAddGold(75); // 225 G
            clock.LoadState(4, 15f);
            Assert.IsTrue(saveSvc.SaveGame(out _));
            Assert.IsTrue(File.Exists(repo.BackupPath));
            Assert.IsFalse(File.Exists(savePath + ".tmp"));

            // Corrupt primary file while .bak still holds valid Day 3 / 150 G snapshot
            File.WriteAllText(savePath, "{BROKEN_JSON_CORRUPTED!!!");

            var loadedInv = new InventoryService(catalog, 6, 6);
            var loadedGold = new EconomyService(0);
            var loadedClock = new GameClock();
            var loadSvc = new SaveService(repo, loadedInv, () => pos, p => pos = p, loadedClock, economyService: loadedGold);

            Assert.IsTrue(loadSvc.LoadGame(out string recoveryMsg));
            Assert.IsTrue(repo.LastLoadRecoveredFromBackup);
            StringAssert.Contains(".bak", recoveryMsg);
            Assert.AreEqual(3, loadedClock.CurrentDay);
            Assert.AreEqual(150, loadedGold.Gold);
            Assert.AreEqual(5, loadedInv.GetItemCount("res_wood"));

            // When BOTH primary and .bak are corrupt -> fails cleanly
            File.WriteAllText(repo.BackupPath, "NOT_JSON");
            Assert.IsFalse(loadSvc.LoadGame(out string totalFailMsg));
            Assert.IsFalse(string.IsNullOrWhiteSpace(totalFailMsg));
        }

        [Test]
        public void QA085_SaveMigrator_MigratesV1ToV2_AndSanitizesUnknownItemsAndInvalidBounds()
        {
            var v1 = new GameSaveData
            {
                schemaVersion = 1,
                currentDay = 0,
                currentHour = 99f,
                gold = 260,
                hasGold = true,
                hasEnergy = false,
                inventorySlots =
                {
                    new InventorySlotSaveData { slotIndex = 0, itemId = "tool_axe", count = 1 },
                    new InventorySlotSaveData { slotIndex = 1, itemId = "legacy_deleted_item", count = 4 },
                    new InventorySlotSaveData { slotIndex = 2, itemId = "res_wood", count = 0 }
                }
            };

            GameSaveData migrated = SaveMigrator.UpgradeV1ToV2(v1, out bool upgraded, out string note);
            Assert.IsTrue(upgraded);
            Assert.AreEqual(SaveMigrator.LatestSupportedSchemaVersion, migrated.schemaVersion);
            Assert.AreEqual(1, migrated.currentDay);
            Assert.AreEqual(6f, migrated.currentHour);
            Assert.AreEqual(260, migrated.gold);
            Assert.IsTrue(migrated.hasEnergy);
            Assert.AreEqual(EnergyService.DefaultMaxEnergy, migrated.energy);
            StringAssert.Contains("v1", note);

            int stripped = SaveMigrator.SanitizeUnknownItems(migrated, id => id == "tool_axe" || id == "res_wood");
            Assert.AreEqual(2, stripped);
            Assert.AreEqual(1, migrated.inventorySlots.Count);
            Assert.AreEqual("tool_axe", migrated.inventorySlots[0].itemId);
        }
    }
}
