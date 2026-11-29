using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DreamIsland.Audio;
using DreamIsland.Core;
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
using UnityEngine.UI;

namespace DreamIsland.Editor
{
    /// <summary>
    /// Idempotent M7 builder: creates AudioCatalog/AudioService, UI Panels (Pause/Settings/Credits/Map/Tutorial),
    /// MainMenu.unity (BuildIndex 0), WorldVfxSystem, DayNightLighting2D, integrates into Game.unity (BuildIndex 1).
    /// </summary>
    public static class M7SceneAndAssetBuilder
    {
        public const string AudioCatalogPath = "Assets/_DreamIsland/Data/AudioCatalog.asset";
        public const string AudioServicePrefabPath = "Assets/_DreamIsland/Prefabs/Systems/AudioService.prefab";
        public const string WorldVfxPrefabPath = "Assets/_DreamIsland/Prefabs/World/WorldVfxSystem.prefab";
        public const string VfxMaterialPath = "Assets/_DreamIsland/Materials/Mat_WorldVfxParticle.mat";

        public const string SettingsPanelPrefabPath = "Assets/_DreamIsland/Prefabs/UI/SettingsPanel.prefab";
        public const string CreditsPanelPrefabPath = "Assets/_DreamIsland/Prefabs/UI/CreditsPanel.prefab";
        public const string MapPanelPrefabPath = "Assets/_DreamIsland/Prefabs/UI/MapPanel.prefab";
        public const string TutorialCardPrefabPath = "Assets/_DreamIsland/Prefabs/UI/TutorialCard.prefab";

        private const string BgmPath = "Assets/_DreamIsland/Audio/BGM/bgm_island_morning.wav";
        private const string AmbiencePath = "Assets/_DreamIsland/Audio/Ambience/amb_island_shore.wav";
        private const string SfxUiClickPath = "Assets/_DreamIsland/Audio/SFX/sfx_ui_click.wav";
        private const string SfxToolSwingPath = "Assets/_DreamIsland/Audio/SFX/sfx_tool_swing.wav";
        private const string SfxFarmTillPath = "Assets/_DreamIsland/Audio/SFX/sfx_farm_till.wav";
        private const string SfxFarmWaterPath = "Assets/_DreamIsland/Audio/SFX/sfx_farm_water.wav";
        private const string SfxHarvestPath = "Assets/_DreamIsland/Audio/SFX/sfx_harvest.wav";
        private const string SfxShopCoinPath = "Assets/_DreamIsland/Audio/SFX/sfx_shop_coin.wav";
        private const string SfxQuestCompletePath = "Assets/_DreamIsland/Audio/SFX/sfx_quest_complete.wav";
        private const string SfxFishSplashPath = "Assets/_DreamIsland/Audio/SFX/sfx_fish_splash.wav";
        private const string SfxCraftCompletePath = "Assets/_DreamIsland/Audio/SFX/sfx_craft_complete.wav";
        private const string SfxFootstepPath = "Assets/_DreamIsland/Audio/SFX/sfx_footstep.wav";
        private const string SfxNpcChimePath = "Assets/_DreamIsland/Audio/SFX/sfx_npc_chime.wav";

        [MenuItem("Tools/DreamIsland/Build/Build M7 MainMenu, UI, Audio & Polish")]
        public static void BuildAllMenu()
        {
            BuildAll();
            Debug.Log("[M7SceneAndAssetBuilder] M7 build completed successfully.");
        }

        public static void ExecuteCli()
        {
            BuildAll();
            Debug.Log("[M7SceneAndAssetBuilder] CLI build succeeded.");
            EditorApplication.Exit(0);
        }

        public static void BuildAll()
        {
            // Rebuild M1..M5 cleanly (including reimporting upgraded M7.4 cozy sprites cleanly)
            M5SceneAndAssetBuilder.BuildAll();

            RemoveUnusedEmptyAudioFolders();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            AudioCatalogDefinition audioCatalog = BuildAudioCatalog();
            GameObject audioServicePrefab = BuildAudioServicePrefab(audioCatalog);
            GameObject worldVfxPrefab = BuildWorldVfxPrefab();

            GameObject pausePrefab = BuildM7PausePanelPrefab();
            GameObject settingsPrefab = BuildSettingsPanelPrefab();
            GameObject creditsPrefab = BuildCreditsPanelPrefab();
            GameObject mapPrefab = BuildMapPanelPrefab();
            GameObject tutorialPrefab = BuildTutorialCardPrefab();

            BuildMainMenuScene(audioServicePrefab, settingsPrefab, creditsPrefab);
            IntegrateM7IntoGameScene(pausePrefab, settingsPrefab, mapPrefab, tutorialPrefab, audioServicePrefab, worldVfxPrefab);
            ConfigureBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static void RemoveUnusedEmptyAudioFolders()
        {
            string[] staleFolders = { "Assets/_DreamIsland/Audio/Ambient", "Assets/_DreamIsland/Audio/Music" };
            foreach (string folder in staleFolders)
            {
                if (AssetDatabase.IsValidFolder(folder))
                {
                    string[] files = Directory.GetFiles(folder, "*", SearchOption.AllDirectories)
                        .Where(f => !f.EndsWith(".meta", StringComparison.OrdinalIgnoreCase))
                        .ToArray();
                    if (files.Length == 0)
                    {
                        AssetDatabase.DeleteAsset(folder);
                    }
                }
            }
        }

        private static AudioCatalogDefinition BuildAudioCatalog()
        {
            M1SceneAndPrefabBuilder.EnsureParentDirectory(AudioCatalogPath);

            var bgm = LoadAudioClipRequired(BgmPath);
            var amb = LoadAudioClipRequired(AmbiencePath);
            var uiClick = LoadAudioClipRequired(SfxUiClickPath);
            var toolSwing = LoadAudioClipRequired(SfxToolSwingPath);
            var farmTill = LoadAudioClipRequired(SfxFarmTillPath);
            var farmWater = LoadAudioClipRequired(SfxFarmWaterPath);
            var harvest = LoadAudioClipRequired(SfxHarvestPath);
            var shopCoin = LoadAudioClipRequired(SfxShopCoinPath);
            var questComplete = LoadAudioClipRequired(SfxQuestCompletePath);
            var fishSplash = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxFishSplashPath);
            var craftComplete = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxCraftCompletePath);
            var footstep = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxFootstepPath);
            var npcChime = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxNpcChimePath);

            AudioCatalogDefinition catalog = AssetDatabase.LoadAssetAtPath<AudioCatalogDefinition>(AudioCatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<AudioCatalogDefinition>();
                AssetDatabase.CreateAsset(catalog, AudioCatalogPath);
            }

            catalog.Configure(
                bgm,
                amb,
                uiClick,
                toolSwing,
                farmTill,
                farmWater,
                harvest,
                shopCoin,
                questComplete,
                fishSplash,
                craftComplete,
                footstep,
                npcChime);
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        private static AudioClip LoadAudioClipRequired(string assetPath)
        {
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
            if (clip == null)
            {
                throw new InvalidOperationException($"Missing required AudioClip at '{assetPath}'.");
            }
            return clip;
        }

        private static GameObject BuildAudioServicePrefab(AudioCatalogDefinition catalog)
        {
            M1SceneAndPrefabBuilder.EnsureParentDirectory(AudioServicePrefabPath);

            var root = new GameObject("AudioService");
            var bgmSource = CreateChildAudioSource(root.transform, "BgmSource", loop: true);
            var ambSource = CreateChildAudioSource(root.transform, "AmbienceSource", loop: true);
            var sfxSource = CreateChildAudioSource(root.transform, "SfxSource", loop: false);

            var service = root.AddComponent<AudioService>();
            service.Configure(catalog, bgmSource, ambSource, sfxSource);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, AudioServicePrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static AudioSource CreateChildAudioSource(Transform parent, string name, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = 0f;
            return src;
        }

        private static GameObject BuildWorldVfxPrefab()
        {
            M1SceneAndPrefabBuilder.EnsureParentDirectory(WorldVfxPrefabPath);
            M1SceneAndPrefabBuilder.EnsureParentDirectory(VfxMaterialPath);

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(VfxMaterialPath);
            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, VfxMaterialPath);
            }
            else if (shader != null && mat.shader != shader)
            {
                mat.shader = shader;
            }
            EditorUtility.SetDirty(mat);

            var root = new GameObject("WorldVfxSystem");
            var psGo = new GameObject("BurstParticles", typeof(ParticleSystem));
            psGo.transform.SetParent(root.transform, false);

            var ps = psGo.GetComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.6f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.30f, 0.50f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 2.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.22f);
            main.gravityModifier = 0.35f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 64;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.22f;

            var psRenderer = psGo.GetComponent<ParticleSystemRenderer>();
            psRenderer.sortingLayerName = "OverheadVFX";
            psRenderer.sortingOrder = 10;
            psRenderer.sharedMaterial = mat;

            var controller = root.AddComponent<WorldVfxController>();
            controller.Configure(ps);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, WorldVfxPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildM7PausePanelPrefab()
        {
            M1SceneAndPrefabBuilder.EnsureParentDirectory(M1SceneAndPrefabBuilder.PausePrefabPath);

            var root = new GameObject("PausePanel", typeof(RectTransform));
            M1SceneAndPrefabBuilder.StretchFull(root.GetComponent<RectTransform>());

            var overlay = new GameObject("Overlay", typeof(RectTransform), typeof(Image));
            overlay.transform.SetParent(root.transform, false);
            M1SceneAndPrefabBuilder.StretchFull(overlay.GetComponent<RectTransform>());
            var overlayImg = overlay.GetComponent<Image>();
            overlayImg.color = new Color(0.08f, 0.06f, 0.05f, 0.58f);
            overlayImg.raycastTarget = true;

            GameObject box = M1SceneAndPrefabBuilder.CreatePanelVisual(overlay.transform, "PauseBox", Vector2.zero, new Vector2(440f, 520f), false);
            var boxRect = box.GetComponent<RectTransform>();
            boxRect.anchorMin = new Vector2(0.5f, 0.5f);
            boxRect.anchorMax = new Vector2(0.5f, 0.5f);
            boxRect.pivot = new Vector2(0.5f, 0.5f);
            boxRect.anchoredPosition = Vector2.zero;
            boxRect.sizeDelta = new Vector2(440f, 520f);

            TMP_Text header = M1SceneAndPrefabBuilder.CreateTmpText(
                box.transform,
                "PauseTitle",
                "TẠM DỪNG",
                28,
                FontStyles.Bold,
                new Vector2(20f, 456f),
                new Vector2(-20f, -14f));
            header.alignment = TextAlignmentOptions.Center;

            Vector2 btnSize = new Vector2(300f, 44f);
            Vector2 center = new Vector2(0.5f, 0.5f);

            Button resumeBtn = M1SceneAndPrefabBuilder.CreateButton(box.transform, "ResumeButton", "Tiếp tục", btnSize, center, center, new Vector2(0f, 152f));
            Button saveBtn = M1SceneAndPrefabBuilder.CreateButton(box.transform, "SaveButton", "Lưu game", btnSize, center, center, new Vector2(0f, 98f));
            Button loadBtn = M1SceneAndPrefabBuilder.CreateButton(box.transform, "LoadButton", "Tải lại", btnSize, center, center, new Vector2(0f, 44f));
            Button settingsBtn = M1SceneAndPrefabBuilder.CreateButton(box.transform, "SettingsButton", "Cài đặt", btnSize, center, center, new Vector2(0f, -10f));
            Button tutorialBtn = M1SceneAndPrefabBuilder.CreateButton(box.transform, "TutorialButton", "Xem hướng dẫn", btnSize, center, center, new Vector2(0f, -64f));
            Button mainMenuBtn = M1SceneAndPrefabBuilder.CreateButton(box.transform, "MainMenuButton", "Về Menu chính", btnSize, center, center, new Vector2(0f, -118f));
            Button quitBtn = M1SceneAndPrefabBuilder.CreateButton(box.transform, "QuitButton", "Thoát game", btnSize, center, center, new Vector2(0f, -172f));

            var ui = root.AddComponent<PausePanelUI>();
            ui.Configure(overlay, resumeBtn, saveBtn, loadBtn, quitBtn);
            ui.ConfigureM7Buttons(settingsBtn, tutorialBtn, mainMenuBtn);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, M1SceneAndPrefabBuilder.PausePrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildSettingsPanelPrefab()
        {
            M1SceneAndPrefabBuilder.EnsureParentDirectory(SettingsPanelPrefabPath);

            var root = new GameObject("SettingsPanel", typeof(RectTransform));
            M1SceneAndPrefabBuilder.StretchFull(root.GetComponent<RectTransform>());

            var overlay = new GameObject("OverlayRoot", typeof(RectTransform), typeof(Image));
            overlay.transform.SetParent(root.transform, false);
            M1SceneAndPrefabBuilder.StretchFull(overlay.GetComponent<RectTransform>());
            var overlayImg = overlay.GetComponent<Image>();
            overlayImg.color = new Color(0.08f, 0.06f, 0.05f, 0.72f);
            overlayImg.raycastTarget = true;

            GameObject win = M1SceneAndPrefabBuilder.CreatePanelVisual(overlay.transform, "SettingsWindow", Vector2.zero, new Vector2(640f, 500f), false);
            var winRect = win.GetComponent<RectTransform>();
            winRect.anchorMin = new Vector2(0.5f, 0.5f);
            winRect.anchorMax = new Vector2(0.5f, 0.5f);
            winRect.pivot = new Vector2(0.5f, 0.5f);

            TMP_Text title = M1SceneAndPrefabBuilder.CreateTmpText(
                win.transform, "TitleLabel", "CÀI ĐẶT", 28, FontStyles.Bold, new Vector2(24f, 434f), new Vector2(-24f, -14f));
            title.alignment = TextAlignmentOptions.Center;

            Slider masterSlider = CreateSliderRow(win.transform, "MasterRow", "Âm lượng tổng", new Vector2(0f, 146f), out TMP_Text masterValue);
            Slider musicSlider = CreateSliderRow(win.transform, "MusicRow", "Nhạc nền", new Vector2(0f, 88f), out TMP_Text musicValue);
            Slider sfxSlider = CreateSliderRow(win.transform, "SfxRow", "Hiệu ứng (SFX)", new Vector2(0f, 30f), out TMP_Text sfxValue);

            // Resolution Row
            CreateLabelAt(win.transform, "ResolutionLabel", "Độ phân giải", new Vector2(-170f, -34f), new Vector2(210f, 36f));
            Button resBtn = M1SceneAndPrefabBuilder.CreateButton(
                win.transform, "ResolutionButton", "1920 x 1080", new Vector2(250f, 42f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(90f, -34f));
            TMP_Text resValueLabel = resBtn.GetComponentInChildren<TMP_Text>();

            // Fullscreen Row
            CreateLabelAt(win.transform, "FullscreenLabel", "Toàn màn hình", new Vector2(-170f, -92f), new Vector2(210f, 36f));
            Toggle fullscreenToggle = CreateToggleControl(win.transform, "FullscreenToggle", new Vector2(90f, -92f));

            // Status Label
            TMP_Text statusLabel = M1SceneAndPrefabBuilder.CreateTmpText(
                win.transform, "StatusLabel", string.Empty, 16, FontStyles.Bold, new Vector2(24f, 72f), new Vector2(-24f, -396f));
            statusLabel.color = new Color(0.16f, 0.45f, 0.22f, 1f);

            Vector2 center = new Vector2(0.5f, 0.5f);
            Button resetBtn = M1SceneAndPrefabBuilder.CreateButton(win.transform, "ResetButton", "Mặc định", new Vector2(148f, 44f), center, center, new Vector2(-170f, -196f));
            Button saveBtn = M1SceneAndPrefabBuilder.CreateButton(win.transform, "SaveButton", "Lưu", new Vector2(148f, 44f), center, center, new Vector2(0f, -196f));
            Button closeBtn = M1SceneAndPrefabBuilder.CreateButton(win.transform, "CloseButton", "Đóng", new Vector2(148f, 44f), center, center, new Vector2(170f, -196f));

            var panelUi = root.AddComponent<SettingsPanelUI>();
            panelUi.Configure(
                overlay,
                masterSlider,
                musicSlider,
                sfxSlider,
                masterValue,
                musicValue,
                sfxValue,
                resBtn,
                resValueLabel,
                fullscreenToggle,
                resetBtn,
                saveBtn,
                closeBtn,
                statusLabel);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, SettingsPanelPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildCreditsPanelPrefab()
        {
            M1SceneAndPrefabBuilder.EnsureParentDirectory(CreditsPanelPrefabPath);

            var root = new GameObject("CreditsPanel", typeof(RectTransform));
            M1SceneAndPrefabBuilder.StretchFull(root.GetComponent<RectTransform>());

            var overlay = new GameObject("OverlayRoot", typeof(RectTransform), typeof(Image));
            overlay.transform.SetParent(root.transform, false);
            M1SceneAndPrefabBuilder.StretchFull(overlay.GetComponent<RectTransform>());
            var overlayImg = overlay.GetComponent<Image>();
            overlayImg.color = new Color(0.08f, 0.06f, 0.05f, 0.72f);
            overlayImg.raycastTarget = true;

            GameObject win = M1SceneAndPrefabBuilder.CreatePanelVisual(overlay.transform, "CreditsWindow", Vector2.zero, new Vector2(640f, 440f), false);
            var winRect = win.GetComponent<RectTransform>();
            winRect.anchorMin = new Vector2(0.5f, 0.5f);
            winRect.anchorMax = new Vector2(0.5f, 0.5f);
            winRect.pivot = new Vector2(0.5f, 0.5f);

            TMP_Text title = M1SceneAndPrefabBuilder.CreateTmpText(
                win.transform, "TitleLabel", "GIỚI THIỆU — DREAM ISLAND", 26, FontStyles.Bold, new Vector2(24f, 374f), new Vector2(-24f, -16f));
            title.alignment = TextAlignmentOptions.Center;

            string bodyText =
                "Trò chơi nông trại & trang trí đảo 2D Cozy\n\n" +
                "• Engine: Unity 6 (URP 2D)\n" +
                "• Phông chữ: Inter Regular & Inter SemiBold (SIL Open Font License 1.1)\n" +
                "• Hình ảnh Pixel Art: Cozy Pastel Island Pack (Project-owned / CC0)\n" +
                "• Âm thanh: Cozy Acoustic Loops, Shore Ambience & UI/Farm SFX (CC0)\n\n" +
                "Cảm ơn bạn đã ghé thăm và xây dựng hòn đảo của riêng mình!";

            TMP_Text body = M1SceneAndPrefabBuilder.CreateTmpText(
                win.transform, "BodyLabel", bodyText, 18, FontStyles.Normal, new Vector2(32f, 88f), new Vector2(-32f, -76f));
            body.alignment = TextAlignmentOptions.TopLeft;

            Button closeBtn = M1SceneAndPrefabBuilder.CreateButton(
                win.transform, "CloseButton", "Đóng", new Vector2(160f, 44f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -168f));

            var panelUi = root.AddComponent<CreditsPanelUI>();
            panelUi.Configure(overlay, title, body, closeBtn);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, CreditsPanelPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildMapPanelPrefab()
        {
            M1SceneAndPrefabBuilder.EnsureParentDirectory(MapPanelPrefabPath);

            var root = new GameObject("MapPanel", typeof(RectTransform));
            M1SceneAndPrefabBuilder.StretchFull(root.GetComponent<RectTransform>());

            var overlay = new GameObject("OverlayRoot", typeof(RectTransform), typeof(Image));
            overlay.transform.SetParent(root.transform, false);
            M1SceneAndPrefabBuilder.StretchFull(overlay.GetComponent<RectTransform>());
            var overlayImg = overlay.GetComponent<Image>();
            overlayImg.color = new Color(0.08f, 0.06f, 0.05f, 0.62f);
            overlayImg.raycastTarget = true;

            GameObject win = M1SceneAndPrefabBuilder.CreatePanelVisual(overlay.transform, "MapWindow", Vector2.zero, new Vector2(690f, 492f), false);
            var winRect = win.GetComponent<RectTransform>();
            winRect.anchorMin = new Vector2(0.5f, 0.5f);
            winRect.anchorMax = new Vector2(0.5f, 0.5f);
            winRect.pivot = new Vector2(0.5f, 0.5f);

            TMP_Text title = M1SceneAndPrefabBuilder.CreateTmpText(
                win.transform, "TitleLabel", "BẢN ĐỒ ĐẢO [M]", 26, FontStyles.Bold, new Vector2(24f, 428f), new Vector2(-120f, -14f));
            title.alignment = TextAlignmentOptions.Left;

            Button closeBtn = M1SceneAndPrefabBuilder.CreateButton(
                win.transform, "CloseButton", "Đóng", new Vector2(96f, 38f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20f, -14f));

            var surfaceGo = new GameObject("MapSurface", typeof(RectTransform), typeof(Image));
            surfaceGo.transform.SetParent(win.transform, false);
            var surfaceRect = surfaceGo.GetComponent<RectTransform>();
            surfaceRect.anchorMin = new Vector2(0.5f, 0.5f);
            surfaceRect.anchorMax = new Vector2(0.5f, 0.5f);
            surfaceRect.pivot = new Vector2(0.5f, 0.5f);
            surfaceRect.anchoredPosition = new Vector2(0f, 24f);
            surfaceRect.sizeDelta = new Vector2(610f, 246f);
            surfaceGo.GetComponent<Image>().color = new Color(0.52f, 0.78f, 0.89f, 1f);

            // Home Cove Zone (west half)
            var homeGo = new GameObject("HomeCoveZone", typeof(RectTransform), typeof(Image));
            homeGo.transform.SetParent(surfaceGo.transform, false);
            var homeRect = homeGo.GetComponent<RectTransform>();
            homeRect.anchorMin = new Vector2(0.5f, 0.5f);
            homeRect.anchorMax = new Vector2(0.5f, 0.5f);
            homeRect.pivot = new Vector2(0.5f, 0.5f);
            homeRect.anchoredPosition = new Vector2(-132f, 0f);
            homeRect.sizeDelta = new Vector2(240f, 176f);
            homeGo.GetComponent<Image>().color = new Color(0.62f, 0.84f, 0.55f, 1f);
            TMP_Text homeLabel = M1SceneAndPrefabBuilder.CreateTmpText(homeGo.transform, "HomeLabel", "Home Cove\nĐã mở khóa", 18, FontStyles.Bold);

            // Bridge marker in middle
            var bridgeGo = new GameObject("BridgeMarker", typeof(RectTransform), typeof(Image));
            bridgeGo.transform.SetParent(surfaceGo.transform, false);
            var bridgeRect = bridgeGo.GetComponent<RectTransform>();
            bridgeRect.anchorMin = new Vector2(0.5f, 0.5f);
            bridgeRect.anchorMax = new Vector2(0.5f, 0.5f);
            bridgeRect.pivot = new Vector2(0.5f, 0.5f);
            bridgeRect.anchoredPosition = new Vector2(0f, -6f);
            bridgeRect.sizeDelta = new Vector2(36f, 22f);
            bridgeGo.GetComponent<Image>().color = new Color(0.76f, 0.56f, 0.36f, 1f);

            // Meadow Farm Zone (east half)
            var meadowGo = new GameObject("MeadowFarmZone", typeof(RectTransform), typeof(Image));
            meadowGo.transform.SetParent(surfaceGo.transform, false);
            var meadowRect = meadowGo.GetComponent<RectTransform>();
            meadowRect.anchorMin = new Vector2(0.5f, 0.5f);
            meadowRect.anchorMax = new Vector2(0.5f, 0.5f);
            meadowRect.pivot = new Vector2(0.5f, 0.5f);
            meadowRect.anchoredPosition = new Vector2(132f, 0f);
            meadowRect.sizeDelta = new Vector2(220f, 156f);
            Image meadowImg = meadowGo.GetComponent<Image>();
            meadowImg.color = new Color(0.84f, 0.80f, 0.75f, 1f);
            TMP_Text meadowLabel = M1SceneAndPrefabBuilder.CreateTmpText(meadowGo.transform, "MeadowLabel", "Meadow Farm\nChưa mở", 17, FontStyles.Bold);

            // Player Pin
            var pinGo = new GameObject("PlayerPin", typeof(RectTransform), typeof(Image));
            pinGo.transform.SetParent(surfaceGo.transform, false);
            var pinRect = pinGo.GetComponent<RectTransform>();
            pinRect.anchorMin = new Vector2(0.5f, 0.5f);
            pinRect.anchorMax = new Vector2(0.5f, 0.5f);
            pinRect.pivot = new Vector2(0.5f, 0.5f);
            pinRect.sizeDelta = new Vector2(20f, 20f);
            pinGo.GetComponent<Image>().color = new Color(0.92f, 0.30f, 0.28f, 1f);

            TMP_Text coordsLabel = M1SceneAndPrefabBuilder.CreateTmpText(
                win.transform, "CoordsLabel", "Vị trí hiện tại: Home Cove (0.0, -1.0)", 18, FontStyles.Bold, new Vector2(24f, 66f), new Vector2(-24f, -380f));
            coordsLabel.alignment = TextAlignmentOptions.Center;

            TMP_Text legendLabel = M1SceneAndPrefabBuilder.CreateTmpText(
                win.transform,
                "LegendLabel",
                "• Home Cove: Nhà & Hòm thư (Bắc), Quầy hàng & Bác Ba (Tây Bắc), Xưởng chế tạo (Tây), Vườn (3x3), Cầu tàu & Bé Mây (Nam)\n• Meadow Farm (qua cầu Đông): 6 ô vườn mở rộng, Cây gỗ/Đá, Gà & Thỏ, Bến câu bờ Nam",
                14,
                FontStyles.Normal,
                new Vector2(24f, 14f),
                new Vector2(-24f, -424f));
            legendLabel.alignment = TextAlignmentOptions.Center;

            var mapUi = root.AddComponent<MapPanelUI>();
            mapUi.Configure(overlay, surfaceRect, pinRect, meadowImg, homeLabel, meadowLabel, coordsLabel, closeBtn);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, MapPanelPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildTutorialCardPrefab()
        {
            M1SceneAndPrefabBuilder.EnsureParentDirectory(TutorialCardPrefabPath);

            var root = new GameObject("TutorialCard", typeof(RectTransform));
            M1SceneAndPrefabBuilder.StretchFull(root.GetComponent<RectTransform>());

            GameObject card = M1SceneAndPrefabBuilder.CreatePanelVisual(root.transform, "CardBox", Vector2.zero, new Vector2(350f, 166f), false);
            var cardRect = card.GetComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(1f, 0f);
            cardRect.anchorMax = new Vector2(1f, 0f);
            cardRect.pivot = new Vector2(1f, 0f);
            cardRect.anchoredPosition = new Vector2(-18f, 18f);
            cardRect.sizeDelta = new Vector2(350f, 166f);
            card.GetComponent<Image>().raycastTarget = false;

            TMP_Text title = M1SceneAndPrefabBuilder.CreateTmpText(
                card.transform, "TitleLabel", "Hướng dẫn (1/5)", 16, FontStyles.Bold, new Vector2(14f, 120f), new Vector2(-14f, -10f));
            title.alignment = TextAlignmentOptions.Left;
            title.raycastTarget = false;

            TMP_Text body = M1SceneAndPrefabBuilder.CreateTmpText(
                card.transform, "BodyLabel", "Dùng [WASD] để di chuyển quanh đảo.", 14, FontStyles.Normal, new Vector2(14f, 52f), new Vector2(-14f, -44f));
            body.alignment = TextAlignmentOptions.TopLeft;
            body.raycastTarget = false;

            Button nextBtn = M1SceneAndPrefabBuilder.CreateButton(
                card.transform, "NextButton", "Tiếp theo", new Vector2(140f, 34f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(14f, 12f));
            TMP_Text nextLabel = nextBtn.GetComponentInChildren<TMP_Text>();
            nextLabel.fontSize = 15;

            Button skipBtn = M1SceneAndPrefabBuilder.CreateButton(
                card.transform, "SkipButton", "Bỏ qua", new Vector2(120f, 34f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-14f, 12f));
            skipBtn.GetComponentInChildren<TMP_Text>().fontSize = 15;

            var ctrl = root.AddComponent<TutorialController>();
            ctrl.Configure(card, title, body, nextBtn, nextLabel, skipBtn);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, TutorialCardPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static void BuildMainMenuScene(
            GameObject audioServicePrefab,
            GameObject settingsPrefab,
            GameObject creditsPrefab)
        {
            M1SceneAndPrefabBuilder.EnsureParentDirectory(SceneFlowController.MainMenuScenePath);
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.backgroundColor = new Color(0.67f, 0.87f, 0.92f, 1f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>();

            // AudioService
            var audioInstanceGo = (GameObject)PrefabUtility.InstantiatePrefab(audioServicePrefab);
            AudioService audioService = audioInstanceGo.GetComponent<AudioService>();

            // EventSystem
            var esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            M1SceneAndPrefabBuilder.ConfigureEventSystemModule(esGo.GetComponent<InputSystemUIInputModule>());

            // Canvas
            var canvasGo = new GameObject("MainMenuCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Cozy sky & island horizon backdrop
            var skyBg = new GameObject("SkyBackdrop", typeof(RectTransform), typeof(Image));
            skyBg.transform.SetParent(canvasGo.transform, false);
            M1SceneAndPrefabBuilder.StretchFull(skyBg.GetComponent<RectTransform>());
            skyBg.GetComponent<Image>().color = new Color(0.64f, 0.86f, 0.92f, 1f);

            var shoreStrip = new GameObject("IslandHorizon", typeof(RectTransform), typeof(Image));
            shoreStrip.transform.SetParent(canvasGo.transform, false);
            var shoreRect = shoreStrip.GetComponent<RectTransform>();
            shoreRect.anchorMin = new Vector2(0f, 0f);
            shoreRect.anchorMax = new Vector2(1f, 0.30f);
            shoreRect.offsetMin = Vector2.zero;
            shoreRect.offsetMax = Vector2.zero;
            shoreStrip.GetComponent<Image>().color = new Color(0.56f, 0.80f, 0.49f, 1f);

            var beachRibbon = new GameObject("BeachRibbon", typeof(RectTransform), typeof(Image));
            beachRibbon.transform.SetParent(canvasGo.transform, false);
            var beachRect = beachRibbon.GetComponent<RectTransform>();
            beachRect.anchorMin = new Vector2(0f, 0f);
            beachRect.anchorMax = new Vector2(1f, 0.12f);
            beachRect.offsetMin = Vector2.zero;
            beachRect.offsetMax = Vector2.zero;
            beachRibbon.GetComponent<Image>().color = new Color(0.93f, 0.85f, 0.65f, 1f);

            // Title Banner
            GameObject titleBox = M1SceneAndPrefabBuilder.CreatePanelVisual(
                canvasGo.transform, "HeroTitlePanel", new Vector2(0f, 278f), new Vector2(680f, 140f), false);
            var titleRect = titleBox.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0.5f, 0.5f);
            titleRect.anchorMax = new Vector2(0.5f, 0.5f);
            titleRect.pivot = new Vector2(0.5f, 0.5f);

            TMP_Text gameTitle = M1SceneAndPrefabBuilder.CreateTmpText(
                titleBox.transform, "GameTitle", "DREAM ISLAND", 48, FontStyles.Bold, new Vector2(20f, 54f), new Vector2(-20f, -14f));
            gameTitle.alignment = TextAlignmentOptions.Center;

            TMP_Text subTitle = M1SceneAndPrefabBuilder.CreateTmpText(
                titleBox.transform, "Subtitle", "Hòn đảo bình yên — Nông trại, Thủ công & Trang trí", 20, FontStyles.Normal, new Vector2(20f, 14f), new Vector2(-20f, -86f));
            subTitle.alignment = TextAlignmentOptions.Center;

            // Main Buttons Card
            GameObject menuCard = M1SceneAndPrefabBuilder.CreatePanelVisual(
                canvasGo.transform, "MenuCard", new Vector2(0f, -54f), new Vector2(440f, 430f), false);
            var menuRect = menuCard.GetComponent<RectTransform>();
            menuRect.anchorMin = new Vector2(0.5f, 0.5f);
            menuRect.anchorMax = new Vector2(0.5f, 0.5f);
            menuRect.pivot = new Vector2(0.5f, 0.5f);

            Vector2 center = new Vector2(0.5f, 0.5f);
            Vector2 btnSize = new Vector2(320f, 52f);

            Button continueBtn = M1SceneAndPrefabBuilder.CreateButton(menuCard.transform, "ContinueButton", "Tiếp tục", btnSize, center, center, new Vector2(0f, 146f));
            TMP_Text continueHint = M1SceneAndPrefabBuilder.CreateTmpText(
                menuCard.transform, "ContinueStatusLabel", "Chưa có dữ liệu lưu", 14, FontStyles.Normal, new Vector2(24f, 308f), new Vector2(-24f, -100f));
            continueHint.color = new Color(0.38f, 0.30f, 0.25f, 1f);

            Button newGameBtn = M1SceneAndPrefabBuilder.CreateButton(menuCard.transform, "NewGameButton", "Chơi mới", btnSize, center, center, new Vector2(0f, 56f));
            Button settingsBtn = M1SceneAndPrefabBuilder.CreateButton(menuCard.transform, "SettingsButton", "Cài đặt", btnSize, center, center, new Vector2(0f, -14f));
            Button creditsBtn = M1SceneAndPrefabBuilder.CreateButton(menuCard.transform, "CreditsButton", "Giới thiệu", btnSize, center, center, new Vector2(0f, -84f));
            Button exitBtn = M1SceneAndPrefabBuilder.CreateButton(menuCard.transform, "ExitButton", "Thoát", btnSize, center, center, new Vector2(0f, -154f));

            // Confirm New Game Sub-panel
            var confirmOverlay = new GameObject("ConfirmNewGamePanel", typeof(RectTransform), typeof(Image));
            confirmOverlay.transform.SetParent(canvasGo.transform, false);
            M1SceneAndPrefabBuilder.StretchFull(confirmOverlay.GetComponent<RectTransform>());
            confirmOverlay.GetComponent<Image>().color = new Color(0.08f, 0.06f, 0.05f, 0.72f);

            GameObject confirmBox = M1SceneAndPrefabBuilder.CreatePanelVisual(confirmOverlay.transform, "ConfirmBox", Vector2.zero, new Vector2(520f, 270f), false);
            var cbRect = confirmBox.GetComponent<RectTransform>();
            cbRect.anchorMin = center;
            cbRect.anchorMax = center;
            cbRect.pivot = center;

            M1SceneAndPrefabBuilder.CreateTmpText(
                confirmBox.transform,
                "ConfirmText",
                "XÁC NHẬN CHƠI MỚI\n\nDữ liệu lưu hiện tại sẽ bị ghi đè khi bắt đầu hành trình mới từ Ngày 1.",
                19,
                FontStyles.Bold,
                new Vector2(24f, 84f),
                new Vector2(-24f, -20f));

            Button confirmYesBtn = M1SceneAndPrefabBuilder.CreateButton(confirmBox.transform, "ConfirmYesButton", "Đồng ý", new Vector2(170f, 46f), center, center, new Vector2(-104f, -76f));
            Button confirmNoBtn = M1SceneAndPrefabBuilder.CreateButton(confirmBox.transform, "ConfirmNoButton", "Hủy", new Vector2(170f, 46f), center, center, new Vector2(104f, -76f));
            confirmOverlay.SetActive(false);

            // Settings & Credits Instances
            var settingsGo = (GameObject)PrefabUtility.InstantiatePrefab(settingsPrefab, canvasGo.transform);
            SettingsPanelUI settingsUi = settingsGo.GetComponent<SettingsPanelUI>();

            var creditsGo = (GameObject)PrefabUtility.InstantiatePrefab(creditsPrefab, canvasGo.transform);
            CreditsPanelUI creditsUi = creditsGo.GetComponent<CreditsPanelUI>();

            // Root Controller
            MainMenuUI menuUi = canvasGo.AddComponent<MainMenuUI>();
            menuUi.Configure(
                continueBtn,
                continueHint,
                newGameBtn,
                settingsBtn,
                creditsBtn,
                exitBtn,
                confirmOverlay,
                confirmYesBtn,
                confirmNoBtn,
                settingsUi,
                creditsUi,
                audioService);

            EditorSceneManager.SaveScene(scene, SceneFlowController.MainMenuScenePath);
        }

        private static void IntegrateM7IntoGameScene(
            GameObject pausePrefab,
            GameObject settingsPrefab,
            GameObject mapPrefab,
            GameObject tutorialPrefab,
            GameObject audioServicePrefab,
            GameObject worldVfxPrefab)
        {
            Scene scene = EditorSceneManager.OpenScene(DreamIslandValidator.GameScenePath, OpenSceneMode.Single);

            GameBootstrapper bootstrapper = UnityEngine.Object.FindAnyObjectByType<GameBootstrapper>(FindObjectsInactive.Include);
            Canvas hudCanvas = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include)
                .FirstOrDefault(c => c.name == "HUDCanvas");
            Light2D globalLight = UnityEngine.Object.FindObjectsByType<Light2D>(FindObjectsInactive.Include)
                .FirstOrDefault(l => l.lightType == Light2D.LightType.Global);

            if (bootstrapper == null || hudCanvas == null || globalLight == null)
            {
                throw new InvalidOperationException("Game.unity is missing GameBootstrapper, HUDCanvas, or Global Light 2D.");
            }

            // Replace PausePanel instance cleanly with M7 upgraded prefab
            PausePanelUI existingPause = UnityEngine.Object.FindAnyObjectByType<PausePanelUI>(FindObjectsInactive.Include);
            if (existingPause != null)
            {
                UnityEngine.Object.DestroyImmediate(existingPause.gameObject);
            }

            // Remove stale M7 instances if re-running idempotently
            DestroyExistingComponentGo<TutorialController>();
            DestroyExistingComponentGo<MapPanelUI>();
            DestroyExistingComponentGo<SettingsPanelUI>();
            DestroyExistingComponentGo<AudioService>();
            DestroyExistingComponentGo<WorldVfxController>();

            var tutorialGo = (GameObject)PrefabUtility.InstantiatePrefab(tutorialPrefab, hudCanvas.transform);
            var mapGo = (GameObject)PrefabUtility.InstantiatePrefab(mapPrefab, hudCanvas.transform);
            var pauseGo = (GameObject)PrefabUtility.InstantiatePrefab(pausePrefab, hudCanvas.transform);
            var settingsGo = (GameObject)PrefabUtility.InstantiatePrefab(settingsPrefab, hudCanvas.transform);

            // Bind updated PausePanelUI back to GameBootstrapper M1 field
            PausePanelUI newPause = pauseGo.GetComponent<PausePanelUI>();
            var bootSer = new SerializedObject(bootstrapper);
            bootSer.FindProperty("m_PausePanelUI").objectReferenceValue = newPause;
            bootSer.ApplyModifiedPropertiesWithoutUndo();

            var audioGo = (GameObject)PrefabUtility.InstantiatePrefab(audioServicePrefab);
            var vfxGo = (GameObject)PrefabUtility.InstantiatePrefab(worldVfxPrefab);

            DayNightLighting2D lighting = globalLight.GetComponent<DayNightLighting2D>();
            if (lighting == null)
            {
                lighting = globalLight.gameObject.AddComponent<DayNightLighting2D>();
            }
            lighting.Configure(globalLight);

            bootstrapper.ConfigureM7References(
                settingsGo.GetComponent<SettingsPanelUI>(),
                mapGo.GetComponent<MapPanelUI>(),
                tutorialGo.GetComponent<TutorialController>(),
                audioGo.GetComponent<AudioService>(),
                lighting,
                vfxGo.GetComponent<WorldVfxController>());

            EditorSceneManager.SaveScene(scene, DreamIslandValidator.GameScenePath);
        }

        private static void ConfigureBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(SceneFlowController.MainMenuScenePath, true),
                new EditorBuildSettingsScene(DreamIslandValidator.GameScenePath, true)
            };

            foreach (var existing in EditorBuildSettings.scenes)
            {
                if (existing.path != SceneFlowController.MainMenuScenePath &&
                    existing.path != DreamIslandValidator.GameScenePath)
                {
                    scenes.Add(existing);
                }
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void DestroyExistingComponentGo<T>() where T : Component
        {
            T[] found = UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include);
            for (int i = 0; i < found.Length; i++)
            {
                if (found[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(found[i].gameObject);
                }
            }
        }

        private static TMP_Text CreateLabelAt(Transform parent, string name, string text, Vector2 anchoredPos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;

            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(DreamIslandProjectSetup.RegularFontAssetPath);
            tmp.text = text;
            tmp.fontSize = 18;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = new Color(0.23f, 0.17f, 0.14f, 1f);
            tmp.alignment = TextAlignmentOptions.Left;
            return tmp;
        }

        private static Slider CreateSliderRow(
            Transform parent,
            string rowName,
            string label,
            Vector2 anchoredPos,
            out TMP_Text valueLabel)
        {
            var rowGo = new GameObject(rowName, typeof(RectTransform));
            rowGo.transform.SetParent(parent, false);
            var rowRect = rowGo.GetComponent<RectTransform>();
            rowRect.anchorMin = new Vector2(0.5f, 0.5f);
            rowRect.anchorMax = new Vector2(0.5f, 0.5f);
            rowRect.pivot = new Vector2(0.5f, 0.5f);
            rowRect.anchoredPosition = anchoredPos;
            rowRect.sizeDelta = new Vector2(560f, 44f);

            CreateLabelAt(rowGo.transform, "Label", label, new Vector2(-170f, 0f), new Vector2(200f, 36f));

            var sliderGo = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
            sliderGo.transform.SetParent(rowGo.transform, false);
            var sliderRect = sliderGo.GetComponent<RectTransform>();
            sliderRect.anchorMin = new Vector2(0.5f, 0.5f);
            sliderRect.anchorMax = new Vector2(0.5f, 0.5f);
            sliderRect.pivot = new Vector2(0.5f, 0.5f);
            sliderRect.anchoredPosition = new Vector2(56f, 0f);
            sliderRect.sizeDelta = new Vector2(210f, 24f);

            var bgGo = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bgGo.transform.SetParent(sliderGo.transform, false);
            M1SceneAndPrefabBuilder.StretchFull(bgGo.GetComponent<RectTransform>());
            bgGo.GetComponent<Image>().color = new Color(0.80f, 0.74f, 0.65f, 1f);

            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(sliderGo.transform, false);
            var fillAreaRect = fillArea.GetComponent<RectTransform>();
            M1SceneAndPrefabBuilder.StretchFull(fillAreaRect);
            fillAreaRect.offsetMin = new Vector2(4f, 4f);
            fillAreaRect.offsetMax = new Vector2(-4f, -4f);

            var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(fillArea.transform, false);
            var fillRect = fillGo.GetComponent<RectTransform>();
            M1SceneAndPrefabBuilder.StretchFull(fillRect);
            fillGo.GetComponent<Image>().color = new Color(0.39f, 0.70f, 0.42f, 1f);

            var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleArea.transform.SetParent(sliderGo.transform, false);
            M1SceneAndPrefabBuilder.StretchFull(handleArea.GetComponent<RectTransform>());

            var handleGo = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handleGo.transform.SetParent(handleArea.transform, false);
            var handleRect = handleGo.GetComponent<RectTransform>();
            handleRect.sizeDelta = new Vector2(18f, 28f);
            var handleImg = handleGo.GetComponent<Image>();
            handleImg.color = new Color(0.95f, 0.87f, 0.68f, 1f);

            var slider = sliderGo.GetComponent<Slider>();
            slider.fillRect = fillRect;
            slider.handleRect = handleRect;
            slider.targetGraphic = handleImg;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;

            valueLabel = CreateLabelAt(rowGo.transform, "ValueLabel", "100%", new Vector2(224f, 0f), new Vector2(72f, 36f));
            valueLabel.alignment = TextAlignmentOptions.Right;
            return slider;
        }

        private static Toggle CreateToggleControl(Transform parent, string name, Vector2 anchoredPos)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Toggle));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = new Vector2(250f, 36f);

            var bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(go.transform, false);
            var bgRect = bg.GetComponent<RectTransform>();
            bgRect.anchorMin = new Vector2(0f, 0.5f);
            bgRect.anchorMax = new Vector2(0f, 0.5f);
            bgRect.pivot = new Vector2(0f, 0.5f);
            bgRect.anchoredPosition = Vector2.zero;
            bgRect.sizeDelta = new Vector2(30f, 30f);
            var bgImg = bg.GetComponent<Image>();
            bgImg.color = new Color(0.84f, 0.78f, 0.68f, 1f);

            var check = new GameObject("Checkmark", typeof(RectTransform), typeof(Image));
            check.transform.SetParent(bg.transform, false);
            var checkRect = check.GetComponent<RectTransform>();
            M1SceneAndPrefabBuilder.StretchFull(checkRect);
            checkRect.offsetMin = new Vector2(5f, 5f);
            checkRect.offsetMax = new Vector2(-5f, -5f);
            var checkImg = check.GetComponent<Image>();
            checkImg.color = new Color(0.24f, 0.58f, 0.30f, 1f);

            var labelGo = CreateLabelAt(go.transform, "Label", "Bật toàn màn hình", new Vector2(18f, 0f), new Vector2(190f, 30f));
            labelGo.fontSize = 16;

            var toggle = go.GetComponent<Toggle>();
            toggle.targetGraphic = bgImg;
            toggle.graphic = checkImg;
            toggle.isOn = false;
            return toggle;
        }
    }
}
