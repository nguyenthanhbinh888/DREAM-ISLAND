using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DreamIsland.Core;
using DreamIsland.Interaction;
using DreamIsland.Player;
using DreamIsland.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

namespace DreamIsland.Editor
{
    /// <summary>
    /// Idempotently creates M1 animations, prefabs, UI, and the Home Cove prototype Game.unity scene.
    /// </summary>
    public static class M1SceneAndPrefabBuilder
    {
        public const string PlayerSheetPath = "Assets/_DreamIsland/Art/Characters/spr_char_player_prototype.png";
        public const string SignpostSpritePath = "Assets/_DreamIsland/Art/Environment/spr_world_signpost_prototype.png";
        public const string TreeSpritePath = "Assets/_DreamIsland/Art/Environment/spr_world_tree_prototype.png";
        public const string CottageSpritePath = "Assets/_DreamIsland/Art/Environment/spr_world_cottage_prototype.png";
        public const string UiPanelSpritePath = "Assets/_DreamIsland/Art/UI/spr_ui_panel_prototype.png";
        public const string InputActionsPath = "Assets/_DreamIsland/Settings/DreamIslandInput.inputactions";

        private const string AnimFolder = "Assets/_DreamIsland/Animations/Player";
        private const string AnimatorControllerPath = AnimFolder + "/PlayerAnimator.controller";

        public const string PlayerPrefabPath = "Assets/_DreamIsland/Prefabs/Characters/Player.prefab";
        public const string SignpostPrefabPath = "Assets/_DreamIsland/Prefabs/World/Signpost.prefab";
        public const string TreePrefabPath = "Assets/_DreamIsland/Prefabs/World/TreeProp.prefab";
        public const string CottagePrefabPath = "Assets/_DreamIsland/Prefabs/World/CottageProp.prefab";
        public const string PromptPrefabPath = "Assets/_DreamIsland/Prefabs/UI/InteractionPrompt.prefab";
        public const string BannerPrefabPath = "Assets/_DreamIsland/Prefabs/UI/MessageBanner.prefab";
        public const string PausePrefabPath = "Assets/_DreamIsland/Prefabs/UI/PausePanel.prefab";

        [MenuItem("Tools/DreamIsland/Build/Build M1 Animations, Prefabs & Game Scene")]
        public static void ExecuteMenu()
        {
            BuildAll();
            Debug.Log("[M1SceneAndPrefabBuilder] Built M1 animations, prefabs, and Game.unity cleanly.");
        }

        public static void ExecuteCli()
        {
            try
            {
                BuildAll();
                Debug.Log("[M1SceneAndPrefabBuilder] CLI build succeeded.");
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

            AnimatorController controller = BuildPlayerAnimations();
            GameObject playerPrefab = BuildPlayerPrefab(controller);
            GameObject signpostPrefab = BuildSignpostPrefab();
            GameObject treePrefab = BuildTreePrefab();
            GameObject cottagePrefab = BuildCottagePrefab();
            GameObject promptPrefab = BuildInteractionPromptPrefab();
            GameObject bannerPrefab = BuildMessageBannerPrefab();
            GameObject pausePrefab = BuildPausePanelPrefab();

            BuildGameScene(
                playerPrefab,
                signpostPrefab,
                treePrefab,
                cottagePrefab,
                promptPrefab,
                bannerPrefab,
                pausePrefab);

            EnsureGameSceneInBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        internal static AnimatorController BuildPlayerAnimations()
        {
            Directory.CreateDirectory(AnimFolder);

            var spritesByName = AssetDatabase.LoadAllAssetsAtPath(PlayerSheetPath)
                .OfType<Sprite>()
                .ToDictionary(s => s.name, s => s);

            AnimationClip idleDown = CreateSpriteClip("Idle_Down", new[] { spritesByName["player_down_0"] }, 4f);
            AnimationClip idleUp = CreateSpriteClip("Idle_Up", new[] { spritesByName["player_up_0"] }, 4f);
            AnimationClip idleLeft = CreateSpriteClip("Idle_Left", new[] { spritesByName["player_left_0"] }, 4f);
            AnimationClip idleRight = CreateSpriteClip("Idle_Right", new[] { spritesByName["player_right_0"] }, 4f);

            AnimationClip walkDown = CreateSpriteClip("Walk_Down", LoadDirFrames(spritesByName, "down"), 8f);
            AnimationClip walkUp = CreateSpriteClip("Walk_Up", LoadDirFrames(spritesByName, "up"), 8f);
            AnimationClip walkLeft = CreateSpriteClip("Walk_Left", LoadDirFrames(spritesByName, "left"), 8f);
            AnimationClip walkRight = CreateSpriteClip("Walk_Right", LoadDirFrames(spritesByName, "right"), 8f);

            if (File.Exists(AnimatorControllerPath))
            {
                AssetDatabase.DeleteAsset(AnimatorControllerPath);
            }

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(AnimatorControllerPath);
            controller.AddParameter("MoveX", AnimatorControllerParameterType.Float);
            controller.AddParameter("MoveY", AnimatorControllerParameterType.Float);
            controller.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);

            AnimatorStateMachine rootSm = controller.layers[0].stateMachine;

            BlendTree idleTree = Create2DBlendTree("IdleBlend", controller, idleDown, idleUp, idleLeft, idleRight);
            AnimatorState idleState = rootSm.AddState("Idle");
            idleState.motion = idleTree;
            rootSm.defaultState = idleState;

            BlendTree walkTree = Create2DBlendTree("WalkBlend", controller, walkDown, walkUp, walkLeft, walkRight);
            AnimatorState walkState = rootSm.AddState("Walk");
            walkState.motion = walkTree;

            AnimatorStateTransition toWalk = idleState.AddTransition(walkState);
            toWalk.hasExitTime = false;
            toWalk.duration = 0f;
            toWalk.AddCondition(AnimatorConditionMode.If, 0f, "IsMoving");

            AnimatorStateTransition toIdle = walkState.AddTransition(idleState);
            toIdle.hasExitTime = false;
            toIdle.duration = 0f;
            toIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsMoving");

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        private static Sprite[] LoadDirFrames(Dictionary<string, Sprite> sprites, string dir)
        {
            return new[]
            {
                sprites[$"player_{dir}_0"],
                sprites[$"player_{dir}_1"],
                sprites[$"player_{dir}_2"],
                sprites[$"player_{dir}_3"]
            };
        }

        private static AnimationClip CreateSpriteClip(string clipName, Sprite[] frames, float fps)
        {
            string clipPath = $"{AnimFolder}/{clipName}.anim";
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, clipPath);
            }

            clip.frameRate = fps;
            var binding = new EditorCurveBinding
            {
                type = typeof(SpriteRenderer),
                path = string.Empty,
                propertyName = "m_Sprite"
            };

            var keyframes = new ObjectReferenceKeyframe[frames.Length];
            for (int i = 0; i < frames.Length; i++)
            {
                keyframes[i] = new ObjectReferenceKeyframe
                {
                    time = i / fps,
                    value = frames[i]
                };
            }

            AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        private static BlendTree Create2DBlendTree(
            string name,
            AnimatorController controller,
            AnimationClip down,
            AnimationClip up,
            AnimationClip left,
            AnimationClip right)
        {
            var tree = new BlendTree
            {
                name = name,
                blendType = BlendTreeType.SimpleDirectional2D,
                blendParameter = "MoveX",
                blendParameterY = "MoveY",
                useAutomaticThresholds = false
            };

            AssetDatabase.AddObjectToAsset(tree, controller);
            tree.AddChild(down, new Vector2(0f, -1f));
            tree.AddChild(up, new Vector2(0f, 1f));
            tree.AddChild(left, new Vector2(-1f, 0f));
            tree.AddChild(right, new Vector2(1f, 0f));
            return tree;
        }

        internal static GameObject BuildPlayerPrefab(AnimatorController controller)
        {
            EnsureParentDirectory(PlayerPrefabPath);

            var root = new GameObject("Player");
            root.tag = "Player";
            root.layer = LayerMask.NameToLayer("Player");

            var sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAllAssetsAtPath(PlayerSheetPath)
                .OfType<Sprite>()
                .First(s => s.name == "player_down_0");
            sr.sortingLayerName = "WorldActors";
            sr.sortingOrder = 0;

            var anim = root.AddComponent<Animator>();
            anim.runtimeAnimatorController = controller;

            var rb = root.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            var col = root.AddComponent<CapsuleCollider2D>();
            col.direction = CapsuleDirection2D.Horizontal;
            col.size = new Vector2(0.58f, 0.40f);
            col.offset = new Vector2(0f, 0.20f);

            var inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            var inputCtrl = root.AddComponent<PlayerInputController>();
            inputCtrl.SetInputActions(inputAsset);

            var motor = root.AddComponent<PlayerMotor2D>();
            var motorSer = new SerializedObject(motor);
            motorSer.FindProperty("m_InputController").objectReferenceValue = inputCtrl;
            motorSer.FindProperty("m_MoveSpeed").floatValue = 5f;
            motorSer.ApplyModifiedPropertiesWithoutUndo();

            var playerAnim = root.AddComponent<PlayerAnimator>();
            var animSer = new SerializedObject(playerAnim);
            animSer.FindProperty("m_Motor").objectReferenceValue = motor;
            animSer.ApplyModifiedPropertiesWithoutUndo();

            var interactor = root.AddComponent<PlayerInteractor>();
            var interSer = new SerializedObject(interactor);
            interSer.FindProperty("m_InteractRange").floatValue = 1.6f;
            interSer.FindProperty("m_InteractableLayerMask").intValue = LayerMask.GetMask("Interactable");
            interSer.FindProperty("m_ObstacleLayerMask").intValue = LayerMask.GetMask("Obstacles");
            interSer.FindProperty("m_Motor").objectReferenceValue = motor;
            interSer.FindProperty("m_InputController").objectReferenceValue = inputCtrl;
            interSer.ApplyModifiedPropertiesWithoutUndo();

            var toolCtrl = root.AddComponent<PlayerToolController>();
            var toolSer = new SerializedObject(toolCtrl);
            toolSer.FindProperty("m_ToolRange").floatValue = 1.75f;
            toolSer.FindProperty("m_ToolUseCooldown").floatValue = 0.20f;
            toolSer.FindProperty("m_TargetLayerMask").intValue = LayerMask.GetMask("Interactable");
            toolSer.FindProperty("m_ObstacleLayerMask").intValue = LayerMask.GetMask("Obstacles");
            toolSer.FindProperty("m_Motor").objectReferenceValue = motor;
            toolSer.FindProperty("m_InputController").objectReferenceValue = inputCtrl;
            toolSer.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        internal static GameObject BuildSignpostPrefab()
        {
            EnsureParentDirectory(SignpostPrefabPath);

            var root = new GameObject("Signpost");
            root.tag = "Interactable";
            root.layer = LayerMask.NameToLayer("Interactable");

            var sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SignpostSpritePath);
            sr.sortingLayerName = "WorldActors";

            var trigger = root.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(1.1f, 1.1f);
            trigger.offset = new Vector2(0f, 0.35f);

            var body = new GameObject("BodyCollider");
            body.transform.SetParent(root.transform, false);
            body.layer = LayerMask.NameToLayer("Obstacles");
            var bodyCol = body.AddComponent<BoxCollider2D>();
            bodyCol.isTrigger = false;
            bodyCol.size = new Vector2(0.55f, 0.30f);
            bodyCol.offset = new Vector2(0f, 0.15f);

            var signpost = root.AddComponent<SignpostInteractable>();
            signpost.Configure(
                "signpost_home_cove",
                "Đọc biển chỉ dẫn",
                "Chào mừng đến với Đảo Mơ! Dùng WASD để di chuyển, nhấn E để tương tác và Esc để tạm dừng.");

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, SignpostPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        internal static GameObject BuildTreePrefab()
        {
            EnsureParentDirectory(TreePrefabPath);

            var root = new GameObject("TreeProp");
            root.layer = LayerMask.NameToLayer("Obstacles");

            var sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(TreeSpritePath);
            sr.sortingLayerName = "WorldActors";

            var col = root.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.75f, 0.45f);
            col.offset = new Vector2(0f, 0.22f);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, TreePrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        internal static GameObject BuildCottagePrefab()
        {
            EnsureParentDirectory(CottagePrefabPath);

            var root = new GameObject("CottageProp");
            root.layer = LayerMask.NameToLayer("Obstacles");

            var sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(CottageSpritePath);
            sr.sortingLayerName = "WorldActors";

            var col = root.AddComponent<BoxCollider2D>();
            col.size = new Vector2(2.15f, 1.15f);
            col.offset = new Vector2(0f, 0.65f);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, CottagePrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        internal static GameObject BuildInteractionPromptPrefab()
        {
            EnsureParentDirectory(PromptPrefabPath);

            var root = new GameObject("InteractionPrompt", typeof(RectTransform));
            var rootRect = root.GetComponent<RectTransform>();
            rootRect.anchorMin = new Vector2(0.5f, 0f);
            rootRect.anchorMax = new Vector2(0.5f, 0f);
            rootRect.pivot = new Vector2(0.5f, 0f);
            rootRect.anchoredPosition = new Vector2(0f, 118f);
            rootRect.sizeDelta = new Vector2(460f, 52f);

            var panelGo = CreatePanelVisual(root.transform, "PromptBox", Vector2.zero, new Vector2(460f, 52f), true);
            TMP_Text label = CreateTmpText(panelGo.transform, "PromptLabel", "[E] Tương tác", 20, FontStyles.Bold);

            var ui = root.AddComponent<InteractionPromptUI>();
            ui.Configure(panelGo, label, null);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PromptPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        internal static GameObject BuildMessageBannerPrefab()
        {
            EnsureParentDirectory(BannerPrefabPath);

            var root = new GameObject("MessageBanner", typeof(RectTransform));
            var rootRect = root.GetComponent<RectTransform>();
            rootRect.anchorMin = new Vector2(0.5f, 1f);
            rootRect.anchorMax = new Vector2(0.5f, 1f);
            rootRect.pivot = new Vector2(0.5f, 1f);
            rootRect.anchoredPosition = new Vector2(0f, -28f);
            rootRect.sizeDelta = new Vector2(680f, 110f);

            var panelGo = CreatePanelVisual(root.transform, "BannerBox", Vector2.zero, new Vector2(680f, 110f), true);

            TMP_Text msgText = CreateTmpText(
                panelGo.transform,
                "MessageLabel",
                "Thông báo",
                22,
                FontStyles.Normal,
                new Vector2(24f, 16f),
                new Vector2(-96f, -16f));

            Button closeBtn = CreateButton(panelGo.transform, "CloseButton", "Đóng", new Vector2(80f, 38f),
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-18f, 0f));

            var ui = root.AddComponent<MessageBannerUI>();
            ui.Configure(panelGo, msgText, closeBtn, null);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, BannerPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        internal static GameObject BuildPausePanelPrefab()
        {
            EnsureParentDirectory(PausePrefabPath);

            var root = new GameObject("PausePanel", typeof(RectTransform));
            var rootRect = root.GetComponent<RectTransform>();
            StretchFull(rootRect);

            var overlay = new GameObject("Overlay", typeof(RectTransform), typeof(Image));
            overlay.transform.SetParent(root.transform, false);
            var overlayRect = overlay.GetComponent<RectTransform>();
            StretchFull(overlayRect);
            overlay.GetComponent<Image>().color = new Color(0.12f, 0.10f, 0.14f, 0.62f);

            var box = CreatePanelVisual(overlay.transform, "Window", Vector2.zero, new Vector2(440f, 390f), false);
            var boxRect = box.GetComponent<RectTransform>();
            boxRect.anchorMin = new Vector2(0.5f, 0.5f);
            boxRect.anchorMax = new Vector2(0.5f, 0.5f);
            boxRect.pivot = new Vector2(0.5f, 0.5f);
            boxRect.anchoredPosition = Vector2.zero;
            boxRect.sizeDelta = new Vector2(440f, 390f);

            CreateTmpText(
                box.transform,
                "TitleLabel",
                "TẠM DỪNG",
                32,
                FontStyles.Bold,
                new Vector2(20f, 290f),
                new Vector2(-20f, -18f));

            Button resumeBtn = CreateButton(
                box.transform,
                "ResumeButton",
                "Tiếp tục",
                new Vector2(280f, 48f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, 70f));

            Button saveBtn = CreateButton(
                box.transform,
                "SaveButton",
                "Lưu game",
                new Vector2(280f, 48f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, 8f));

            Button loadBtn = CreateButton(
                box.transform,
                "LoadButton",
                "Tải lại",
                new Vector2(280f, 48f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, -54f));

            Button quitBtn = CreateButton(
                box.transform,
                "QuitButton",
                "Thoát game",
                new Vector2(280f, 48f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, -116f));

            var ui = root.AddComponent<PausePanelUI>();
            ui.Configure(overlay, resumeBtn, saveBtn, loadBtn, quitBtn);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PausePrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        internal static GameObject CreatePanelVisual(Transform parent, string name, Vector2 anchoredPos, Vector2 size, bool stretchToParent)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            if (stretchToParent)
            {
                StretchFull(rect);
            }
            else
            {
                rect.anchoredPosition = anchoredPos;
                rect.sizeDelta = size;
            }

            var img = go.GetComponent<Image>();
            img.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(UiPanelSpritePath);
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            return go;
        }

        internal static TMP_Text CreateTmpText(
            Transform parent,
            string name,
            string text,
            int fontSize,
            FontStyles style,
            Vector2? offsetMin = null,
            Vector2? offsetMax = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            StretchFull(rect);
            rect.offsetMin = offsetMin ?? new Vector2(14f, 6f);
            rect.offsetMax = offsetMax ?? new Vector2(-14f, -6f);

            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(DreamIslandProjectSetup.RegularFontAssetPath);
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = new Color(0.23f, 0.17f, 0.14f, 1f); // #3B2B23 cozy dark brown
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            return tmp;
        }

        internal static Button CreateButton(
            Transform parent,
            string name,
            string label,
            Vector2 size,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 anchoredPos)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(anchorMax.x, anchorMax.y);
            rect.sizeDelta = size;
            rect.anchoredPosition = anchoredPos;

            var img = go.GetComponent<Image>();
            img.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(UiPanelSpritePath);
            img.type = Image.Type.Sliced;
            img.color = new Color(0.95f, 0.87f, 0.68f, 1f);

            var btn = go.GetComponent<Button>();
            ColorBlock colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.96f, 0.82f, 1f);
            colors.pressedColor = new Color(0.86f, 0.78f, 0.60f, 1f);
            btn.colors = colors;

            CreateTmpText(go.transform, "Label", label, 20, FontStyles.Bold, new Vector2(8f, 4f), new Vector2(-8f, -4f));
            return btn;
        }

        internal readonly struct BaseGameSceneRefs
        {
            public readonly Scene Scene;
            public readonly GameBootstrapper Bootstrapper;
            public readonly Transform CanvasTransform;
            public readonly PlayerToolController ToolController;
            public readonly GameObject PausePanel;

            public BaseGameSceneRefs(
                Scene scene,
                GameBootstrapper bootstrapper,
                Transform canvasTransform,
                PlayerToolController toolController,
                GameObject pausePanel)
            {
                Scene = scene;
                Bootstrapper = bootstrapper;
                CanvasTransform = canvasTransform;
                ToolController = toolController;
                PausePanel = pausePanel;
            }
        }

        private static void BuildGameScene(
            GameObject playerPrefab,
            GameObject signpostPrefab,
            GameObject treePrefab,
            GameObject cottagePrefab,
            GameObject promptPrefab,
            GameObject bannerPrefab,
            GameObject pausePrefab)
        {
            BaseGameSceneRefs refs = BuildBaseGameScene(
                playerPrefab,
                signpostPrefab,
                treePrefab,
                cottagePrefab,
                promptPrefab,
                bannerPrefab,
                pausePrefab);

            EditorSceneManager.SaveScene(refs.Scene, DreamIslandValidator.GameScenePath);
        }

        internal static BaseGameSceneRefs BuildBaseGameScene(
            GameObject playerPrefab,
            GameObject signpostPrefab,
            GameObject treePrefab,
            GameObject cottagePrefab,
            GameObject promptPrefab,
            GameObject bannerPrefab,
            GameObject pausePrefab)
        {
            EnsureParentDirectory(DreamIslandValidator.GameScenePath);
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Tilemap World
            var gridGo = new GameObject("Grid", typeof(Grid));
            Tilemap waterMap = CreateTilemapLayer(gridGo.transform, "Water", "Water", 0, "Obstacles", withCollider: true);
            Tilemap groundMap = CreateTilemapLayer(gridGo.transform, "Ground", "Ground", 0, "Default", withCollider: false);
            Tilemap detailMap = CreateTilemapLayer(gridGo.transform, "GroundDetail", "GroundDetail", 0, "Default", withCollider: false);
            Tilemap obstacleMap = CreateTilemapLayer(gridGo.transform, "Obstacles", "WorldActors", -5, "Obstacles", withCollider: true);

            PopulateHomeCoveTilemaps(waterMap, groundMap, detailMap, obstacleMap);
            RebuildTilemapColliders(waterMap, obstacleMap);

            // 2. Island Bounds
            var boundsGo = new GameObject("IslandBounds", typeof(IslandBounds2D));
            boundsGo.tag = "IslandBounds";
            var bounds2D = boundsGo.GetComponent<IslandBounds2D>();
            bounds2D.Configure(Vector2.zero, new Vector2(28f, 20f));

            // 3. Global Light 2D (illuminates all sorting layers)
            var lightGo = new GameObject("Global Light 2D", typeof(Light2D));
            var light2D = lightGo.GetComponent<Light2D>();
            light2D.lightType = Light2D.LightType.Global;
            light2D.color = new Color(1f, 0.98f, 0.94f, 1f);
            light2D.intensity = 1f;
            var lightSer = new SerializedObject(light2D);
            var applyLayersProp = lightSer.FindProperty("m_ApplyToSortingLayers");
            int[] allSortingLayerIds = SortingLayer.layers.Select(l => l.id).ToArray();
            applyLayersProp.arraySize = allSortingLayerIds.Length;
            for (int i = 0; i < allSortingLayerIds.Length; i++)
            {
                applyLayersProp.GetArrayElementAtIndex(i).intValue = allSortingLayerIds[i];
            }
            lightSer.ApplyModifiedPropertiesWithoutUndo();

            // 4. World Props
            var propsRoot = new GameObject("WorldProps");
            InstantiateProp(cottagePrefab, propsRoot.transform, "Cottage", new Vector3(0f, 3.6f, 0f));
            InstantiateProp(treePrefab, propsRoot.transform, "Tree_NW", new Vector3(-6.0f, 3.5f, 0f));
            InstantiateProp(treePrefab, propsRoot.transform, "Tree_SW", new Vector3(-7.5f, -2.5f, 0f));
            InstantiateProp(treePrefab, propsRoot.transform, "Tree_NE", new Vector3(6.5f, 3.0f, 0f));
            InstantiateProp(treePrefab, propsRoot.transform, "Tree_SE", new Vector3(7.5f, -2.0f, 0f));
            InstantiateProp(signpostPrefab, propsRoot.transform, "Signpost", new Vector3(2.2f, -1.0f, 0f));

            // 5. Player
            var playerGo = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            playerGo.name = "Player";
            playerGo.transform.position = new Vector3(0f, -1.0f, 0f);
            var inputCtrl = playerGo.GetComponent<PlayerInputController>();
            var motor = playerGo.GetComponent<PlayerMotor2D>();
            var interactor = playerGo.GetComponent<PlayerInteractor>();
            var toolCtrl = playerGo.GetComponent<PlayerToolController>();

            // 6. Main Camera
            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(UniversalAdditionalCameraData), typeof(CameraFollow2D));
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, -1.0f, -10f);
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.5f;
            cam.backgroundColor = new Color(0.20f, 0.49f, 0.64f, 1f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            var camFollow = camGo.GetComponent<CameraFollow2D>();
            camFollow.Configure(playerGo.transform, bounds2D);

            // 7. HUD Canvas & Panels
            var canvasGo = new GameObject("HUDCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var promptGo = (GameObject)PrefabUtility.InstantiatePrefab(promptPrefab, canvasGo.transform);
            var promptUi = promptGo.GetComponent<InteractionPromptUI>();
            BindInteractorField(promptUi, interactor);

            var bannerGo = (GameObject)PrefabUtility.InstantiatePrefab(bannerPrefab, canvasGo.transform);
            var bannerUi = bannerGo.GetComponent<MessageBannerUI>();
            BindInteractorField(bannerUi, interactor);

            var pauseGo = (GameObject)PrefabUtility.InstantiatePrefab(pausePrefab, canvasGo.transform);
            var pauseUi = pauseGo.GetComponent<PausePanelUI>();

            // 8. EventSystem with persistent InputActionReferences
            var eventGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            ConfigureEventSystemModule(eventGo.GetComponent<InputSystemUIInputModule>());

            // 9. GameBootstrapper
            var bootstrapGo = new GameObject("GameBootstrapper", typeof(GameBootstrapper));
            var bootstrapper = bootstrapGo.GetComponent<GameBootstrapper>();
            bootstrapper.ConfigureReferences(inputCtrl, motor, interactor, camFollow, bounds2D, promptUi, bannerUi, pauseUi);

            return new BaseGameSceneRefs(scene, bootstrapper, canvasGo.transform, toolCtrl, pauseGo);
        }

        private static Tilemap CreateTilemapLayer(
            Transform parent,
            string name,
            string sortingLayerName,
            int sortingOrder,
            string physicsLayerName,
            bool withCollider)
        {
            var go = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
            go.transform.SetParent(parent, false);
            go.layer = LayerMask.NameToLayer(physicsLayerName);

            var renderer = go.GetComponent<TilemapRenderer>();
            renderer.sortingLayerName = sortingLayerName;
            renderer.sortingOrder = sortingOrder;

            if (withCollider)
            {
                var rb = go.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Static;

                var tileCol = go.AddComponent<TilemapCollider2D>();
                tileCol.compositeOperation = Collider2D.CompositeOperation.Merge;

                var compCol = go.AddComponent<CompositeCollider2D>();
                compCol.geometryType = CompositeCollider2D.GeometryType.Polygons;
                compCol.generationType = CompositeCollider2D.GenerationType.Synchronous;
            }

            return go.GetComponent<Tilemap>();
        }

        private static void RebuildTilemapColliders(params Tilemap[] tilemaps)
        {
            foreach (Tilemap tm in tilemaps)
            {
                if (tm == null)
                {
                    continue;
                }

                tm.RefreshAllTiles();
                var tileCol = tm.GetComponent<TilemapCollider2D>();
                if (tileCol != null)
                {
                    tileCol.ProcessTilemapChanges();
                }

                var compCol = tm.GetComponent<CompositeCollider2D>();
                if (compCol != null)
                {
                    compCol.GenerateGeometry();
                }
            }

            Physics2D.SyncTransforms();
        }

        private static void PopulateHomeCoveTilemaps(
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
            Tile woodDeck = LoadTile("tile_wood_deck");
            Tile fence = LoadTile("tile_fence");
            Tile rock = LoadTile("tile_rock");
            Tile bush = LoadTile("tile_bush");
            Tile pebbles = LoadTile("tile_pebbles");

            // Bounds [-14..13] x [-10..9]
            for (int y = -10; y <= 9; y++)
            {
                for (int x = -14; x <= 13; x++)
                {
                    var pos = new Vector3Int(x, y, 0);

                    bool isIslandCore = x >= -10 && x <= 9 && y >= -6 && y <= 6;
                    bool isShoreRing = !isIslandCore && x >= -11 && x <= 10 && y >= -7 && y <= 7;

                    if (isIslandCore)
                    {
                        bool isBeachBottom = y <= -5;
                        groundMap.SetTile(pos, isBeachBottom ? sand : grass);
                    }
                    else if (isShoreRing)
                    {
                        // Southern dock opening x = 0..1, y = -7..-6 is walkable wood deck over shallow water
                        if ((x == 0 || x == 1) && y == -7)
                        {
                            groundMap.SetTile(pos, woodDeck);
                        }
                        else
                        {
                            waterMap.SetTile(pos, shallowWater);
                        }
                    }
                    else
                    {
                        waterMap.SetTile(pos, deepWater);
                    }
                }
            }

            // Dirt path from Cottage door (0,2) down to dock (0,-6) and right toward Signpost (2,-1)
            for (int y = -5; y <= 2; y++)
            {
                groundMap.SetTile(new Vector3Int(0, y, 0), dirtPath);
            }
            for (int x = 1; x <= 5; x++)
            {
                groundMap.SetTile(new Vector3Int(x, -1, 0), dirtPath);
            }

            // Wooden dock extending over beach
            groundMap.SetTile(new Vector3Int(0, -6, 0), woodDeck);
            groundMap.SetTile(new Vector3Int(1, -6, 0), woodDeck);

            // Ground detail flowers & pebbles
            Vector3Int[] flowerCoords =
            {
                new Vector3Int(-4, 1, 0), new Vector3Int(-3, -2, 0),
                new Vector3Int(4, 2, 0), new Vector3Int(5, -3, 0),
                new Vector3Int(-8, 4, 0), new Vector3Int(7, 4, 0)
            };
            foreach (var c in flowerCoords) detailMap.SetTile(c, flowers);

            detailMap.SetTile(new Vector3Int(1, 0, 0), pebbles);
            detailMap.SetTile(new Vector3Int(-1, -3, 0), pebbles);

            // Perimeter obstacles (never blocking spawn (0,-1) or signpost (2,-1) or dock)
            Vector3Int[] rocks =
            {
                new Vector3Int(-10, 6, 0), new Vector3Int(-9, 6, 0),
                new Vector3Int(9, 6, 0), new Vector3Int(8, 6, 0),
                new Vector3Int(-10, -4, 0), new Vector3Int(9, -4, 0)
            };
            foreach (var r in rocks) obstacleMap.SetTile(r, rock);

            Vector3Int[] bushes =
            {
                new Vector3Int(-8, 6, 0), new Vector3Int(-7, 6, 0),
                new Vector3Int(7, 6, 0), new Vector3Int(6, 6, 0),
                new Vector3Int(-4, 4, 0), new Vector3Int(4, 4, 0)
            };
            foreach (var b in bushes) obstacleMap.SetTile(b, bush);

            for (int x = -5; x <= -2; x++) obstacleMap.SetTile(new Vector3Int(x, -4, 0), fence);
            for (int x = 3; x <= 6; x++) obstacleMap.SetTile(new Vector3Int(x, -4, 0), fence);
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

        private static GameObject InstantiateProp(GameObject prefab, Transform parent, string name, Vector3 position)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.name = name;
            instance.transform.position = position;
            return instance;
        }

        private static void BindInteractorField(Component uiComponent, PlayerInteractor interactor)
        {
            var serialized = new SerializedObject(uiComponent);
            serialized.FindProperty("m_Interactor").objectReferenceValue = interactor;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void ConfigureEventSystemModule(InputSystemUIInputModule uiModule)
        {
            var inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            var refs = new Dictionary<string, InputActionReference>();
            foreach (var r in AssetDatabase.LoadAllAssetsAtPath(InputActionsPath).OfType<InputActionReference>())
            {
                if (r != null && r.action != null && r.action.actionMap != null)
                {
                    refs[$"{r.action.actionMap.name}/{r.action.name}"] = r;
                }
            }

            var ser = new SerializedObject(uiModule);
            ser.FindProperty("m_ActionsAsset").objectReferenceValue = inputAsset;
            AssignRef(ser, "m_PointAction", refs, "UI/Point");
            AssignRef(ser, "m_MoveAction", refs, "UI/Navigate");
            AssignRef(ser, "m_SubmitAction", refs, "UI/Submit");
            AssignRef(ser, "m_CancelAction", refs, "UI/Cancel");
            AssignRef(ser, "m_LeftClickAction", refs, "UI/Click");
            AssignRef(ser, "m_RightClickAction", refs, "UI/RightClick");
            AssignRef(ser, "m_MiddleClickAction", refs, "UI/MiddleClick");
            AssignRef(ser, "m_ScrollWheelAction", refs, "UI/ScrollWheel");
            AssignRef(ser, "m_TrackedDevicePositionAction", refs, "UI/TrackedDevicePosition");
            AssignRef(ser, "m_TrackedDeviceOrientationAction", refs, "UI/TrackedDeviceOrientation");
            ser.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AssignRef(
            SerializedObject ser,
            string propName,
            Dictionary<string, InputActionReference> refs,
            string actionKey)
        {
            var prop = ser.FindProperty(propName);
            if (prop != null && refs.TryGetValue(actionKey, out var actionRef))
            {
                prop.objectReferenceValue = actionRef;
            }
        }

        internal static void EnsureGameSceneInBuildSettings()
        {
            var list = new List<EditorBuildSettingsScene>();
            if (!EditorBuildSettings.scenes.Any(s => s.path == DreamIslandValidator.GameScenePath))
            {
                list.Add(new EditorBuildSettingsScene(DreamIslandValidator.GameScenePath, true));
            }

            foreach (var existing in EditorBuildSettings.scenes)
            {
                if (existing.path == DreamIslandValidator.GameScenePath)
                {
                    list.Add(new EditorBuildSettingsScene(existing.path, true));
                }
                else
                {
                    list.Add(existing);
                }
            }

            EditorBuildSettings.scenes = list.ToArray();
        }

        internal static void EnsureParentDirectory(string assetPath)
        {
            string dir = Path.GetDirectoryName(assetPath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }
        }

        internal static void StretchFull(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
