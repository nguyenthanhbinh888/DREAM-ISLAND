using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.Tilemaps;

namespace DreamIsland.Editor
{
    /// <summary>
    /// Idempotent project setup utility for M0.5 (Vietnamese TMP fonts, art import standards)
    /// and M1.1 (tags, layers, sorting layers, top-down Physics2D, URP 2D Y-sorting, sliced tiles).
    /// </summary>
    public static class DreamIslandProjectSetup
    {
        public const float PixelsPerUnit = 32f;

        private const string Renderer2DPath = "Assets/Settings/Renderer2D.asset";
        private const string TagManagerPath = "ProjectSettings/TagManager.asset";
        private const string PlayerSheetPath = "Assets/_DreamIsland/Art/Characters/spr_char_player_prototype.png";
        private const string TileSheetPath = "Assets/_DreamIsland/Art/Environment/spr_tile_island_prototype.png";
        private const string CottagePath = "Assets/_DreamIsland/Art/Environment/spr_world_cottage_prototype.png";
        private const string TreePath = "Assets/_DreamIsland/Art/Environment/spr_world_tree_prototype.png";
        private const string SignpostPath = "Assets/_DreamIsland/Art/Environment/spr_world_signpost_prototype.png";
        private const string UiPanelPath = "Assets/_DreamIsland/Art/UI/spr_ui_panel_prototype.png";
        public const string ItemsSheetPath = "Assets/_DreamIsland/Art/Items/spr_items_m2_sheet.png";
        public const string TreeStumpPath = "Assets/_DreamIsland/Art/Environment/spr_world_tree_stump_prototype.png";
        public const string RockNodePath = "Assets/_DreamIsland/Art/Environment/spr_world_rock_node_prototype.png";
        public const string RockRubblePath = "Assets/_DreamIsland/Art/Environment/spr_world_rock_rubble_prototype.png";
        public const string UiSlotPath = "Assets/_DreamIsland/Art/UI/spr_ui_slot_prototype.png";
        public const string UiBagIconPath = "Assets/_DreamIsland/Art/UI/spr_ui_bag_icon.png";
        public const string FarmSoilSheetPath = "Assets/_DreamIsland/Art/Environment/spr_farm_soil_sheet.png";
        public const string CropsSheetPath = "Assets/_DreamIsland/Art/Crops/spr_crops_sheet.png";
        public const string BedSpritePath = "Assets/_DreamIsland/Art/Environment/spr_world_bed_prototype.png";
        public const string TileHighlightPath = "Assets/_DreamIsland/Art/UI/spr_world_tile_highlight.png";
        public const string ShopStandSpritePath = "Assets/_DreamIsland/Art/Environment/spr_world_shop_stand_prototype.png";
        public const string GoldCoinIconPath = "Assets/_DreamIsland/Art/UI/spr_ui_gold_coin.png";
        public const string QuestScrollIconPath = "Assets/_DreamIsland/Art/UI/spr_ui_quest_icon.png";

        public const string FurnChairPath = "Assets/_DreamIsland/Art/Furniture/spr_furn_chair.png";
        public const string FurnTablePath = "Assets/_DreamIsland/Art/Furniture/spr_furn_table.png";
        public const string FurnFlowerPotPath = "Assets/_DreamIsland/Art/Furniture/spr_furn_flower_pot.png";
        public const string FurnGardenLampPath = "Assets/_DreamIsland/Art/Furniture/spr_furn_garden_lamp.png";
        public const string FurnWoodenFencePath = "Assets/_DreamIsland/Art/Furniture/spr_furn_wooden_fence.png";
        public const string FurnStoneBenchPath = "Assets/_DreamIsland/Art/Furniture/spr_furn_stone_bench.png";
        public const string BridgeBrokenPath = "Assets/_DreamIsland/Art/Environment/spr_world_bridge_broken.png";
        public const string BridgeRestoredPath = "Assets/_DreamIsland/Art/Environment/spr_world_bridge_restored.png";

        // M6 Stretch Content Sprites
        public const string ItemsM6SheetPath = "Assets/_DreamIsland/Art/Items/spr_items_m6_sheet.png";
        public const string CropsM6SheetPath = "Assets/_DreamIsland/Art/Crops/spr_crops_m6_sheet.png";
        public const string AnimalsM6SheetPath = "Assets/_DreamIsland/Art/Animals/spr_animals_m6_sheet.png";
        public const string WorkbenchSpritePath = "Assets/_DreamIsland/Art/Environment/spr_world_workbench.png";
        public const string FishingSpotSpritePath = "Assets/_DreamIsland/Art/Environment/spr_world_fishing_spot.png";
        public const string FurnMailboxPath = "Assets/_DreamIsland/Art/Furniture/spr_furn_mailbox.png";
        public const string FurnStoneWellPath = "Assets/_DreamIsland/Art/Furniture/spr_furn_stone_well.png";
        public const string FurnWoodCratePath = "Assets/_DreamIsland/Art/Furniture/spr_furn_wood_crate.png";
        public const string FurnScarecrowPath = "Assets/_DreamIsland/Art/Furniture/spr_furn_scarecrow.png";

        // Cozy Living Island Sprites
        public const string NpcsCozySheetPath = "Assets/_DreamIsland/Art/Characters/spr_npcs_cozy_sheet.png";
        public const string CozyUiIconsPath = "Assets/_DreamIsland/Art/UI/spr_ui_cozy_icons.png";
        public const string HomeMailboxPath = "Assets/_DreamIsland/Art/Environment/spr_world_mailbox_home.png";
        public const string MapIconPath = "Assets/_DreamIsland/Art/UI/spr_ui_map_icon.png";

        private const string RegularFontTtfPath = "Assets/_DreamIsland/Art/UI/Fonts/Inter-Regular.ttf";
        private const string SemiBoldFontTtfPath = "Assets/_DreamIsland/Art/UI/Fonts/Inter-SemiBold.ttf";
        public const string RegularFontAssetPath = "Assets/_DreamIsland/Art/UI/Fonts/Inter-Regular SDF.asset";
        public const string SemiBoldFontAssetPath = "Assets/_DreamIsland/Art/UI/Fonts/Inter-SemiBold SDF.asset";
        public const string TilesFolder = "Assets/_DreamIsland/Tilemaps/Tiles";

        private const string VietnamesePreloadCharacters =
            " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~" +
            "ÀÁÂÃÈÉÊÌÍÒÓÔÕÙÚÝàáâãèéêìíòóôõùúýĂăĐđĨĩŨũƠơƯư" +
            "ẠạẢảẤấẦầẨẩẪẫẬậẮắẰằẲẳẴẵẶặẸẹẺẻẼẽẾếỀềỂểỄễỆệ" +
            "ỈỉỊịỌọỎỏỐốỒồỔổỖỗỘộỚớỜờỞởỠỡỢợỤụỦủỨứỪừỬửỮữỰự" +
            "ỲỳỴỵỶỷỸỹ–—…•°";

        public static readonly string[] RequiredTags = { "Player", "Interactable", "IslandBounds" };

        public static readonly (int index, string name)[] RequiredUserLayers =
        {
            (6, "Player"),
            (7, "Obstacles"),
            (8, "Interactable"),
            (9, "WorldBounds")
        };

        public static readonly string[] RequiredSortingLayers =
        {
            "Default",
            "Water",
            "Ground",
            "GroundDetail",
            "WorldActors",
            "OverheadVFX",
            "WorldUI"
        };

        [MenuItem("Tools/DreamIsland/Setup/Run M0.5 & M1.1 Foundation Setup")]
        public static void ExecuteMenu()
        {
            ApplyAll();
            Debug.Log("[DreamIslandProjectSetup] M0.5 & M1.1 Foundation Setup completed cleanly.");
        }

        public static void ExecuteCli()
        {
            try
            {
                ApplyAll();
                Debug.Log("[DreamIslandProjectSetup] CLI M0.5 & M1.1 Foundation Setup succeeded.");
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorApplication.Exit(1);
            }
        }

        public static void ApplyAll()
        {
            ConfigurePhysics2D();
            ConfigureTagsAndLayers();
            ConfigureRenderer2D();
            ConfigureProjectMetadata();
            ConfigureSpritesAndTiles();
            ConfigureVietnameseFonts();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static void ConfigurePhysics2D()
        {
            Physics2D.gravity = Vector2.zero;
            var physicsAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/Physics2DSettings.asset");
            if (physicsAssets != null && physicsAssets.Length > 0)
            {
                var serialized = new SerializedObject(physicsAssets[0]);
                var gravityProp = serialized.FindProperty("m_Gravity");
                if (gravityProp != null)
                {
                    gravityProp.vector2Value = Vector2.zero;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
                EditorUtility.SetDirty(physicsAssets[0]);
            }
        }

        private static void ConfigureTagsAndLayers()
        {
            var tagManagerAssets = AssetDatabase.LoadAllAssetsAtPath(TagManagerPath);
            if (tagManagerAssets == null || tagManagerAssets.Length == 0)
            {
                throw new InvalidOperationException("Unable to load ProjectSettings/TagManager.asset");
            }

            var serialized = new SerializedObject(tagManagerAssets[0]);

            // Tags
            var tagsProp = serialized.FindProperty("tags");
            foreach (string tag in RequiredTags)
            {
                bool exists = false;
                for (int i = 0; i < tagsProp.arraySize; i++)
                {
                    if (tagsProp.GetArrayElementAtIndex(i).stringValue == tag)
                    {
                        exists = true;
                        break;
                    }
                }

                if (!exists)
                {
                    int idx = tagsProp.arraySize;
                    tagsProp.InsertArrayElementAtIndex(idx);
                    tagsProp.GetArrayElementAtIndex(idx).stringValue = tag;
                }
            }

            // User Physics Layers
            var layersProp = serialized.FindProperty("layers");
            foreach (var (index, name) in RequiredUserLayers)
            {
                if (index < layersProp.arraySize)
                {
                    layersProp.GetArrayElementAtIndex(index).stringValue = name;
                }
            }

            // Sorting Layers (preserve Default uniqueID = 0, append/ensure order cleanly)
            var sortingLayersProp = serialized.FindProperty("m_SortingLayers");
            var existingIds = new Dictionary<string, uint>();
            for (int i = 0; i < sortingLayersProp.arraySize; i++)
            {
                var el = sortingLayersProp.GetArrayElementAtIndex(i);
                string n = el.FindPropertyRelative("name").stringValue;
                uint id = (uint)el.FindPropertyRelative("uniqueID").intValue;
                existingIds[n] = id;
            }

            uint nextId = 1001;
            foreach (uint id in existingIds.Values)
            {
                if (id >= nextId) nextId = id + 1;
            }

            sortingLayersProp.ClearArray();
            for (int i = 0; i < RequiredSortingLayers.Length; i++)
            {
                string layerName = RequiredSortingLayers[i];
                sortingLayersProp.InsertArrayElementAtIndex(i);
                var el = sortingLayersProp.GetArrayElementAtIndex(i);
                el.FindPropertyRelative("name").stringValue = layerName;

                uint uid = layerName == "Default"
                    ? 0u
                    : (existingIds.TryGetValue(layerName, out uint prev) && prev != 0u ? prev : nextId++);
                el.FindPropertyRelative("uniqueID").intValue = unchecked((int)uid);
                el.FindPropertyRelative("locked").boolValue = false;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureRenderer2D()
        {
            var rendererData = AssetDatabase.LoadAssetAtPath<Renderer2DData>(Renderer2DPath);
            if (rendererData == null)
            {
                throw new InvalidOperationException($"Missing Renderer2DData at {Renderer2DPath}");
            }

            var serialized = new SerializedObject(rendererData);
            var sortModeProp = serialized.FindProperty("m_TransparencySortMode");
            var sortAxisProp = serialized.FindProperty("m_TransparencySortAxis");
            sortModeProp.intValue = (int)TransparencySortMode.CustomAxis;
            sortAxisProp.vector3Value = new Vector3(0f, 1f, 0f);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(rendererData);
        }

        private static void ConfigureM6Sprites()
        {
            if (File.Exists(ItemsM6SheetPath))
            {
                var m6Items = new (string name, int col, int rowFromTop)[]
                {
                    ("icon_tool_fishing_rod", 0, 0),
                    ("icon_fish_blue", 1, 0),
                    ("icon_fish_clownfish", 2, 0),
                    ("icon_fish_gold", 3, 0),
                    ("icon_fish_jellyfish", 0, 1),
                    ("icon_fish_rainbow", 1, 1),
                    ("icon_seed_sunflower", 2, 1),
                    ("icon_crop_sunflower", 3, 1),
                    ("icon_seed_pumpkin", 0, 2),
                    ("icon_crop_pumpkin", 1, 2),
                    ("icon_res_animal_feed", 2, 2),
                    ("icon_prod_egg", 3, 2),
                    ("icon_prod_wool", 0, 3),
                    ("icon_food_fish_skewer", 1, 3),
                    ("icon_food_veggie_salad", 2, 3)
                };

                var rects = m6Items.Select(icon => CreateSpriteRect(
                    icon.name,
                    new Rect(icon.col * 32, (3 - icon.rowFromTop) * 32, 32, 32),
                    new Vector2(0.5f, 0.5f))).ToList();
                ConfigureMultipleSpriteSheet(ItemsM6SheetPath, rects);
            }

            if (File.Exists(CropsM6SheetPath))
            {
                string[] m6Crops = { "sunflower", "pumpkin" };
                var cropRects = new List<SpriteRect>(8);
                for (int row = 0; row < m6Crops.Length; row++)
                {
                    for (int stage = 0; stage < 4; stage++)
                    {
                        cropRects.Add(CreateSpriteRect(
                            $"crop_{m6Crops[row]}_{stage}",
                            new Rect(stage * 32, (1 - row) * 32, 32, 32),
                            new Vector2(0.5f, 0.15f)));
                    }
                }
                ConfigureMultipleSpriteSheet(CropsM6SheetPath, cropRects);
            }

            if (File.Exists(AnimalsM6SheetPath))
            {
                string[] animals = { "chicken", "rabbit" };
                var animalRects = new List<SpriteRect>(8);
                for (int row = 0; row < animals.Length; row++)
                {
                    for (int frame = 0; frame < 4; frame++)
                    {
                        animalRects.Add(CreateSpriteRect(
                            $"animal_{animals[row]}_{frame}",
                            new Rect(frame * 32, (1 - row) * 32, 32, 32),
                            new Vector2(0.5f, 0.15f)));
                    }
                }
                ConfigureMultipleSpriteSheet(AnimalsM6SheetPath, animalRects);
            }

            if (File.Exists(WorkbenchSpritePath)) ConfigureSingleSprite(WorkbenchSpritePath, new Vector2(0.5f, 0.18f), Vector4.zero);
            if (File.Exists(FishingSpotSpritePath)) ConfigureSingleSprite(FishingSpotSpritePath, new Vector2(0.5f, 0.50f), Vector4.zero);
            if (File.Exists(FurnMailboxPath)) ConfigureSingleSprite(FurnMailboxPath, new Vector2(0.5f, 0.28f), Vector4.zero);
            if (File.Exists(FurnStoneWellPath)) ConfigureSingleSprite(FurnStoneWellPath, new Vector2(0.5f, 0.35f), Vector4.zero);
            if (File.Exists(FurnWoodCratePath)) ConfigureSingleSprite(FurnWoodCratePath, new Vector2(0.5f, 0.40f), Vector4.zero);
            if (File.Exists(FurnScarecrowPath)) ConfigureSingleSprite(FurnScarecrowPath, new Vector2(0.5f, 0.20f), Vector4.zero);

            ConfigureCozyLivingSprites();
        }

        private static void ConfigureCozyLivingSprites()
        {
            if (File.Exists(NpcsCozySheetPath))
            {
                // Row 0 top (unityY=32): Bác Ba; Row 1 bottom (unityY=0): Bé Mây
                string[] npcPrefixes = { "npc_ba", "npc_may" };
                var npcRects = new List<SpriteRect>(8);
                for (int row = 0; row < npcPrefixes.Length; row++)
                {
                    int unityY = (1 - row) * 32;
                    for (int frame = 0; frame < 4; frame++)
                    {
                        npcRects.Add(CreateSpriteRect(
                            $"{npcPrefixes[row]}_{frame}",
                            new Rect(frame * 32, unityY, 32, 32),
                            new Vector2(0.5f, 0.125f)));
                    }
                }
                ConfigureMultipleSpriteSheet(NpcsCozySheetPath, npcRects);
            }

            if (File.Exists(CozyUiIconsPath))
            {
                var cozyIcons = new (string name, int col)[]
                {
                    ("icon_weather_sun", 0),
                    ("icon_weather_rain", 1),
                    ("icon_social_heart", 2)
                };
                var iconRects = cozyIcons.Select(ic => CreateSpriteRect(
                    ic.name,
                    new Rect(ic.col * 32, 0, 32, 32),
                    new Vector2(0.5f, 0.5f))).ToList();
                ConfigureMultipleSpriteSheet(CozyUiIconsPath, iconRects);
            }

            if (File.Exists(HomeMailboxPath))
            {
                ConfigureSingleSprite(HomeMailboxPath, new Vector2(0.5f, 0.125f), Vector4.zero);
            }

            if (File.Exists(MapIconPath))
            {
                ConfigureSingleSprite(MapIconPath, new Vector2(0.5f, 0.5f), Vector4.zero);
            }
        }

        private static void ConfigureProjectMetadata()
        {
            PlayerSettings.productName = "DREAM ISLAND";
            if (PlayerSettings.companyName == "DefaultCompany")
            {
                PlayerSettings.companyName = "DreamIslandStudio";
            }
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        }

        private static void ConfigureSpritesAndTiles()
        {
            // Player sheet: 128x128 (4 cols x 4 rows of 32x32). Unity bottom-left origin!
            var playerRects = new List<SpriteRect>(16);
            string[] dirs = { "down", "up", "left", "right" };
            for (int rowFromTop = 0; rowFromTop < 4; rowFromTop++)
            {
                int unityY = (3 - rowFromTop) * 32;
                for (int col = 0; col < 4; col++)
                {
                    playerRects.Add(CreateSpriteRect(
                        $"player_{dirs[rowFromTop]}_{col}",
                        new Rect(col * 32, unityY, 32, 32),
                        new Vector2(0.5f, 0.125f)));
                }
            }
            ConfigureMultipleSpriteSheet(PlayerSheetPath, playerRects);

            // Tile sheet: 256x64 (8 cols x 2 rows of 32x32)
            var tileDefs = new (string name, int col, int rowFromTop, Tile.ColliderType colliderType)[]
            {
                ("tile_deep_water",    0, 0, Tile.ColliderType.Grid),
                ("tile_shallow_water", 1, 0, Tile.ColliderType.Grid),
                ("tile_grass",         2, 0, Tile.ColliderType.None),
                ("tile_flowers",       3, 0, Tile.ColliderType.None),
                ("tile_sand",          4, 0, Tile.ColliderType.None),
                ("tile_dirt_path",     5, 0, Tile.ColliderType.None),
                ("tile_wood_deck",     6, 0, Tile.ColliderType.None),
                ("tile_fence",         7, 0, Tile.ColliderType.Grid),
                ("tile_rock",          0, 1, Tile.ColliderType.Grid),
                ("tile_bush",          1, 1, Tile.ColliderType.Grid),
                ("tile_pebbles",       2, 1, Tile.ColliderType.None)
            };

            var tileRects = tileDefs.Select(t => CreateSpriteRect(
                t.name,
                new Rect(t.col * 32, (1 - t.rowFromTop) * 32, 32, 32),
                new Vector2(0.5f, 0.5f))).ToList();
            ConfigureMultipleSpriteSheet(TileSheetPath, tileRects);

            // Single props & 9-slice UI panel
            ConfigureSingleSprite(CottagePath, new Vector2(0.5f, 0.10f), Vector4.zero);
            ConfigureSingleSprite(TreePath, new Vector2(0.5f, 0.125f), Vector4.zero);
            ConfigureSingleSprite(SignpostPath, new Vector2(0.5f, 0.125f), Vector4.zero);
            ConfigureSingleSprite(UiPanelPath, new Vector2(0.5f, 0.5f), new Vector4(12f, 12f, 12f, 12f));

            // M2 items sheet (128x96 = 4 cols x 3 rows of 32x32 icons)
            var itemIconNames = new (string name, int col, int rowFromTop)[]
            {
                ("icon_tool_axe", 0, 0),
                ("icon_tool_pickaxe", 1, 0),
                ("icon_tool_hoe", 2, 0),
                ("icon_tool_watering_can", 3, 0),
                ("icon_res_wood", 0, 1),
                ("icon_res_stone", 1, 1),
                ("icon_seed_carrot", 2, 1),
                ("icon_seed_tomato", 3, 1),
                ("icon_seed_strawberry", 0, 2),
                ("icon_crop_carrot", 1, 2),
                ("icon_crop_tomato", 2, 2),
                ("icon_crop_strawberry", 3, 2)
            };

            var itemRects = itemIconNames.Select(icon => CreateSpriteRect(
                icon.name,
                new Rect(icon.col * 32, (2 - icon.rowFromTop) * 32, 32, 32),
                new Vector2(0.5f, 0.5f))).ToList();
            ConfigureMultipleSpriteSheet(ItemsSheetPath, itemRects);

            ConfigureSingleSprite(TreeStumpPath, new Vector2(0.5f, 0.125f), Vector4.zero);
            ConfigureSingleSprite(RockNodePath, new Vector2(0.5f, 0.125f), Vector4.zero);
            ConfigureSingleSprite(RockRubblePath, new Vector2(0.5f, 0.125f), Vector4.zero);
            ConfigureSingleSprite(UiSlotPath, new Vector2(0.5f, 0.5f), new Vector4(6f, 6f, 6f, 6f));
            ConfigureSingleSprite(UiBagIconPath, new Vector2(0.5f, 0.5f), Vector4.zero);

            // M3 farming, sleep bed & world tile highlight sprites
            var soilSpecs = new (string name, int col)[]
            {
                ("soil_arable_border", 0),
                ("soil_tilled_dry", 1),
                ("soil_tilled_watered", 2),
            };
            var soilRects = soilSpecs.Select(s => CreateSpriteRect(
                s.name,
                new Rect(s.col * 32, 0, 32, 32),
                new Vector2(0.5f, 0.5f))).ToList();
            ConfigureMultipleSpriteSheet(FarmSoilSheetPath, soilRects);

            string[] cropKeys = { "carrot", "tomato", "strawberry" };
            var cropRects = new List<SpriteRect>(12);
            for (int row = 0; row < cropKeys.Length; row++)
            {
                for (int stage = 0; stage < 4; stage++)
                {
                    cropRects.Add(CreateSpriteRect(
                        $"crop_{cropKeys[row]}_{stage}",
                        new Rect(stage * 32, (2 - row) * 32, 32, 32),
                        new Vector2(0.5f, 0.15f)));
                }
            }
            ConfigureMultipleSpriteSheet(CropsSheetPath, cropRects);

            ConfigureSingleSprite(BedSpritePath, new Vector2(0.5f, 0.15f), Vector4.zero);
            ConfigureSingleSprite(TileHighlightPath, new Vector2(0.5f, 0.5f), Vector4.zero);
            ConfigureSingleSprite(ShopStandSpritePath, new Vector2(0.5f, 0.12f), Vector4.zero);
            ConfigureSingleSprite(GoldCoinIconPath, new Vector2(0.5f, 0.5f), Vector4.zero);
            ConfigureSingleSprite(QuestScrollIconPath, new Vector2(0.5f, 0.5f), Vector4.zero);

            ConfigureSingleSprite(FurnChairPath, new Vector2(0.5f, 0.42f), Vector4.zero);
            ConfigureSingleSprite(FurnTablePath, new Vector2(0.5f, 0.42f), Vector4.zero);
            ConfigureSingleSprite(FurnFlowerPotPath, new Vector2(0.5f, 0.38f), Vector4.zero);
            ConfigureSingleSprite(FurnGardenLampPath, new Vector2(0.5f, 0.25f), Vector4.zero);
            ConfigureSingleSprite(FurnWoodenFencePath, new Vector2(0.5f, 0.38f), Vector4.zero);
            ConfigureSingleSprite(FurnStoneBenchPath, new Vector2(0.5f, 0.50f), Vector4.zero);
            ConfigureSingleSprite(BridgeBrokenPath, new Vector2(0.5f, 0.50f), Vector4.zero);
            ConfigureSingleSprite(BridgeRestoredPath, new Vector2(0.5f, 0.50f), Vector4.zero);

            ConfigureM6Sprites();

            // Create Tile assets
            Directory.CreateDirectory(TilesFolder);
            var spritesByName = AssetDatabase.LoadAllAssetsAtPath(TileSheetPath)
                .OfType<Sprite>()
                .ToDictionary(s => s.name, s => s);

            foreach (var def in tileDefs)
            {
                if (!spritesByName.TryGetValue(def.name, out Sprite sprite))
                {
                    throw new InvalidOperationException($"Sliced sprite '{def.name}' missing from {TileSheetPath}");
                }

                string tileAssetPath = $"{TilesFolder}/{def.name}.asset";
                Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(tileAssetPath);
                if (tile == null)
                {
                    tile = ScriptableObject.CreateInstance<Tile>();
                    AssetDatabase.CreateAsset(tile, tileAssetPath);
                }

                tile.sprite = sprite;
                tile.colliderType = def.colliderType;
                tile.color = Color.white;
                EditorUtility.SetDirty(tile);
            }
        }

        private static SpriteRect CreateSpriteRect(string name, Rect rect, Vector2 pivot)
        {
            return new SpriteRect
            {
                name = name,
                rect = rect,
                alignment = SpriteAlignment.Custom,
                pivot = pivot,
                border = Vector4.zero,
                spriteID = GUID.Generate()
            };
        }

        private static void ConfigureMultipleSpriteSheet(string assetPath, List<SpriteRect> desiredRects)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                throw new InvalidOperationException($"TextureImporter not found at {assetPath}");
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            dataProvider.InitSpriteEditorDataProvider();

            var existing = dataProvider.GetSpriteRects()?.ToDictionary(r => r.name, r => r.spriteID)
                           ?? new Dictionary<string, GUID>();
            foreach (var rect in desiredRects)
            {
                if (existing.TryGetValue(rect.name, out GUID existingGuid))
                {
                    rect.spriteID = existingGuid;
                }
            }

            dataProvider.SetSpriteRects(desiredRects.ToArray());
            var nameFileIdProvider = dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            if (nameFileIdProvider != null)
            {
                var pairs = desiredRects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)).ToList();
                nameFileIdProvider.SetNameFileIdPairs(pairs);
            }

            dataProvider.Apply();
            importer.SaveAndReimport();
        }

        private static void ConfigureSingleSprite(string assetPath, Vector2 pivot, Vector4 border)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                throw new InvalidOperationException($"TextureImporter not found at {assetPath}");
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            settings.spriteBorder = border;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        private static void ConfigureVietnameseFonts()
        {
            var tmpSettings = Resources.Load<TMP_Settings>("TMP Settings");
            if (tmpSettings == null)
            {
                throw new InvalidOperationException("TMP Settings not found in Resources. Import TMP Essential Resources first.");
            }

            var serializedSettings = new SerializedObject(tmpSettings);
            var clearDynamicProp = serializedSettings.FindProperty("m_ClearDynamicDataOnBuild");
            if (clearDynamicProp != null)
            {
                clearDynamicProp.boolValue = false;
                serializedSettings.ApplyModifiedPropertiesWithoutUndo();
            }

            TMP_FontAsset regularSdf = EnsureTmpFontAsset(RegularFontTtfPath, RegularFontAssetPath);
            TMP_FontAsset semiBoldSdf = EnsureTmpFontAsset(SemiBoldFontTtfPath, SemiBoldFontAssetPath);

            serializedSettings.Update();
            var defaultFontProp = serializedSettings.FindProperty("m_defaultFontAsset");
            defaultFontProp.objectReferenceValue = regularSdf;

            var fallbackProp = serializedSettings.FindProperty("m_fallbackFontAssets");
            bool hasSemiBoldFallback = false;
            for (int i = 0; i < fallbackProp.arraySize; i++)
            {
                if (fallbackProp.GetArrayElementAtIndex(i).objectReferenceValue == semiBoldSdf)
                {
                    hasSemiBoldFallback = true;
                    break;
                }
            }
            if (!hasSemiBoldFallback)
            {
                int idx = fallbackProp.arraySize;
                fallbackProp.InsertArrayElementAtIndex(idx);
                fallbackProp.GetArrayElementAtIndex(idx).objectReferenceValue = semiBoldSdf;
            }

            serializedSettings.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(tmpSettings);
        }

        private static void DisableClearDynamicDataOnBuild(TMP_FontAsset fontAsset)
        {
            var serialized = new SerializedObject(fontAsset);
            var prop = serialized.FindProperty("m_ClearDynamicDataOnBuild");
            if (prop != null)
            {
                prop.boolValue = false;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static TMP_FontAsset EnsureTmpFontAsset(string ttfAssetPath, string sdfAssetPath)
        {
            var fontImporter = AssetImporter.GetAtPath(ttfAssetPath) as TrueTypeFontImporter;
            if (fontImporter != null)
            {
                fontImporter.fontTextureCase = FontTextureCase.Dynamic;
                fontImporter.includeFontData = true;
                fontImporter.SaveAndReimport();
            }

            var sourceFont = AssetDatabase.LoadAssetAtPath<Font>(ttfAssetPath);
            if (sourceFont == null)
            {
                throw new InvalidOperationException($"Source font missing at {ttfAssetPath}");
            }

            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(sdfAssetPath);
            if (existing != null)
            {
                if (existing.characterTable != null && existing.characterTable.Count > 0)
                {
                    DisableClearDynamicDataOnBuild(existing);
                    PreloadVietnameseGlyphs(existing);
                    EditorUtility.SetDirty(existing);
                    return existing;
                }

                AssetDatabase.DeleteAsset(sdfAssetPath);
            }

            FontEngine.InitializeFontEngine();
            TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(
                sourceFont,
                48,
                5,
                GlyphRenderMode.SDFAA,
                1024,
                1024,
                AtlasPopulationMode.Dynamic,
                true);

            if (fontAsset == null)
            {
                throw new InvalidOperationException($"Failed to create TMP_FontAsset from {ttfAssetPath}");
            }

            string baseName = Path.GetFileNameWithoutExtension(sdfAssetPath);
            fontAsset.name = baseName;
            AssetDatabase.CreateAsset(fontAsset, sdfAssetPath);

            if (fontAsset.atlasTextures != null && fontAsset.atlasTextures.Length > 0 && fontAsset.atlasTextures[0] != null)
            {
                fontAsset.atlasTextures[0].name = baseName + " Atlas";
                AssetDatabase.AddObjectToAsset(fontAsset.atlasTextures[0], fontAsset);
            }

            if (fontAsset.material != null)
            {
                fontAsset.material.name = baseName + " Material";
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            }

            DisableClearDynamicDataOnBuild(fontAsset);
            PreloadVietnameseGlyphs(fontAsset);
            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();
            return fontAsset;
        }

        private static void PreloadVietnameseGlyphs(TMP_FontAsset fontAsset)
        {
            uint[] unicodes = VietnamesePreloadCharacters.Select(c => (uint)c).Distinct().ToArray();
            bool ok = fontAsset.TryAddCharacters(unicodes, out uint[] missing);
            if (!ok || (missing != null && missing.Length > 0))
            {
                string missingChars = missing == null ? "" : string.Join(",", missing.Select(u => $"U+{u:X4}"));
                Debug.LogWarning($"[DreamIslandProjectSetup] Font {fontAsset.name} missing glyphs: {missingChars}");
            }
            if (fontAsset.atlasTextures != null)
            {
                foreach (var tex in fontAsset.atlasTextures)
                {
                    if (tex != null) EditorUtility.SetDirty(tex);
                }
            }
            EditorUtility.SetDirty(fontAsset);
        }
    }
}
