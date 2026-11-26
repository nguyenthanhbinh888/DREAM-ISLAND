using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DreamIsland.Core;
using DreamIsland.Farming;
using DreamIsland.Interaction;
using DreamIsland.Inventory;
using DreamIsland.Player;
using DreamIsland.TimeSystem;
using DreamIsland.UI;
using DreamIsland.World;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DreamIsland.Editor
{
    /// <summary>
    /// Idempotent M3 builder: generates GameClockConfig, CropDefinitions/CropDatabase,
    /// FarmPlot/Bed/HudClock prefabs, and integrates FarmZone + TileHighlight + Bed into Game.unity.
    /// </summary>
    public static class M3SceneAndAssetBuilder
    {
        public const string ClockConfigPath = "Assets/_DreamIsland/Data/GameClockConfig.asset";
        public const string CropsDataFolder = "Assets/_DreamIsland/Data/Crops";
        public const string CropDatabasePath = "Assets/_DreamIsland/Data/CropDatabase.asset";
        public const string BedPrefabPath = "Assets/_DreamIsland/Prefabs/World/BedInteractable.prefab";
        public const string FarmPlotPrefabPath = "Assets/_DreamIsland/Prefabs/World/FarmPlot.prefab";
        public const string HudClockPrefabPath = "Assets/_DreamIsland/Prefabs/UI/HudClock.prefab";

        [MenuItem("Tools/DreamIsland/Build/Build M3 Crops, Farm Zone, Sleep Bed & Game Scene")]
        public static void BuildAllMenu()
        {
            BuildAll();
            Debug.Log("[M3SceneAndAssetBuilder] M3 build completed successfully.");
        }

        public static void ExecuteCli()
        {
            BuildAll();
            Debug.Log("[M3SceneAndAssetBuilder] CLI build succeeded.");
            EditorApplication.Exit(0);
        }

        public static void BuildAll()
        {
            // Rebuild M1 + M2 foundation cleanly (also applies DreamIslandProjectSetup including M3 sprites)
            M2SceneAndAssetBuilder.BuildAll();

            ItemDatabase itemDatabase = AssetDatabase.LoadAssetAtPath<ItemDatabase>(M2SceneAndAssetBuilder.ItemDatabasePath);
            if (itemDatabase == null)
            {
                throw new InvalidOperationException($"ItemDatabase not found at {M2SceneAndAssetBuilder.ItemDatabasePath}");
            }

            GameClockConfig clockConfig = BuildClockConfigAsset();
            CropDatabase cropDatabase = BuildCropsAndDatabase(itemDatabase);

            GameObject bedPrefab = BuildBedPrefab();
            GameObject farmPlotPrefab = BuildFarmPlotPrefab();
            GameObject hudClockPrefab = BuildHudClockPrefab();

            IntegrateM3IntoGameScene(
                clockConfig,
                cropDatabase,
                bedPrefab,
                farmPlotPrefab,
                hudClockPrefab);

            M1SceneAndPrefabBuilder.EnsureGameSceneInBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static GameClockConfig BuildClockConfigAsset()
        {
            M1SceneAndPrefabBuilder.EnsureParentDirectory(ClockConfigPath);

            GameClockConfig config = AssetDatabase.LoadAssetAtPath<GameClockConfig>(ClockConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<GameClockConfig>();
                AssetDatabase.CreateAsset(config, ClockConfigPath);
            }

            config.Configure(startHour: 6, endOfDayHour: 24, secondsPerGameDay: 180f);
            EditorUtility.SetDirty(config);
            return config;
        }

        public static CropDatabase BuildCropsAndDatabase(ItemDatabase itemDatabase)
        {
            Directory.CreateDirectory(CropsDataFolder);

            var cropSpritesByName = AssetDatabase.LoadAllAssetsAtPath(DreamIslandProjectSetup.CropsSheetPath)
                .OfType<Sprite>()
                .ToDictionary(s => s.name, s => s);

            var specs = new (
                string assetName,
                string cropId,
                string displayName,
                string seedItemId,
                string harvestItemId,
                int harvestAmount,
                int growthDays,
                bool requiresDailyWater,
                string spritePrefix)[]
            {
                ("Crop_Carrot", "crop_carrot", "Cà rốt", "seed_carrot", "crop_carrot", 1, 2, true, "crop_carrot"),
                ("Crop_Tomato", "crop_tomato", "Cà chua", "seed_tomato", "crop_tomato", 1, 3, true, "crop_tomato"),
                ("Crop_Strawberry", "crop_strawberry", "Dâu tây", "seed_strawberry", "crop_strawberry", 1, 4, true, "crop_strawberry"),
            };

            var definitions = new List<CropDefinition>(specs.Length);
            foreach (var spec in specs)
            {
                var stages = new Sprite[4];
                for (int i = 0; i < 4; i++)
                {
                    string key = $"{spec.spritePrefix}_{i}";
                    if (!cropSpritesByName.TryGetValue(key, out Sprite stageSprite))
                    {
                        throw new InvalidOperationException($"Missing sliced crop sprite '{key}' in {DreamIslandProjectSetup.CropsSheetPath}");
                    }
                    stages[i] = stageSprite;
                }

                string assetPath = $"{CropsDataFolder}/{spec.assetName}.asset";
                CropDefinition def = AssetDatabase.LoadAssetAtPath<CropDefinition>(assetPath);
                if (def == null)
                {
                    def = ScriptableObject.CreateInstance<CropDefinition>();
                    AssetDatabase.CreateAsset(def, assetPath);
                }

                def.Configure(
                    spec.cropId,
                    spec.displayName,
                    spec.seedItemId,
                    spec.harvestItemId,
                    spec.harvestAmount,
                    spec.growthDays,
                    spec.requiresDailyWater,
                    stages);
                EditorUtility.SetDirty(def);
                definitions.Add(def);
            }

            CropDatabase db = AssetDatabase.LoadAssetAtPath<CropDatabase>(CropDatabasePath);
            if (db == null)
            {
                db = ScriptableObject.CreateInstance<CropDatabase>();
                AssetDatabase.CreateAsset(db, CropDatabasePath);
            }

            db.SetCrops(definitions);
            List<string> validationErrors = db.Validate(itemDatabase);
            if (validationErrors.Count > 0)
            {
                throw new InvalidOperationException("CropDatabase validation failed:\n" + string.Join("\n", validationErrors));
            }

            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            return db;
        }

        private static GameObject BuildBedPrefab()
        {
            M1SceneAndPrefabBuilder.EnsureParentDirectory(BedPrefabPath);

            var root = new GameObject("BedInteractable");
            root.layer = LayerMask.NameToLayer("Interactable");

            var sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(DreamIslandProjectSetup.BedSpritePath);
            sr.sortingLayerName = "WorldActors";
            sr.sortingOrder = 0;

            var interactTrigger = root.AddComponent<CircleCollider2D>();
            interactTrigger.isTrigger = true;
            interactTrigger.radius = 1.05f;
            interactTrigger.offset = new Vector2(0f, 0.15f);

            var bed = root.AddComponent<BedInteractable>();
            bed.Configure("bed_home_cove", "Ngủ qua ngày mới", priority: 2);

            var body = new GameObject("BodyCollider");
            body.transform.SetParent(root.transform, false);
            body.layer = LayerMask.NameToLayer("Obstacles");
            var bodyCol = body.AddComponent<BoxCollider2D>();
            bodyCol.isTrigger = false;
            bodyCol.size = new Vector2(0.85f, 0.50f);
            bodyCol.offset = new Vector2(0f, 0.28f);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, BedPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildFarmPlotPrefab()
        {
            M1SceneAndPrefabBuilder.EnsureParentDirectory(FarmPlotPrefabPath);

            Dictionary<string, Sprite> soilSprites = LoadSoilSprites();

            var root = new GameObject("FarmPlot");
            root.layer = LayerMask.NameToLayer("Interactable");

            var trigger = root.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(0.88f, 0.88f);
            trigger.offset = Vector2.zero;

            var soilGo = new GameObject("SoilSprite");
            soilGo.transform.SetParent(root.transform, false);
            var soilSr = soilGo.AddComponent<SpriteRenderer>();
            soilSr.sprite = soilSprites["soil_arable_border"];
            soilSr.sortingLayerName = "GroundDetail";
            soilSr.sortingOrder = 5;

            var cropGo = new GameObject("CropSprite");
            cropGo.transform.SetParent(root.transform, false);
            cropGo.transform.localPosition = new Vector3(0f, -0.32f, 0f);
            var cropSr = cropGo.AddComponent<SpriteRenderer>();
            cropSr.sprite = null;
            cropSr.sortingLayerName = "WorldActors";
            cropSr.sortingOrder = 1;

            var plot = root.AddComponent<FarmPlot>();
            plot.Configure(
                Vector2Int.zero,
                soilSr,
                cropSr,
                soilSprites["soil_arable_border"],
                soilSprites["soil_tilled_dry"],
                soilSprites["soil_tilled_watered"]);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, FarmPlotPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildHudClockPrefab()
        {
            M1SceneAndPrefabBuilder.EnsureParentDirectory(HudClockPrefabPath);

            var root = new GameObject("HudClock", typeof(RectTransform));
            var rootRect = root.GetComponent<RectTransform>();
            rootRect.anchorMin = new Vector2(0f, 1f);
            rootRect.anchorMax = new Vector2(0f, 1f);
            rootRect.pivot = new Vector2(0f, 1f);
            rootRect.anchoredPosition = new Vector2(18f, -18f);
            rootRect.sizeDelta = new Vector2(248f, 52f);

            GameObject panelGo = M1SceneAndPrefabBuilder.CreatePanelVisual(
                root.transform,
                "ClockPanel",
                Vector2.zero,
                Vector2.zero,
                stretchToParent: true);

            TMP_Text clockLabel = M1SceneAndPrefabBuilder.CreateTmpText(
                panelGo.transform,
                "ClockLabel",
                "Ngày 1  •  06:00",
                20,
                FontStyles.Bold,
                new Vector2(12f, 6f),
                new Vector2(-12f, -6f));
            clockLabel.alignment = TextAlignmentOptions.Center;

            var hudClock = root.AddComponent<HudClockView>();
            hudClock.Configure(panelGo, clockLabel);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, HudClockPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static void IntegrateM3IntoGameScene(
            GameClockConfig clockConfig,
            CropDatabase cropDatabase,
            GameObject bedPrefab,
            GameObject farmPlotPrefab,
            GameObject hudClockPrefab)
        {
            Scene scene = EditorSceneManager.OpenScene(DreamIslandValidator.GameScenePath, OpenSceneMode.Single);

            GameBootstrapper bootstrapper = UnityEngine.Object.FindAnyObjectByType<GameBootstrapper>(FindObjectsInactive.Include);
            PlayerMotor2D playerMotor = UnityEngine.Object.FindAnyObjectByType<PlayerMotor2D>(FindObjectsInactive.Include);
            PlayerInteractor interactor = UnityEngine.Object.FindAnyObjectByType<PlayerInteractor>(FindObjectsInactive.Include);
            PlayerToolController toolController = UnityEngine.Object.FindAnyObjectByType<PlayerToolController>(FindObjectsInactive.Include);
            ToastFeedbackUI toastUi = UnityEngine.Object.FindAnyObjectByType<ToastFeedbackUI>(FindObjectsInactive.Include);

            if (bootstrapper == null || playerMotor == null || interactor == null || toolController == null)
            {
                throw new InvalidOperationException("Game.unity is missing core M1/M2 player/bootstrapper components.");
            }

            GameObject hudCanvasGo = GameObject.Find("HUDCanvas");
            if (hudCanvasGo == null)
            {
                throw new InvalidOperationException("Game.unity is missing HUDCanvas.");
            }

            Transform worldPropsTransform = GameObject.Find("WorldProps")?.transform;

            // 1. Place BedInteractable beside Cottage porch (clear of QA-012 obstacle corridor at x=0)
            var bedGo = (GameObject)PrefabUtility.InstantiatePrefab(bedPrefab, worldPropsTransform);
            bedGo.name = "BedInteractable";
            bedGo.transform.position = new Vector3(1.55f, 3.20f, 0f);
            BedInteractable bedInteractable = bedGo.GetComponent<BedInteractable>();

            // 2. Build 3x3 arable FarmZone (cells x=[1..3], y=[0..2] => world centers (1.5,0.5)..(3.5,2.5))
            Dictionary<string, Sprite> soilSprites = LoadSoilSprites();
            var farmZoneGo = new GameObject("FarmZone");
            var farmManager = farmZoneGo.AddComponent<FarmManager>();
            var plots = new List<FarmPlot>(9);

            for (int y = 0; y <= 2; y++)
            {
                for (int x = 1; x <= 3; x++)
                {
                    var cell = new Vector2Int(x, y);
                    var plotGo = (GameObject)PrefabUtility.InstantiatePrefab(farmPlotPrefab, farmZoneGo.transform);
                    plotGo.name = $"FarmPlot_{x}_{y}";
                    plotGo.transform.position = GridCoordinateService.CellToWorldCenter(cell);

                    var plot = plotGo.GetComponent<FarmPlot>();
                    Transform soilTf = plotGo.transform.Find("SoilSprite");
                    Transform cropTf = plotGo.transform.Find("CropSprite");
                    SpriteRenderer soilSr = soilTf != null ? soilTf.GetComponent<SpriteRenderer>() : null;
                    SpriteRenderer cropSr = cropTf != null ? cropTf.GetComponent<SpriteRenderer>() : null;

                    plot.Configure(
                        cell,
                        soilSr,
                        cropSr,
                        soilSprites["soil_arable_border"],
                        soilSprites["soil_tilled_dry"],
                        soilSprites["soil_tilled_watered"]);
                    plots.Add(plot);
                }
            }

            farmManager.Configure(cropDatabase, plots.ToArray());

            // 3. Top-left HUD Clock
            var hudClockGo = (GameObject)PrefabUtility.InstantiatePrefab(hudClockPrefab, hudCanvasGo.transform);
            hudClockGo.name = "HudClock";
            HudClockView hudClockView = hudClockGo.GetComponent<HudClockView>();

            // Keep PausePanel on top of all HUD widgets
            Transform pausePanel = hudCanvasGo.transform.Find("PausePanel");
            if (pausePanel != null)
            {
                pausePanel.SetAsLastSibling();
            }

            // 4. World-space TileHighlight cursor
            var highlightGo = new GameObject("TileHighlight");
            var highlightSr = highlightGo.AddComponent<SpriteRenderer>();
            highlightSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(DreamIslandProjectSetup.TileHighlightPath);
            highlightSr.sortingLayerName = "WorldUI";
            highlightSr.sortingOrder = 10;
            highlightSr.enabled = false;

            var tileHighlightView = highlightGo.AddComponent<TileHighlightView>();
            tileHighlightView.Configure(highlightSr, playerMotor, interactor, toolController);

            // 5. Wire Bed onto ToastFeedbackUI + all M3 refs onto GameBootstrapper
            if (toastUi != null)
            {
                var toastSer = new SerializedObject(toastUi);
                SerializedProperty bedProp = toastSer.FindProperty("m_BedInteractable");
                if (bedProp != null)
                {
                    bedProp.objectReferenceValue = bedInteractable;
                    toastSer.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            bootstrapper.ConfigureM3References(
                clockConfig,
                farmManager,
                bedInteractable,
                hudClockView,
                tileHighlightView);

            EditorSceneManager.SaveScene(scene, DreamIslandValidator.GameScenePath);
        }

        private static Dictionary<string, Sprite> LoadSoilSprites()
        {
            var sprites = AssetDatabase.LoadAllAssetsAtPath(DreamIslandProjectSetup.FarmSoilSheetPath)
                .OfType<Sprite>()
                .ToDictionary(s => s.name, s => s);

            string[] required = { "soil_arable_border", "soil_tilled_dry", "soil_tilled_watered" };
            foreach (string key in required)
            {
                if (!sprites.ContainsKey(key))
                {
                    throw new InvalidOperationException($"Missing sliced soil sprite '{key}' in {DreamIslandProjectSetup.FarmSoilSheetPath}");
                }
            }

            return sprites;
        }
    }
}
