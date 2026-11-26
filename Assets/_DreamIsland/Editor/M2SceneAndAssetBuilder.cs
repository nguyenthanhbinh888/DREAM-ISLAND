using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DreamIsland.Core;
using DreamIsland.Inventory;
using DreamIsland.Player;
using DreamIsland.UI;
using DreamIsland.World;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DreamIsland.Editor
{
    /// <summary>
    /// Idempotently creates M2 ItemDefinitions, ItemDatabase, TreeNode/RockNode prefabs,
    /// Hotbar/InventoryPanel/ToastFeedback UI prefabs, and integrates M2 into Game.unity.
    /// </summary>
    public static class M2SceneAndAssetBuilder
    {
        public const string ItemsDataFolder = "Assets/_DreamIsland/Data/Items";
        public const string ItemDatabasePath = ItemsDataFolder + "/ItemDatabase.asset";

        public const string TreeNodePrefabPath = "Assets/_DreamIsland/Prefabs/World/TreeNode.prefab";
        public const string RockNodePrefabPath = "Assets/_DreamIsland/Prefabs/World/RockNode.prefab";

        public const string HotbarPrefabPath = "Assets/_DreamIsland/Prefabs/UI/Hotbar.prefab";
        public const string InventoryPanelPrefabPath = "Assets/_DreamIsland/Prefabs/UI/InventoryPanel.prefab";
        public const string ToastPrefabPath = "Assets/_DreamIsland/Prefabs/UI/ToastFeedback.prefab";

        [MenuItem("Tools/DreamIsland/Build/Build M2 Items, Resource Nodes, UI & Game Scene")]
        public static void ExecuteMenu()
        {
            BuildAll();
            Debug.Log("[M2SceneAndAssetBuilder] Built M2 items, resource nodes, UI, and integrated Game.unity cleanly.");
        }

        public static void ExecuteCli()
        {
            try
            {
                BuildAll();
                Debug.Log("[M2SceneAndAssetBuilder] CLI build succeeded.");
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorApplication.Exit(1);
            }
        }

        public static void BuildAll()
        {
            DreamIslandProjectSetup.ApplyAll();

            ItemDatabase itemDatabase = BuildItemDefinitionsAndDatabase();

            AnimatorController controller = M1SceneAndPrefabBuilder.BuildPlayerAnimations();
            GameObject playerPrefab = M1SceneAndPrefabBuilder.BuildPlayerPrefab(controller);
            GameObject signpostPrefab = M1SceneAndPrefabBuilder.BuildSignpostPrefab();
            GameObject treePrefab = M1SceneAndPrefabBuilder.BuildTreePrefab();
            GameObject cottagePrefab = M1SceneAndPrefabBuilder.BuildCottagePrefab();
            GameObject promptPrefab = M1SceneAndPrefabBuilder.BuildInteractionPromptPrefab();
            GameObject bannerPrefab = M1SceneAndPrefabBuilder.BuildMessageBannerPrefab();
            GameObject pausePrefab = M1SceneAndPrefabBuilder.BuildPausePanelPrefab();

            GameObject treeNodePrefab = BuildTreeNodePrefab();
            GameObject rockNodePrefab = BuildRockNodePrefab();
            GameObject hotbarPrefab = BuildHotbarPrefab();
            GameObject inventoryPanelPrefab = BuildInventoryPanelPrefab();
            GameObject toastPrefab = BuildToastFeedbackPrefab();

            BuildIntegratedGameScene(
                itemDatabase,
                playerPrefab,
                signpostPrefab,
                treePrefab,
                cottagePrefab,
                promptPrefab,
                bannerPrefab,
                pausePrefab,
                treeNodePrefab,
                rockNodePrefab,
                hotbarPrefab,
                inventoryPanelPrefab,
                toastPrefab);

            M1SceneAndPrefabBuilder.EnsureGameSceneInBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        public static ItemDatabase BuildItemDefinitionsAndDatabase()
        {
            Directory.CreateDirectory(ItemsDataFolder);

            var iconsByName = AssetDatabase.LoadAllAssetsAtPath(DreamIslandProjectSetup.ItemsSheetPath)
                .OfType<Sprite>()
                .ToDictionary(s => s.name, s => s);

            var defsSpec = new (
                string id,
                string displayName,
                string description,
                string spriteName,
                ItemCategory category,
                ToolType toolType,
                int maxStack,
                int buyPrice,
                int sellPrice,
                bool isSellable)[]
            {
                ("tool_axe", "Rìu gỗ", "Dùng để chặt cây thu thập Gỗ.", "icon_tool_axe", ItemCategory.Tool, ToolType.Axe, 1, 0, 0, false),
                ("tool_pickaxe", "Cuốc chim", "Dùng để đập đá thu thập Đá.", "icon_tool_pickaxe", ItemCategory.Tool, ToolType.Pickaxe, 1, 0, 0, false),
                ("tool_hoe", "Cuốc đất", "Dùng để xới đất chuẩn bị gieo hạt.", "icon_tool_hoe", ItemCategory.Tool, ToolType.Hoe, 1, 0, 0, false),
                ("tool_watering_can", "Bình tưới", "Dùng để tưới nước cho cây trồng mỗi ngày.", "icon_tool_watering_can", ItemCategory.Tool, ToolType.WateringCan, 1, 0, 0, false),

                ("res_wood", "Gỗ", "Gỗ khai thác từ cây trên đảo. Bán 2 Gold hoặc dùng chế tạo/mở đường.", "icon_res_wood", ItemCategory.Resource, ToolType.None, 99, 0, 2, true),
                ("res_stone", "Đá", "Đá khai thác từ tảng đá trên đảo. Bán 2 Gold hoặc dùng nâng cấp.", "icon_res_stone", ItemCategory.Resource, ToolType.None, 99, 0, 2, true),

                ("seed_carrot", "Hạt cà rốt", "Hạt giống cà rốt. Lớn trong 2 ngày nếu tưới đủ.", "icon_seed_carrot", ItemCategory.Seed, ToolType.None, 99, 5, 2, true),
                ("seed_tomato", "Hạt cà chua", "Hạt giống cà chua. Lớn trong 3 ngày nếu tưới đủ.", "icon_seed_tomato", ItemCategory.Seed, ToolType.None, 99, 10, 5, true),
                ("seed_strawberry", "Hạt dâu tây", "Hạt giống dâu tây ngọt. Lớn trong 4 ngày nếu tưới đủ.", "icon_seed_strawberry", ItemCategory.Seed, ToolType.None, 99, 15, 7, true),

                ("crop_carrot", "Cà rốt", "Cà rốt tươi vừa thu hoạch từ vườn.", "icon_crop_carrot", ItemCategory.Crop, ToolType.None, 99, 0, 15, true),
                ("crop_tomato", "Cà chua", "Cà chua chín mọng trên đảo.", "icon_crop_tomato", ItemCategory.Crop, ToolType.None, 99, 0, 25, true),
                ("crop_strawberry", "Dâu tây", "Trái dâu tây đỏ thơm ngát.", "icon_crop_strawberry", ItemCategory.Crop, ToolType.None, 99, 0, 40, true)
            };

            var loadedDefs = new List<ItemDefinition>(defsSpec.Length);
            foreach (var spec in defsSpec)
            {
                string path = $"{ItemsDataFolder}/{spec.id}.asset";
                ItemDefinition item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
                if (item == null)
                {
                    item = ScriptableObject.CreateInstance<ItemDefinition>();
                    AssetDatabase.CreateAsset(item, path);
                }

                iconsByName.TryGetValue(spec.spriteName, out Sprite icon);
                item.Configure(
                    spec.id,
                    spec.displayName,
                    spec.description,
                    icon,
                    spec.category,
                    spec.toolType,
                    spec.maxStack,
                    spec.buyPrice,
                    spec.sellPrice,
                    spec.isSellable);
                EditorUtility.SetDirty(item);
                loadedDefs.Add(item);
            }

            ItemDatabase db = AssetDatabase.LoadAssetAtPath<ItemDatabase>(ItemDatabasePath);
            if (db == null)
            {
                db = ScriptableObject.CreateInstance<ItemDatabase>();
                AssetDatabase.CreateAsset(db, ItemDatabasePath);
            }

            db.SetItems(loadedDefs);
            EditorUtility.SetDirty(db);
            return db;
        }

        private static GameObject BuildTreeNodePrefab()
        {
            return BuildResourceNodePrefab(
                prefabPath: TreeNodePrefabPath,
                name: "TreeNode",
                nodeId: "node_tree_default",
                displayName: "Cây gỗ",
                requiredTool: ToolType.Axe,
                durability: 3,
                dropItemId: "res_wood",
                dropAmount: 2,
                activeSpritePath: M1SceneAndPrefabBuilder.TreeSpritePath,
                depletedSpritePath: DreamIslandProjectSetup.TreeStumpPath,
                solidSize: new Vector2(0.55f, 0.38f),
                solidOffset: new Vector2(0f, 0.22f),
                triggerRadius: 0.85f,
                triggerOffset: new Vector2(0f, 0.30f));
        }

        private static GameObject BuildRockNodePrefab()
        {
            return BuildResourceNodePrefab(
                prefabPath: RockNodePrefabPath,
                name: "RockNode",
                nodeId: "node_rock_default",
                displayName: "Tảng đá",
                requiredTool: ToolType.Pickaxe,
                durability: 3,
                dropItemId: "res_stone",
                dropAmount: 2,
                activeSpritePath: DreamIslandProjectSetup.RockNodePath,
                depletedSpritePath: DreamIslandProjectSetup.RockRubblePath,
                solidSize: new Vector2(0.72f, 0.50f),
                solidOffset: new Vector2(0f, 0.22f),
                triggerRadius: 0.78f,
                triggerOffset: new Vector2(0f, 0.22f));
        }

        private static GameObject BuildResourceNodePrefab(
            string prefabPath,
            string name,
            string nodeId,
            string displayName,
            ToolType requiredTool,
            int durability,
            string dropItemId,
            int dropAmount,
            string activeSpritePath,
            string depletedSpritePath,
            Vector2 solidSize,
            Vector2 solidOffset,
            float triggerRadius,
            Vector2 triggerOffset)
        {
            M1SceneAndPrefabBuilder.EnsureParentDirectory(prefabPath);

            var root = new GameObject(name);
            root.tag = "Interactable";
            root.layer = LayerMask.NameToLayer("Interactable");

            Sprite activeSprite = AssetDatabase.LoadAssetAtPath<Sprite>(activeSpritePath);
            Sprite depletedSprite = AssetDatabase.LoadAssetAtPath<Sprite>(depletedSpritePath);

            var sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = activeSprite;
            sr.sortingLayerName = "WorldActors";

            var trigger = root.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = triggerRadius;
            trigger.offset = triggerOffset;

            var bodyGo = new GameObject("BodyCollider");
            bodyGo.transform.SetParent(root.transform, false);
            bodyGo.layer = LayerMask.NameToLayer("Obstacles");
            var bodyCol = bodyGo.AddComponent<BoxCollider2D>();
            bodyCol.isTrigger = false;
            bodyCol.size = solidSize;
            bodyCol.offset = solidOffset;

            var node = root.AddComponent<ResourceNode>();
            node.Configure(
                nodeId,
                displayName,
                requiredTool,
                durability,
                dropItemId,
                dropAmount,
                25f,
                activeSprite,
                depletedSprite,
                sr,
                bodyCol,
                trigger);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildHotbarPrefab()
        {
            M1SceneAndPrefabBuilder.EnsureParentDirectory(HotbarPrefabPath);

            var root = new GameObject("Hotbar", typeof(RectTransform));
            var rootRect = root.GetComponent<RectTransform>();
            rootRect.anchorMin = new Vector2(0.5f, 0f);
            rootRect.anchorMax = new Vector2(0.5f, 0f);
            rootRect.pivot = new Vector2(0.5f, 0f);
            rootRect.anchoredPosition = new Vector2(0f, 18f);
            rootRect.sizeDelta = new Vector2(548f, 88f);

            var barPanel = M1SceneAndPrefabBuilder.CreatePanelVisual(root.transform, "BarBox", Vector2.zero, new Vector2(548f, 88f), true);
            var hlg = barPanel.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(14, 14, 10, 10);
            hlg.spacing = 8f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;

            var slotViews = new SlotViewUI[6];
            for (int i = 0; i < 6; i++)
            {
                slotViews[i] = CreateSlotView(barPanel.transform, $"HotbarSlot_{i + 1}", i, 68f, showKeyBadge: true);
            }

            // Bag button on the right end of hotbar
            var bagGo = new GameObject("BagButton", typeof(RectTransform), typeof(Image), typeof(Button));
            bagGo.transform.SetParent(barPanel.transform, false);
            var bagRect = bagGo.GetComponent<RectTransform>();
            bagRect.sizeDelta = new Vector2(68f, 68f);

            var bagFrame = bagGo.GetComponent<Image>();
            bagFrame.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(DreamIslandProjectSetup.UiSlotPath);
            bagFrame.type = Image.Type.Sliced;
            bagFrame.color = new Color(0.95f, 0.87f, 0.68f, 1f);

            var bagIconGo = new GameObject("BagIcon", typeof(RectTransform), typeof(Image));
            bagIconGo.transform.SetParent(bagGo.transform, false);
            var bagIconRect = bagIconGo.GetComponent<RectTransform>();
            M1SceneAndPrefabBuilder.StretchFull(bagIconRect);
            bagIconRect.offsetMin = new Vector2(12f, 14f);
            bagIconRect.offsetMax = new Vector2(-12f, -10f);
            var bagIconImg = bagIconGo.GetComponent<Image>();
            bagIconImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(DreamIslandProjectSetup.UiBagIconPath);
            bagIconImg.preserveAspect = true;
            bagIconImg.raycastTarget = false;

            var bagHint = M1SceneAndPrefabBuilder.CreateTmpText(
                bagGo.transform, "KeyBadge", "I", 14, FontStyles.Bold,
                new Vector2(4f, 2f), new Vector2(-4f, -2f));
            bagHint.alignment = TextAlignmentOptions.BottomRight;
            bagHint.raycastTarget = false;

            var hotbarUi = root.AddComponent<HotbarUI>();
            hotbarUi.Configure(barPanel, slotViews, bagGo.GetComponent<Button>());

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, HotbarPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildInventoryPanelPrefab()
        {
            M1SceneAndPrefabBuilder.EnsureParentDirectory(InventoryPanelPrefabPath);

            var root = new GameObject("InventoryPanel", typeof(RectTransform));
            var rootRect = root.GetComponent<RectTransform>();
            M1SceneAndPrefabBuilder.StretchFull(rootRect);

            var overlay = new GameObject("Overlay", typeof(RectTransform), typeof(Image));
            overlay.transform.SetParent(root.transform, false);
            M1SceneAndPrefabBuilder.StretchFull(overlay.GetComponent<RectTransform>());
            overlay.GetComponent<Image>().color = new Color(0.12f, 0.10f, 0.14f, 0.52f);

            var window = M1SceneAndPrefabBuilder.CreatePanelVisual(overlay.transform, "Window", Vector2.zero, new Vector2(560f, 510f), false);
            var winRect = window.GetComponent<RectTransform>();
            winRect.anchorMin = new Vector2(0.5f, 0.5f);
            winRect.anchorMax = new Vector2(0.5f, 0.5f);
            winRect.pivot = new Vector2(0.5f, 0.5f);
            winRect.anchoredPosition = new Vector2(0f, 24f);
            winRect.sizeDelta = new Vector2(560f, 510f);

            TMP_Text title = M1SceneAndPrefabBuilder.CreateTmpText(
                window.transform, "TitleLabel", "TÚI ĐỒ (24 Ô)", 26, FontStyles.Bold,
                new Vector2(20f, 452f), new Vector2(-110f, -14f));
            title.alignment = TextAlignmentOptions.Left;

            Button closeBtn = M1SceneAndPrefabBuilder.CreateButton(
                window.transform, "CloseButton", "Đóng", new Vector2(88f, 38f),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -14f));

            // 24-slot 6x4 Grid
            var gridGo = new GameObject("SlotsGrid", typeof(RectTransform), typeof(GridLayoutGroup));
            gridGo.transform.SetParent(window.transform, false);
            var gridRect = gridGo.GetComponent<RectTransform>();
            gridRect.anchorMin = new Vector2(0.5f, 1f);
            gridRect.anchorMax = new Vector2(0.5f, 1f);
            gridRect.pivot = new Vector2(0.5f, 1f);
            gridRect.anchoredPosition = new Vector2(0f, -66f);
            gridRect.sizeDelta = new Vector2(490f, 316f);

            var grid = gridGo.GetComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(72f, 72f);
            grid.spacing = new Vector2(10f, 8f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 6;
            grid.childAlignment = TextAnchor.UpperCenter;

            var slots = new SlotViewUI[24];
            for (int i = 0; i < 24; i++)
            {
                slots[i] = CreateSlotView(gridGo.transform, $"InvSlot_{i:00}", i, 72f, showKeyBadge: i < 6);
            }

            // Item Info footer box
            var detailGo = new GameObject("DetailFooter", typeof(RectTransform), typeof(Image));
            detailGo.transform.SetParent(window.transform, false);
            var detailRect = detailGo.GetComponent<RectTransform>();
            detailRect.anchorMin = new Vector2(0f, 0f);
            detailRect.anchorMax = new Vector2(1f, 0f);
            detailRect.pivot = new Vector2(0.5f, 0f);
            detailRect.offsetMin = new Vector2(20f, 18f);
            detailRect.offsetMax = new Vector2(-20f, 114f);
            var detailImg = detailGo.GetComponent<Image>();
            detailImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(DreamIslandProjectSetup.UiSlotPath);
            detailImg.type = Image.Type.Sliced;
            detailImg.color = new Color(0.99f, 0.96f, 0.90f, 1f);

            TMP_Text nameLabel = M1SceneAndPrefabBuilder.CreateTmpText(
                detailGo.transform, "ItemNameLabel", "Túi đồ", 20, FontStyles.Bold,
                new Vector2(14f, 58f), new Vector2(-14f, -6f));
            nameLabel.alignment = TextAlignmentOptions.Left;

            TMP_Text descLabel = M1SceneAndPrefabBuilder.CreateTmpText(
                detailGo.transform, "ItemDescLabel", "Bấm chọn 2 ô để đổi chỗ.", 16, FontStyles.Normal,
                new Vector2(14f, 28f), new Vector2(-14f, -34f));
            descLabel.alignment = TextAlignmentOptions.Left;

            TMP_Text metaLabel = M1SceneAndPrefabBuilder.CreateTmpText(
                detailGo.transform, "ItemMetaLabel", "", 15, FontStyles.Italic,
                new Vector2(14f, 4f), new Vector2(-14f, -64f));
            metaLabel.alignment = TextAlignmentOptions.Left;

            var invUi = root.AddComponent<InventoryPanelUI>();
            invUi.Configure(overlay, slots, nameLabel, descLabel, metaLabel, closeBtn);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, InventoryPanelPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildToastFeedbackPrefab()
        {
            M1SceneAndPrefabBuilder.EnsureParentDirectory(ToastPrefabPath);

            var root = new GameObject("ToastFeedback", typeof(RectTransform));
            var rootRect = root.GetComponent<RectTransform>();
            rootRect.anchorMin = new Vector2(0.5f, 0f);
            rootRect.anchorMax = new Vector2(0.5f, 0f);
            rootRect.pivot = new Vector2(0.5f, 0f);
            rootRect.anchoredPosition = new Vector2(0f, 186f);
            rootRect.sizeDelta = new Vector2(460f, 48f);

            var box = M1SceneAndPrefabBuilder.CreatePanelVisual(root.transform, "ToastBox", Vector2.zero, new Vector2(460f, 48f), true);
            TMP_Text label = M1SceneAndPrefabBuilder.CreateTmpText(box.transform, "ToastLabel", "+2 Gỗ", 19, FontStyles.Bold);
            label.raycastTarget = false;

            var toastUi = root.AddComponent<ToastFeedbackUI>();
            toastUi.Configure(box, box.GetComponent<Image>(), label, null);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, ToastPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static SlotViewUI CreateSlotView(Transform parent, string name, int slotIndex, float size, bool showKeyBadge)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(SlotViewUI));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(size, size);

            var frameImg = go.GetComponent<Image>();
            frameImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(DreamIslandProjectSetup.UiSlotPath);
            frameImg.type = Image.Type.Sliced;
            frameImg.color = Color.white;

            // Selection glow frame
            var highlightGo = new GameObject("Highlight", typeof(RectTransform), typeof(Image));
            highlightGo.transform.SetParent(go.transform, false);
            M1SceneAndPrefabBuilder.StretchFull(highlightGo.GetComponent<RectTransform>());
            var highlightImg = highlightGo.GetComponent<Image>();
            highlightImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(DreamIslandProjectSetup.UiSlotPath);
            highlightImg.type = Image.Type.Sliced;
            highlightImg.color = new Color(0.95f, 0.78f, 0.34f, 0.45f);
            highlightImg.raycastTarget = false;
            highlightGo.SetActive(false);

            // Item icon
            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(go.transform, false);
            var iconRect = iconGo.GetComponent<RectTransform>();
            M1SceneAndPrefabBuilder.StretchFull(iconRect);
            iconRect.offsetMin = new Vector2(10f, 10f);
            iconRect.offsetMax = new Vector2(-10f, -10f);
            var iconImg = iconGo.GetComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;
            iconImg.enabled = false;

            // Stack count bottom-right
            TMP_Text countLabel = M1SceneAndPrefabBuilder.CreateTmpText(
                go.transform, "CountLabel", string.Empty, 16, FontStyles.Bold,
                new Vector2(4f, 2f), new Vector2(-5f, -4f));
            countLabel.alignment = TextAlignmentOptions.BottomRight;
            countLabel.raycastTarget = false;
            countLabel.gameObject.SetActive(false);

            // Key number top-left
            TMP_Text keyLabel = M1SceneAndPrefabBuilder.CreateTmpText(
                go.transform, "KeyLabel", showKeyBadge ? (slotIndex + 1).ToString() : string.Empty, 13, FontStyles.Bold,
                new Vector2(5f, 4f), new Vector2(-4f, -3f));
            keyLabel.alignment = TextAlignmentOptions.TopLeft;
            keyLabel.color = new Color(0.45f, 0.32f, 0.22f, 0.85f);
            keyLabel.raycastTarget = false;
            if (!showKeyBadge)
            {
                keyLabel.gameObject.SetActive(false);
            }

            var slotView = go.GetComponent<SlotViewUI>();
            slotView.Configure(slotIndex, go.GetComponent<Button>(), frameImg, highlightImg, iconImg, countLabel, keyLabel);
            return slotView;
        }

        private static void BuildIntegratedGameScene(
            ItemDatabase itemDatabase,
            GameObject playerPrefab,
            GameObject signpostPrefab,
            GameObject treePrefab,
            GameObject cottagePrefab,
            GameObject promptPrefab,
            GameObject bannerPrefab,
            GameObject pausePrefab,
            GameObject treeNodePrefab,
            GameObject rockNodePrefab,
            GameObject hotbarPrefab,
            GameObject inventoryPanelPrefab,
            GameObject toastPrefab)
        {
            var sceneRefs = M1SceneAndPrefabBuilder.BuildBaseGameScene(
                playerPrefab,
                signpostPrefab,
                treePrefab,
                cottagePrefab,
                promptPrefab,
                bannerPrefab,
                pausePrefab);

            // Instantiate harvestable ResourceNodes clear of spawn (0,-1), signpost (2.2,-1), cottage path, and dock (0.5,-6.2)
            var nodesRoot = new GameObject("ResourceNodes");
            CreateNodeInstance(treeNodePrefab, nodesRoot.transform, "TreeNode_West_01", "node_tree_west_01", new Vector3(-3.5f, -1.0f, 0f));
            CreateNodeInstance(treeNodePrefab, nodesRoot.transform, "TreeNode_East_01", "node_tree_east_01", new Vector3(5.0f, 1.5f, 0f));
            CreateNodeInstance(treeNodePrefab, nodesRoot.transform, "TreeNode_SouthWest_01", "node_tree_sw_01", new Vector3(-5.0f, -3.5f, 0f));

            CreateNodeInstance(rockNodePrefab, nodesRoot.transform, "RockNode_East_01", "node_rock_east_01", new Vector3(4.5f, -2.5f, 0f));
            CreateNodeInstance(rockNodePrefab, nodesRoot.transform, "RockNode_West_01", "node_rock_west_01", new Vector3(-4.0f, 1.8f, 0f));
            CreateNodeInstance(rockNodePrefab, nodesRoot.transform, "RockNode_South_01", "node_rock_south_01", new Vector3(-2.5f, -5.2f, 0f));

            // Instantiate M2 HUD & Panels under HUDCanvas (ordered behind PausePanel so Pause renders on top)
            var hotbarGo = (GameObject)PrefabUtility.InstantiatePrefab(hotbarPrefab, sceneRefs.CanvasTransform);
            var hotbarUi = hotbarGo.GetComponent<HotbarUI>();

            var toastGo = (GameObject)PrefabUtility.InstantiatePrefab(toastPrefab, sceneRefs.CanvasTransform);
            var toastUi = toastGo.GetComponent<ToastFeedbackUI>();
            var toastSer = new SerializedObject(toastUi);
            toastSer.FindProperty("m_ToolController").objectReferenceValue = sceneRefs.ToolController;
            toastSer.ApplyModifiedPropertiesWithoutUndo();

            var invGo = (GameObject)PrefabUtility.InstantiatePrefab(inventoryPanelPrefab, sceneRefs.CanvasTransform);
            var invUi = invGo.GetComponent<InventoryPanelUI>();

            // Keep PausePanel as last sibling so it always renders above HUD & Inventory
            if (sceneRefs.PausePanel != null)
            {
                sceneRefs.PausePanel.transform.SetAsLastSibling();
            }

            sceneRefs.Bootstrapper.ConfigureM2References(
                itemDatabase,
                sceneRefs.ToolController,
                hotbarUi,
                invUi,
                toastUi);

            EditorSceneManager.SaveScene(sceneRefs.Scene, DreamIslandValidator.GameScenePath);
        }

        private static void CreateNodeInstance(
            GameObject prefab,
            Transform parent,
            string instanceName,
            string nodeId,
            Vector3 position)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = instanceName;
            go.transform.position = position;

            var node = go.GetComponent<ResourceNode>();
            var ser = new SerializedObject(node);
            ser.FindProperty("m_NodeId").stringValue = nodeId;
            ser.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
