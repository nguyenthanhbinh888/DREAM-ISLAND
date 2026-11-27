using System;
using System.Collections.Generic;
using System.IO;
using DreamIsland.Core;
using DreamIsland.Economy;
using DreamIsland.Inventory;
using DreamIsland.Quest;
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
    /// Idempotent M4 builder: generates ShopCatalog, 6 QuestDefinitions & QuestDatabase,
    /// ShopStand, HudGold, HudQuestHint, ShopPanel, QuestJournalPanel prefabs, and integrates into Game.unity.
    /// </summary>
    public static class M4SceneAndAssetBuilder
    {
        public const string ShopCatalogPath = "Assets/_DreamIsland/Data/ShopCatalog.asset";
        public const string QuestsDataFolder = "Assets/_DreamIsland/Data/Quests";
        public const string QuestDatabasePath = "Assets/_DreamIsland/Data/QuestDatabase.asset";

        public const string ShopStandPrefabPath = "Assets/_DreamIsland/Prefabs/World/ShopStand.prefab";
        public const string HudGoldPrefabPath = "Assets/_DreamIsland/Prefabs/UI/HudGold.prefab";
        public const string HudQuestHintPrefabPath = "Assets/_DreamIsland/Prefabs/UI/HudQuestHint.prefab";
        public const string ShopPanelPrefabPath = "Assets/_DreamIsland/Prefabs/UI/ShopPanel.prefab";
        public const string QuestJournalPrefabPath = "Assets/_DreamIsland/Prefabs/UI/QuestJournalPanel.prefab";

        [MenuItem("Tools/DreamIsland/Build/Build M4 Economy, Shop, 6 Quests & Game Scene")]
        public static void BuildAllMenu()
        {
            BuildAll();
            Debug.Log("[M4SceneAndAssetBuilder] M4 build completed successfully.");
        }

        public static void ExecuteCli()
        {
            BuildAll();
            Debug.Log("[M4SceneAndAssetBuilder] CLI build succeeded.");
            EditorApplication.Exit(0);
        }

        public static void BuildAll()
        {
            // Rebuild M1 + M2 + M3 foundation cleanly (also slices M4 sprites via DreamIslandProjectSetup)
            M3SceneAndAssetBuilder.BuildAll();

            ItemDatabase itemDatabase = AssetDatabase.LoadAssetAtPath<ItemDatabase>(M2SceneAndAssetBuilder.ItemDatabasePath);
            if (itemDatabase == null)
            {
                throw new InvalidOperationException($"ItemDatabase not found at {M2SceneAndAssetBuilder.ItemDatabasePath}");
            }

            ShopCatalogDefinition shopCatalog = BuildShopCatalog(itemDatabase);
            QuestDatabase questDatabase = BuildQuestsAndDatabase(itemDatabase);

            GameObject shopStandPrefab = BuildShopStandPrefab();
            GameObject hudGoldPrefab = BuildHudGoldPrefab();
            GameObject hudQuestHintPrefab = BuildHudQuestHintPrefab();
            GameObject shopPanelPrefab = BuildShopPanelPrefab();
            GameObject questJournalPrefab = BuildQuestJournalPrefab();

            IntegrateM4IntoGameScene(
                shopCatalog,
                questDatabase,
                shopStandPrefab,
                hudGoldPrefab,
                hudQuestHintPrefab,
                shopPanelPrefab,
                questJournalPrefab);

            M1SceneAndPrefabBuilder.EnsureGameSceneInBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        public static ShopCatalogDefinition BuildShopCatalog(ItemDatabase itemDatabase)
        {
            M1SceneAndPrefabBuilder.EnsureParentDirectory(ShopCatalogPath);

            ShopCatalogDefinition catalog = AssetDatabase.LoadAssetAtPath<ShopCatalogDefinition>(ShopCatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<ShopCatalogDefinition>();
                AssetDatabase.CreateAsset(catalog, ShopCatalogPath);
            }

            var entries = new List<ShopCatalogEntry>
            {
                new ShopCatalogEntry { itemId = "seed_carrot", buyPriceOverride = 0, maxStock = -1 },
                new ShopCatalogEntry { itemId = "seed_tomato", buyPriceOverride = 0, maxStock = -1 },
                new ShopCatalogEntry { itemId = "seed_strawberry", buyPriceOverride = 0, maxStock = -1 }
            };

            catalog.Configure(entries);
            List<string> errors = catalog.Validate(itemDatabase);
            if (errors.Count > 0)
            {
                throw new InvalidOperationException("ShopCatalog validation failed:\n" + string.Join("\n", errors));
            }

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            return catalog;
        }

        public static QuestDatabase BuildQuestsAndDatabase(ItemDatabase itemDatabase)
        {
            Directory.CreateDirectory(QuestsDataFolder);

            var specs = new (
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
                    "Quest_01",
                    "q01_gather_resources",
                    "Bước đầu trên đảo",
                    "Thu thập tài nguyên cơ bản quanh Home Cove để làm quen với công cụ.",
                    string.Empty,
                    new[]
                    {
                        new QuestObjectiveDefinition { description = "Thu thập Gỗ", objectiveType = QuestObjectiveType.GatherItem, targetId = "res_wood", requiredCount = 2 },
                        new QuestObjectiveDefinition { description = "Thu thập Đá", objectiveType = QuestObjectiveType.GatherItem, targetId = "res_stone", requiredCount = 2 }
                    },
                    25,
                    "seed_carrot",
                    2
                ),
                (
                    "Quest_02",
                    "q02_prepare_and_plant",
                    "Chuẩn bị mảnh vườn",
                    "Dùng Cuốc đất [3] xới đất tại khu vườn và gieo hạt giống [5].",
                    "q01_gather_resources",
                    new[]
                    {
                        new QuestObjectiveDefinition { description = "Xới đất trồng", objectiveType = QuestObjectiveType.TillPlot, targetId = string.Empty, requiredCount = 1 },
                        new QuestObjectiveDefinition { description = "Gieo hạt giống", objectiveType = QuestObjectiveType.PlantSeed, targetId = string.Empty, requiredCount = 1 }
                    },
                    20,
                    string.Empty,
                    0
                ),
                (
                    "Quest_03",
                    "q03_water_and_harvest",
                    "Chăm sóc & Thu hoạch",
                    "Tưới nước mỗi ngày bằng Bình tưới [4], ngủ qua đêm và thu hoạch nông sản chín.",
                    "q02_prepare_and_plant",
                    new[]
                    {
                        new QuestObjectiveDefinition { description = "Tưới nước cây", objectiveType = QuestObjectiveType.WaterPlot, targetId = string.Empty, requiredCount = 1 },
                        new QuestObjectiveDefinition { description = "Thu hoạch nông sản", objectiveType = QuestObjectiveType.HarvestCrop, targetId = string.Empty, requiredCount = 1 }
                    },
                    30,
                    "seed_tomato",
                    1
                ),
                (
                    "Quest_04",
                    "q04_market_trade",
                    "Giao thương tại Cửa hàng",
                    "Ghé Cửa hàng Đảo để bán nông sản kiếm Gold và mua thêm hạt giống mới.",
                    "q03_water_and_harvest",
                    new[]
                    {
                        new QuestObjectiveDefinition { description = "Bán nông sản/tài nguyên", objectiveType = QuestObjectiveType.SellItem, targetId = string.Empty, requiredCount = 1 },
                        new QuestObjectiveDefinition { description = "Mua hạt tại Cửa hàng", objectiveType = QuestObjectiveType.BuyItem, targetId = string.Empty, requiredCount = 1 }
                    },
                    40,
                    string.Empty,
                    0
                ),
                (
                    "Quest_05",
                    "q05_decorate_island",
                    "Trang trí hòn đảo",
                    "Mua đồ nội thất và đặt vật phẩm trang trí đầu tiên trên Home Cove.",
                    "q04_market_trade",
                    new[]
                    {
                        new QuestObjectiveDefinition { description = "Đặt đồ trang trí", objectiveType = QuestObjectiveType.PlaceDecoration, targetId = string.Empty, requiredCount = 1 }
                    },
                    50,
                    string.Empty,
                    0
                ),
                (
                    "Quest_06",
                    "q06_unlock_meadow",
                    "Mở rộng Meadow Farm",
                    "Tích lũy Gold, Gỗ, Đá để khôi phục cầu mở khóa vùng đất Meadow Farm.",
                    "q05_decorate_island",
                    new[]
                    {
                        new QuestObjectiveDefinition { description = "Mở khóa Meadow Farm", objectiveType = QuestObjectiveType.UnlockArea, targetId = "meadow_farm", requiredCount = 1 }
                    },
                    100,
                    string.Empty,
                    0
                )
            };

            var defs = new List<QuestDefinition>(specs.Length);
            foreach (var s in specs)
            {
                string path = $"{QuestsDataFolder}/{s.assetName}.asset";
                QuestDefinition def = AssetDatabase.LoadAssetAtPath<QuestDefinition>(path);
                if (def == null)
                {
                    def = ScriptableObject.CreateInstance<QuestDefinition>();
                    AssetDatabase.CreateAsset(def, path);
                }

                def.Configure(
                    s.questId,
                    s.title,
                    s.desc,
                    s.prereqId,
                    s.objectives,
                    s.rewardGold,
                    s.rewardItemId,
                    s.rewardItemAmount);
                EditorUtility.SetDirty(def);
                defs.Add(def);
            }

            QuestDatabase db = AssetDatabase.LoadAssetAtPath<QuestDatabase>(QuestDatabasePath);
            if (db == null)
            {
                db = ScriptableObject.CreateInstance<QuestDatabase>();
                AssetDatabase.CreateAsset(db, QuestDatabasePath);
            }

            db.SetQuests(defs);
            List<string> errors = db.Validate(itemDatabase);
            if (errors.Count > 0)
            {
                throw new InvalidOperationException("QuestDatabase validation failed:\n" + string.Join("\n", errors));
            }

            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            return db;
        }

        private static GameObject BuildShopStandPrefab()
        {
            M1SceneAndPrefabBuilder.EnsureParentDirectory(ShopStandPrefabPath);

            var root = new GameObject("ShopStand");
            root.layer = LayerMask.NameToLayer("Interactable");

            var sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(DreamIslandProjectSetup.ShopStandSpritePath);
            sr.sortingLayerName = "WorldActors";
            sr.sortingOrder = 0;

            var trigger = root.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 1.25f;
            trigger.offset = new Vector2(0f, 0.25f);

            var stand = root.AddComponent<ShopStand>();
            stand.Configure("shop_island_stand", "Mở Cửa hàng Đảo", priority: 2);

            var body = new GameObject("BodyCollider");
            body.transform.SetParent(root.transform, false);
            body.layer = LayerMask.NameToLayer("Obstacles");
            var bodyCol = body.AddComponent<BoxCollider2D>();
            bodyCol.isTrigger = false;
            bodyCol.size = new Vector2(1.45f, 0.65f);
            bodyCol.offset = new Vector2(0f, 0.35f);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, ShopStandPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildHudGoldPrefab()
        {
            M1SceneAndPrefabBuilder.EnsureParentDirectory(HudGoldPrefabPath);

            var root = new GameObject("HudGold", typeof(RectTransform));
            var rootRect = root.GetComponent<RectTransform>();
            rootRect.anchorMin = new Vector2(0f, 1f);
            rootRect.anchorMax = new Vector2(0f, 1f);
            rootRect.pivot = new Vector2(0f, 1f);
            rootRect.anchoredPosition = new Vector2(18f, -78f);
            rootRect.sizeDelta = new Vector2(196f, 44f);

            GameObject panelGo = M1SceneAndPrefabBuilder.CreatePanelVisual(
                root.transform,
                "GoldPanel",
                Vector2.zero,
                Vector2.zero,
                stretchToParent: true);

            var iconGo = new GameObject("CoinIcon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(panelGo.transform, false);
            var iconRect = iconGo.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0f, 0.5f);
            iconRect.anchorMax = new Vector2(0f, 0.5f);
            iconRect.pivot = new Vector2(0f, 0.5f);
            iconRect.anchoredPosition = new Vector2(14f, 0f);
            iconRect.sizeDelta = new Vector2(26f, 26f);
            var iconImg = iconGo.GetComponent<Image>();
            iconImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(DreamIslandProjectSetup.GoldCoinIconPath);
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            TMP_Text label = M1SceneAndPrefabBuilder.CreateTmpText(
                panelGo.transform,
                "GoldLabel",
                "50 G",
                20,
                FontStyles.Bold,
                new Vector2(46f, 4f),
                new Vector2(-12f, -4f));
            label.alignment = TextAlignmentOptions.Left;

            var goldView = root.AddComponent<HudGoldView>();
            goldView.Configure(panelGo, label);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, HudGoldPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildHudQuestHintPrefab()
        {
            M1SceneAndPrefabBuilder.EnsureParentDirectory(HudQuestHintPrefabPath);

            var root = new GameObject("HudQuestHint", typeof(RectTransform));
            var rootRect = root.GetComponent<RectTransform>();
            rootRect.anchorMin = new Vector2(1f, 1f);
            rootRect.anchorMax = new Vector2(1f, 1f);
            rootRect.pivot = new Vector2(1f, 1f);
            rootRect.anchoredPosition = new Vector2(-18f, -18f);
            rootRect.sizeDelta = new Vector2(272f, 84f);

            GameObject panelGo = M1SceneAndPrefabBuilder.CreatePanelVisual(
                root.transform,
                "HintPanel",
                Vector2.zero,
                Vector2.zero,
                stretchToParent: true);
            Button openBtn = panelGo.AddComponent<Button>();
            openBtn.targetGraphic = panelGo.GetComponent<Image>();

            var iconGo = new GameObject("QuestIcon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(panelGo.transform, false);
            var iconRect = iconGo.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0f, 1f);
            iconRect.anchorMax = new Vector2(0f, 1f);
            iconRect.pivot = new Vector2(0f, 1f);
            iconRect.anchoredPosition = new Vector2(10f, -10f);
            iconRect.sizeDelta = new Vector2(24f, 24f);
            var iconImg = iconGo.GetComponent<Image>();
            iconImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(DreamIslandProjectSetup.QuestScrollIconPath);
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            TMP_Text titleLabel = M1SceneAndPrefabBuilder.CreateTmpText(
                panelGo.transform,
                "HintTitle",
                "Bước đầu trên đảo [J]",
                16,
                FontStyles.Bold,
                new Vector2(40f, 48f),
                new Vector2(-10f, -8f));
            titleLabel.alignment = TextAlignmentOptions.Left;
            titleLabel.raycastTarget = false;

            TMP_Text progressLabel = M1SceneAndPrefabBuilder.CreateTmpText(
                panelGo.transform,
                "HintProgress",
                "Thu thập Gỗ (0/2)",
                14,
                FontStyles.Normal,
                new Vector2(12f, 8f),
                new Vector2(-10f, -38f));
            progressLabel.alignment = TextAlignmentOptions.TopLeft;
            progressLabel.raycastTarget = false;

            var hintView = root.AddComponent<HudQuestHintView>();
            hintView.Configure(panelGo, titleLabel, progressLabel, openBtn);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, HudQuestHintPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildShopPanelPrefab()
        {
            M1SceneAndPrefabBuilder.EnsureParentDirectory(ShopPanelPrefabPath);

            var root = new GameObject("ShopPanel", typeof(RectTransform));
            var rootRect = root.GetComponent<RectTransform>();
            StretchFull(rootRect);

            var panelRoot = new GameObject("OverlayRoot", typeof(RectTransform), typeof(Image));
            panelRoot.transform.SetParent(root.transform, false);
            StretchFull(panelRoot.GetComponent<RectTransform>());
            var backdrop = panelRoot.GetComponent<Image>();
            backdrop.color = new Color(0.08f, 0.06f, 0.05f, 0.48f);
            backdrop.raycastTarget = true;

            GameObject winGo = M1SceneAndPrefabBuilder.CreatePanelVisual(
                panelRoot.transform,
                "ShopWindow",
                Vector2.zero,
                new Vector2(860f, 520f),
                stretchToParent: false);

            TMP_Text headerTitle = M1SceneAndPrefabBuilder.CreateTmpText(
                winGo.transform,
                "TitleLabel",
                "CỬA HÀNG ĐẢO",
                26,
                FontStyles.Bold,
                new Vector2(22f, 464f),
                new Vector2(-320f, -14f));
            headerTitle.alignment = TextAlignmentOptions.Left;

            TMP_Text goldLabel = M1SceneAndPrefabBuilder.CreateTmpText(
                winGo.transform,
                "ShopGoldLabel",
                "Gold hiện có: 50 G",
                20,
                FontStyles.Bold,
                new Vector2(480f, 466f),
                new Vector2(-120f, -16f));
            goldLabel.alignment = TextAlignmentOptions.Right;

            Button closeBtn = M1SceneAndPrefabBuilder.CreateButton(
                winGo.transform,
                "CloseButton",
                "Đóng",
                new Vector2(88f, 38f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-18f, -14f));

            TMP_Text buyHeading = M1SceneAndPrefabBuilder.CreateTmpText(
                winGo.transform,
                "BuyHeading",
                "Mua hạt giống & vật phẩm",
                18,
                FontStyles.Bold,
                new Vector2(24f, 424f),
                new Vector2(-444f, -64f));
            buyHeading.alignment = TextAlignmentOptions.Left;

            TMP_Text sellHeading = M1SceneAndPrefabBuilder.CreateTmpText(
                winGo.transform,
                "SellHeading",
                "Bán nông sản & tài nguyên",
                18,
                FontStyles.Bold,
                new Vector2(444f, 424f),
                new Vector2(-24f, -64f));
            sellHeading.alignment = TextAlignmentOptions.Left;

            ShopRowViewUI[] buyRows = CreateShopScrollColumn(
                winGo.transform,
                "BuyScrollColumn",
                new Vector2(22f, -96f),
                new Vector2(398f, 368f),
                rowCount: 12,
                rowPrefix: "BuyRow");
            ShopRowViewUI[] sellRows = CreateShopScrollColumn(
                winGo.transform,
                "SellScrollColumn",
                new Vector2(440f, -96f),
                new Vector2(398f, 368f),
                rowCount: 24,
                rowPrefix: "SellRow");

            TMP_Text statusLabel = M1SceneAndPrefabBuilder.CreateTmpText(
                winGo.transform,
                "StatusLabel",
                "Chọn vật phẩm để mua hoặc bán.",
                17,
                FontStyles.Bold,
                new Vector2(22f, 14f),
                new Vector2(-22f, -470f));
            statusLabel.alignment = TextAlignmentOptions.Center;

            var shopUi = root.AddComponent<ShopPanelUI>();
            shopUi.Configure(panelRoot, goldLabel, statusLabel, closeBtn, buyRows, sellRows);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, ShopPanelPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        internal static ShopRowViewUI[] CreateShopScrollColumn(
            Transform parent,
            string name,
            Vector2 topLeftAnchored,
            Vector2 size,
            int rowCount,
            string rowPrefix)
        {
            var scrollGo = new GameObject(
                name,
                typeof(RectTransform),
                typeof(Image),
                typeof(RectMask2D),
                typeof(ScrollRect));
            scrollGo.transform.SetParent(parent, false);

            var scrollRectTransform = scrollGo.GetComponent<RectTransform>();
            scrollRectTransform.anchorMin = new Vector2(0f, 1f);
            scrollRectTransform.anchorMax = new Vector2(0f, 1f);
            scrollRectTransform.pivot = new Vector2(0f, 1f);
            scrollRectTransform.anchoredPosition = topLeftAnchored;
            scrollRectTransform.sizeDelta = size;

            var viewportImg = scrollGo.GetComponent<Image>();
            viewportImg.color = new Color(0.84f, 0.78f, 0.68f, 0.25f);
            viewportImg.raycastTarget = true;

            var contentGo = new GameObject(
                "Content",
                typeof(RectTransform),
                typeof(VerticalLayoutGroup),
                typeof(ContentSizeFitter));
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
            scroll.viewport = scrollRectTransform;
            scroll.content = contentRect;

            var rows = new ShopRowViewUI[rowCount];
            for (int i = 0; i < rowCount; i++)
            {
                rows[i] = CreateShopRow(contentGo.transform, $"{rowPrefix}_{i + 1}", Vector2.zero, size.x);
            }

            return rows;
        }

        private static ShopRowViewUI CreateShopRow(Transform parent, string name, Vector2 topLeftAnchored, float width)
        {
            var rowGo = M1SceneAndPrefabBuilder.CreatePanelVisual(
                parent,
                name,
                topLeftAnchored,
                new Vector2(width, 52f),
                stretchToParent: false);
            var rowRect = rowGo.GetComponent<RectTransform>();
            rowRect.anchorMin = new Vector2(0f, 1f);
            rowRect.anchorMax = new Vector2(0f, 1f);
            rowRect.pivot = new Vector2(0f, 1f);
            rowRect.anchoredPosition = topLeftAnchored;
            rowGo.GetComponent<Image>().color = new Color(0.95f, 0.90f, 0.80f, 1f);
            var layoutEl = rowGo.AddComponent<LayoutElement>();
            layoutEl.minHeight = 52f;
            layoutEl.preferredHeight = 52f;

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(rowGo.transform, false);
            var iconRect = iconGo.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0f, 0.5f);
            iconRect.anchorMax = new Vector2(0f, 0.5f);
            iconRect.pivot = new Vector2(0f, 0.5f);
            iconRect.anchoredPosition = new Vector2(10f, 0f);
            iconRect.sizeDelta = new Vector2(36f, 36f);
            var iconImg = iconGo.GetComponent<Image>();
            iconImg.preserveAspect = true;

            TMP_Text nameLabel = M1SceneAndPrefabBuilder.CreateTmpText(
                rowGo.transform,
                "NameLabel",
                "Vật phẩm",
                16,
                FontStyles.Bold,
                new Vector2(54f, 24f),
                new Vector2(-96f, -4f));
            nameLabel.alignment = TextAlignmentOptions.Left;

            TMP_Text detailLabel = M1SceneAndPrefabBuilder.CreateTmpText(
                rowGo.transform,
                "DetailLabel",
                "5 G",
                14,
                FontStyles.Normal,
                new Vector2(54f, 4f),
                new Vector2(-96f, -26f));
            detailLabel.alignment = TextAlignmentOptions.Left;

            Button actionBtn = M1SceneAndPrefabBuilder.CreateButton(
                rowGo.transform,
                "ActionButton",
                "Mua",
                new Vector2(80f, 36f),
                new Vector2(1f, 0.5f),
                new Vector2(1f, 0.5f),
                new Vector2(-8f, 0f));
            actionBtn.GetComponent<RectTransform>().pivot = new Vector2(1f, 0.5f);
            TMP_Text btnLabel = actionBtn.GetComponentInChildren<TMP_Text>();

            var rowView = rowGo.AddComponent<ShopRowViewUI>();
            rowView.Configure(rowGo, iconImg, nameLabel, detailLabel, actionBtn, btnLabel);
            return rowView;
        }

        private static GameObject BuildQuestJournalPrefab()
        {
            M1SceneAndPrefabBuilder.EnsureParentDirectory(QuestJournalPrefabPath);

            var root = new GameObject("QuestJournalPanel", typeof(RectTransform));
            StretchFull(root.GetComponent<RectTransform>());

            var panelRoot = new GameObject("OverlayRoot", typeof(RectTransform), typeof(Image));
            panelRoot.transform.SetParent(root.transform, false);
            StretchFull(panelRoot.GetComponent<RectTransform>());
            var backdrop = panelRoot.GetComponent<Image>();
            backdrop.color = new Color(0.08f, 0.06f, 0.05f, 0.48f);
            backdrop.raycastTarget = true;

            GameObject winGo = M1SceneAndPrefabBuilder.CreatePanelVisual(
                panelRoot.transform,
                "JournalWindow",
                Vector2.zero,
                new Vector2(780f, 540f),
                stretchToParent: false);

            TMP_Text headerTitle = M1SceneAndPrefabBuilder.CreateTmpText(
                winGo.transform,
                "TitleLabel",
                "SỔ NHIỆM VỤ [J]",
                26,
                FontStyles.Bold,
                new Vector2(22f, 484f),
                new Vector2(-130f, -14f));
            headerTitle.alignment = TextAlignmentOptions.Left;

            Button closeBtn = M1SceneAndPrefabBuilder.CreateButton(
                winGo.transform,
                "CloseButton",
                "Đóng",
                new Vector2(88f, 38f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-18f, -14f));

            var questRows = new QuestRowViewUI[6];
            for (int i = 0; i < 6; i++)
            {
                float topY = -66f - i * 68f;
                questRows[i] = CreateQuestRow(winGo.transform, $"QuestRow_{i + 1}", new Vector2(20f, topY), 740f);
            }

            TMP_Text statusLabel = M1SceneAndPrefabBuilder.CreateTmpText(
                winGo.transform,
                "StatusLabel",
                "Nhấn [Nhận thưởng] khi hoàn thành mục tiêu.",
                16,
                FontStyles.Bold,
                new Vector2(22f, 12f),
                new Vector2(-22f, -490f));
            statusLabel.alignment = TextAlignmentOptions.Center;

            var journalUi = root.AddComponent<QuestJournalUI>();
            journalUi.Configure(panelRoot, statusLabel, closeBtn, questRows);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, QuestJournalPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        internal static QuestRowViewUI CreateQuestRow(Transform parent, string name, Vector2 topLeftAnchored, float width)
        {
            var rowGo = M1SceneAndPrefabBuilder.CreatePanelVisual(
                parent,
                name,
                topLeftAnchored,
                new Vector2(width, 62f),
                stretchToParent: false);
            var rowRect = rowGo.GetComponent<RectTransform>();
            rowRect.anchorMin = new Vector2(0f, 1f);
            rowRect.anchorMax = new Vector2(0f, 1f);
            rowRect.pivot = new Vector2(0f, 1f);
            rowRect.anchoredPosition = topLeftAnchored;
            rowGo.GetComponent<Image>().color = new Color(0.95f, 0.91f, 0.83f, 1f);

            TMP_Text titleLabel = M1SceneAndPrefabBuilder.CreateTmpText(
                rowGo.transform,
                "QuestTitle",
                "Tên nhiệm vụ",
                17,
                FontStyles.Bold,
                new Vector2(14f, 32f),
                new Vector2(-310f, -6f));
            titleLabel.alignment = TextAlignmentOptions.Left;

            TMP_Text statusLabel = M1SceneAndPrefabBuilder.CreateTmpText(
                rowGo.transform,
                "QuestStatus",
                "[Đang thực hiện]",
                15,
                FontStyles.Bold,
                new Vector2(440f, 32f),
                new Vector2(-146f, -6f));
            statusLabel.alignment = TextAlignmentOptions.Right;

            TMP_Text bodyLabel = M1SceneAndPrefabBuilder.CreateTmpText(
                rowGo.transform,
                "QuestBody",
                "Mục tiêu & Thưởng",
                14,
                FontStyles.Normal,
                new Vector2(14f, 4f),
                new Vector2(-146f, -30f));
            bodyLabel.alignment = TextAlignmentOptions.Left;

            Button claimBtn = M1SceneAndPrefabBuilder.CreateButton(
                rowGo.transform,
                "ClaimButton",
                "Nhận thưởng",
                new Vector2(128f, 42f),
                new Vector2(1f, 0.5f),
                new Vector2(1f, 0.5f),
                new Vector2(-10f, 0f));
            claimBtn.GetComponent<RectTransform>().pivot = new Vector2(1f, 0.5f);
            TMP_Text btnLabel = claimBtn.GetComponentInChildren<TMP_Text>();

            var rowView = rowGo.AddComponent<QuestRowViewUI>();
            rowView.Configure(rowGo, titleLabel, statusLabel, bodyLabel, claimBtn, btnLabel);
            return rowView;
        }

        private static void IntegrateM4IntoGameScene(
            ShopCatalogDefinition shopCatalog,
            QuestDatabase questDatabase,
            GameObject shopStandPrefab,
            GameObject hudGoldPrefab,
            GameObject hudQuestHintPrefab,
            GameObject shopPanelPrefab,
            GameObject questJournalPrefab)
        {
            Scene scene = EditorSceneManager.OpenScene(DreamIslandValidator.GameScenePath, OpenSceneMode.Single);

            GameBootstrapper bootstrapper = UnityEngine.Object.FindAnyObjectByType<GameBootstrapper>(FindObjectsInactive.Include);
            ToastFeedbackUI toastUi = UnityEngine.Object.FindAnyObjectByType<ToastFeedbackUI>(FindObjectsInactive.Include);
            GameObject hudCanvasGo = GameObject.Find("HUDCanvas");

            if (bootstrapper == null || hudCanvasGo == null)
            {
                throw new InvalidOperationException("Game.unity is missing GameBootstrapper or HUDCanvas.");
            }

            Transform worldPropsTransform = GameObject.Find("WorldProps")?.transform;

            // 1. Instantiate ShopStand in clean west village courtyard (-1.8, 1.8)
            var shopGo = (GameObject)PrefabUtility.InstantiatePrefab(shopStandPrefab, worldPropsTransform);
            shopGo.name = "ShopStand";
            shopGo.transform.position = new Vector3(-1.8f, 1.8f, 0f);
            ShopStand shopStand = shopGo.GetComponent<ShopStand>();

            // 2. Instantiate M4 HUD & Modal Panels under HUDCanvas
            var hudGoldGo = (GameObject)PrefabUtility.InstantiatePrefab(hudGoldPrefab, hudCanvasGo.transform);
            hudGoldGo.name = "HudGold";
            HudGoldView hudGoldView = hudGoldGo.GetComponent<HudGoldView>();

            var hudQuestGo = (GameObject)PrefabUtility.InstantiatePrefab(hudQuestHintPrefab, hudCanvasGo.transform);
            hudQuestGo.name = "HudQuestHint";
            HudQuestHintView hudQuestHintView = hudQuestGo.GetComponent<HudQuestHintView>();

            var shopPanelGo = (GameObject)PrefabUtility.InstantiatePrefab(shopPanelPrefab, hudCanvasGo.transform);
            shopPanelGo.name = "ShopPanel";
            ShopPanelUI shopPanelUi = shopPanelGo.GetComponent<ShopPanelUI>();

            var questJournalGo = (GameObject)PrefabUtility.InstantiatePrefab(questJournalPrefab, hudCanvasGo.transform);
            questJournalGo.name = "QuestJournalPanel";
            QuestJournalUI questJournalUi = questJournalGo.GetComponent<QuestJournalUI>();

            // Keep PausePanel on top of all UI panels
            Transform pausePanel = hudCanvasGo.transform.Find("PausePanel");
            if (pausePanel != null)
            {
                pausePanel.SetAsLastSibling();
            }

            if (toastUi != null)
            {
                var toastSer = new SerializedObject(toastUi);
                SerializedProperty shopProp = toastSer.FindProperty("m_ShopPanel");
                if (shopProp != null)
                {
                    shopProp.objectReferenceValue = shopPanelUi;
                    toastSer.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            bootstrapper.ConfigureM4References(
                shopCatalog,
                questDatabase,
                shopStand,
                hudGoldView,
                hudQuestHintView,
                shopPanelUi,
                questJournalUi);

            EditorSceneManager.SaveScene(scene, DreamIslandValidator.GameScenePath);
        }

        private static void StretchFull(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
