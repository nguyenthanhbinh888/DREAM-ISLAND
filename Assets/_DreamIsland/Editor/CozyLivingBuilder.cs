using System;
using System.Collections.Generic;
using System.Linq;
using DreamIsland.Animals;
using DreamIsland.Building;
using DreamIsland.Core;
using DreamIsland.Farming;
using DreamIsland.Interaction;
using DreamIsland.Player;
using DreamIsland.Social;
using DreamIsland.UI;
using DreamIsland.World;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DreamIsland.Editor
{
    /// <summary>
    /// Idempotent Hướng 1 ("Cozy Living Island") builder: creates NpcDatabase, NPC prefabs (Bác Ba, Bé Mây),
    /// HomeMailbox prefab, GardenLamp Point Light2D upgrade, CozyAtmosphere (Rain/Fireflies/Footsteps),
    /// HudWeather, HudEnergy, NpcDialoguePanel, MailboxPanel, and integrates cleanly into Game.unity.
    /// </summary>
    public static class CozyLivingBuilder
    {
        public const string NpcsDataFolder = "Assets/_DreamIsland/Data/Npcs";
        public const string NpcDatabasePath = "Assets/_DreamIsland/Data/NpcDatabase.asset";

        public const string HomeMailboxPrefabPath = "Assets/_DreamIsland/Prefabs/World/HomeMailbox.prefab";
        public const string NpcBaPrefabPath = "Assets/_DreamIsland/Prefabs/Characters/Npc_BacBa.prefab";
        public const string NpcMayPrefabPath = "Assets/_DreamIsland/Prefabs/Characters/Npc_BeMay.prefab";
        public const string GardenLampPrefabPath = "Assets/_DreamIsland/Prefabs/World/Furniture/Furniture_GardenLamp.prefab";
        public const string CozyAtmospherePrefabPath = "Assets/_DreamIsland/Prefabs/World/CozyAtmosphereSystem.prefab";

        public const string HudWeatherPrefabPath = "Assets/_DreamIsland/Prefabs/UI/HudWeather.prefab";
        public const string HudEnergyPrefabPath = "Assets/_DreamIsland/Prefabs/UI/HudEnergy.prefab";
        public const string HudMiniMapPrefabPath = "Assets/_DreamIsland/Prefabs/UI/HudMiniMap.prefab";
        public const string NpcDialoguePanelPrefabPath = "Assets/_DreamIsland/Prefabs/UI/NpcDialoguePanel.prefab";
        public const string MailboxPanelPrefabPath = "Assets/_DreamIsland/Prefabs/UI/MailboxPanel.prefab";

        [MenuItem("Tools/DreamIsland/Build/Build Cozy Living Island (Huong 1)")]
        public static void BuildAllMenu()
        {
            BuildAll();
            Debug.Log("[CozyLivingBuilder] Cozy Living Island (Huong 1) build completed successfully.");
        }

        public static void ExecuteCli()
        {
            BuildAll();
            Debug.Log("[CozyLivingBuilder] CLI build succeeded.");
            EditorApplication.Exit(0);
        }

        public static void BuildAll()
        {
            // Rebuild M1..M7 + M6 baseline cleanly first (slices Hướng 1 sprites & loads new SFX in AudioCatalog)
            M6SceneAndAssetBuilder.BuildAll();

            NpcDatabase npcDb = BuildNpcDatabase();
            UpgradeGardenLampPrefab();
            UpgradePlayerPrefabWithActionVisuals();

            GameObject homeMailboxPrefab = BuildHomeMailboxPrefab();
            GameObject npcBaPrefab = BuildNpcPrefab(NpcBaPrefabPath, "Npc_BacBa", npcDb.Npcs[0], new Vector2(-3.6f, 0.55f), new Vector2(0.45f, 0.30f));
            GameObject npcMayPrefab = BuildNpcPrefab(NpcMayPrefabPath, "Npc_BeMay", npcDb.Npcs[1], new Vector2(-1.6f, -3.8f), new Vector2(0.80f, 0.35f));
            GameObject atmospherePrefab = BuildCozyAtmospherePrefab();

            GameObject hudWeatherPrefab = BuildHudWeatherPrefab();
            GameObject hudEnergyPrefab = BuildHudEnergyPrefab();
            GameObject hudMiniMapPrefab = BuildHudMiniMapPrefab();
            GameObject npcDialoguePrefab = BuildNpcDialoguePanelPrefab();
            GameObject mailboxPanelPrefab = BuildMailboxPanelPrefab();

            IntegrateCozyLivingIntoGameScene(
                npcDb,
                homeMailboxPrefab,
                npcBaPrefab,
                npcMayPrefab,
                atmospherePrefab,
                hudWeatherPrefab,
                hudEnergyPrefab,
                hudMiniMapPrefab,
                npcDialoguePrefab,
                mailboxPanelPrefab);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static NpcDatabase BuildNpcDatabase()
        {
            M1SceneAndPrefabBuilder.EnsureParentDirectory(NpcsDataFolder + "/Npc_Ba.asset");
            M1SceneAndPrefabBuilder.EnsureParentDirectory(NpcDatabasePath);

            var sprites = AssetDatabase.LoadAllAssetsAtPath(DreamIslandProjectSetup.NpcsCozySheetPath)
                .OfType<Sprite>()
                .ToDictionary(s => s.name, s => s);

            Sprite[] baFrames = { sprites["npc_ba_0"], sprites["npc_ba_1"], sprites["npc_ba_2"], sprites["npc_ba_3"] };
            Sprite[] mayFrames = { sprites["npc_may_0"], sprites["npc_may_1"], sprites["npc_may_2"], sprites["npc_may_3"] };

            NpcDefinition baDef = CreateOrUpdateNpc(
                $"{NpcsDataFolder}/Npc_Ba.asset",
                "npc_ba",
                "Bác Ba",
                "Chủ Tiệm Tạp Hóa Đảo Mơ",
                new[] { "crop_pumpkin", "fish_gold", "food_fish_skewer" },
                "Chào buổi sáng! Tiệm tạp hóa lúc nào cũng đầy hạt giống tươi mới cho mảnh vườn của cháu.",
                "Nắng trưa dịu nhẹ thế này, làm thêm luống cà rốt hoặc câu vài con cá là hết ý!",
                "Chiều tà rồi đấy, thắp đèn sân vườn lên trông ấm áp hẳn ra cháu nhỉ.",
                "Trời mưa nhẹ thật dễ chịu! Đất vườn tự thấm nước hết rồi, cháu đỡ phải tưới hôm nay nhé.",
                "Ồ, đúng món bác thích nhất! Cảm ơn cháu nhiều lắm, tấm lòng quý hóa quá!",
                "Cảm ơn món quà dễ thương của cháu! Bác giữ kỹ trên quầy nhé.",
                0.72f,
                baFrames);

            NpcDefinition mayDef = CreateOrUpdateNpc(
                $"{NpcsDataFolder}/Npc_May.asset",
                "npc_may",
                "Bé Mây",
                "Người Yêu Hoa & Bờ Biển",
                new[] { "crop_sunflower", "crop_strawberry", "food_veggie_salad" },
                "Chào ngày mới nha! Gió biển sáng nay mát rượi luôn, cá cũng bơi gần cầu tàu lắm đấy!",
                "Hoa trên đảo nở rộ dưới nắng đẹp chưa kìa! Bạn trồng thử Hướng dương chưa?",
                "Hoàng hôn nhuộm tím cả Home Cove rồi, tối nay chắc sẽ có đom đóm bay quanh bãi cỏ đấy!",
                "Nghe tiếng mưa rơi lách tách vui tai ghê! Cây cối hôm nay uống nước no nê rồi.",
                "Oa!! Bông hoa với món này mình mê nhất luôn á! Cảm ơn bạn nhiều nha!",
                "Xinh quá đi, cảm ơn bạn đã tặng quà cho Mây hôm nay nhé!",
                0.88f,
                mayFrames);

            NpcDatabase db = AssetDatabase.LoadAssetAtPath<NpcDatabase>(NpcDatabasePath);
            if (db == null)
            {
                db = ScriptableObject.CreateInstance<NpcDatabase>();
                AssetDatabase.CreateAsset(db, NpcDatabasePath);
            }

            db.SetNpcs(new[] { baDef, mayDef });
            EditorUtility.SetDirty(db);

            List<string> errors = db.Validate();
            if (errors.Count > 0)
            {
                throw new InvalidOperationException("NpcDatabase validation failed:\n" + string.Join("\n", errors));
            }

            return db;
        }

        private static NpcDefinition CreateOrUpdateNpc(
            string assetPath,
            string npcId,
            string displayName,
            string roleTitle,
            string[] favorites,
            string morning,
            string afternoon,
            string evening,
            string rainy,
            string giftLike,
            string giftThanks,
            float moveSpeed,
            Sprite[] frames)
        {
            NpcDefinition def = AssetDatabase.LoadAssetAtPath<NpcDefinition>(assetPath);
            if (def == null)
            {
                def = ScriptableObject.CreateInstance<NpcDefinition>();
                AssetDatabase.CreateAsset(def, assetPath);
            }

            def.Configure(npcId, displayName, roleTitle, favorites, morning, afternoon, evening, rainy, giftLike, giftThanks, moveSpeed, frames);
            EditorUtility.SetDirty(def);
            return def;
        }

        private static void UpgradeGardenLampPrefab()
        {
            GameObject lampAsset = AssetDatabase.LoadAssetAtPath<GameObject>(GardenLampPrefabPath);
            if (lampAsset == null)
            {
                throw new InvalidOperationException($"Missing GardenLamp prefab at '{GardenLampPrefabPath}'.");
            }

            GameObject contents = PrefabUtility.LoadPrefabContents(GardenLampPrefabPath);
            try
            {
                Transform existingLight = contents.transform.Find("LampPointLight");
                GameObject lightGo = existingLight != null ? existingLight.gameObject : new GameObject("LampPointLight");
                if (existingLight == null)
                {
                    lightGo.transform.SetParent(contents.transform, false);
                }

                lightGo.transform.localPosition = new Vector3(0f, 0.35f, 0f);
                Light2D light = GetOrAddComponent<Light2D>(lightGo);
                light.lightType = Light2D.LightType.Point;
                light.color = new Color(1.00f, 0.86f, 0.54f, 1f);
                light.intensity = 0f;
                light.enabled = false;

                var lightSer = new SerializedObject(light);
                SerializedProperty innerProp = lightSer.FindProperty("m_PointLightInnerRadius");
                if (innerProp != null) innerProp.floatValue = 0.65f;
                SerializedProperty outerProp = lightSer.FindProperty("m_PointLightOuterRadius");
                if (outerProp != null) outerProp.floatValue = 3.85f;
                SerializedProperty falloffProp = lightSer.FindProperty("m_FalloffIntensity");
                if (falloffProp != null) falloffProp.floatValue = 0.55f;
                SerializedProperty applyLayersProp = lightSer.FindProperty("m_ApplyToSortingLayers");
                if (applyLayersProp != null)
                {
                    int[] allSortingLayerIds = SortingLayer.layers.Select(l => l.id).ToArray();
                    applyLayersProp.arraySize = allSortingLayerIds.Length;
                    for (int i = 0; i < allSortingLayerIds.Length; i++)
                    {
                        applyLayersProp.GetArrayElementAtIndex(i).intValue = allSortingLayerIds[i];
                    }
                }
                lightSer.ApplyModifiedPropertiesWithoutUndo();

                var ctrl = GetOrAddComponent<GardenLampLightController>(contents);
                ctrl.Configure(light);

                PrefabUtility.SaveAsPrefabAsset(contents, GardenLampPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        private static GameObject BuildHomeMailboxPrefab()
        {
            M1SceneAndPrefabBuilder.EnsureParentDirectory(HomeMailboxPrefabPath);

            var root = new GameObject("HomeMailbox");
            root.tag = "Interactable";
            root.layer = LayerMask.NameToLayer("Interactable");

            var sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(DreamIslandProjectSetup.HomeMailboxPath);
            sr.sortingLayerName = "WorldActors";

            var trigger = root.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 0.85f;
            trigger.offset = new Vector2(0f, 0.25f);

            var bodyGo = new GameObject("BodyCollider");
            bodyGo.transform.SetParent(root.transform, false);
            bodyGo.layer = LayerMask.NameToLayer("Obstacles");
            var bodyCol = bodyGo.AddComponent<BoxCollider2D>();
            bodyCol.isTrigger = false;
            bodyCol.size = new Vector2(0.55f, 0.35f);
            bodyCol.offset = new Vector2(0f, 0.16f);

            var indicatorGo = new GameObject("UnreadBadge");
            indicatorGo.transform.SetParent(root.transform, false);
            indicatorGo.transform.localPosition = new Vector3(0.28f, 0.82f, 0f);
            var indSr = indicatorGo.AddComponent<SpriteRenderer>();
            indSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(DreamIslandProjectSetup.QuestScrollIconPath);
            indSr.sortingLayerName = "OverheadVFX";
            indSr.sortingOrder = 15;
            indicatorGo.transform.localScale = new Vector3(0.45f, 0.45f, 1f);

            var interactable = root.AddComponent<CozyMailboxInteractable>();
            interactable.Configure(indicatorGo);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, HomeMailboxPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildNpcPrefab(
            string prefabPath,
            string goName,
            NpcDefinition def,
            Vector2 homeCenter,
            Vector2 halfExtents)
        {
            M1SceneAndPrefabBuilder.EnsureParentDirectory(prefabPath);

            var root = new GameObject(goName);
            root.tag = "Interactable";
            root.layer = LayerMask.NameToLayer("Interactable");

            var sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = def != null ? def.Portrait : null;
            sr.sortingLayerName = "WorldActors";

            var trigger = root.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 0.82f;
            trigger.offset = new Vector2(0f, 0.32f);

            var ctrl = root.AddComponent<IslandNpcController>();
            ctrl.Configure(def, homeCenter, halfExtents, sr, LayerMask.GetMask("Obstacles", "WorldBounds", "Player"));

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildCozyAtmospherePrefab()
        {
            M1SceneAndPrefabBuilder.EnsureParentDirectory(CozyAtmospherePrefabPath);
            Material vfxMat = AssetDatabase.LoadAssetAtPath<Material>(M7SceneAndAssetBuilder.VfxMaterialPath);

            var root = new GameObject("CozyAtmosphereSystem");

            // Rain ParticleSystem
            var rainGo = new GameObject("RainParticles", typeof(ParticleSystem));
            rainGo.transform.SetParent(root.transform, false);
            var rainPs = rainGo.GetComponent<ParticleSystem>();
            var rainMain = rainPs.main;
            rainMain.duration = 2.0f;
            rainMain.loop = true;
            rainMain.playOnAwake = false;
            rainMain.startLifetime = new ParticleSystem.MinMaxCurve(0.85f, 1.25f);
            rainMain.startSpeed = new ParticleSystem.MinMaxCurve(6.0f, 8.0f);
            rainMain.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.14f);
            rainMain.startColor = new Color(0.72f, 0.88f, 1.00f, 0.72f);
            rainMain.simulationSpace = ParticleSystemSimulationSpace.World;
            rainMain.maxParticles = 140;

            var rainEmission = rainPs.emission;
            rainEmission.enabled = true;
            rainEmission.rateOverTime = 55f;

            var rainShape = rainPs.shape;
            rainShape.enabled = true;
            rainShape.shapeType = ParticleSystemShapeType.Box;
            rainShape.scale = new Vector3(16f, 2f, 1f);
            rainShape.rotation = new Vector3(0f, 0f, -15f);

            var rainVel = rainPs.velocityOverLifetime;
            rainVel.enabled = true;
            rainVel.space = ParticleSystemSimulationSpace.World;
            rainVel.x = -1.6f;
            rainVel.y = -7.5f;

            var rainRenderer = rainGo.GetComponent<ParticleSystemRenderer>();
            rainRenderer.sortingLayerName = "OverheadVFX";
            rainRenderer.sortingOrder = 5;
            rainRenderer.sharedMaterial = vfxMat;

            // Night Firefly ParticleSystem
            var flyGo = new GameObject("FireflyParticles", typeof(ParticleSystem));
            flyGo.transform.SetParent(root.transform, false);
            var flyPs = flyGo.GetComponent<ParticleSystem>();
            var flyMain = flyPs.main;
            flyMain.duration = 3.0f;
            flyMain.loop = true;
            flyMain.playOnAwake = false;
            flyMain.startLifetime = new ParticleSystem.MinMaxCurve(2.0f, 3.4f);
            flyMain.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);
            flyMain.startSize = new ParticleSystem.MinMaxCurve(0.09f, 0.16f);
            flyMain.startColor = new Color(0.98f, 0.94f, 0.48f, 0.85f);
            flyMain.simulationSpace = ParticleSystemSimulationSpace.World;
            flyMain.maxParticles = 40;

            var flyEmission = flyPs.emission;
            flyEmission.enabled = true;
            flyEmission.rateOverTime = 12f;

            var flyShape = flyPs.shape;
            flyShape.enabled = true;
            flyShape.shapeType = ParticleSystemShapeType.Box;
            flyShape.scale = new Vector3(14f, 9f, 1f);

            var flyRenderer = flyGo.GetComponent<ParticleSystemRenderer>();
            flyRenderer.sortingLayerName = "OverheadVFX";
            flyRenderer.sortingOrder = 6;
            flyRenderer.sharedMaterial = vfxMat;

            var ctrl = root.AddComponent<CozyAtmosphereController>();
            ctrl.Configure(rainPs, flyPs, null);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, CozyAtmospherePrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static Dictionary<string, Sprite> LoadCozyUiIcons()
        {
            return AssetDatabase.LoadAllAssetsAtPath(DreamIslandProjectSetup.CozyUiIconsPath)
                .OfType<Sprite>()
                .ToDictionary(s => s.name, s => s);
        }

        private static GameObject BuildHudWeatherPrefab()
        {
            M1SceneAndPrefabBuilder.EnsureParentDirectory(HudWeatherPrefabPath);
            var icons = LoadCozyUiIcons();
            icons.TryGetValue("icon_weather_sun", out Sprite sunSprite);
            icons.TryGetValue("icon_weather_rain", out Sprite rainSprite);

            var root = new GameObject("HudWeather", typeof(RectTransform));
            var rootRect = root.GetComponent<RectTransform>();
            rootRect.anchorMin = new Vector2(0f, 1f);
            rootRect.anchorMax = new Vector2(0f, 1f);
            rootRect.pivot = new Vector2(0f, 1f);
            rootRect.anchoredPosition = new Vector2(274f, -18f);
            rootRect.sizeDelta = new Vector2(168f, 52f);

            GameObject panelGo = M1SceneAndPrefabBuilder.CreatePanelVisual(root.transform, "WeatherPanel", Vector2.zero, Vector2.zero, stretchToParent: true);

            var iconGo = new GameObject("WeatherIcon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(panelGo.transform, false);
            var iconRect = iconGo.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0f, 0.5f);
            iconRect.anchorMax = new Vector2(0f, 0.5f);
            iconRect.pivot = new Vector2(0f, 0.5f);
            iconRect.anchoredPosition = new Vector2(10f, 0f);
            iconRect.sizeDelta = new Vector2(28f, 28f);
            var iconImg = iconGo.GetComponent<Image>();
            iconImg.sprite = sunSprite;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            TMP_Text label = M1SceneAndPrefabBuilder.CreateTmpText(
                panelGo.transform,
                "WeatherLabel",
                "Nắng đẹp",
                18,
                FontStyles.Bold,
                new Vector2(44f, 6f),
                new Vector2(-10f, -6f));
            label.alignment = TextAlignmentOptions.Left;

            var view = root.AddComponent<HudWeatherView>();
            view.Configure(panelGo, iconImg, label, sunSprite, rainSprite);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, HudWeatherPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildHudEnergyPrefab()
        {
            M1SceneAndPrefabBuilder.EnsureParentDirectory(HudEnergyPrefabPath);

            var root = new GameObject("HudEnergy", typeof(RectTransform));
            var rootRect = root.GetComponent<RectTransform>();
            rootRect.anchorMin = new Vector2(0f, 1f);
            rootRect.anchorMax = new Vector2(0f, 1f);
            rootRect.pivot = new Vector2(0f, 1f);
            rootRect.anchoredPosition = new Vector2(18f, -130f);
            rootRect.sizeDelta = new Vector2(196f, 38f);

            GameObject panelGo = M1SceneAndPrefabBuilder.CreatePanelVisual(root.transform, "EnergyPanel", Vector2.zero, Vector2.zero, stretchToParent: true);

            var trackGo = new GameObject("EnergyTrack", typeof(RectTransform), typeof(Image));
            trackGo.transform.SetParent(panelGo.transform, false);
            var trackRect = trackGo.GetComponent<RectTransform>();
            trackRect.anchorMin = Vector2.zero;
            trackRect.anchorMax = Vector2.one;
            trackRect.offsetMin = new Vector2(10f, 7f);
            trackRect.offsetMax = new Vector2(-10f, -7f);
            trackGo.GetComponent<Image>().color = new Color(0.22f, 0.19f, 0.16f, 0.85f);

            var fillGo = new GameObject("EnergyFill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(trackGo.transform, false);
            var fillRect = fillGo.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.pivot = new Vector2(0f, 0.5f);
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            var fillImg = fillGo.GetComponent<Image>();
            fillImg.color = new Color(0.28f, 0.72f, 0.42f, 1f);
            fillImg.raycastTarget = false;

            TMP_Text label = M1SceneAndPrefabBuilder.CreateTmpText(
                panelGo.transform,
                "EnergyLabel",
                "NL: 100/100",
                15,
                FontStyles.Bold,
                new Vector2(8f, 4f),
                new Vector2(-8f, -4f));
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color(0.99f, 0.98f, 0.94f, 1f);

            var view = root.AddComponent<HudEnergyView>();
            view.Configure(panelGo, fillImg, label);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, HudEnergyPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildHudMiniMapPrefab()
        {
            M1SceneAndPrefabBuilder.EnsureParentDirectory(HudMiniMapPrefabPath);

            var root = new GameObject("HudMiniMap", typeof(RectTransform));
            var rootRect = root.GetComponent<RectTransform>();
            rootRect.anchorMin = new Vector2(1f, 1f);
            rootRect.anchorMax = new Vector2(1f, 1f);
            rootRect.pivot = new Vector2(1f, 1f);
            rootRect.anchoredPosition = new Vector2(-18f, -110f);
            rootRect.sizeDelta = new Vector2(212f, 128f);

            GameObject panelGo = M1SceneAndPrefabBuilder.CreatePanelVisual(root.transform, "MiniMapPanel", Vector2.zero, Vector2.zero, stretchToParent: true);
            Button openBtn = panelGo.AddComponent<Button>();
            openBtn.targetGraphic = panelGo.GetComponent<Image>();

            var iconGo = new GameObject("MapIcon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(panelGo.transform, false);
            var iconRect = iconGo.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0f, 1f);
            iconRect.anchorMax = new Vector2(0f, 1f);
            iconRect.pivot = new Vector2(0f, 1f);
            iconRect.anchoredPosition = new Vector2(10f, -6f);
            iconRect.sizeDelta = new Vector2(22f, 22f);
            var iconImg = iconGo.GetComponent<Image>();
            iconImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(DreamIslandProjectSetup.MapIconPath);
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            TMP_Text areaLabel = M1SceneAndPrefabBuilder.CreateTmpText(
                panelGo.transform, "AreaLabel", "Home Cove [M]", 13, FontStyles.Bold, new Vector2(36f, 96f), new Vector2(-10f, -6f));
            areaLabel.alignment = TextAlignmentOptions.Left;
            areaLabel.raycastTarget = false;

            var surfaceGo = new GameObject("MiniMapSurface", typeof(RectTransform), typeof(Image));
            surfaceGo.transform.SetParent(panelGo.transform, false);
            var surfaceRect = surfaceGo.GetComponent<RectTransform>();
            surfaceRect.anchorMin = Vector2.zero;
            surfaceRect.anchorMax = Vector2.one;
            surfaceRect.offsetMin = new Vector2(10f, 10f);
            surfaceRect.offsetMax = new Vector2(-10f, -32f);
            var surfaceImg = surfaceGo.GetComponent<Image>();
            surfaceImg.color = new Color(0.50f, 0.77f, 0.89f, 1f);
            surfaceImg.raycastTarget = false;

            // Home Cove miniature island
            var homeGo = new GameObject("HomeCoveZone", typeof(RectTransform), typeof(Image));
            homeGo.transform.SetParent(surfaceGo.transform, false);
            var homeRect = homeGo.GetComponent<RectTransform>();
            homeRect.anchorMin = homeRect.anchorMax = homeRect.pivot = new Vector2(0.5f, 0.5f);
            homeRect.anchoredPosition = new Vector2(-42f, 0f);
            homeRect.sizeDelta = new Vector2(76f, 62f);
            var homeImg = homeGo.GetComponent<Image>();
            homeImg.color = new Color(0.62f, 0.84f, 0.55f, 1f);
            homeImg.raycastTarget = false;

            // Tiny cottage & garden accents inside Home Cove minimap
            CreateMiniDot(homeGo.transform, "CottageMark", new Vector2(-4f, 18f), new Vector2(12f, 10f), new Color(0.86f, 0.42f, 0.34f, 1f));
            CreateMiniDot(homeGo.transform, "GardenMark", new Vector2(12f, 6f), new Vector2(14f, 12f), new Color(0.56f, 0.40f, 0.25f, 1f));

            // Bridge indicator
            var bridgeGo = new GameObject("BridgeIndicator", typeof(RectTransform), typeof(Image));
            bridgeGo.transform.SetParent(surfaceGo.transform, false);
            var bridgeRect = bridgeGo.GetComponent<RectTransform>();
            bridgeRect.anchorMin = bridgeRect.anchorMax = bridgeRect.pivot = new Vector2(0.5f, 0.5f);
            bridgeRect.anchoredPosition = new Vector2(0f, -2f);
            bridgeRect.sizeDelta = new Vector2(16f, 10f);
            var bridgeImg = bridgeGo.GetComponent<Image>();
            bridgeImg.color = new Color(0.74f, 0.34f, 0.30f, 1f);
            bridgeImg.raycastTarget = false;

            // Meadow Farm miniature island
            var meadowGo = new GameObject("MeadowFarmZone", typeof(RectTransform), typeof(Image));
            meadowGo.transform.SetParent(surfaceGo.transform, false);
            var meadowRect = meadowGo.GetComponent<RectTransform>();
            meadowRect.anchorMin = meadowRect.anchorMax = meadowRect.pivot = new Vector2(0.5f, 0.5f);
            meadowRect.anchoredPosition = new Vector2(42f, 0f);
            meadowRect.sizeDelta = new Vector2(70f, 54f);
            var meadowImg = meadowGo.GetComponent<Image>();
            meadowImg.color = new Color(0.80f, 0.77f, 0.71f, 1f);
            meadowImg.raycastTarget = false;

            // NPC & Player pins
            RectTransform baPin = CreateMiniDot(surfaceGo.transform, "BacBaPin", Vector2.zero, new Vector2(7f, 7f), new Color(1.00f, 0.85f, 0.24f, 1f));
            RectTransform mayPin = CreateMiniDot(surfaceGo.transform, "BeMayPin", Vector2.zero, new Vector2(7f, 7f), new Color(1.00f, 0.62f, 0.76f, 1f));
            RectTransform playerPin = CreateMiniDot(surfaceGo.transform, "PlayerPin", Vector2.zero, new Vector2(10f, 10f), new Color(0.94f, 0.26f, 0.24f, 1f));

            var view = root.AddComponent<HudMiniMapView>();
            view.Configure(panelGo, surfaceRect, playerPin, baPin, mayPin, meadowImg, bridgeImg, areaLabel, openBtn);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, HudMiniMapPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static RectTransform CreateMiniDot(Transform parent, string name, Vector2 anchoredPos, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return rect;
        }

        private static GameObject BuildNpcDialoguePanelPrefab()
        {
            M1SceneAndPrefabBuilder.EnsureParentDirectory(NpcDialoguePanelPrefabPath);
            var icons = LoadCozyUiIcons();
            icons.TryGetValue("icon_social_heart", out Sprite heartSprite);

            var root = new GameObject("NpcDialoguePanel", typeof(RectTransform));
            M1SceneAndPrefabBuilder.StretchFull(root.GetComponent<RectTransform>());

            var overlay = new GameObject("OverlayRoot", typeof(RectTransform), typeof(Image));
            overlay.transform.SetParent(root.transform, false);
            M1SceneAndPrefabBuilder.StretchFull(overlay.GetComponent<RectTransform>());
            overlay.GetComponent<Image>().color = new Color(0.08f, 0.06f, 0.05f, 0.48f);

            GameObject win = M1SceneAndPrefabBuilder.CreatePanelVisual(overlay.transform, "DialogueWindow", Vector2.zero, new Vector2(620f, 340f), false);
            var winRect = win.GetComponent<RectTransform>();
            winRect.anchorMin = winRect.anchorMax = winRect.pivot = new Vector2(0.5f, 0.5f);

            // Portrait Box
            GameObject portraitBg = M1SceneAndPrefabBuilder.CreatePanelVisual(win.transform, "PortraitFrame", Vector2.zero, new Vector2(96f, 96f), false);
            var pBgRect = portraitBg.GetComponent<RectTransform>();
            pBgRect.anchorMin = pBgRect.anchorMax = new Vector2(0f, 1f);
            pBgRect.pivot = new Vector2(0f, 1f);
            pBgRect.anchoredPosition = new Vector2(20f, -20f);
            pBgRect.sizeDelta = new Vector2(96f, 96f);

            var portraitGo = new GameObject("PortraitImage", typeof(RectTransform), typeof(Image));
            portraitGo.transform.SetParent(portraitBg.transform, false);
            var pImgRect = portraitGo.GetComponent<RectTransform>();
            pImgRect.anchorMin = Vector2.zero;
            pImgRect.anchorMax = Vector2.one;
            pImgRect.offsetMin = new Vector2(8f, 8f);
            pImgRect.offsetMax = new Vector2(-8f, -8f);
            var portraitImg = portraitGo.GetComponent<Image>();
            portraitImg.preserveAspect = true;

            TMP_Text nameLabel = M1SceneAndPrefabBuilder.CreateTmpText(
                win.transform, "NameLabel", "Bác Ba", 24, FontStyles.Bold, new Vector2(130f, 286f), new Vector2(-118f, -18f));
            nameLabel.alignment = TextAlignmentOptions.Left;

            TMP_Text roleLabel = M1SceneAndPrefabBuilder.CreateTmpText(
                win.transform, "RoleLabel", "Chủ Tiệm Đảo Mơ", 16, FontStyles.Normal, new Vector2(130f, 256f), new Vector2(-118f, -52f));
            roleLabel.alignment = TextAlignmentOptions.Left;

            var heartGo = new GameObject("HeartIcon", typeof(RectTransform), typeof(Image));
            heartGo.transform.SetParent(win.transform, false);
            var hRect = heartGo.GetComponent<RectTransform>();
            hRect.anchorMin = hRect.anchorMax = new Vector2(0f, 1f);
            hRect.pivot = new Vector2(0f, 1f);
            hRect.anchoredPosition = new Vector2(130f, -92f);
            hRect.sizeDelta = new Vector2(24f, 24f);
            var heartImg = heartGo.GetComponent<Image>();
            heartImg.sprite = heartSprite;
            heartImg.preserveAspect = true;

            TMP_Text friendLabel = M1SceneAndPrefabBuilder.CreateTmpText(
                win.transform, "FriendshipLabel", "Thân thiết: 0/5 ♥ (0/500)", 16, FontStyles.Bold, new Vector2(160f, 224f), new Vector2(-24f, -88f));
            friendLabel.alignment = TextAlignmentOptions.Left;

            GameObject bodyBg = M1SceneAndPrefabBuilder.CreatePanelVisual(win.transform, "SpeechBox", Vector2.zero, new Vector2(580f, 134f), false);
            var bBgRect = bodyBg.GetComponent<RectTransform>();
            bBgRect.anchorMin = bBgRect.anchorMax = new Vector2(0.5f, 0.5f);
            bBgRect.pivot = new Vector2(0.5f, 0.5f);
            bBgRect.anchoredPosition = new Vector2(0f, -12f);
            bBgRect.sizeDelta = new Vector2(580f, 134f);
            bodyBg.GetComponent<Image>().color = new Color(0.96f, 0.93f, 0.85f, 1f);

            TMP_Text dialogueLabel = M1SceneAndPrefabBuilder.CreateTmpText(
                bodyBg.transform, "DialogueLabel", "Chào bạn đến với Dream Island!", 18, FontStyles.Normal, new Vector2(16f, 12f), new Vector2(-16f, -12f));
            dialogueLabel.alignment = TextAlignmentOptions.TopLeft;

            Button closeBtn = M1SceneAndPrefabBuilder.CreateButton(
                win.transform, "CloseButton", "Đóng", new Vector2(88f, 36f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -18f));
            Button talkBtn = M1SceneAndPrefabBuilder.CreateButton(
                win.transform, "TalkButton", "Trò chuyện", new Vector2(160f, 42f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(24f, 16f));
            Button giftBtn = M1SceneAndPrefabBuilder.CreateButton(
                win.transform, "GiftButton", "Tặng quà ở Hotbar", new Vector2(240f, 42f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-24f, 16f));
            giftBtn.GetComponent<RectTransform>().pivot = new Vector2(1f, 0f);
            TMP_Text giftLabel = giftBtn.GetComponentInChildren<TMP_Text>();
            giftLabel.fontSize = 15;

            var ui = root.AddComponent<NpcDialoguePanelUI>();
            ui.Configure(overlay, portraitImg, heartImg, nameLabel, roleLabel, friendLabel, dialogueLabel, talkBtn, giftBtn, giftLabel, closeBtn);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, NpcDialoguePanelPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildMailboxPanelPrefab()
        {
            M1SceneAndPrefabBuilder.EnsureParentDirectory(MailboxPanelPrefabPath);

            var root = new GameObject("MailboxPanel", typeof(RectTransform));
            M1SceneAndPrefabBuilder.StretchFull(root.GetComponent<RectTransform>());

            var overlay = new GameObject("OverlayRoot", typeof(RectTransform), typeof(Image));
            overlay.transform.SetParent(root.transform, false);
            M1SceneAndPrefabBuilder.StretchFull(overlay.GetComponent<RectTransform>());
            overlay.GetComponent<Image>().color = new Color(0.08f, 0.06f, 0.05f, 0.48f);

            GameObject win = M1SceneAndPrefabBuilder.CreatePanelVisual(overlay.transform, "MailboxWindow", Vector2.zero, new Vector2(600f, 420f), false);
            var winRect = win.GetComponent<RectTransform>();
            winRect.anchorMin = winRect.anchorMax = winRect.pivot = new Vector2(0.5f, 0.5f);

            TMP_Text headerLabel = M1SceneAndPrefabBuilder.CreateTmpText(
                win.transform, "HeaderLabel", "HÒM THƯ ĐẢO MƠ (1/1)", 24, FontStyles.Bold, new Vector2(24f, 366f), new Vector2(-120f, -14f));
            headerLabel.alignment = TextAlignmentOptions.Left;

            Button closeBtn = M1SceneAndPrefabBuilder.CreateButton(
                win.transform, "CloseButton", "Đóng", new Vector2(88f, 36f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -18f));

            TMP_Text senderLabel = M1SceneAndPrefabBuilder.CreateTmpText(
                win.transform, "SenderLabel", "Người gửi: Thị trưởng Đảo Mơ", 16, FontStyles.Bold, new Vector2(24f, 330f), new Vector2(-24f, -56f));
            senderLabel.alignment = TextAlignmentOptions.Left;

            TMP_Text subjectLabel = M1SceneAndPrefabBuilder.CreateTmpText(
                win.transform, "SubjectLabel", "Chào mừng đến với Dream Island!", 19, FontStyles.Bold, new Vector2(24f, 298f), new Vector2(-24f, -86f));
            subjectLabel.alignment = TextAlignmentOptions.Left;

            GameObject bodyBg = M1SceneAndPrefabBuilder.CreatePanelVisual(win.transform, "LetterBodyBox", Vector2.zero, new Vector2(552f, 174f), false);
            var bRect = bodyBg.GetComponent<RectTransform>();
            bRect.anchorMin = bRect.anchorMax = new Vector2(0.5f, 0.5f);
            bRect.pivot = new Vector2(0.5f, 0.5f);
            bRect.anchoredPosition = new Vector2(0f, -4f);
            bRect.sizeDelta = new Vector2(552f, 174f);
            bodyBg.GetComponent<Image>().color = new Color(0.97f, 0.94f, 0.87f, 1f);

            TMP_Text bodyLabel = M1SceneAndPrefabBuilder.CreateTmpText(
                bodyBg.transform, "BodyLabel", "Nội dung thư...", 17, FontStyles.Normal, new Vector2(16f, 12f), new Vector2(-16f, -12f));
            bodyLabel.alignment = TextAlignmentOptions.TopLeft;

            TMP_Text attachLabel = M1SceneAndPrefabBuilder.CreateTmpText(
                win.transform, "AttachmentLabel", "Quà đính kèm: +1 Hạt hướng dương", 16, FontStyles.Bold, new Vector2(24f, 70f), new Vector2(-24f, -310f));
            attachLabel.alignment = TextAlignmentOptions.Left;

            Button prevBtn = M1SceneAndPrefabBuilder.CreateButton(
                win.transform, "PrevButton", "< Thư trước", new Vector2(130f, 42f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(24f, 18f));
            Button claimBtn = M1SceneAndPrefabBuilder.CreateButton(
                win.transform, "ClaimButton", "Nhận quà", new Vector2(180f, 42f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f));
            claimBtn.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
            TMP_Text claimLabel = claimBtn.GetComponentInChildren<TMP_Text>();
            Button nextBtn = M1SceneAndPrefabBuilder.CreateButton(
                win.transform, "NextButton", "Thư sau >", new Vector2(130f, 42f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-24f, 18f));
            nextBtn.GetComponent<RectTransform>().pivot = new Vector2(1f, 0f);

            var ui = root.AddComponent<MailboxPanelUI>();
            ui.Configure(overlay, headerLabel, senderLabel, subjectLabel, bodyLabel, attachLabel, prevBtn, nextBtn, claimBtn, claimLabel, closeBtn);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, MailboxPanelPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static void IntegrateCozyLivingIntoGameScene(
            NpcDatabase npcDb,
            GameObject homeMailboxPrefab,
            GameObject npcBaPrefab,
            GameObject npcMayPrefab,
            GameObject atmospherePrefab,
            GameObject hudWeatherPrefab,
            GameObject hudEnergyPrefab,
            GameObject hudMiniMapPrefab,
            GameObject npcDialoguePrefab,
            GameObject mailboxPanelPrefab)
        {
            Scene scene = EditorSceneManager.OpenScene(DreamIslandValidator.GameScenePath, OpenSceneMode.Single);

            GameBootstrapper bootstrapper = UnityEngine.Object.FindAnyObjectByType<GameBootstrapper>(FindObjectsInactive.Include);
            Canvas hudCanvas = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include)
                .FirstOrDefault(c => c.name == "HUDCanvas");
            Transform worldProps = GameObject.Find("WorldProps")?.transform;

            if (bootstrapper == null || hudCanvas == null || worldProps == null)
            {
                throw new InvalidOperationException("Game.unity is missing GameBootstrapper, HUDCanvas, or WorldProps.");
            }

            DestroyExistingComponentGo<HudWeatherView>();
            DestroyExistingComponentGo<HudEnergyView>();
            DestroyExistingComponentGo<HudMiniMapView>();
            DestroyExistingComponentGo<NpcDialoguePanelUI>();
            DestroyExistingComponentGo<MailboxPanelUI>();
            DestroyExistingComponentGo<CozyMailboxInteractable>();
            DestroyExistingComponentGo<IslandNpcController>();
            DestroyExistingComponentGo<CozyAtmosphereController>();

            GameObject staleNpcsContainer = GameObject.Find("WorldNpcs");
            if (staleNpcsContainer != null) UnityEngine.Object.DestroyImmediate(staleNpcsContainer);

            var weatherGo = (GameObject)PrefabUtility.InstantiatePrefab(hudWeatherPrefab, hudCanvas.transform);
            weatherGo.name = "HudWeather";
            var energyGo = (GameObject)PrefabUtility.InstantiatePrefab(hudEnergyPrefab, hudCanvas.transform);
            energyGo.name = "HudEnergy";
            var miniMapGo = (GameObject)PrefabUtility.InstantiatePrefab(hudMiniMapPrefab, hudCanvas.transform);
            miniMapGo.name = "HudMiniMap";
            var dialogueGo = (GameObject)PrefabUtility.InstantiatePrefab(npcDialoguePrefab, hudCanvas.transform);
            dialogueGo.name = "NpcDialoguePanel";
            var mailboxPanelGo = (GameObject)PrefabUtility.InstantiatePrefab(mailboxPanelPrefab, hudCanvas.transform);
            mailboxPanelGo.name = "MailboxPanel";

            // Keep PausePanel & SettingsPanel topmost above new modal panels
            Transform pausePanel = hudCanvas.transform.Find("PausePanel");
            Transform settingsPanel = hudCanvas.transform.Find("SettingsPanel");
            if (pausePanel != null) pausePanel.SetAsLastSibling();
            if (settingsPanel != null) settingsPanel.SetAsLastSibling();

            // Home Mailbox at front yard left of Cottage
            var mailboxWorldGo = (GameObject)PrefabUtility.InstantiatePrefab(homeMailboxPrefab, worldProps);
            mailboxWorldGo.name = "HomeMailbox";
            mailboxWorldGo.transform.position = new Vector3(-1.15f, 3.15f, 0f);
            CozyMailboxInteractable homeMailbox = mailboxWorldGo.GetComponent<CozyMailboxInteractable>();

            // Villagers in Home Cove
            var npcsContainer = new GameObject("WorldNpcs");
            var baGo = (GameObject)PrefabUtility.InstantiatePrefab(npcBaPrefab, npcsContainer.transform);
            baGo.name = "Npc_BacBa";
            baGo.GetComponent<IslandNpcController>().Configure(
                npcDb.Npcs[0],
                new Vector2(-3.6f, 0.55f),
                new Vector2(0.45f, 0.30f),
                baGo.GetComponent<SpriteRenderer>(),
                LayerMask.GetMask("Obstacles", "WorldBounds", "Player"));

            var mayGo = (GameObject)PrefabUtility.InstantiatePrefab(npcMayPrefab, npcsContainer.transform);
            mayGo.name = "Npc_BeMay";
            mayGo.GetComponent<IslandNpcController>().Configure(
                npcDb.Npcs[1],
                new Vector2(-1.6f, -3.8f),
                new Vector2(0.80f, 0.35f),
                mayGo.GetComponent<SpriteRenderer>(),
                LayerMask.GetMask("Obstacles", "WorldBounds", "Player"));

            // Cozy Atmosphere System
            var atmosphereGo = (GameObject)PrefabUtility.InstantiatePrefab(atmospherePrefab);
            atmosphereGo.name = "CozyAtmosphereSystem";
            CozyAtmosphereController atmosphereCtrl = atmosphereGo.GetComponent<CozyAtmosphereController>();

            bootstrapper.ConfigureCozyLivingReferences(
                npcDb,
                dialogueGo.GetComponent<NpcDialoguePanelUI>(),
                mailboxPanelGo.GetComponent<MailboxPanelUI>(),
                weatherGo.GetComponent<HudWeatherView>(),
                energyGo.GetComponent<HudEnergyView>(),
                homeMailbox,
                atmosphereCtrl,
                miniMapGo.GetComponent<HudMiniMapView>());

            ExpandMeadowFarmInScene();

            EditorSceneManager.SaveScene(scene, DreamIslandValidator.GameScenePath);
        }

        private static void UpgradePlayerPrefabWithActionVisuals()
        {
            GameObject contents = PrefabUtility.LoadPrefabContents(M1SceneAndPrefabBuilder.PlayerPrefabPath);
            try
            {
                Transform handTf = contents.transform.Find("ToolHandVisual");
                GameObject handGo = handTf != null ? handTf.gameObject : new GameObject("ToolHandVisual");
                if (handTf == null) handGo.transform.SetParent(contents.transform, false);
                var handSr = GetOrAddComponent<SpriteRenderer>(handGo);
                handSr.sortingLayerName = "WorldActors";
                handSr.sortingOrder = 6;
                handSr.enabled = false;
                handGo.transform.localScale = new Vector3(0.78f, 0.78f, 1f);

                Transform heartTf = contents.transform.Find("RestHeartVisual");
                GameObject heartGo = heartTf != null ? heartTf.gameObject : new GameObject("RestHeartVisual");
                if (heartTf == null) heartGo.transform.SetParent(contents.transform, false);
                var heartSr = GetOrAddComponent<SpriteRenderer>(heartGo);
                var cozyIcons = LoadCozyUiIcons();
                if (cozyIcons.TryGetValue("icon_social_heart", out Sprite heartSprite))
                {
                    heartSr.sprite = heartSprite;
                }
                heartSr.sortingLayerName = "OverheadVFX";
                heartSr.sortingOrder = 12;
                heartSr.enabled = false;
                heartGo.transform.localScale = new Vector3(0.55f, 0.55f, 1f);
                heartGo.transform.localPosition = new Vector3(0f, 1.18f, 0f);

                var ctrl = GetOrAddComponent<PlayerActionVisualController>(contents);
                ctrl.Configure(handSr, heartSr);

                PrefabUtility.SaveAsPrefabAsset(contents, M1SceneAndPrefabBuilder.PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        private static T GetOrAddComponent<T>(GameObject go) where T : Component
        {
            T comp = go.GetComponent<T>();
            if (comp == null) comp = go.AddComponent<T>();
            return comp;
        }

        private static void ExpandMeadowFarmInScene()
        {
            CropDatabase cropDb = AssetDatabase.LoadAssetAtPath<CropDatabase>(M3SceneAndAssetBuilder.CropDatabasePath);
            AnimalDatabase animalDb = AssetDatabase.LoadAssetAtPath<AnimalDatabase>(M6SceneAndAssetBuilder.AnimalDatabasePath);
            GameObject farmPlotPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(M3SceneAndAssetBuilder.FarmPlotPrefabPath);
            GameObject treeNodePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(M2SceneAndAssetBuilder.TreeNodePrefabPath);
            GameObject rockNodePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(M2SceneAndAssetBuilder.RockNodePrefabPath);
            GameObject signpostPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(M1SceneAndPrefabBuilder.SignpostPrefabPath);
            GameObject chickenPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(M6SceneAndAssetBuilder.ChickenPrefabPath);

            // 1. Add 6 fertile arable plots inside Meadow Farm (x = 17..19, y = -2..-1)
            FarmManager farmManager = UnityEngine.Object.FindAnyObjectByType<FarmManager>(FindObjectsInactive.Include);
            if (farmManager != null && farmPlotPrefab != null && cropDb != null)
            {
                var soilSprites = AssetDatabase.LoadAllAssetsAtPath(DreamIslandProjectSetup.FarmSoilSheetPath)
                    .OfType<Sprite>()
                    .ToDictionary(s => s.name, s => s);

                var existingPlots = farmManager.GetComponentsInChildren<FarmPlot>(true);
                for (int i = 0; i < existingPlots.Length; i++)
                {
                    if (existingPlots[i] != null && existingPlots[i].name.StartsWith("FarmPlot_Meadow_", StringComparison.Ordinal))
                    {
                        UnityEngine.Object.DestroyImmediate(existingPlots[i].gameObject);
                    }
                }

                for (int y = -2; y <= -1; y++)
                {
                    for (int x = 17; x <= 19; x++)
                    {
                        var cell = new Vector2Int(x, y);
                        var plotGo = (GameObject)PrefabUtility.InstantiatePrefab(farmPlotPrefab, farmManager.transform);
                        plotGo.name = $"FarmPlot_Meadow_{x}_{y}";
                        plotGo.transform.position = GridCoordinateService.CellToWorldCenter(cell);

                        var plot = plotGo.GetComponent<FarmPlot>();
                        SpriteRenderer soilSr = plotGo.transform.Find("SoilSprite")?.GetComponent<SpriteRenderer>();
                        SpriteRenderer cropSr = plotGo.transform.Find("CropSprite")?.GetComponent<SpriteRenderer>();
                        plot.Configure(
                            cell,
                            soilSr,
                            cropSr,
                            soilSprites["soil_arable_border"],
                            soilSprites["soil_tilled_dry"],
                            soilSprites["soil_tilled_watered"]);
                    }
                }

                FarmPlot[] allPlots = farmManager.GetComponentsInChildren<FarmPlot>(true);
                farmManager.Configure(cropDb, allPlots);
                EditorUtility.SetDirty(farmManager);
            }

            // 2. Add Meadow Farm Tree & Rock ResourceNodes
            Transform nodesContainer = GameObject.Find("ResourceNodes")?.transform;
            if (nodesContainer != null && treeNodePrefab != null && rockNodePrefab != null)
            {
                string[] staleNames = { "TreeNode_Meadow_01", "RockNode_Meadow_01" };
                for (int i = 0; i < staleNames.Length; i++)
                {
                    Transform stale = nodesContainer.Find(staleNames[i]);
                    if (stale != null) UnityEngine.Object.DestroyImmediate(stale.gameObject);
                }

                var treeGo = (GameObject)PrefabUtility.InstantiatePrefab(treeNodePrefab, nodesContainer);
                treeGo.name = "TreeNode_Meadow_01";
                treeGo.transform.position = new Vector3(14.5f, 3.2f, 0f);
                var treeSer = new SerializedObject(treeGo.GetComponent<ResourceNode>());
                treeSer.FindProperty("m_NodeId").stringValue = "tree_meadow_01";
                treeSer.FindProperty("m_DisplayName").stringValue = "Cây gỗ Meadow";
                treeSer.ApplyModifiedPropertiesWithoutUndo();

                var rockGo = (GameObject)PrefabUtility.InstantiatePrefab(rockNodePrefab, nodesContainer);
                rockGo.name = "RockNode_Meadow_01";
                rockGo.transform.position = new Vector3(21.5f, 0.8f, 0f);
                var rockSer = new SerializedObject(rockGo.GetComponent<ResourceNode>());
                rockSer.FindProperty("m_NodeId").stringValue = "rock_meadow_01";
                rockSer.FindProperty("m_DisplayName").stringValue = "Tảng đá Meadow";
                rockSer.ApplyModifiedPropertiesWithoutUndo();
            }

            // 3. Add Meadow Chicken in south Meadow pasture
            Transform animalsContainer = GameObject.Find("WorldAnimals")?.transform;
            if (animalsContainer != null && chickenPrefab != null && animalDb != null && animalDb.Animals.Count > 0)
            {
                Transform staleChicken = animalsContainer.Find("chicken_meadow_1");
                if (staleChicken != null) UnityEngine.Object.DestroyImmediate(staleChicken.gameObject);

                var chGo = (GameObject)PrefabUtility.InstantiatePrefab(chickenPrefab, animalsContainer);
                chGo.name = "chicken_meadow_1";
                chGo.GetComponent<AnimalController>().Configure(
                    "chicken_meadow_1",
                    animalDb.Animals[0],
                    new Vector2(14.8f, -3.2f),
                    new Vector2(1.1f, 0.7f),
                    chGo.GetComponent<SpriteRenderer>(),
                    LayerMask.GetMask("Obstacles", "WorldBounds", "Player"));
            }

            // 4. Add Meadow Welcome Signpost (uses MeadowInfoSign so SignpostInteractable stays unique to Home Cove)
            Transform worldProps = GameObject.Find("WorldProps")?.transform;
            if (worldProps != null && signpostPrefab != null)
            {
                Transform staleSign = worldProps.Find("Signpost_Meadow");
                if (staleSign != null) UnityEngine.Object.DestroyImmediate(staleSign.gameObject);

                var signGo = (GameObject)PrefabUtility.InstantiatePrefab(signpostPrefab, worldProps);
                signGo.name = "Signpost_Meadow";
                signGo.transform.position = new Vector3(14.5f, 1.3f, 0f);
                PrefabUtility.UnpackPrefabInstance(signGo, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                var legacySign = signGo.GetComponent<SignpostInteractable>();
                if (legacySign != null) UnityEngine.Object.DestroyImmediate(legacySign);
                var meadowSign = GetOrAddComponent<MeadowInfoSign>(signGo);
                meadowSign.Configure(
                    "meadow_signpost",
                    "Đọc bảng Meadow Farm [E]",
                    "Meadow Farm: Khu đất mở rộng với 6 ô vườn màu mỡ, gỗ đá, gà thỏ và điểm câu cá bờ Nam!");
            }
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
