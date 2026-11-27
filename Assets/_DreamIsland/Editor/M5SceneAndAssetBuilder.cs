using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DreamIsland.Building;
using DreamIsland.Core;
using DreamIsland.Economy;
using DreamIsland.Inventory;
using DreamIsland.Player;
using DreamIsland.UI;
using DreamIsland.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace DreamIsland.Editor
{
    /// <summary>
    /// Idempotent M5 builder: generates 6 Furniture definitions/prefabs/shop entries,
    /// BridgeGate prefab, Meadow Farm tilemap expansion, PlacementController + GhostView, and saves Game.unity.
    /// </summary>
    public static class M5SceneAndAssetBuilder
    {
        public const string FurnitureDataFolder = "Assets/_DreamIsland/Data/Furniture";
        public const string FurnitureDatabasePath = "Assets/_DreamIsland/Data/FurnitureDatabase.asset";
        public const string FurniturePrefabFolder = "Assets/_DreamIsland/Prefabs/World/Furniture";
        public const string BridgeGatePrefabPath = "Assets/_DreamIsland/Prefabs/World/BridgeGate.prefab";

        [MenuItem("Tools/DreamIsland/Build/Build M5 Furniture, Placement, AreaGate & Game Scene")]
        public static void BuildAllMenu()
        {
            BuildAll();
            Debug.Log("[M5SceneAndAssetBuilder] M5 build completed successfully.");
        }

        public static void ExecuteCli()
        {
            BuildAll();
            Debug.Log("[M5SceneAndAssetBuilder] CLI build succeeded.");
            EditorApplication.Exit(0);
        }

        public static void BuildAll()
        {
            // Rebuild M1..M4 foundation cleanly (also applies DreamIslandProjectSetup including M5 sprites)
            M4SceneAndAssetBuilder.BuildAll();

            ItemDatabase itemDb = AssetDatabase.LoadAssetAtPath<ItemDatabase>(M2SceneAndAssetBuilder.ItemDatabasePath);
            ShopCatalogDefinition shopCatalog = AssetDatabase.LoadAssetAtPath<ShopCatalogDefinition>(M4SceneAndAssetBuilder.ShopCatalogPath);
            if (itemDb == null || shopCatalog == null)
            {
                throw new InvalidOperationException("ItemDatabase or ShopCatalogDefinition missing before M5 build.");
            }

            FurnitureDatabase furnitureDb = BuildFurnitureItemsShopAndDatabase(itemDb, shopCatalog);
            GameObject bridgeGatePrefab = BuildBridgeGatePrefab();

            IntegrateM5IntoGameScene(furnitureDb, bridgeGatePrefab);

            M1SceneAndPrefabBuilder.EnsureGameSceneInBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        public static FurnitureDatabase BuildFurnitureItemsShopAndDatabase(
            ItemDatabase itemDb,
            ShopCatalogDefinition shopCatalog)
        {
            Directory.CreateDirectory(FurnitureDataFolder);
            Directory.CreateDirectory(FurniturePrefabFolder);

            var specs = new (
                string assetName,
                string id,
                string displayName,
                string description,
                string spritePath,
                Vector2Int footprint,
                bool canRotate,
                int buyPrice,
                int sellPrice)[]
            {
                (
                    "Furniture_Chair",
                    "furn_chair",
                    "Ghế gỗ",
                    "Ghế gỗ ấm áp trang trí sân vườn (1x1, xoay được bằng phím [R]).",
                    DreamIslandProjectSetup.FurnChairPath,
                    new Vector2Int(1, 1),
                    true,
                    15,
                    7
                ),
                (
                    "Furniture_Table",
                    "furn_table",
                    "Bàn trà nhỏ",
                    "Bàn gỗ tròn kèm tách trà ấm trang trí sân nhà (1x1, xoay [R]).",
                    DreamIslandProjectSetup.FurnTablePath,
                    new Vector2Int(1, 1),
                    true,
                    25,
                    12
                ),
                (
                    "Furniture_FlowerPot",
                    "furn_flower_pot",
                    "Chậu hoa đảo",
                    "Chậu đất nung với cụm hoa dại rực rỡ (1x1).",
                    DreamIslandProjectSetup.FurnFlowerPotPath,
                    new Vector2Int(1, 1),
                    false,
                    20,
                    10
                ),
                (
                    "Furniture_GardenLamp",
                    "furn_garden_lamp",
                    "Đèn sân vườn",
                    "Cột đèn sắt chiếu sáng ấm áp cho lối đi đảo (1x1).",
                    DreamIslandProjectSetup.FurnGardenLampPath,
                    new Vector2Int(1, 1),
                    false,
                    30,
                    15
                ),
                (
                    "Furniture_WoodenFence",
                    "furn_wooden_fence",
                    "Hàng rào gỗ",
                    "Đoạn hàng rào gỗ trắng ấm áp phân khu vườn (1x1, xoay [R]).",
                    DreamIslandProjectSetup.FurnWoodenFencePath,
                    new Vector2Int(1, 1),
                    true,
                    15,
                    7
                ),
                (
                    "Furniture_StoneBench",
                    "furn_stone_bench",
                    "Ghế đá công viên",
                    "Ghế đá dài 2x1 ô có đệm xanh, nhấn [R] để xoay ngang/dọc.",
                    DreamIslandProjectSetup.FurnStoneBenchPath,
                    new Vector2Int(2, 1),
                    true,
                    45,
                    22
                )
            };

            var existingItems = itemDb.Items.Where(x => x != null).ToList();
            var shopEntries = shopCatalog.Entries.ToList();
            var furnitureDefs = new List<FurnitureDefinition>(specs.Length);

            foreach (var spec in specs)
            {
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spec.spritePath);
                if (sprite == null)
                {
                    throw new InvalidOperationException($"Missing furniture sprite at {spec.spritePath}");
                }

                // 1. PlacedFurniture world prefab
                string prefabPath = $"{FurniturePrefabFolder}/{spec.assetName}.prefab";
                GameObject worldPrefab = BuildPlacedFurniturePrefab(prefabPath, spec.id, sprite, spec.footprint);

                // 2. ItemDefinition asset (so Shop & Inventory hold & stack Furniture natively)
                string itemPath = $"{M2SceneAndAssetBuilder.ItemsDataFolder}/{spec.id}.asset";
                ItemDefinition itemDef = AssetDatabase.LoadAssetAtPath<ItemDefinition>(itemPath);
                if (itemDef == null)
                {
                    itemDef = ScriptableObject.CreateInstance<ItemDefinition>();
                    AssetDatabase.CreateAsset(itemDef, itemPath);
                }

                itemDef.Configure(
                    spec.id,
                    spec.displayName,
                    spec.description,
                    sprite,
                    ItemCategory.Furniture,
                    ToolType.None,
                    99,
                    spec.buyPrice,
                    spec.sellPrice,
                    isSellable: true,
                    energyCost: 0,
                    worldPrefab: worldPrefab);
                EditorUtility.SetDirty(itemDef);

                if (!existingItems.Any(i => string.Equals(i.ItemId, spec.id, StringComparison.Ordinal)))
                {
                    existingItems.Add(itemDef);
                }

                // 3. FurnitureDefinition asset
                string furnPath = $"{FurnitureDataFolder}/{spec.assetName}.asset";
                FurnitureDefinition furnDef = AssetDatabase.LoadAssetAtPath<FurnitureDefinition>(furnPath);
                if (furnDef == null)
                {
                    furnDef = ScriptableObject.CreateInstance<FurnitureDefinition>();
                    AssetDatabase.CreateAsset(furnDef, furnPath);
                }

                furnDef.Configure(
                    spec.id,
                    spec.displayName,
                    spec.description,
                    spec.footprint,
                    spec.canRotate,
                    spec.buyPrice,
                    spec.sellPrice,
                    sprite,
                    worldPrefab);
                EditorUtility.SetDirty(furnDef);
                furnitureDefs.Add(furnDef);

                // 4. Register in ShopCatalog
                if (!shopEntries.Any(e => string.Equals(e.itemId, spec.id, StringComparison.Ordinal)))
                {
                    shopEntries.Add(new ShopCatalogEntry
                    {
                        itemId = spec.id,
                        buyPriceOverride = 0,
                        maxStock = -1
                    });
                }
            }

            itemDb.SetItems(existingItems);
            EditorUtility.SetDirty(itemDb);
            List<string> itemErrors = itemDb.Validate();
            if (itemErrors.Count > 0)
            {
                throw new InvalidOperationException("ItemDatabase M5 validation failed:\n" + string.Join("\n", itemErrors));
            }

            shopCatalog.Configure(shopEntries);
            EditorUtility.SetDirty(shopCatalog);
            List<string> shopErrors = shopCatalog.Validate(itemDb);
            if (shopErrors.Count > 0)
            {
                throw new InvalidOperationException("ShopCatalog M5 validation failed:\n" + string.Join("\n", shopErrors));
            }

            FurnitureDatabase furnDb = AssetDatabase.LoadAssetAtPath<FurnitureDatabase>(FurnitureDatabasePath);
            if (furnDb == null)
            {
                furnDb = ScriptableObject.CreateInstance<FurnitureDatabase>();
                AssetDatabase.CreateAsset(furnDb, FurnitureDatabasePath);
            }

            furnDb.SetFurniture(furnitureDefs);
            EditorUtility.SetDirty(furnDb);
            List<string> furnErrors = furnDb.Validate(itemDb, shopCatalog);
            if (furnErrors.Count > 0)
            {
                throw new InvalidOperationException("FurnitureDatabase M5 validation failed:\n" + string.Join("\n", furnErrors));
            }

            AssetDatabase.SaveAssets();
            return furnDb;
        }

        internal static GameObject BuildPlacedFurniturePrefab(
            string prefabPath,
            string furnitureId,
            Sprite sprite,
            Vector2Int footprint)
        {
            M1SceneAndPrefabBuilder.EnsureParentDirectory(prefabPath);

            var root = new GameObject($"Placed_{furnitureId}");
            root.layer = LayerMask.NameToLayer("Interactable");

            var interactTrigger = root.AddComponent<BoxCollider2D>();
            interactTrigger.isTrigger = true;
            interactTrigger.size = new Vector2(footprint.x + 0.30f, footprint.y + 0.30f);

            var visualGo = new GameObject("Visual");
            visualGo.transform.SetParent(root.transform, false);
            var sr = visualGo.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingLayerName = "WorldActors";
            sr.sortingOrder = 0;

            var bodyGo = new GameObject("BodyCollider");
            bodyGo.transform.SetParent(root.transform, false);
            bodyGo.layer = LayerMask.NameToLayer("Obstacles");
            var bodyCol = bodyGo.AddComponent<BoxCollider2D>();
            bodyCol.isTrigger = false;
            bodyCol.size = new Vector2(Mathf.Max(0.55f, footprint.x - 0.16f), Mathf.Max(0.45f, footprint.y - 0.18f));

            var comp = root.AddComponent<PlacedFurniture>();
            comp.ConfigurePrefab(furnitureId, sr, bodyCol, interactTrigger);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildBridgeGatePrefab()
        {
            M1SceneAndPrefabBuilder.EnsureParentDirectory(BridgeGatePrefabPath);

            var root = new GameObject("AreaGate_MeadowFarm");
            root.layer = LayerMask.NameToLayer("Interactable");

            // Bridge entrance pivot is at Home Cove side (x = 10.0) so PlayerInteractor reach (1.6f) triggers reliably;
            // blocker + bridge sprites offset +1.0 on X to center cleanly across creek tiles (x = 10..12).
            var trigger = root.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(3.6f, 2.2f);
            trigger.offset = new Vector2(1.0f, 0f);

            var blockerGo = new GameObject("GateBlocker");
            blockerGo.transform.SetParent(root.transform, false);
            blockerGo.transform.localPosition = new Vector3(1.0f, 0f, 0f);
            blockerGo.layer = LayerMask.NameToLayer("Obstacles");
            var blockerCol = blockerGo.AddComponent<BoxCollider2D>();
            blockerCol.isTrigger = false;
            blockerCol.size = new Vector2(2.1f, 2.0f);
            blockerCol.offset = Vector2.zero;

            var lockedGo = new GameObject("LockedVisual");
            lockedGo.transform.SetParent(root.transform, false);
            lockedGo.transform.localPosition = new Vector3(1.0f, 0f, 0f);
            var lockedSr = lockedGo.AddComponent<SpriteRenderer>();
            lockedSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(DreamIslandProjectSetup.BridgeBrokenPath);
            lockedSr.sortingLayerName = "GroundDetail";
            lockedSr.sortingOrder = 8;

            var unlockedGo = new GameObject("UnlockedVisual");
            unlockedGo.transform.SetParent(root.transform, false);
            unlockedGo.transform.localPosition = new Vector3(1.0f, 0f, 0f);
            var unlockedSr = unlockedGo.AddComponent<SpriteRenderer>();
            unlockedSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(DreamIslandProjectSetup.BridgeRestoredPath);
            unlockedSr.sortingLayerName = "GroundDetail";
            unlockedSr.sortingOrder = 8;
            unlockedGo.SetActive(false);

            var gate = root.AddComponent<AreaGate>();
            gate.Configure(
                areaId: "meadow_farm",
                displayName: "Cầu Meadow Farm",
                requiredGold: 30,
                requiredWood: 2,
                requiredStone: 2,
                blockingCollider: blockerCol,
                lockedVisual: lockedGo,
                unlockedVisual: unlockedGo);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, BridgeGatePrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static void IntegrateM5IntoGameScene(FurnitureDatabase furnitureDb, GameObject bridgeGatePrefab)
        {
            Scene scene = EditorSceneManager.OpenScene(DreamIslandValidator.GameScenePath, OpenSceneMode.Single);

            GameBootstrapper bootstrapper = UnityEngine.Object.FindAnyObjectByType<GameBootstrapper>(FindObjectsInactive.Include);
            PlayerInputController inputCtrl = UnityEngine.Object.FindAnyObjectByType<PlayerInputController>(FindObjectsInactive.Include);
            PlayerMotor2D playerMotor = UnityEngine.Object.FindAnyObjectByType<PlayerMotor2D>(FindObjectsInactive.Include);
            IslandBounds2D islandBounds = UnityEngine.Object.FindAnyObjectByType<IslandBounds2D>(FindObjectsInactive.Include);
            ToastFeedbackUI toastUi = UnityEngine.Object.FindAnyObjectByType<ToastFeedbackUI>(FindObjectsInactive.Include);
            GameObject gridGo = GameObject.Find("Grid");

            if (bootstrapper == null || inputCtrl == null || playerMotor == null || gridGo == null)
            {
                throw new InvalidOperationException("Game.unity is missing core M1..M4 scene components.");
            }

            Tilemap waterMap = gridGo.transform.Find("Water")?.GetComponent<Tilemap>();
            Tilemap groundMap = gridGo.transform.Find("Ground")?.GetComponent<Tilemap>();
            Tilemap detailMap = gridGo.transform.Find("GroundDetail")?.GetComponent<Tilemap>();
            Tilemap obstacleMap = gridGo.transform.Find("Obstacles")?.GetComponent<Tilemap>();

            // 1. Paint Creek crossing & Meadow Farm expansion cleanly East of Home Cove
            PopulateMeadowFarmExpansion(gridGo.transform, waterMap, groundMap, detailMap, obstacleMap);
            RebuildTilemapColliders(waterMap, obstacleMap);

            // Expand camera/world bounds to cover [-14..26] x [-10..10]
            if (islandBounds != null)
            {
                islandBounds.Configure(new Vector2(6f, 0f), new Vector2(40f, 20f));
            }

            // 2. Place AreaGate entrance at (10.0, -0.5) so visuals/blocker cover (11.0, -0.5) across creek x=10..12
            Transform worldPropsTransform = GameObject.Find("WorldProps")?.transform;
            var gateGo = (GameObject)PrefabUtility.InstantiatePrefab(bridgeGatePrefab, worldPropsTransform);
            gateGo.name = "AreaGate_MeadowFarm";
            gateGo.transform.position = new Vector3(10.0f, -0.5f, 0f);
            AreaGate meadowGate = gateGo.GetComponent<AreaGate>();

            // Scenic props inside Meadow Farm
            GameObject treePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(M1SceneAndPrefabBuilder.TreePrefabPath);
            if (treePrefab != null && worldPropsTransform != null)
            {
                var tree1 = (GameObject)PrefabUtility.InstantiatePrefab(treePrefab, worldPropsTransform);
                tree1.name = "Tree_Meadow_NE";
                tree1.transform.position = new Vector3(20.0f, 3.5f, 0f);

                var tree2 = (GameObject)PrefabUtility.InstantiatePrefab(treePrefab, worldPropsTransform);
                tree2.name = "Tree_Meadow_SE";
                tree2.transform.position = new Vector3(20.0f, -3.5f, 0f);
            }

            // 3. PlacedObjects container + Ghost + PlacementController
            var placedRootGo = new GameObject("PlacedObjects");

            var ghostGo = new GameObject("PlacementGhost");
            var ghostSr = ghostGo.AddComponent<SpriteRenderer>();
            ghostSr.sortingLayerName = "WorldUI";
            ghostSr.sortingOrder = 12;
            ghostSr.enabled = false;
            var ghostView = ghostGo.AddComponent<PlacementGhostView>();
            ghostView.Configure(ghostSr);

            var placementSystemGo = new GameObject("PlacementSystem");
            var placementCtrl = placementSystemGo.AddComponent<PlacementController>();
            placementCtrl.Configure(furnitureDb, ghostView, placedRootGo.transform, inputCtrl, playerMotor);

            // 4. Wire ToastFeedbackUI + GameBootstrapper M5 refs
            if (toastUi != null)
            {
                var toastSer = new SerializedObject(toastUi);
                SerializedProperty placeProp = toastSer.FindProperty("m_PlacementController");
                if (placeProp != null) placeProp.objectReferenceValue = placementCtrl;
                SerializedProperty gateProp = toastSer.FindProperty("m_AreaGate");
                if (gateProp != null) gateProp.objectReferenceValue = meadowGate;
                toastSer.ApplyModifiedPropertiesWithoutUndo();
            }

            bootstrapper.ConfigureM5References(
                furnitureDb,
                placementCtrl,
                meadowGate,
                waterMap,
                groundMap,
                obstacleMap);

            EditorSceneManager.SaveScene(scene, DreamIslandValidator.GameScenePath);
        }

        private static void PopulateMeadowFarmExpansion(
            Transform gridParent,
            Tilemap waterMap,
            Tilemap groundMap,
            Tilemap detailMap,
            Tilemap obstacleMap)
        {
            Tile deepWater = LoadTile("tile_deep_water");
            Tile shallowWater = LoadTile("tile_shallow_water");
            Tile grass = LoadTile("tile_grass");
            Tile flowers = LoadTile("tile_flowers");
            Tile sand = LoadTile("tile_sand");
            Tile dirtPath = LoadTile("tile_dirt_path");
            Tile rock = LoadTile("tile_rock");
            Tile bush = LoadTile("tile_bush");
            Tile pebbles = LoadTile("tile_pebbles");

            // Non-colliding water visual under bridge passage (10..12, -1..0) so GateBlocker alone locks/unlocks crossing
            Transform creekTf = gridParent.Find("CreekVisual");
            Tilemap creekVisualMap;
            if (creekTf == null)
            {
                var creekGo = new GameObject("CreekVisual", typeof(Tilemap), typeof(TilemapRenderer));
                creekGo.transform.SetParent(gridParent, false);
                var cr = creekGo.GetComponent<TilemapRenderer>();
                cr.sortingLayerName = "Water";
                cr.sortingOrder = 0;
                creekVisualMap = creekGo.GetComponent<Tilemap>();
            }
            else
            {
                creekVisualMap = creekTf.GetComponent<Tilemap>();
            }

            // Connect Home Cove eastern path (6..9, -1) right to bridge entrance
            for (int x = 6; x <= 9; x++)
            {
                groundMap.SetTile(new Vector3Int(x, -1, 0), dirtPath);
            }

            for (int y = -10; y <= 9; y++)
            {
                for (int x = 10; x <= 26; x++)
                {
                    var pos = new Vector3Int(x, y, 0);
                    waterMap.SetTile(pos, null);
                    groundMap.SetTile(pos, null);
                    detailMap.SetTile(pos, null);
                    obstacleMap.SetTile(pos, null);

                    bool isCreekPassage = x >= 10 && x <= 12 && (y == -1 || y == 0);
                    bool isMeadowCore = x >= 13 && x <= 22 && y >= -5 && y <= 5;
                    bool isMeadowShore = !isMeadowCore && !isCreekPassage &&
                                         ((x >= 10 && x <= 12 && y >= -7 && y <= 7) ||
                                          (x >= 13 && x <= 23 && y >= -6 && y <= 6));

                    if (isCreekPassage)
                    {
                        creekVisualMap.SetTile(pos, shallowWater);
                    }
                    else if (isMeadowCore)
                    {
                        groundMap.SetTile(pos, y == -5 ? sand : grass);
                    }
                    else if (isMeadowShore)
                    {
                        waterMap.SetTile(pos, shallowWater);
                    }
                    else
                    {
                        waterMap.SetTile(pos, deepWater);
                    }
                }
            }

            // Dirt arrival path in Meadow Farm
            for (int x = 13; x <= 16; x++)
            {
                groundMap.SetTile(new Vector3Int(x, -1, 0), dirtPath);
                groundMap.SetTile(new Vector3Int(x, 0, 0), dirtPath);
            }

            // Scenic Meadow flowers & pebbles
            Vector3Int[] flowerSpots =
            {
                new Vector3Int(15, 3, 0), new Vector3Int(16, 4, 0), new Vector3Int(18, 2, 0),
                new Vector3Int(17, -3, 0), new Vector3Int(19, -2, 0), new Vector3Int(21, 1, 0)
            };
            foreach (var f in flowerSpots) detailMap.SetTile(f, flowers);
            detailMap.SetTile(new Vector3Int(15, -2, 0), pebbles);

            // Meadow perimeter natural accents (never blocking path)
            obstacleMap.SetTile(new Vector3Int(13, 5, 0), rock);
            obstacleMap.SetTile(new Vector3Int(22, 5, 0), rock);
            obstacleMap.SetTile(new Vector3Int(14, 5, 0), bush);
            obstacleMap.SetTile(new Vector3Int(22, -4, 0), bush);
        }

        private static void RebuildTilemapColliders(params Tilemap[] tilemaps)
        {
            foreach (Tilemap tm in tilemaps)
            {
                if (tm == null) continue;
                tm.RefreshAllTiles();
                var tileCol = tm.GetComponent<TilemapCollider2D>();
                if (tileCol != null) tileCol.ProcessTilemapChanges();
                var compCol = tm.GetComponent<CompositeCollider2D>();
                if (compCol != null) compCol.GenerateGeometry();
            }

            Physics2D.SyncTransforms();
        }

        private static Tile LoadTile(string tileName)
        {
            string path = $"{DreamIslandProjectSetup.TilesFolder}/{tileName}.asset";
            Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile == null)
            {
                throw new InvalidOperationException($"Missing Tile asset at {path}");
            }
            return tile;
        }
    }
}
