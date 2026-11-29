using System;
using System.Collections.Generic;
using System.Linq;
using DreamIsland.Animals;
using DreamIsland.Audio;
using DreamIsland.Building;
using DreamIsland.Core;
using DreamIsland.Crafting;
using DreamIsland.Economy;
using DreamIsland.Farming;
using DreamIsland.Fishing;
using DreamIsland.Interaction;
using DreamIsland.Inventory;
using DreamIsland.Player;
using DreamIsland.Quest;
using DreamIsland.Social;
using DreamIsland.TimeSystem;
using DreamIsland.UI;
using DreamIsland.World;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace DreamIsland.Editor
{
    /// <summary>
    /// Validates scenes, prefabs, project settings, and serialized references for DREAM ISLAND.
    /// </summary>
    public static class DreamIslandValidator
    {
        public const string GameScenePath = "Assets/_DreamIsland/Scenes/Game.unity";

        [MenuItem("Tools/DreamIsland/Validate/Run M1 Project & Scene Validation")]
        public static void ExecuteMenu()
        {
            List<string> errors = ValidateAll();
            if (errors.Count == 0)
            {
                Debug.Log("[DreamIslandValidator] Validation PASSED with 0 errors.");
            }
            else
            {
                foreach (string err in errors)
                {
                    Debug.LogError($"[DreamIslandValidator] {err}");
                }
            }
        }

        public static void ExecuteCli()
        {
            try
            {
                List<string> errors = ValidateAll();
                if (errors.Count == 0)
                {
                    Debug.Log("[DreamIslandValidator] CLI Validation PASSED with 0 errors.");
                    return;
                }

                foreach (string err in errors)
                {
                    Debug.LogError($"[DreamIslandValidator] {err}");
                }

                EditorApplication.Exit(1);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorApplication.Exit(1);
            }
        }

        public static List<string> ValidateAll()
        {
            var errors = new List<string>();
            ValidateProjectSettings(errors);
            ValidatePrefabs(errors);
            ValidateMainMenuScene(errors);
            ValidateGameScene(errors);
            return errors;
        }

        private static void ValidateProjectSettings(List<string> errors)
        {
            if (Physics2D.gravity != Vector2.zero)
            {
                errors.Add($"Physics2D.gravity expected (0,0) but was {Physics2D.gravity}");
            }

            string[] actualSorting = SortingLayer.layers.Select(l => l.name).ToArray();
            if (!actualSorting.SequenceEqual(DreamIslandProjectSetup.RequiredSortingLayers))
            {
                errors.Add($"SortingLayers mismatch. Actual: {string.Join(", ", actualSorting)}");
            }

            var rendererData = AssetDatabase.LoadAssetAtPath<Renderer2DData>("Assets/Settings/Renderer2D.asset");
            if (rendererData == null)
            {
                errors.Add("Missing Assets/Settings/Renderer2D.asset");
            }
            else
            {
                var serialized = new SerializedObject(rendererData);
                if (serialized.FindProperty("m_TransparencySortMode").intValue != (int)TransparencySortMode.CustomAxis)
                {
                    errors.Add("Renderer2D TransparencySortMode is not CustomAxis.");
                }
                if (serialized.FindProperty("m_TransparencySortAxis").vector3Value != new Vector3(0f, 1f, 0f))
                {
                    errors.Add("Renderer2D TransparencySortAxis is not (0, 1, 0).");
                }
            }

            if (TMP_Settings.defaultFontAsset == null)
            {
                errors.Add("TMP_Settings.defaultFontAsset is null.");
            }

            bool gameSceneInBuild = EditorBuildSettings.scenes.Any(s => s.enabled && s.path == GameScenePath);
            if (!gameSceneInBuild)
            {
                errors.Add($"Scene '{GameScenePath}' is not enabled in EditorBuildSettings.");
            }

            if (EditorBuildSettings.scenes.Length < 2 ||
                !EditorBuildSettings.scenes[0].enabled ||
                EditorBuildSettings.scenes[0].path != SceneFlowController.MainMenuScenePath)
            {
                errors.Add($"Scene '{SceneFlowController.MainMenuScenePath}' must be enabled at BuildIndex 0.");
            }
        }

        private static void ValidatePrefabs(List<string> errors)
        {
            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_DreamIsland/Prefabs" });
            if (prefabGuids.Length == 0)
            {
                errors.Add("No prefabs found under Assets/_DreamIsland/Prefabs.");
                return;
            }

            foreach (string guid in prefabGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                {
                    errors.Add($"Failed to load prefab at {path}");
                    continue;
                }

                CheckMissingScriptsRecursive(prefab, $"Prefab({path})", errors);
            }
        }

        private static void ValidateGameScene(List<string> errors)
        {
            if (!System.IO.File.Exists(GameScenePath))
            {
                errors.Add($"Missing Game scene at {GameScenePath}");
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                errors.Add($"Failed to open Game scene at {GameScenePath}");
                return;
            }

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                CheckMissingScriptsRecursive(root, $"Scene({GameScenePath})", errors);
            }

            var bootstrapper = ValidateSceneComponent<GameBootstrapper>(scene, errors);
            var playerMotor = ValidateSceneComponent<PlayerMotor2D>(scene, errors);
            var inputCtrl = ValidateSceneComponent<PlayerInputController>(scene, errors);
            ValidateSceneComponent<PlayerAnimator>(scene, errors);
            var interactor = ValidateSceneComponent<PlayerInteractor>(scene, errors);
            var toolCtrl = ValidateSceneComponent<PlayerToolController>(scene, errors);
            var camFollow = ValidateSceneComponent<CameraFollow2D>(scene, errors);
            ValidateSceneComponent<IslandBounds2D>(scene, errors);
            ValidateSceneComponent<InteractionPromptUI>(scene, errors);
            ValidateSceneComponent<MessageBannerUI>(scene, errors);
            ValidateSceneComponent<PausePanelUI>(scene, errors);
            ValidateSceneComponent<HotbarUI>(scene, errors);
            ValidateSceneComponent<InventoryPanelUI>(scene, errors);
            ValidateSceneComponent<ToastFeedbackUI>(scene, errors);
            ValidateSceneComponent<SignpostInteractable>(scene, errors);
            ValidateSceneComponent<EventSystem>(scene, errors);
            var uiModule = ValidateSceneComponent<InputSystemUIInputModule>(scene, errors);

            ValidateM2DatabaseAndSceneNodes(scene, toolCtrl, errors);
            ValidateM3Systems(scene, bootstrapper, errors);
            ValidateM4Systems(scene, bootstrapper, errors);
            ValidateM5Systems(scene, bootstrapper, errors);
            ValidateM7Systems(scene, bootstrapper, errors);
            ValidateM6Systems(scene, bootstrapper, errors);
            ValidateCozyLivingSystems(scene, bootstrapper, errors);

            if (playerMotor != null && playerMotor.GetComponent<Rigidbody2D>() == null)
            {
                errors.Add("PlayerMotor2D is missing Rigidbody2D.");
            }

            if (inputCtrl != null)
            {
                var serInput = new SerializedObject(inputCtrl);
                if (serInput.FindProperty("m_InputActions").objectReferenceValue == null)
                {
                    errors.Add("PlayerInputController is missing m_InputActions.");
                }
            }

            if (camFollow != null)
            {
                var cam = camFollow.GetComponent<Camera>();
                if (cam == null || !cam.orthographic)
                {
                    errors.Add("Main Camera must be orthographic.");
                }
            }

            if (uiModule != null && uiModule.actionsAsset == null)
            {
                errors.Add("InputSystemUIInputModule is missing actionsAsset.");
            }

            if (interactor != null)
            {
                var serInteractor = new SerializedObject(interactor);
                if (serInteractor.FindProperty("m_Motor").objectReferenceValue == null ||
                    serInteractor.FindProperty("m_InputController").objectReferenceValue == null)
                {
                    errors.Add("PlayerInteractor has unassigned serialized references.");
                }
            }

            string[] requiredTilemaps = { "Water", "Ground", "GroundDetail", "Obstacles" };
            var tilemaps = UnityEngine.Object.FindObjectsByType<Tilemap>(FindObjectsInactive.Include);
            foreach (string req in requiredTilemaps)
            {
                var tm = tilemaps.FirstOrDefault(t => t.name == req);
                if (tm == null)
                {
                    errors.Add($"Missing Tilemap layer '{req}' in {GameScenePath}");
                    continue;
                }

                if (req == "Water" || req == "Obstacles")
                {
                    var tileCol = tm.GetComponent<TilemapCollider2D>();
                    var compCol = tm.GetComponent<CompositeCollider2D>();
                    if (tileCol == null || compCol == null)
                    {
                        errors.Add($"Tilemap '{req}' is missing TilemapCollider2D or CompositeCollider2D.");
                    }
                    else if (compCol.pathCount == 0 || compCol.shapeCount == 0)
                    {
                        errors.Add($"Tilemap '{req}' CompositeCollider2D has empty collision geometry (pathCount={compCol.pathCount}, shapeCount={compCol.shapeCount}).");
                    }
                }
            }
        }

        private static void ValidateM2DatabaseAndSceneNodes(Scene scene, PlayerToolController toolCtrl, List<string> errors)
        {
            ItemDatabase db = AssetDatabase.LoadAssetAtPath<ItemDatabase>(M2SceneAndAssetBuilder.ItemDatabasePath);
            if (db == null)
            {
                errors.Add($"Missing ItemDatabase asset at {M2SceneAndAssetBuilder.ItemDatabasePath}");
                return;
            }

            errors.AddRange(db.Validate());

            string[] requiredItemIds =
            {
                "tool_axe", "tool_pickaxe", "tool_hoe", "tool_watering_can",
                "res_wood", "res_stone",
                "seed_carrot", "seed_tomato", "seed_strawberry",
                "crop_carrot", "crop_tomato", "crop_strawberry"
            };
            foreach (string id in requiredItemIds)
            {
                if (!db.ContainsItem(id))
                {
                    errors.Add($"ItemDatabase is missing required item '{id}'.");
                }
            }

            var bootstrapper = UnityEngine.Object.FindAnyObjectByType<GameBootstrapper>(FindObjectsInactive.Include);
            if (bootstrapper != null)
            {
                var serBoot = new SerializedObject(bootstrapper);
                string[] requiredBootProps =
                {
                    "m_ItemDatabase",
                    "m_PlayerToolController",
                    "m_HotbarUI",
                    "m_InventoryPanelUI",
                    "m_ToastFeedbackUI"
                };
                foreach (string prop in requiredBootProps)
                {
                    if (serBoot.FindProperty(prop).objectReferenceValue == null)
                    {
                        errors.Add($"GameBootstrapper is missing M2 serialized reference '{prop}'.");
                    }
                }
            }

            if (toolCtrl != null)
            {
                var serTool = new SerializedObject(toolCtrl);
                if (serTool.FindProperty("m_Motor").objectReferenceValue == null ||
                    serTool.FindProperty("m_InputController").objectReferenceValue == null)
                {
                    errors.Add("PlayerToolController has unassigned serialized references.");
                }
            }

            var nodes = UnityEngine.Object.FindObjectsByType<ResourceNode>(FindObjectsInactive.Include);
            var seenNodeIds = new HashSet<string>(StringComparer.Ordinal);
            bool hasAxeNode = false;
            bool hasPickaxeNode = false;

            foreach (ResourceNode node in nodes)
            {
                if (string.IsNullOrWhiteSpace(node.NodeId))
                {
                    errors.Add($"ResourceNode '{node.name}' has empty NodeId.");
                }
                else if (!seenNodeIds.Add(node.NodeId))
                {
                    errors.Add($"Duplicate ResourceNode NodeId '{node.NodeId}'.");
                }

                if (!db.ContainsItem(node.DropItemId))
                {
                    errors.Add($"ResourceNode '{node.name}' references missing DropItemId '{node.DropItemId}'.");
                }

                if (node.RequiredTool == ToolType.Axe) hasAxeNode = true;
                if (node.RequiredTool == ToolType.Pickaxe) hasPickaxeNode = true;
            }

            if (!hasAxeNode) errors.Add($"Scene {scene.path} has no Axe-harvestable ResourceNode.");
            if (!hasPickaxeNode) errors.Add($"Scene {scene.path} has no Pickaxe-harvestable ResourceNode.");
        }

        private static void ValidateM3Systems(Scene scene, GameBootstrapper bootstrapper, List<string> errors)
        {
            GameClockConfig clockConfig = AssetDatabase.LoadAssetAtPath<GameClockConfig>(M3SceneAndAssetBuilder.ClockConfigPath);
            if (clockConfig == null)
            {
                errors.Add($"Missing GameClockConfig asset at {M3SceneAndAssetBuilder.ClockConfigPath}");
            }
            else if (clockConfig.SecondsPerGameDay < 5f)
            {
                errors.Add($"GameClockConfig SecondsPerGameDay invalid: {clockConfig.SecondsPerGameDay}");
            }

            ItemDatabase itemDb = AssetDatabase.LoadAssetAtPath<ItemDatabase>(M2SceneAndAssetBuilder.ItemDatabasePath);
            CropDatabase cropDb = AssetDatabase.LoadAssetAtPath<CropDatabase>(M3SceneAndAssetBuilder.CropDatabasePath);
            if (cropDb == null)
            {
                errors.Add($"Missing CropDatabase asset at {M3SceneAndAssetBuilder.CropDatabasePath}");
            }
            else
            {
                if (itemDb != null)
                {
                    foreach (string err in cropDb.Validate(itemDb))
                    {
                        errors.Add($"CropDatabase: {err}");
                    }
                }

                string[] requiredCrops = { "crop_carrot", "crop_tomato", "crop_strawberry" };
                foreach (string cropId in requiredCrops)
                {
                    if (!cropDb.TryGetDefinition(cropId, out CropDefinition def))
                    {
                        errors.Add($"CropDatabase is missing required M3 crop '{cropId}'.");
                    }
                    else if (def.StageSprites == null || def.StageSprites.Length < 4 || def.StageSprites.Any(s => s == null))
                    {
                        errors.Add($"CropDefinition '{cropId}' must have 4 non-null stage sprites.");
                    }
                }
            }

            var farmManager = ValidateSceneComponent<FarmManager>(scene, errors);
            var bed = ValidateSceneComponent<BedInteractable>(scene, errors);
            var hudClock = ValidateSceneComponent<HudClockView>(scene, errors);
            var tileHighlight = ValidateSceneComponent<TileHighlightView>(scene, errors);

            if (farmManager != null && farmManager.CropDatabase == null)
            {
                errors.Add("FarmManager has null CropDatabase reference.");
            }

            int interactableLayer = LayerMask.NameToLayer("Interactable");
            int obstaclesLayer = LayerMask.NameToLayer("Obstacles");

            FarmPlot[] plots = UnityEngine.Object.FindObjectsByType<FarmPlot>(FindObjectsInactive.Include);
            if (plots.Length < 9)
            {
                errors.Add($"Expected at least 9 FarmPlot instances in {scene.path}, found {plots.Length}.");
            }

            var seenCells = new HashSet<Vector2Int>();
            foreach (FarmPlot plot in plots)
            {
                if (!seenCells.Add(plot.Cell))
                {
                    errors.Add($"Duplicate FarmPlot cell coordinate: {plot.Cell}");
                }

                if (plot.gameObject.layer != interactableLayer)
                {
                    errors.Add($"FarmPlot '{plot.name}' must be on Interactable layer.");
                }

                Collider2D col = plot.GetComponent<Collider2D>();
                if (col == null || !col.isTrigger)
                {
                    errors.Add($"FarmPlot '{plot.name}' requires a trigger Collider2D.");
                }

                var serPlot = new SerializedObject(plot);
                if (serPlot.FindProperty("m_SoilRenderer")?.objectReferenceValue == null ||
                    serPlot.FindProperty("m_CropRenderer")?.objectReferenceValue == null)
                {
                    errors.Add($"FarmPlot '{plot.name}' is missing SoilRenderer or CropRenderer reference.");
                }
            }

            if (bed != null)
            {
                if (bed.gameObject.layer != interactableLayer)
                {
                    errors.Add("BedInteractable must be on Interactable layer.");
                }

                Collider2D triggerCol = bed.GetComponent<Collider2D>();
                if (triggerCol == null || !triggerCol.isTrigger)
                {
                    errors.Add("BedInteractable requires a trigger Collider2D.");
                }

                bool hasSolidBody = bed.GetComponentsInChildren<Collider2D>(true)
                    .Any(c => c != triggerCol && !c.isTrigger && c.gameObject.layer == obstaclesLayer);
                if (!hasSolidBody)
                {
                    errors.Add("BedInteractable requires a non-trigger child Collider2D on Obstacles layer.");
                }
            }

            if (hudClock != null)
            {
                var serClock = new SerializedObject(hudClock);
                if (serClock.FindProperty("m_ClockRoot")?.objectReferenceValue == null ||
                    serClock.FindProperty("m_ClockLabel")?.objectReferenceValue == null)
                {
                    errors.Add("HudClockView is missing m_ClockRoot or m_ClockLabel.");
                }
            }

            if (tileHighlight != null)
            {
                var serHl = new SerializedObject(tileHighlight);
                if (serHl.FindProperty("m_Renderer")?.objectReferenceValue == null ||
                    serHl.FindProperty("m_PlayerMotor")?.objectReferenceValue == null ||
                    serHl.FindProperty("m_Interactor")?.objectReferenceValue == null ||
                    serHl.FindProperty("m_ToolController")?.objectReferenceValue == null)
                {
                    errors.Add("TileHighlightView is missing one or more required serialized references.");
                }
            }

            if (bootstrapper != null)
            {
                var serBoot = new SerializedObject(bootstrapper);
                string[] bootProps =
                {
                    "m_ClockConfig",
                    "m_FarmManager",
                    "m_BedInteractable",
                    "m_HudClockView",
                    "m_TileHighlightView"
                };

                foreach (string propName in bootProps)
                {
                    SerializedProperty prop = serBoot.FindProperty(propName);
                    if (prop == null || prop.objectReferenceValue == null)
                    {
                        errors.Add($"GameBootstrapper is missing M3 reference '{propName}'.");
                    }
                }
            }
        }

        private static void ValidateM4Systems(Scene scene, GameBootstrapper bootstrapper, List<string> errors)
        {
            ItemDatabase itemDb = AssetDatabase.LoadAssetAtPath<ItemDatabase>(M2SceneAndAssetBuilder.ItemDatabasePath);
            ShopCatalogDefinition shopCatalog = AssetDatabase.LoadAssetAtPath<ShopCatalogDefinition>(M4SceneAndAssetBuilder.ShopCatalogPath);
            if (shopCatalog == null)
            {
                errors.Add($"Missing ShopCatalogDefinition asset at {M4SceneAndAssetBuilder.ShopCatalogPath}");
            }
            else if (itemDb != null)
            {
                foreach (string err in shopCatalog.Validate(itemDb))
                {
                    errors.Add($"ShopCatalog: {err}");
                }
            }

            QuestDatabase questDb = AssetDatabase.LoadAssetAtPath<QuestDatabase>(M4SceneAndAssetBuilder.QuestDatabasePath);
            if (questDb == null)
            {
                errors.Add($"Missing QuestDatabase asset at {M4SceneAndAssetBuilder.QuestDatabasePath}");
            }
            else
            {
                if (questDb.Quests.Count < 6)
                {
                    errors.Add($"Expected at least 6 QuestDefinitions in QuestDatabase, found {questDb.Quests.Count}.");
                }

                if (itemDb != null)
                {
                    foreach (string err in questDb.Validate(itemDb))
                    {
                        errors.Add($"QuestDatabase: {err}");
                    }
                }
            }

            var shopStand = ValidateSceneComponent<ShopStand>(scene, errors);
            var hudGold = ValidateSceneComponent<HudGoldView>(scene, errors);
            var hudQuestHint = ValidateSceneComponent<HudQuestHintView>(scene, errors);
            var shopPanel = ValidateSceneComponent<ShopPanelUI>(scene, errors);
            var questJournal = ValidateSceneComponent<QuestJournalUI>(scene, errors);

            int interactableLayer = LayerMask.NameToLayer("Interactable");
            int obstaclesLayer = LayerMask.NameToLayer("Obstacles");

            if (shopStand != null)
            {
                if (shopStand.gameObject.layer != interactableLayer)
                {
                    errors.Add("ShopStand must be on Interactable layer.");
                }

                Collider2D triggerCol = shopStand.GetComponent<Collider2D>();
                if (triggerCol == null || !triggerCol.isTrigger)
                {
                    errors.Add("ShopStand requires a trigger Collider2D.");
                }

                bool hasSolidBody = shopStand.GetComponentsInChildren<Collider2D>(true)
                    .Any(c => c != triggerCol && !c.isTrigger && c.gameObject.layer == obstaclesLayer);
                if (!hasSolidBody)
                {
                    errors.Add("ShopStand requires a non-trigger child Collider2D on Obstacles layer.");
                }
            }

            if (hudGold != null)
            {
                var serGold = new SerializedObject(hudGold);
                if (serGold.FindProperty("m_GoldRoot")?.objectReferenceValue == null ||
                    serGold.FindProperty("m_GoldLabel")?.objectReferenceValue == null)
                {
                    errors.Add("HudGoldView is missing m_GoldRoot or m_GoldLabel.");
                }
            }

            if (hudQuestHint != null)
            {
                var serHint = new SerializedObject(hudQuestHint);
                if (serHint.FindProperty("m_HintRoot")?.objectReferenceValue == null ||
                    serHint.FindProperty("m_TitleLabel")?.objectReferenceValue == null ||
                    serHint.FindProperty("m_ProgressLabel")?.objectReferenceValue == null)
                {
                    errors.Add("HudQuestHintView is missing serialized UI references.");
                }
            }

            if (shopPanel != null)
            {
                var serShop = new SerializedObject(shopPanel);
                if (serShop.FindProperty("m_PanelRoot")?.objectReferenceValue == null ||
                    serShop.FindProperty("m_GoldLabel")?.objectReferenceValue == null ||
                    serShop.FindProperty("m_StatusLabel")?.objectReferenceValue == null ||
                    serShop.FindProperty("m_CloseButton")?.objectReferenceValue == null ||
                    serShop.FindProperty("m_BuyRows").arraySize < 6 ||
                    serShop.FindProperty("m_SellRows").arraySize < 24)
                {
                    errors.Add("ShopPanelUI is missing serialized UI references or row slots.");
                }
            }

            if (questJournal != null)
            {
                var serJournal = new SerializedObject(questJournal);
                if (serJournal.FindProperty("m_PanelRoot")?.objectReferenceValue == null ||
                    serJournal.FindProperty("m_StatusLabel")?.objectReferenceValue == null ||
                    serJournal.FindProperty("m_CloseButton")?.objectReferenceValue == null ||
                    serJournal.FindProperty("m_QuestRows").arraySize < 6)
                {
                    errors.Add("QuestJournalUI is missing serialized UI references or quest rows.");
                }
            }

            if (bootstrapper != null)
            {
                var serBoot = new SerializedObject(bootstrapper);
                string[] bootProps =
                {
                    "m_ShopCatalog",
                    "m_QuestDatabase",
                    "m_ShopStand",
                    "m_HudGoldView",
                    "m_HudQuestHintView",
                    "m_ShopPanelUI",
                    "m_QuestJournalUI"
                };

                foreach (string propName in bootProps)
                {
                    SerializedProperty prop = serBoot.FindProperty(propName);
                    if (prop == null || prop.objectReferenceValue == null)
                    {
                        errors.Add($"GameBootstrapper is missing M4 reference '{propName}'.");
                    }
                }
            }
        }

        private static void ValidateM5Systems(Scene scene, GameBootstrapper bootstrapper, List<string> errors)
        {
            ItemDatabase itemDb = AssetDatabase.LoadAssetAtPath<ItemDatabase>(M2SceneAndAssetBuilder.ItemDatabasePath);
            ShopCatalogDefinition shopCatalog = AssetDatabase.LoadAssetAtPath<ShopCatalogDefinition>(M4SceneAndAssetBuilder.ShopCatalogPath);
            FurnitureDatabase furnDb = AssetDatabase.LoadAssetAtPath<FurnitureDatabase>(M5SceneAndAssetBuilder.FurnitureDatabasePath);

            if (furnDb == null)
            {
                errors.Add($"Missing FurnitureDatabase asset at {M5SceneAndAssetBuilder.FurnitureDatabasePath}");
            }
            else
            {
                foreach (string err in furnDb.Validate(itemDb, shopCatalog))
                {
                    errors.Add($"FurnitureDatabase: {err}");
                }

                string[] requiredFurniture =
                {
                    "furn_chair", "furn_table", "furn_flower_pot",
                    "furn_garden_lamp", "furn_wooden_fence", "furn_stone_bench"
                };
                foreach (string furnId in requiredFurniture)
                {
                    if (!furnDb.TryGetDefinition(furnId, out _))
                    {
                        errors.Add($"FurnitureDatabase is missing required M5 furniture '{furnId}'.");
                    }
                }
            }

            var placementCtrl = ValidateSceneComponent<PlacementController>(scene, errors);
            var ghostView = ValidateSceneComponent<PlacementGhostView>(scene, errors);
            var meadowGate = ValidateSceneComponent<AreaGate>(scene, errors);

            int interactableLayer = LayerMask.NameToLayer("Interactable");
            int obstaclesLayer = LayerMask.NameToLayer("Obstacles");

            if (placementCtrl != null)
            {
                var serPlace = new SerializedObject(placementCtrl);
                if (serPlace.FindProperty("m_FurnitureDatabase")?.objectReferenceValue == null ||
                    serPlace.FindProperty("m_GhostView")?.objectReferenceValue == null ||
                    serPlace.FindProperty("m_PlacedRoot")?.objectReferenceValue == null ||
                    serPlace.FindProperty("m_InputController")?.objectReferenceValue == null ||
                    serPlace.FindProperty("m_PlayerMotor")?.objectReferenceValue == null)
                {
                    errors.Add("PlacementController is missing one or more required serialized references.");
                }
            }

            if (ghostView != null)
            {
                var serGhost = new SerializedObject(ghostView);
                if (serGhost.FindProperty("m_Renderer")?.objectReferenceValue == null)
                {
                    errors.Add("PlacementGhostView is missing m_Renderer.");
                }
            }

            if (meadowGate != null)
            {
                if (meadowGate.gameObject.layer != interactableLayer)
                {
                    errors.Add("AreaGate must be on Interactable layer.");
                }

                Collider2D triggerCol = meadowGate.GetComponent<Collider2D>();
                if (triggerCol == null || !triggerCol.isTrigger)
                {
                    errors.Add("AreaGate requires a trigger Collider2D.");
                }

                bool hasGateBlocker = meadowGate.GetComponentsInChildren<Collider2D>(true)
                    .Any(c => c != triggerCol && !c.isTrigger && c.gameObject.layer == obstaclesLayer);
                if (!hasGateBlocker)
                {
                    errors.Add("AreaGate requires a solid child Collider2D on Obstacles layer.");
                }
            }

            if (bootstrapper != null)
            {
                var serBoot = new SerializedObject(bootstrapper);
                string[] bootProps =
                {
                    "m_FurnitureDatabase",
                    "m_PlacementController",
                    "m_MeadowGate",
                    "m_WaterTilemap",
                    "m_GroundTilemap",
                    "m_ObstacleTilemap"
                };

                foreach (string propName in bootProps)
                {
                    SerializedProperty prop = serBoot.FindProperty(propName);
                    if (prop == null || prop.objectReferenceValue == null)
                    {
                        errors.Add($"GameBootstrapper is missing M5 reference '{propName}'.");
                    }
                }
            }
        }

        private static void ValidateMainMenuScene(List<string> errors)
        {
            if (!System.IO.File.Exists(SceneFlowController.MainMenuScenePath))
            {
                errors.Add($"Missing MainMenu scene at {SceneFlowController.MainMenuScenePath}");
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(SceneFlowController.MainMenuScenePath, OpenSceneMode.Single);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                errors.Add($"Failed to open MainMenu scene at {SceneFlowController.MainMenuScenePath}");
                return;
            }

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                CheckMissingScriptsRecursive(root, $"Scene({SceneFlowController.MainMenuScenePath})", errors);
            }

            ValidateSceneComponent<MainMenuUI>(scene, errors);
            ValidateSceneComponent<SettingsPanelUI>(scene, errors);
            ValidateSceneComponent<CreditsPanelUI>(scene, errors);
            ValidateSceneComponent<AudioService>(scene, errors);
            ValidateSceneComponent<EventSystem>(scene, errors);
            var uiModule = ValidateSceneComponent<InputSystemUIInputModule>(scene, errors);
            if (uiModule != null && uiModule.actionsAsset == null)
            {
                errors.Add("MainMenu InputSystemUIInputModule is missing actionsAsset.");
            }
        }

        private static void ValidateM7Systems(Scene scene, GameBootstrapper bootstrapper, List<string> errors)
        {
            AudioCatalogDefinition catalog = AssetDatabase.LoadAssetAtPath<AudioCatalogDefinition>(M7SceneAndAssetBuilder.AudioCatalogPath);
            if (catalog == null)
            {
                errors.Add($"Missing AudioCatalogDefinition at {M7SceneAndAssetBuilder.AudioCatalogPath}");
            }
            else
            {
                if (catalog.BgmMorning == null || catalog.AmbienceShore == null)
                {
                    errors.Add("AudioCatalogDefinition is missing BGM or Ambience clip.");
                }

                foreach (SoundCueId cue in Enum.GetValues(typeof(SoundCueId)))
                {
                    if (catalog.ResolveCue(cue) == null)
                    {
                        errors.Add($"AudioCatalogDefinition is missing SFX clip for {cue}.");
                    }
                }
            }

            ValidateSceneComponent<SettingsPanelUI>(scene, errors);
            ValidateSceneComponent<MapPanelUI>(scene, errors);
            ValidateSceneComponent<TutorialController>(scene, errors);
            ValidateSceneComponent<AudioService>(scene, errors);
            ValidateSceneComponent<DayNightLighting2D>(scene, errors);
            ValidateSceneComponent<WorldVfxController>(scene, errors);

            if (bootstrapper != null)
            {
                var serBoot = new SerializedObject(bootstrapper);
                string[] bootProps =
                {
                    "m_SettingsPanelUI",
                    "m_MapPanelUI",
                    "m_TutorialController",
                    "m_AudioService",
                    "m_DayNightLighting",
                    "m_WorldVfxController"
                };

                foreach (string propName in bootProps)
                {
                    SerializedProperty prop = serBoot.FindProperty(propName);
                    if (prop == null || prop.objectReferenceValue == null)
                    {
                        errors.Add($"GameBootstrapper is missing M7 reference '{propName}'.");
                    }
                }
            }
        }

        private static void ValidateM6Systems(Scene scene, GameBootstrapper bootstrapper, List<string> errors)
        {
            var itemDb = AssetDatabase.LoadAssetAtPath<ItemDatabase>(M2SceneAndAssetBuilder.ItemDatabasePath);
            var cropDb = AssetDatabase.LoadAssetAtPath<CropDatabase>(M3SceneAndAssetBuilder.CropDatabasePath);
            var furnDb = AssetDatabase.LoadAssetAtPath<FurnitureDatabase>(M5SceneAndAssetBuilder.FurnitureDatabasePath);
            var questDb = AssetDatabase.LoadAssetAtPath<QuestDatabase>(M4SceneAndAssetBuilder.QuestDatabasePath);
            var shopCatalog = AssetDatabase.LoadAssetAtPath<ShopCatalogDefinition>(M4SceneAndAssetBuilder.ShopCatalogPath);
            var fishDb = AssetDatabase.LoadAssetAtPath<FishDatabase>(M6SceneAndAssetBuilder.FishDatabasePath);
            var craftDb = AssetDatabase.LoadAssetAtPath<CraftingDatabase>(M6SceneAndAssetBuilder.CraftingDatabasePath);
            var animalDb = AssetDatabase.LoadAssetAtPath<AnimalDatabase>(M6SceneAndAssetBuilder.AnimalDatabasePath);

            if (cropDb != null && cropDb.Crops.Count < 5) errors.Add($"Expected >= 5 crops in M6, found {cropDb.Crops.Count}");
            if (furnDb != null && furnDb.Furniture.Count < 8) errors.Add($"Expected >= 8 furniture in M6, found {furnDb.Furniture.Count}");
            if (questDb != null && questDb.Quests.Count < 8) errors.Add($"Expected >= 8 quests in M6, found {questDb.Quests.Count}");
            if (fishDb == null || fishDb.Fish.Count < 5) errors.Add("FishDatabase missing or < 5 fish.");
            else errors.AddRange(fishDb.Validate(itemDb));

            if (craftDb == null || craftDb.Recipes.Count < 5) errors.Add("CraftingDatabase missing or < 5 recipes.");
            else errors.AddRange(craftDb.Validate(itemDb));

            if (animalDb == null || animalDb.Animals.Count < 2) errors.Add("AnimalDatabase missing or < 2 animal definitions.");
            else errors.AddRange(animalDb.Validate(itemDb));

            if (furnDb != null) errors.AddRange(furnDb.Validate(itemDb, shopCatalog));

            ValidateSceneComponent<FishingSpot>(scene, errors);
            ValidateSceneComponent<CraftingStation>(scene, errors);
            ValidateSceneComponent<AnimalController>(scene, errors);
            ValidateSceneComponent<FishingMiniGameUI>(scene, errors);
            ValidateSceneComponent<CraftingPanelUI>(scene, errors);

            if (bootstrapper != null)
            {
                var serBoot = new SerializedObject(bootstrapper);
                string[] bootProps =
                {
                    "m_FishDatabase",
                    "m_CraftingDatabase",
                    "m_AnimalDatabase",
                    "m_CraftingStation",
                    "m_FishingMiniGameUI",
                    "m_CraftingPanelUI"
                };

                foreach (string propName in bootProps)
                {
                    SerializedProperty prop = serBoot.FindProperty(propName);
                    if (prop == null || prop.objectReferenceValue == null)
                    {
                        errors.Add($"GameBootstrapper is missing M6 reference '{propName}'.");
                    }
                }
            }
        }

        private static void ValidateCozyLivingSystems(Scene scene, GameBootstrapper bootstrapper, List<string> errors)
        {
            var npcDb = AssetDatabase.LoadAssetAtPath<NpcDatabase>(CozyLivingBuilder.NpcDatabasePath);
            if (npcDb == null || npcDb.Npcs.Count < 2)
            {
                errors.Add("NpcDatabase missing or < 2 villagers.");
            }
            else
            {
                errors.AddRange(npcDb.Validate());
            }

            GameObject lampPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CozyLivingBuilder.GardenLampPrefabPath);
            if (lampPrefab == null)
            {
                errors.Add($"Missing GardenLamp prefab at {CozyLivingBuilder.GardenLampPrefabPath}");
            }
            else
            {
                if (lampPrefab.GetComponent<GardenLampLightController>() == null ||
                    lampPrefab.GetComponentInChildren<UnityEngine.Rendering.Universal.Light2D>(true) == null)
                {
                    errors.Add("GardenLamp prefab is missing GardenLampLightController or Light2D.");
                }
            }

            IslandNpcController[] npcs = UnityEngine.Object.FindObjectsByType<IslandNpcController>(FindObjectsInactive.Include);
            if (npcs.Length < 2)
            {
                errors.Add($"Expected at least 2 IslandNpcController villagers in {scene.path}, found {npcs.Length}.");
            }

            ValidateSceneComponent<CozyMailboxInteractable>(scene, errors);
            ValidateSceneComponent<NpcDialoguePanelUI>(scene, errors);
            ValidateSceneComponent<MailboxPanelUI>(scene, errors);
            ValidateSceneComponent<HudWeatherView>(scene, errors);
            ValidateSceneComponent<HudEnergyView>(scene, errors);
            ValidateSceneComponent<HudMiniMapView>(scene, errors);
            ValidateSceneComponent<CozyAtmosphereController>(scene, errors);
            ValidateSceneComponent<PlayerActionVisualController>(scene, errors);

            FarmPlot[] totalPlots = UnityEngine.Object.FindObjectsByType<FarmPlot>(FindObjectsInactive.Include);
            if (totalPlots.Length < 15)
            {
                errors.Add($"Expected at least 15 FarmPlot cells across Home Cove & Meadow Farm, found {totalPlots.Length}.");
            }

            if (bootstrapper != null)
            {
                var serBoot = new SerializedObject(bootstrapper);
                string[] bootProps =
                {
                    "m_NpcDatabase",
                    "m_NpcDialoguePanelUI",
                    "m_MailboxPanelUI",
                    "m_HudWeatherView",
                    "m_HudEnergyView",
                    "m_HudMiniMapView",
                    "m_HomeMailbox",
                    "m_CozyAtmosphere"
                };

                foreach (string propName in bootProps)
                {
                    SerializedProperty prop = serBoot.FindProperty(propName);
                    if (prop == null || prop.objectReferenceValue == null)
                    {
                        errors.Add($"GameBootstrapper is missing Cozy Living reference '{propName}'.");
                    }
                }
            }
        }

        private static T ValidateSceneComponent<T>(Scene scene, List<string> errors) where T : Component
        {
            var found = UnityEngine.Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);
            if (found == null)
            {
                errors.Add($"Missing component {typeof(T).Name} in scene {scene.path}");
            }

            return found;
        }

        private static void CheckMissingScriptsRecursive(GameObject go, string context, List<string> errors)
        {
            int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
            if (missing > 0)
            {
                errors.Add($"{context}: GameObject '{go.name}' has {missing} missing script(s).");
            }

            foreach (Transform child in go.transform)
            {
                CheckMissingScriptsRecursive(child.gameObject, context, errors);
            }
        }
    }
}
