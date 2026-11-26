using System;
using System.Collections.Generic;
using System.Linq;
using DreamIsland.Core;
using DreamIsland.Interaction;
using DreamIsland.Inventory;
using DreamIsland.Player;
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

            ValidateSceneComponent<GameBootstrapper>(scene, errors);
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
