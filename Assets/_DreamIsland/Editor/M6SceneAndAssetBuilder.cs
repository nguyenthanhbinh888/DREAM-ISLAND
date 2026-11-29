using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DreamIsland.Animals;
using DreamIsland.Building;
using DreamIsland.Core;
using DreamIsland.Crafting;
using DreamIsland.Economy;
using DreamIsland.Farming;
using DreamIsland.Fishing;
using DreamIsland.Inventory;
using DreamIsland.Quest;
using DreamIsland.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DreamIsland.Editor
{
    /// <summary>
    /// Idempotent M6 builder: expands Crops (5), Furniture (10), Quests (9), builds Fishing (5 fish + mini-game UI + spots),
    /// Crafting (7 recipes + workbench + UI), Animals (Chicken + Rabbit), upgrades Shop/Quest UI capacities, and integrates into Game.unity.
    /// </summary>
    public static class M6SceneAndAssetBuilder
    {
        public const string FishDataFolder = "Assets/_DreamIsland/Data/Fish";
        public const string FishDatabasePath = "Assets/_DreamIsland/Data/FishDatabase.asset";
        public const string RecipesDataFolder = "Assets/_DreamIsland/Data/Recipes";
        public const string CraftingDatabasePath = "Assets/_DreamIsland/Data/CraftingDatabase.asset";
        public const string AnimalsDataFolder = "Assets/_DreamIsland/Data/Animals";
        public const string AnimalDatabasePath = "Assets/_DreamIsland/Data/AnimalDatabase.asset";

        public const string FishingSpotPrefabPath = "Assets/_DreamIsland/Prefabs/World/FishingSpot.prefab";
        public const string CraftingStationPrefabPath = "Assets/_DreamIsland/Prefabs/World/CraftingStation.prefab";
        public const string ChickenPrefabPath = "Assets/_DreamIsland/Prefabs/Animals/Animal_Chicken.prefab";
        public const string RabbitPrefabPath = "Assets/_DreamIsland/Prefabs/Animals/Animal_Rabbit.prefab";

        public const string FishingMiniGamePrefabPath = "Assets/_DreamIsland/Prefabs/UI/FishingMiniGamePanel.prefab";
        public const string CraftingPanelPrefabPath = "Assets/_DreamIsland/Prefabs/UI/CraftingPanel.prefab";

        [MenuItem("Tools/DreamIsland/Build/Build M6 Fishing, Crafting, Animals & Content Expansion")]
        public static void BuildAllMenu()
        {
            BuildAll();
            Debug.Log("[M6SceneAndAssetBuilder] M6 build completed successfully.");
        }

        public static void ExecuteCli()
        {
            BuildAll();
            Debug.Log("[M6SceneAndAssetBuilder] CLI build succeeded.");
            EditorApplication.Exit(0);
        }

        public static void BuildAll()
        {
            // Rebuild M1..M5 + M7 baseline cleanly first (applies DreamIslandProjectSetup slicing M6 sheets cleanly)
            M7SceneAndAssetBuilder.BuildAll();

            ItemDatabase itemDb = AssetDatabase.LoadAssetAtPath<ItemDatabase>(M2SceneAndAssetBuilder.ItemDatabasePath);
            CropDatabase cropDb = AssetDatabase.LoadAssetAtPath<CropDatabase>(M3SceneAndAssetBuilder.CropDatabasePath);
            ShopCatalogDefinition shopCatalog = AssetDatabase.LoadAssetAtPath<ShopCatalogDefinition>(M4SceneAndAssetBuilder.ShopCatalogPath);
            QuestDatabase questDb = AssetDatabase.LoadAssetAtPath<QuestDatabase>(M4SceneAndAssetBuilder.QuestDatabasePath);
            FurnitureDatabase furnDb = AssetDatabase.LoadAssetAtPath<FurnitureDatabase>(M5SceneAndAssetBuilder.FurnitureDatabasePath);

            if (itemDb == null || cropDb == null || shopCatalog == null || questDb == null || furnDb == null)
            {
                throw new InvalidOperationException("Missing M2..M5 ScriptableObject databases before M6 build.");
            }

            AddM6Items(itemDb);
            ExpandCropsToFive(cropDb);
            ExpandFurnitureAndShop(itemDb, furnDb, shopCatalog);

            FishDatabase fishDb = BuildFishDatabase(itemDb);
            CraftingDatabase craftDb = BuildCraftingDatabase(itemDb);
            AnimalDatabase animalDb = BuildAnimalDatabase(itemDb);
            ExpandQuestsToNine(itemDb, questDb);

            GameObject shopPanelPrefab = RebuildShopPanelWith20BuyRows();
            GameObject questPanelPrefab = RebuildQuestJournalScrollableWith9Rows();
            GameObject fishingPanelPrefab = BuildFishingMiniGamePanelPrefab();
            GameObject craftingPanelPrefab = BuildCraftingPanelPrefab();

            GameObject fishingSpotPrefab = BuildFishingSpotPrefab();
            GameObject craftingStationPrefab = BuildCraftingStationPrefab();
            GameObject chickenPrefab = BuildAnimalPrefab(ChickenPrefabPath, "Animal_Chicken", animalDb.Animals[0]);
            GameObject rabbitPrefab = BuildAnimalPrefab(RabbitPrefabPath, "Animal_Rabbit", animalDb.Animals[1]);

            IntegrateM6IntoGameScene(
                fishDb,
                craftDb,
                animalDb,
                shopPanelPrefab,
                questPanelPrefab,
                fishingPanelPrefab,
                craftingPanelPrefab,
                fishingSpotPrefab,
                craftingStationPrefab,
                chickenPrefab,
                rabbitPrefab);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static Dictionary<string, Sprite> LoadM6ItemIcons()
        {
            return AssetDatabase.LoadAllAssetsAtPath(DreamIslandProjectSetup.ItemsM6SheetPath)
                .OfType<Sprite>()
                .ToDictionary(s => s.name, s => s);
        }

        private static void AddM6Items(ItemDatabase itemDb)
        {
            var icons = LoadM6ItemIcons();
            var m6Items = new (
                string id,
                string displayName,
                string desc,
                Sprite sprite,
                ItemCategory category,
                ToolType toolType,
                int maxStack,
                int buyPrice,
                int sellPrice,
                bool isSellable)[]
            {
                ("tool_fishing_rod", "Cần câu cá", "Dùng câu cá tại cầu tàu hoặc bờ hồ trên đảo.", icons["icon_tool_fishing_rod"], ItemCategory.Tool, ToolType.FishingRod, 1, 20, 0, false),
                ("fish_blue", "Cá Xanh", "Cá nước nông phổ biến quanh đảo.", icons["icon_fish_blue"], ItemCategory.Fish, ToolType.None, 99, 0, 15, true),
                ("fish_clownfish", "Cá Hề", "Loài cá nhỏ màu cam rực rỡ gần rạn san hô.", icons["icon_fish_clownfish"], ItemCategory.Fish, ToolType.None, 99, 0, 20, true),
                ("fish_gold", "Cá Vàng", "Cá vảy óng ánh mang lại nhiều Gold khi bán.", icons["icon_fish_gold"], ItemCategory.Fish, ToolType.None, 99, 0, 35, true),
                ("fish_jellyfish", "Sứa Mặt Trăng", "Loài sứa quý phát sáng dịu quanh bờ đảo.", icons["icon_fish_jellyfish"], ItemCategory.Fish, ToolType.None, 99, 0, 55, true),
                ("fish_rainbow", "Cá Cầu Vồng", "Loài cá cực hiếm bảy sắc cầu vồng của Dream Island.", icons["icon_fish_rainbow"], ItemCategory.Fish, ToolType.None, 99, 0, 85, true),

                ("seed_sunflower", "Hạt hướng dương", "Hạt hoa hướng dương. Lớn trong 4 ngày nếu tưới đủ.", icons["icon_seed_sunflower"], ItemCategory.Seed, ToolType.None, 99, 15, 7, true),
                ("crop_sunflower", "Hoa hướng dương", "Bông hướng dương vàng rực vừa thu hoạch.", icons["icon_crop_sunflower"], ItemCategory.Crop, ToolType.None, 99, 0, 35, true),
                ("seed_pumpkin", "Hạt bí ngô", "Hạt bí ngô giá trị cao. Lớn trong 6 ngày nếu tưới đủ.", icons["icon_seed_pumpkin"], ItemCategory.Seed, ToolType.None, 99, 30, 15, true),
                ("crop_pumpkin", "Bí ngô", "Trái bí ngô to tròn mùa thu.", icons["icon_crop_pumpkin"], ItemCategory.Crop, ToolType.None, 99, 0, 80, true),

                ("res_animal_feed", "Cỏ thức ăn", "Thức ăn bổ dưỡng dùng chăm sóc Gà và Thỏ mỗi ngày.", icons["icon_res_animal_feed"], ItemCategory.Resource, ToolType.None, 99, 5, 2, true),
                ("prod_egg", "Trứng gà tươi", "Trứng sạch thu từ Gà Mái Mơ trên đảo.", icons["icon_prod_egg"], ItemCategory.Resource, ToolType.None, 99, 0, 22, true),
                ("prod_wool_tuft", "Lông thỏ mềm", "Lông thỏ trắng mịn thu từ Thỏ Bông.", icons["icon_prod_wool"], ItemCategory.Resource, ToolType.None, 99, 0, 30, true),

                ("food_fish_skewer", "Cá nướng thơm", "Món cá xiên nướng chế tạo từ Cá Xanh và Gỗ.", icons["icon_food_fish_skewer"], ItemCategory.Food, ToolType.None, 99, 0, 28, true),
                ("food_veggie_salad", "Salad nông trại", "Salad tươi ngon chế tạo từ Cà rốt và Cà chua.", icons["icon_food_veggie_salad"], ItemCategory.Food, ToolType.None, 99, 0, 50, true),

                ("furn_mailbox", "Hòm thư gỗ", "Hòm thư nhỏ xinh đặt trước nhà (1x1, xoay [R]).", AssetDatabase.LoadAssetAtPath<Sprite>(DreamIslandProjectSetup.FurnMailboxPath), ItemCategory.Furniture, ToolType.None, 99, 30, 15, true),
                ("furn_stone_well", "Giếng đá nhỏ", "Giếng đá trang trí sân vườn cổ điển (1x1).", AssetDatabase.LoadAssetAtPath<Sprite>(DreamIslandProjectSetup.FurnStoneWellPath), ItemCategory.Furniture, ToolType.None, 99, 55, 27, true),
                ("furn_wood_crate", "Thùng gỗ trang trí", "Thùng gỗ chứa đồ phong cách nông trại (1x1).", AssetDatabase.LoadAssetAtPath<Sprite>(DreamIslandProjectSetup.FurnWoodCratePath), ItemCategory.Furniture, ToolType.None, 99, 20, 10, true),
                ("furn_scarecrow", "Bù nhìn giữ vườn", "Bù nhìn rơm dễ thương bảo vệ mảnh vườn (1x1, xoay [R]).", AssetDatabase.LoadAssetAtPath<Sprite>(DreamIslandProjectSetup.FurnScarecrowPath), ItemCategory.Furniture, ToolType.None, 99, 40, 20, true)
            };

            var list = new List<ItemDefinition>(itemDb.Items);
            var indexById = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null) indexById[list[i].ItemId] = i;
            }

            foreach (var spec in m6Items)
            {
                string path = $"{M2SceneAndAssetBuilder.ItemsDataFolder}/{spec.id}.asset";
                ItemDefinition def = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
                if (def == null)
                {
                    def = ScriptableObject.CreateInstance<ItemDefinition>();
                    AssetDatabase.CreateAsset(def, path);
                }

                def.Configure(spec.id, spec.displayName, spec.desc, spec.sprite, spec.category, spec.toolType, spec.maxStack, spec.buyPrice, spec.sellPrice, spec.isSellable);
                EditorUtility.SetDirty(def);

                if (indexById.TryGetValue(spec.id, out int existingIdx))
                {
                    list[existingIdx] = def;
                }
                else
                {
                    indexById[spec.id] = list.Count;
                    list.Add(def);
                }
            }

            itemDb.SetItems(list);
            EditorUtility.SetDirty(itemDb);
            List<string> errors = itemDb.Validate();
            if (errors.Count > 0)
            {
                throw new InvalidOperationException("ItemDatabase M6 validation failed:\n" + string.Join("\n", errors));
            }
        }

        private static void ExpandCropsToFive(CropDatabase cropDb)
        {
            var sprites = AssetDatabase.LoadAllAssetsAtPath(DreamIslandProjectSetup.CropsM6SheetPath)
                .OfType<Sprite>()
                .ToDictionary(s => s.name, s => s);

            var specs = new (string assetName, string cropId, string displayName, string seedId, string harvestId, int days, string prefix)[]
            {
                ("Crop_Sunflower", "crop_sunflower", "Hoa hướng dương", "seed_sunflower", "crop_sunflower", 4, "crop_sunflower"),
                ("Crop_Pumpkin", "crop_pumpkin", "Bí ngô", "seed_pumpkin", "crop_pumpkin", 6, "crop_pumpkin")
            };

            var list = new List<CropDefinition>(cropDb.Crops);
            var indexById = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null) indexById[list[i].CropId] = i;
            }

            foreach (var s in specs)
            {
                var stages = new Sprite[4];
                for (int i = 0; i < 4; i++)
                {
                    stages[i] = sprites[$"{s.prefix}_{i}"];
                }

                string path = $"{M3SceneAndAssetBuilder.CropsDataFolder}/{s.assetName}.asset";
                CropDefinition def = AssetDatabase.LoadAssetAtPath<CropDefinition>(path);
                if (def == null)
                {
                    def = ScriptableObject.CreateInstance<CropDefinition>();
                    AssetDatabase.CreateAsset(def, path);
                }
                def.Configure(s.cropId, s.displayName, s.seedId, s.harvestId, 1, s.days, true, stages);
                EditorUtility.SetDirty(def);

                if (indexById.TryGetValue(s.cropId, out int idx)) list[idx] = def;
                else { indexById[s.cropId] = list.Count; list.Add(def); }
            }

            cropDb.SetCrops(list);
            EditorUtility.SetDirty(cropDb);
        }

        private static void ExpandFurnitureAndShop(ItemDatabase itemDb, FurnitureDatabase furnDb, ShopCatalogDefinition shopCatalog)
        {
            var m6FurnSpecs = new (string assetName, string id, string displayName, string desc, string spritePath, bool canRotate, int buy, int sell)[]
            {
                ("Furniture_Mailbox", "furn_mailbox", "Hòm thư gỗ", "Hòm thư nhỏ xinh đặt trước nhà.", DreamIslandProjectSetup.FurnMailboxPath, true, 30, 15),
                ("Furniture_StoneWell", "furn_stone_well", "Giếng đá nhỏ", "Giếng đá trang trí sân vườn.", DreamIslandProjectSetup.FurnStoneWellPath, false, 55, 27),
                ("Furniture_WoodCrate", "furn_wood_crate", "Thùng gỗ trang trí", "Thùng gỗ trang trí nông trại.", DreamIslandProjectSetup.FurnWoodCratePath, false, 20, 10),
                ("Furniture_Scarecrow", "furn_scarecrow", "Bù nhìn giữ vườn", "Bù nhìn rơm dễ thương đặt gần luống cây.", DreamIslandProjectSetup.FurnScarecrowPath, true, 40, 20)
            };

            var furnList = new List<FurnitureDefinition>(furnDb.Furniture);
            var furnIdxById = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < furnList.Count; i++)
            {
                if (furnList[i] != null) furnIdxById[furnList[i].FurnitureId] = i;
            }

            foreach (var spec in m6FurnSpecs)
            {
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spec.spritePath);
                string prefabPath = $"{M5SceneAndAssetBuilder.FurniturePrefabFolder}/{spec.assetName}.prefab";
                GameObject worldPrefab = M5SceneAndAssetBuilder.BuildPlacedFurniturePrefab(prefabPath, spec.id, sprite, Vector2Int.one);

                string assetPath = $"{M5SceneAndAssetBuilder.FurnitureDataFolder}/{spec.assetName}.asset";
                FurnitureDefinition furnDef = AssetDatabase.LoadAssetAtPath<FurnitureDefinition>(assetPath);
                if (furnDef == null)
                {
                    furnDef = ScriptableObject.CreateInstance<FurnitureDefinition>();
                    AssetDatabase.CreateAsset(furnDef, assetPath);
                }

                furnDef.Configure(spec.id, spec.displayName, spec.desc, Vector2Int.one, spec.canRotate, spec.buy, spec.sell, sprite, worldPrefab);
                EditorUtility.SetDirty(furnDef);

                if (furnIdxById.TryGetValue(spec.id, out int idx)) furnList[idx] = furnDef;
                else { furnIdxById[spec.id] = furnList.Count; furnList.Add(furnDef); }
            }

            furnDb.SetFurniture(furnList);
            EditorUtility.SetDirty(furnDb);

            // Expand Shop Catalog cleanly preserving M4 + M5 entries
            var shopEntries = new List<ShopCatalogEntry>(shopCatalog.Entries);
            var existingShopIds = new HashSet<string>(shopEntries.Select(e => e.itemId), StringComparer.Ordinal);
            string[] newShopIds =
            {
                "tool_fishing_rod",
                "seed_sunflower",
                "seed_pumpkin",
                "res_animal_feed",
                "furn_mailbox",
                "furn_stone_well",
                "furn_wood_crate",
                "furn_scarecrow"
            };

            foreach (string id in newShopIds)
            {
                if (!existingShopIds.Contains(id))
                {
                    shopEntries.Add(new ShopCatalogEntry { itemId = id, buyPriceOverride = 0, maxStock = -1 });
                    existingShopIds.Add(id);
                }
            }

            shopCatalog.Configure(shopEntries);
            EditorUtility.SetDirty(shopCatalog);

            List<string> shopErrs = shopCatalog.Validate(itemDb);
            if (shopErrs.Count > 0) throw new InvalidOperationException("ShopCatalog M6 errors:\n" + string.Join("\n", shopErrs));
            List<string> furnErrs = furnDb.Validate(itemDb, shopCatalog);
            if (furnErrs.Count > 0) throw new InvalidOperationException("FurnitureDatabase M6 errors:\n" + string.Join("\n", furnErrs));
        }

        private static FishDatabase BuildFishDatabase(ItemDatabase itemDb)
        {
            Directory.CreateDirectory(FishDataFolder);
            var icons = LoadM6ItemIcons();

            var specs = new (string assetName, string id, string name, FishRarity rarity, string itemId, float weight, string loc, float width, string iconKey)[]
            {
                ("Fish_Blue", "fish_blue", "Cá Xanh", FishRarity.Common, "fish_blue", 40f, "any", 0.34f, "icon_fish_blue"),
                ("Fish_Clownfish", "fish_clownfish", "Cá Hề", FishRarity.Common, "fish_clownfish", 28f, "shore", 0.32f, "icon_fish_clownfish"),
                ("Fish_Gold", "fish_gold", "Cá Vàng", FishRarity.Uncommon, "fish_gold", 18f, "any", 0.28f, "icon_fish_gold"),
                ("Fish_Jellyfish", "fish_jellyfish", "Sứa Mặt Trăng", FishRarity.Rare, "fish_jellyfish", 9f, "any", 0.24f, "icon_fish_jellyfish"),
                ("Fish_Rainbow", "fish_rainbow", "Cá Cầu Vồng", FishRarity.Epic, "fish_rainbow", 5f, "any", 0.22f, "icon_fish_rainbow")
            };

            var defs = new List<FishDefinition>(specs.Length);
            foreach (var s in specs)
            {
                string path = $"{FishDataFolder}/{s.assetName}.asset";
                FishDefinition def = AssetDatabase.LoadAssetAtPath<FishDefinition>(path);
                if (def == null)
                {
                    def = ScriptableObject.CreateInstance<FishDefinition>();
                    AssetDatabase.CreateAsset(def, path);
                }

                def.Configure(s.id, s.name, s.rarity, s.itemId, s.weight, s.loc, 6f, 24f, s.width, icons[s.iconKey]);
                EditorUtility.SetDirty(def);
                defs.Add(def);
            }

            FishDatabase db = AssetDatabase.LoadAssetAtPath<FishDatabase>(FishDatabasePath);
            if (db == null)
            {
                db = ScriptableObject.CreateInstance<FishDatabase>();
                AssetDatabase.CreateAsset(db, FishDatabasePath);
            }

            db.SetFish(defs);
            EditorUtility.SetDirty(db);
            List<string> errors = db.Validate(itemDb);
            if (errors.Count > 0) throw new InvalidOperationException("FishDatabase errors:\n" + string.Join("\n", errors));
            return db;
        }

        private static CraftingDatabase BuildCraftingDatabase(ItemDatabase itemDb)
        {
            Directory.CreateDirectory(RecipesDataFolder);

            var specs = new (string assetName, string id, string name, string desc, RecipeIngredient[] ings, string outputId, int outAmt)[]
            {
                ("Recipe_FishingRod", "recipe_fishing_rod", "Cần câu cá", "Chế tạo cần câu từ Gỗ và Đá.",
                    new[] { new RecipeIngredient { itemId = "res_wood", amount = 2 }, new RecipeIngredient { itemId = "res_stone", amount = 1 } },
                    "tool_fishing_rod", 1),
                ("Recipe_AnimalFeed", "recipe_animal_feed", "Cỏ thức ăn", "Làm 3 bó cỏ thức ăn cho vật nuôi.",
                    new[] { new RecipeIngredient { itemId = "crop_carrot", amount = 1 }, new RecipeIngredient { itemId = "res_wood", amount = 1 } },
                    "res_animal_feed", 3),
                ("Recipe_Chair", "recipe_chair", "Ghế gỗ thủ công", "Đóng ghế gỗ ấm áp từ 4 Gỗ.",
                    new[] { new RecipeIngredient { itemId = "res_wood", amount = 4 } },
                    "furn_chair", 1),
                ("Recipe_WoodCrate", "recipe_wood_crate", "Thùng gỗ trang trí", "Đóng thùng gỗ trang trại từ 3 Gỗ.",
                    new[] { new RecipeIngredient { itemId = "res_wood", amount = 3 } },
                    "furn_wood_crate", 1),
                ("Recipe_FlowerPot", "recipe_flower_pot", "Chậu hoa gốm", "Chế tác chậu hoa từ Đá và Dâu tây.",
                    new[] { new RecipeIngredient { itemId = "res_stone", amount = 2 }, new RecipeIngredient { itemId = "crop_strawberry", amount = 1 } },
                    "furn_flower_pot", 1),
                ("Recipe_FishSkewer", "recipe_fish_skewer", "Cá nướng thơm", "Nướng Cá Xanh trên than gỗ thơm lừng.",
                    new[] { new RecipeIngredient { itemId = "fish_blue", amount = 1 }, new RecipeIngredient { itemId = "res_wood", amount = 1 } },
                    "food_fish_skewer", 1),
                ("Recipe_VeggieSalad", "recipe_veggie_salad", "Salad nông trại", "Trộn salad tươi từ Cà rốt và Cà chua.",
                    new[] { new RecipeIngredient { itemId = "crop_carrot", amount = 1 }, new RecipeIngredient { itemId = "crop_tomato", amount = 1 } },
                    "food_veggie_salad", 1)
            };

            var defs = new List<RecipeDefinition>(specs.Length);
            foreach (var s in specs)
            {
                string path = $"{RecipesDataFolder}/{s.assetName}.asset";
                RecipeDefinition def = AssetDatabase.LoadAssetAtPath<RecipeDefinition>(path);
                if (def == null)
                {
                    def = ScriptableObject.CreateInstance<RecipeDefinition>();
                    AssetDatabase.CreateAsset(def, path);
                }
                def.Configure(s.id, s.name, s.desc, s.ings, s.outputId, s.outAmt);
                EditorUtility.SetDirty(def);
                defs.Add(def);
            }

            CraftingDatabase db = AssetDatabase.LoadAssetAtPath<CraftingDatabase>(CraftingDatabasePath);
            if (db == null)
            {
                db = ScriptableObject.CreateInstance<CraftingDatabase>();
                AssetDatabase.CreateAsset(db, CraftingDatabasePath);
            }
            db.SetRecipes(defs);
            EditorUtility.SetDirty(db);
            List<string> errors = db.Validate(itemDb);
            if (errors.Count > 0) throw new InvalidOperationException("CraftingDatabase errors:\n" + string.Join("\n", errors));
            return db;
        }

        private static AnimalDatabase BuildAnimalDatabase(ItemDatabase itemDb)
        {
            Directory.CreateDirectory(AnimalsDataFolder);
            var animSprites = AssetDatabase.LoadAllAssetsAtPath(DreamIslandProjectSetup.AnimalsM6SheetPath)
                .OfType<Sprite>()
                .ToDictionary(s => s.name, s => s);

            Sprite[] chickenFrames = { animSprites["animal_chicken_0"], animSprites["animal_chicken_1"], animSprites["animal_chicken_2"], animSprites["animal_chicken_3"] };
            Sprite[] rabbitFrames = { animSprites["animal_rabbit_0"], animSprites["animal_rabbit_1"], animSprites["animal_rabbit_2"], animSprites["animal_rabbit_3"] };

            AnimalDefinition chicken = CreateOrUpdateAnimalAsset(
                $"{AnimalsDataFolder}/Animal_Chicken.asset", "animal_chicken", "Gà Mái Mơ", AnimalSpecies.Chicken, "res_animal_feed", "prod_egg", 1, 1.05f, chickenFrames);
            AnimalDefinition rabbit = CreateOrUpdateAnimalAsset(
                $"{AnimalsDataFolder}/Animal_Rabbit.asset", "animal_rabbit", "Thỏ Bông Trắng", AnimalSpecies.Rabbit, "res_animal_feed", "prod_wool_tuft", 1, 1.15f, rabbitFrames);

            AnimalDatabase db = AssetDatabase.LoadAssetAtPath<AnimalDatabase>(AnimalDatabasePath);
            if (db == null)
            {
                db = ScriptableObject.CreateInstance<AnimalDatabase>();
                AssetDatabase.CreateAsset(db, AnimalDatabasePath);
            }

            db.SetAnimals(new[] { chicken, rabbit });
            EditorUtility.SetDirty(db);
            List<string> errors = db.Validate(itemDb);
            if (errors.Count > 0) throw new InvalidOperationException("AnimalDatabase errors:\n" + string.Join("\n", errors));
            return db;
        }

        private static AnimalDefinition CreateOrUpdateAnimalAsset(
            string path,
            string id,
            string displayName,
            AnimalSpecies species,
            string feedId,
            string productId,
            int amount,
            float speed,
            Sprite[] frames)
        {
            AnimalDefinition def = AssetDatabase.LoadAssetAtPath<AnimalDefinition>(path);
            if (def == null)
            {
                def = ScriptableObject.CreateInstance<AnimalDefinition>();
                AssetDatabase.CreateAsset(def, path);
            }
            def.Configure(id, displayName, species, feedId, productId, amount, speed, frames);
            EditorUtility.SetDirty(def);
            return def;
        }

        private static void ExpandQuestsToNine(ItemDatabase itemDb, QuestDatabase questDb)
        {
            var m6Quests = new (
                string assetName,
                string questId,
                string title,
                string desc,
                string prereqId,
                QuestObjectiveDefinition[] objectives,
                int rewardGold,
                string rewardItemId,
                int rewardItemAmount)[]
            {
                (
                    "Quest_07",
                    "q07_first_catch",
                    "Buổi câu cá yên bình",
                    "Mua hoặc chế tạo Cần câu cá và câu con cá đầu tiên tại cầu tàu.",
                    "q06_unlock_meadow",
                    new[] { new QuestObjectiveDefinition { description = "Câu cá bất kỳ", objectiveType = QuestObjectiveType.CatchFish, targetId = string.Empty, requiredCount = 1 } },
                    40,
                    "seed_sunflower",
                    2
                ),
                (
                    "Quest_08",
                    "q08_island_crafter",
                    "Thợ thủ công trên đảo",
                    "Dùng Bàn chế tạo gần nhà để chế tạo một vật phẩm hoặc món ăn.",
                    "q07_first_catch",
                    new[] { new QuestObjectiveDefinition { description = "Chế tạo vật phẩm", objectiveType = QuestObjectiveType.CraftItem, targetId = string.Empty, requiredCount = 1 } },
                    50,
                    "seed_pumpkin",
                    2
                ),
                (
                    "Quest_09",
                    "q09_cozy_caretaker",
                    "Người bạn của muông thú",
                    "Mua/chế tạo Cỏ thức ăn và cho Gà hoặc Thỏ trên đảo ăn.",
                    "q08_island_crafter",
                    new[] { new QuestObjectiveDefinition { description = "Chăm sóc vật nuôi", objectiveType = QuestObjectiveType.CareAnimal, targetId = string.Empty, requiredCount = 1 } },
                    80,
                    "furn_scarecrow",
                    1
                )
            };

            var list = new List<QuestDefinition>(questDb.Quests);
            var indexById = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null) indexById[list[i].QuestId] = i;
            }

            foreach (var s in m6Quests)
            {
                string path = $"{M4SceneAndAssetBuilder.QuestsDataFolder}/{s.assetName}.asset";
                QuestDefinition def = AssetDatabase.LoadAssetAtPath<QuestDefinition>(path);
                if (def == null)
                {
                    def = ScriptableObject.CreateInstance<QuestDefinition>();
                    AssetDatabase.CreateAsset(def, path);
                }

                def.Configure(s.questId, s.title, s.desc, s.prereqId, s.objectives, s.rewardGold, s.rewardItemId, s.rewardItemAmount);
                EditorUtility.SetDirty(def);

                if (indexById.TryGetValue(s.questId, out int idx)) list[idx] = def;
                else { indexById[s.questId] = list.Count; list.Add(def); }
            }

            questDb.SetQuests(list);
            EditorUtility.SetDirty(questDb);
            List<string> errors = questDb.Validate(itemDb);
            if (errors.Count > 0) throw new InvalidOperationException("QuestDatabase M6 errors:\n" + string.Join("\n", errors));
        }

        private static GameObject RebuildShopPanelWith20BuyRows()
        {
            var root = new GameObject("ShopPanel", typeof(RectTransform));
            M1SceneAndPrefabBuilder.StretchFull(root.GetComponent<RectTransform>());

            var panelRoot = new GameObject("OverlayRoot", typeof(RectTransform), typeof(Image));
            panelRoot.transform.SetParent(root.transform, false);
            M1SceneAndPrefabBuilder.StretchFull(panelRoot.GetComponent<RectTransform>());
            var backdrop = panelRoot.GetComponent<Image>();
            backdrop.color = new Color(0.08f, 0.06f, 0.05f, 0.48f);
            backdrop.raycastTarget = true;

            GameObject winGo = M1SceneAndPrefabBuilder.CreatePanelVisual(panelRoot.transform, "ShopWindow", Vector2.zero, new Vector2(860f, 520f), false);
            TMP_Text headerTitle = M1SceneAndPrefabBuilder.CreateTmpText(
                winGo.transform, "TitleLabel", "CỬA HÀNG ĐẢO", 26, FontStyles.Bold, new Vector2(22f, 464f), new Vector2(-320f, -14f));
            headerTitle.alignment = TextAlignmentOptions.Left;

            TMP_Text goldLabel = M1SceneAndPrefabBuilder.CreateTmpText(
                winGo.transform, "ShopGoldLabel", "Gold hiện có: 50 G", 20, FontStyles.Bold, new Vector2(480f, 466f), new Vector2(-120f, -16f));
            goldLabel.alignment = TextAlignmentOptions.Right;

            Button closeBtn = M1SceneAndPrefabBuilder.CreateButton(
                winGo.transform, "CloseButton", "Đóng", new Vector2(88f, 38f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -14f));

            TMP_Text buyHeading = M1SceneAndPrefabBuilder.CreateTmpText(
                winGo.transform, "BuyHeading", "Mua hạt giống, dụng cụ & nội thất", 18, FontStyles.Bold, new Vector2(24f, 424f), new Vector2(-444f, -64f));
            buyHeading.alignment = TextAlignmentOptions.Left;

            TMP_Text sellHeading = M1SceneAndPrefabBuilder.CreateTmpText(
                winGo.transform, "SellHeading", "Bán nông sản, cá & tài nguyên", 18, FontStyles.Bold, new Vector2(444f, 424f), new Vector2(-24f, -64f));
            sellHeading.alignment = TextAlignmentOptions.Left;

            ShopRowViewUI[] buyRows = M4SceneAndAssetBuilder.CreateShopScrollColumn(
                winGo.transform, "BuyScrollColumn", new Vector2(22f, -96f), new Vector2(398f, 368f), rowCount: 20, rowPrefix: "BuyRow");
            ShopRowViewUI[] sellRows = M4SceneAndAssetBuilder.CreateShopScrollColumn(
                winGo.transform, "SellScrollColumn", new Vector2(440f, -96f), new Vector2(398f, 368f), rowCount: 24, rowPrefix: "SellRow");

            TMP_Text statusLabel = M1SceneAndPrefabBuilder.CreateTmpText(
                winGo.transform, "StatusLabel", "Chọn vật phẩm để mua hoặc bán.", 17, FontStyles.Bold, new Vector2(22f, 14f), new Vector2(-22f, -470f));
            statusLabel.alignment = TextAlignmentOptions.Center;

            var shopUi = root.AddComponent<ShopPanelUI>();
            shopUi.Configure(panelRoot, goldLabel, statusLabel, closeBtn, buyRows, sellRows);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, M4SceneAndAssetBuilder.ShopPanelPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject RebuildQuestJournalScrollableWith9Rows()
        {
            var root = new GameObject("QuestJournalPanel", typeof(RectTransform));
            M1SceneAndPrefabBuilder.StretchFull(root.GetComponent<RectTransform>());

            var panelRoot = new GameObject("OverlayRoot", typeof(RectTransform), typeof(Image));
            panelRoot.transform.SetParent(root.transform, false);
            M1SceneAndPrefabBuilder.StretchFull(panelRoot.GetComponent<RectTransform>());
            var backdrop = panelRoot.GetComponent<Image>();
            backdrop.color = new Color(0.08f, 0.06f, 0.05f, 0.48f);
            backdrop.raycastTarget = true;

            GameObject winGo = M1SceneAndPrefabBuilder.CreatePanelVisual(panelRoot.transform, "JournalWindow", Vector2.zero, new Vector2(780f, 540f), false);

            TMP_Text headerTitle = M1SceneAndPrefabBuilder.CreateTmpText(
                winGo.transform, "TitleLabel", "SỔ NHIỆM VỤ [J]", 26, FontStyles.Bold, new Vector2(22f, 484f), new Vector2(-130f, -14f));
            headerTitle.alignment = TextAlignmentOptions.Left;

            Button closeBtn = M1SceneAndPrefabBuilder.CreateButton(
                winGo.transform, "CloseButton", "Đóng", new Vector2(88f, 38f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -14f));

            // ScrollRect for up to 10 Quests
            var scrollGo = new GameObject("QuestScroll", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            scrollGo.transform.SetParent(winGo.transform, false);
            var scrollRectTf = scrollGo.GetComponent<RectTransform>();
            scrollRectTf.anchorMin = new Vector2(0f, 1f);
            scrollRectTf.anchorMax = new Vector2(0f, 1f);
            scrollRectTf.pivot = new Vector2(0f, 1f);
            scrollRectTf.anchoredPosition = new Vector2(20f, -66f);
            scrollRectTf.sizeDelta = new Vector2(740f, 412f);
            scrollGo.GetComponent<Image>().color = new Color(0.84f, 0.78f, 0.68f, 0.20f);

            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(scrollGo.transform, false);
            var contentRect = contentGo.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = Vector2.zero;

            var vlg = contentGo.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childForceExpandWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandHeight = false;

            var fitter = contentGo.GetComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = scrollGo.GetComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 28f;
            scroll.viewport = scrollRectTf;
            scroll.content = contentRect;

            var questRows = new QuestRowViewUI[10];
            for (int i = 0; i < 10; i++)
            {
                questRows[i] = M4SceneAndAssetBuilder.CreateQuestRow(contentGo.transform, $"QuestRow_{i + 1}", Vector2.zero, 732f);
                var le = questRows[i].gameObject.AddComponent<LayoutElement>();
                le.minHeight = 62f;
                le.preferredHeight = 62f;
            }

            TMP_Text statusLabel = M1SceneAndPrefabBuilder.CreateTmpText(
                winGo.transform, "StatusLabel", "Nhấn [Nhận thưởng] khi hoàn thành mục tiêu.", 16, FontStyles.Bold, new Vector2(22f, 12f), new Vector2(-22f, -490f));
            statusLabel.alignment = TextAlignmentOptions.Center;

            var journalUi = root.AddComponent<QuestJournalUI>();
            journalUi.Configure(panelRoot, statusLabel, closeBtn, questRows);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, M4SceneAndAssetBuilder.QuestJournalPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildFishingMiniGamePanelPrefab()
        {
            M1SceneAndPrefabBuilder.EnsureParentDirectory(FishingMiniGamePrefabPath);

            var root = new GameObject("FishingMiniGamePanel", typeof(RectTransform));
            M1SceneAndPrefabBuilder.StretchFull(root.GetComponent<RectTransform>());

            var overlay = new GameObject("OverlayRoot", typeof(RectTransform), typeof(Image));
            overlay.transform.SetParent(root.transform, false);
            M1SceneAndPrefabBuilder.StretchFull(overlay.GetComponent<RectTransform>());
            overlay.GetComponent<Image>().color = new Color(0.08f, 0.06f, 0.05f, 0.56f);

            GameObject win = M1SceneAndPrefabBuilder.CreatePanelVisual(overlay.transform, "FishingWindow", Vector2.zero, new Vector2(560f, 260f), false);
            var winRect = win.GetComponent<RectTransform>();
            winRect.anchorMin = winRect.anchorMax = winRect.pivot = new Vector2(0.5f, 0.5f);

            M1SceneAndPrefabBuilder.CreateTmpText(
                win.transform, "TitleLabel", "CÂU CÁ THƯ GIÃN", 24, FontStyles.Bold, new Vector2(24f, 196f), new Vector2(-24f, -14f));

            var trackGo = new GameObject("BarTrack", typeof(RectTransform), typeof(Image));
            trackGo.transform.SetParent(win.transform, false);
            var trackRect = trackGo.GetComponent<RectTransform>();
            trackRect.anchorMin = trackRect.anchorMax = trackRect.pivot = new Vector2(0.5f, 0.5f);
            trackRect.anchoredPosition = new Vector2(0f, 18f);
            trackRect.sizeDelta = new Vector2(440f, 34f);
            trackGo.GetComponent<Image>().color = new Color(0.24f, 0.36f, 0.44f, 1f);

            var zoneGo = new GameObject("TargetZone", typeof(RectTransform), typeof(Image));
            zoneGo.transform.SetParent(trackGo.transform, false);
            var zoneRect = zoneGo.GetComponent<RectTransform>();
            zoneRect.anchorMin = zoneRect.anchorMax = zoneRect.pivot = new Vector2(0.5f, 0.5f);
            zoneRect.sizeDelta = new Vector2(132f, 30f);
            zoneGo.GetComponent<Image>().color = new Color(0.45f, 0.82f, 0.46f, 1f);

            var cursorGo = new GameObject("Cursor", typeof(RectTransform), typeof(Image));
            cursorGo.transform.SetParent(trackGo.transform, false);
            var cursorRect = cursorGo.GetComponent<RectTransform>();
            cursorRect.anchorMin = cursorRect.anchorMax = cursorRect.pivot = new Vector2(0.5f, 0.5f);
            cursorRect.sizeDelta = new Vector2(12f, 44f);
            cursorGo.GetComponent<Image>().color = new Color(0.98f, 0.36f, 0.30f, 1f);

            TMP_Text statusLabel = M1SceneAndPrefabBuilder.CreateTmpText(
                win.transform, "StatusLabel", "Bấm [Giật cần!] hoặc [Space] khi kim vào vùng xanh!", 16, FontStyles.Normal, new Vector2(24f, 64f), new Vector2(-24f, -146f));

            Vector2 c = new Vector2(0.5f, 0.5f);
            Button catchBtn = M1SceneAndPrefabBuilder.CreateButton(win.transform, "CatchButton", "Giật cần!", new Vector2(170f, 44f), c, c, new Vector2(-102f, -84f));
            Button cancelBtn = M1SceneAndPrefabBuilder.CreateButton(win.transform, "CancelButton", "Hủy", new Vector2(130f, 44f), c, c, new Vector2(102f, -84f));

            var ui = root.AddComponent<FishingMiniGameUI>();
            ui.Configure(overlay, trackRect, zoneRect, cursorRect, statusLabel, catchBtn, cancelBtn);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, FishingMiniGamePrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildCraftingPanelPrefab()
        {
            M1SceneAndPrefabBuilder.EnsureParentDirectory(CraftingPanelPrefabPath);

            var root = new GameObject("CraftingPanel", typeof(RectTransform));
            M1SceneAndPrefabBuilder.StretchFull(root.GetComponent<RectTransform>());

            var overlay = new GameObject("OverlayRoot", typeof(RectTransform), typeof(Image));
            overlay.transform.SetParent(root.transform, false);
            M1SceneAndPrefabBuilder.StretchFull(overlay.GetComponent<RectTransform>());
            overlay.GetComponent<Image>().color = new Color(0.08f, 0.06f, 0.05f, 0.52f);

            GameObject win = M1SceneAndPrefabBuilder.CreatePanelVisual(overlay.transform, "CraftingWindow", Vector2.zero, new Vector2(740f, 520f), false);
            var winRect = win.GetComponent<RectTransform>();
            winRect.anchorMin = winRect.anchorMax = winRect.pivot = new Vector2(0.5f, 0.5f);

            TMP_Text title = M1SceneAndPrefabBuilder.CreateTmpText(
                win.transform, "TitleLabel", "BÀN CHẾ TẠO", 26, FontStyles.Bold, new Vector2(24f, 464f), new Vector2(-130f, -14f));
            title.alignment = TextAlignmentOptions.Left;

            Button closeBtn = M1SceneAndPrefabBuilder.CreateButton(
                win.transform, "CloseButton", "Đóng", new Vector2(88f, 38f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -14f));

            var scrollGo = new GameObject("RecipeScroll", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            scrollGo.transform.SetParent(win.transform, false);
            var scrollRectTf = scrollGo.GetComponent<RectTransform>();
            scrollRectTf.anchorMin = new Vector2(0f, 1f);
            scrollRectTf.anchorMax = new Vector2(0f, 1f);
            scrollRectTf.pivot = new Vector2(0f, 1f);
            scrollRectTf.anchoredPosition = new Vector2(20f, -64f);
            scrollRectTf.sizeDelta = new Vector2(700f, 392f);
            scrollGo.GetComponent<Image>().color = new Color(0.84f, 0.78f, 0.68f, 0.20f);

            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(scrollGo.transform, false);
            var contentRect = contentGo.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = Vector2.zero;

            var vlg = contentGo.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childForceExpandWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandHeight = false;
            var fitter = contentGo.GetComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = scrollGo.GetComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 28f;
            scroll.viewport = scrollRectTf;
            scroll.content = contentRect;

            var rows = new RecipeRowViewUI[8];
            for (int i = 0; i < 8; i++)
            {
                rows[i] = CreateRecipeRow(contentGo.transform, $"RecipeRow_{i + 1}", 692f);
            }

            TMP_Text statusLabel = M1SceneAndPrefabBuilder.CreateTmpText(
                win.transform, "StatusLabel", "Chọn công thức bạn muốn chế tạo.", 16, FontStyles.Bold, new Vector2(22f, 14f), new Vector2(-22f, -470f));
            statusLabel.alignment = TextAlignmentOptions.Center;

            var ui = root.AddComponent<CraftingPanelUI>();
            ui.Configure(overlay, statusLabel, closeBtn, rows);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, CraftingPanelPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static RecipeRowViewUI CreateRecipeRow(Transform parent, string name, float width)
        {
            GameObject rowGo = M1SceneAndPrefabBuilder.CreatePanelVisual(parent, name, Vector2.zero, new Vector2(width, 58f), false);
            rowGo.GetComponent<Image>().color = new Color(0.95f, 0.91f, 0.83f, 1f);
            var le = rowGo.AddComponent<LayoutElement>();
            le.minHeight = 58f;
            le.preferredHeight = 58f;

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(rowGo.transform, false);
            var iconRect = iconGo.GetComponent<RectTransform>();
            iconRect.anchorMin = iconRect.anchorMax = new Vector2(0f, 0.5f);
            iconRect.pivot = new Vector2(0f, 0.5f);
            iconRect.anchoredPosition = new Vector2(10f, 0f);
            iconRect.sizeDelta = new Vector2(38f, 38f);
            var iconImg = iconGo.GetComponent<Image>();
            iconImg.preserveAspect = true;

            TMP_Text titleLabel = M1SceneAndPrefabBuilder.CreateTmpText(
                rowGo.transform, "TitleLabel", "Công thức", 17, FontStyles.Bold, new Vector2(58f, 28f), new Vector2(-134f, -6f));
            titleLabel.alignment = TextAlignmentOptions.Left;

            TMP_Text ingLabel = M1SceneAndPrefabBuilder.CreateTmpText(
                rowGo.transform, "IngredientsLabel", "Nguyên liệu", 14, FontStyles.Normal, new Vector2(58f, 4f), new Vector2(-134f, -28f));
            ingLabel.alignment = TextAlignmentOptions.Left;

            Button craftBtn = M1SceneAndPrefabBuilder.CreateButton(
                rowGo.transform, "CraftButton", "Chế tạo", new Vector2(110f, 40f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-10f, 0f));
            craftBtn.GetComponent<RectTransform>().pivot = new Vector2(1f, 0.5f);

            var row = rowGo.AddComponent<RecipeRowViewUI>();
            row.Configure(rowGo, iconImg, titleLabel, ingLabel, craftBtn);
            return row;
        }

        private static GameObject BuildFishingSpotPrefab()
        {
            M1SceneAndPrefabBuilder.EnsureParentDirectory(FishingSpotPrefabPath);

            var root = new GameObject("FishingSpot");
            root.tag = "Interactable";
            root.layer = LayerMask.NameToLayer("Interactable");

            var visualGo = new GameObject("WaterVisual");
            visualGo.transform.SetParent(root.transform, false);
            visualGo.transform.localPosition = new Vector3(0f, -0.75f, 0f);
            var sr = visualGo.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(DreamIslandProjectSetup.FishingSpotSpritePath);
            sr.sortingLayerName = "Water";
            sr.sortingOrder = 5;

            var trigger = root.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 1.25f;

            root.AddComponent<FishingSpot>();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, FishingSpotPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildCraftingStationPrefab()
        {
            M1SceneAndPrefabBuilder.EnsureParentDirectory(CraftingStationPrefabPath);

            var root = new GameObject("CraftingStation");
            root.tag = "Interactable";
            root.layer = LayerMask.NameToLayer("Interactable");

            var sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(DreamIslandProjectSetup.WorkbenchSpritePath);
            sr.sortingLayerName = "WorldActors";

            var trigger = root.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(1.4f, 1.3f);
            trigger.offset = new Vector2(0f, 0.3f);

            var bodyGo = new GameObject("BodyCollider");
            bodyGo.transform.SetParent(root.transform, false);
            bodyGo.layer = LayerMask.NameToLayer("Obstacles");
            var bodyCol = bodyGo.AddComponent<BoxCollider2D>();
            bodyCol.isTrigger = false;
            bodyCol.size = new Vector2(1.05f, 0.52f);
            bodyCol.offset = new Vector2(0f, 0.25f);

            root.AddComponent<CraftingStation>();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, CraftingStationPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildAnimalPrefab(string prefabPath, string goName, AnimalDefinition def)
        {
            M1SceneAndPrefabBuilder.EnsureParentDirectory(prefabPath);

            var root = new GameObject(goName);
            root.tag = "Interactable";
            root.layer = LayerMask.NameToLayer("Interactable");

            var sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = def.Frames != null && def.Frames.Length > 0 ? def.Frames[0] : null;
            sr.sortingLayerName = "WorldActors";

            var trigger = root.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 0.72f;
            trigger.offset = new Vector2(0f, 0.22f);

            var ctrl = root.AddComponent<AnimalController>();
            ctrl.Configure(goName, def, Vector2.zero, new Vector2(1.3f, 0.7f), sr, LayerMask.GetMask("Obstacles", "WorldBounds", "Player"));

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static void IntegrateM6IntoGameScene(
            FishDatabase fishDb,
            CraftingDatabase craftDb,
            AnimalDatabase animalDb,
            GameObject shopPanelPrefab,
            GameObject questPanelPrefab,
            GameObject fishingPanelPrefab,
            GameObject craftingPanelPrefab,
            GameObject fishingSpotPrefab,
            GameObject craftingStationPrefab,
            GameObject chickenPrefab,
            GameObject rabbitPrefab)
        {
            Scene scene = EditorSceneManager.OpenScene(DreamIslandValidator.GameScenePath, OpenSceneMode.Single);

            GameBootstrapper bootstrapper = UnityEngine.Object.FindAnyObjectByType<GameBootstrapper>(FindObjectsInactive.Include);
            ToastFeedbackUI toastUi = UnityEngine.Object.FindAnyObjectByType<ToastFeedbackUI>(FindObjectsInactive.Include);
            Canvas hudCanvas = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include)
                .FirstOrDefault(c => c.name == "HUDCanvas");
            Transform worldProps = GameObject.Find("WorldProps")?.transform;

            if (bootstrapper == null || hudCanvas == null || worldProps == null)
            {
                throw new InvalidOperationException("Game.unity is missing GameBootstrapper, HUDCanvas, or WorldProps.");
            }

            // Replace ShopPanel & QuestJournalPanel cleanly with upgraded M6 capacities
            DestroyExistingComponentGo<ShopPanelUI>();
            DestroyExistingComponentGo<QuestJournalUI>();
            DestroyExistingComponentGo<FishingMiniGameUI>();
            DestroyExistingComponentGo<CraftingPanelUI>();
            DestroyExistingComponentGo<FishingSpot>();
            DestroyExistingComponentGo<CraftingStation>();
            DestroyExistingComponentGo<AnimalController>();

            var shopPanelGo = (GameObject)PrefabUtility.InstantiatePrefab(shopPanelPrefab, hudCanvas.transform);
            shopPanelGo.name = "ShopPanel";
            ShopPanelUI shopPanelUi = shopPanelGo.GetComponent<ShopPanelUI>();

            var questPanelGo = (GameObject)PrefabUtility.InstantiatePrefab(questPanelPrefab, hudCanvas.transform);
            questPanelGo.name = "QuestJournalPanel";
            QuestJournalUI questJournalUi = questPanelGo.GetComponent<QuestJournalUI>();

            var fishingPanelGo = (GameObject)PrefabUtility.InstantiatePrefab(fishingPanelPrefab, hudCanvas.transform);
            fishingPanelGo.name = "FishingMiniGamePanel";
            FishingMiniGameUI fishingPanelUi = fishingPanelGo.GetComponent<FishingMiniGameUI>();

            var craftingPanelGo = (GameObject)PrefabUtility.InstantiatePrefab(craftingPanelPrefab, hudCanvas.transform);
            craftingPanelGo.name = "CraftingPanel";
            CraftingPanelUI craftingPanelUi = craftingPanelGo.GetComponent<CraftingPanelUI>();

            // Keep PausePanel & SettingsPanel above all M4/M6 panels
            Transform pausePanel = hudCanvas.transform.Find("PausePanel");
            Transform settingsPanel = hudCanvas.transform.Find("SettingsPanel");
            if (pausePanel != null) pausePanel.SetAsLastSibling();
            if (settingsPanel != null) settingsPanel.SetAsLastSibling();

            // Rebind M4 UI references cleanly on GameBootstrapper & ToastFeedbackUI
            var bootSer = new SerializedObject(bootstrapper);
            bootSer.FindProperty("m_ShopPanelUI").objectReferenceValue = shopPanelUi;
            bootSer.FindProperty("m_QuestJournalUI").objectReferenceValue = questJournalUi;
            bootSer.ApplyModifiedPropertiesWithoutUndo();

            if (toastUi != null)
            {
                var toastSer = new SerializedObject(toastUi);
                toastSer.FindProperty("m_ShopPanel").objectReferenceValue = shopPanelUi;
                toastSer.ApplyModifiedPropertiesWithoutUndo();
            }

            // World Crafting Station clear of all M2 ResourceNodes (-4.0, 1.8 is RockNode_West_01)
            var craftGo = (GameObject)PrefabUtility.InstantiatePrefab(craftingStationPrefab, worldProps);
            craftGo.name = "CraftingStation";
            craftGo.transform.position = new Vector3(-6.5f, 1.5f, 0f);
            CraftingStation craftingStation = craftGo.GetComponent<CraftingStation>();

            // World Fishing Spots at Home Dock edge & Meadow Farm South Shore edge (unobstructed LOS from dock/shore)
            var dockSpotGo = (GameObject)PrefabUtility.InstantiatePrefab(fishingSpotPrefab, worldProps);
            dockSpotGo.name = "FishingSpot_HomeDock";
            dockSpotGo.transform.position = new Vector3(0.5f, -6.80f, 0f);
            dockSpotGo.GetComponent<FishingSpot>().Configure("spot_home_dock", "shore", "Cầu tàu Home Cove");

            var meadowSpotGo = (GameObject)PrefabUtility.InstantiatePrefab(fishingSpotPrefab, worldProps);
            meadowSpotGo.name = "FishingSpot_MeadowShore";
            meadowSpotGo.transform.position = new Vector3(18.0f, -4.80f, 0f);
            meadowSpotGo.GetComponent<FishingSpot>().Configure("spot_meadow_shore", "shore", "Bờ Meadow Farm");

            // Cozy Animals in Home Cove & Meadow Farm (clear of all ResourceNodes & Fences)
            GameObject existingAnimalsContainer = GameObject.Find("WorldAnimals");
            if (existingAnimalsContainer != null) UnityEngine.Object.DestroyImmediate(existingAnimalsContainer);
            var animalsContainer = new GameObject("WorldAnimals");

            SpawnAnimalInstance(chickenPrefab, animalsContainer.transform, "chicken_home_1", animalDb.Animals[0], new Vector2(6.2f, -1.8f), new Vector2(1.0f, 0.6f));
            SpawnAnimalInstance(chickenPrefab, animalsContainer.transform, "chicken_home_2", animalDb.Animals[0], new Vector2(7.5f, -2.5f), new Vector2(1.0f, 0.6f));
            SpawnAnimalInstance(rabbitPrefab, animalsContainer.transform, "rabbit_home_1", animalDb.Animals[1], new Vector2(-6.8f, -1.8f), new Vector2(1.2f, 0.6f));
            SpawnAnimalInstance(rabbitPrefab, animalsContainer.transform, "rabbit_meadow_1", animalDb.Animals[1], new Vector2(17.0f, 1.8f), new Vector2(1.5f, 1.0f));

            bootstrapper.ConfigureM6References(fishDb, craftDb, animalDb, craftingStation, fishingPanelUi, craftingPanelUi);

            EditorSceneManager.SaveScene(scene, DreamIslandValidator.GameScenePath);
        }

        private static void SpawnAnimalInstance(
            GameObject prefab,
            Transform parent,
            string instanceId,
            AnimalDefinition def,
            Vector2 homeCenter,
            Vector2 halfExtents)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = instanceId;
            var ctrl = go.GetComponent<AnimalController>();
            ctrl.Configure(instanceId, def, homeCenter, halfExtents, go.GetComponent<SpriteRenderer>(), LayerMask.GetMask("Obstacles", "WorldBounds", "Player"));
        }

        private static void DestroyExistingComponentGo<T>() where T : Component
        {
            T[] found = UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include);
            for (int i = 0; i < found.Length; i++)
            {
                if (found[i] != null) UnityEngine.Object.DestroyImmediate(found[i].gameObject);
            }
        }
    }
}
