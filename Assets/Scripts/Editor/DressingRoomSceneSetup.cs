using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DressingRoom.Editor
{
    /// <summary>
    /// Configures MainRoom.unity with the male avatar podium anchor, camera framing,
    /// New Input System EventSystem, and the 3-button side dressing-room UI.
    /// </summary>
    public static class DressingRoomSceneSetup
    {
        private const string MainRoomScenePath = "Assets/Scenes/MainRoom.unity";
        private const string AnimatorControllerPath =
            "Packages/com.genies.avatar-sdk.client/Internal/Avatars/Runtime/Assets/CommonAnimations/GeniesAvatarAnimator.controller";
        private const string GeniesInputActionsPath =
            "Assets/ThirdParty/Genies Starter Assets/Sample Starter Scenes/Common/InputActions/InputActions_GeniesInput.inputactions";
        private const string FallbackInputActionsPath = "Assets/Config/Input/InputSystem_Actions.inputactions";
        private const string CardSpritePath =
            "Assets/ThirdParty/Genies Starter Assets/Sample Starter Scenes/Common/Art/UI Elements/ui40_card_bg_white.png";
        private const string ButtonSpritePath =
            "Assets/ThirdParty/Genies Starter Assets/Sample Starter Scenes/Common/Art/UI Elements/ui40_button_primary_white.png";
        private const string TmpFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        [MenuItem("Tools/Dressing Room/Setup MainRoom Scene")]
        public static void ApplySetupAndSave()
        {
            Scene scene = EditorSceneManager.OpenScene(MainRoomScenePath, OpenSceneMode.Single);

            // Clean up any prior generated dressing-room objects so repeated runs stay tidy.
            DestroyIfExists("DressingRoomManager");
            DestroyIfExists("PodiumAvatarAnchor");
            DestroyIfExists("DressingRoomCanvas");
            DestroyIfExists("EventSystem");

            // Frame Main Camera cleanly on the podium, male avatar, and mirror.
            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.transform.SetPositionAndRotation(new Vector3(0f, 1.9f, -4.5f), Quaternion.Euler(6f, 0f, 0f));
                mainCam.fieldOfView = 55f;
            }

            // Locate podium top surface (Ring_02 sits atop Podium_Top at y = 0.42).
            GameObject ring02Go = GameObject.Find("Ring_02");
            Renderer podiumSurfaceRenderer = ring02Go != null ? ring02Go.GetComponent<Renderer>() : null;
            float podiumTopY = podiumSurfaceRenderer != null ? podiumSurfaceRenderer.bounds.max.y : 0.42f;

            // Create avatar anchor centered on podium facing the camera (-Z).
            var anchorGo = new GameObject("PodiumAvatarAnchor");
            GameObject centrePodium = GameObject.Find("Centre_Podium");
            if (centrePodium != null)
            {
                anchorGo.transform.SetParent(centrePodium.transform, worldPositionStays: false);
            }
            anchorGo.transform.position = new Vector3(0f, podiumTopY, 0f);
            anchorGo.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            // Create manager GameObject.
            var managerGo = new GameObject("DressingRoomManager");
            var avatarController = managerGo.AddComponent<DressingRoomAvatarController>();

            RuntimeAnimatorController animController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(AnimatorControllerPath);

            var controllerSo = new SerializedObject(avatarController);
            controllerSo.FindProperty("_avatarAnchor").objectReferenceValue = anchorGo.transform;
            controllerSo.FindProperty("_podiumSurfaceRenderer").objectReferenceValue = podiumSurfaceRenderer;
            controllerSo.FindProperty("_animatorController").objectReferenceValue = animController;
            controllerSo.FindProperty("_fallbackPodiumTopY").floatValue = podiumTopY;
            controllerSo.ApplyModifiedPropertiesWithoutUndo();

            // Create EventSystem configured for Unity's New Input System.
            CreateEventSystem();

            // Create side panel UI with the 3 required buttons.
            CreateSidePanelUI(avatarController);

            // Ensure MainRoom is first and enabled in Build Settings.
            ConfigureBuildSettings();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, MainRoomScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[DressingRoomSceneSetup] MainRoom.unity configured and saved cleanly.");
        }

        private static void CreateEventSystem()
        {
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            var uiModule = esGo.AddComponent<InputSystemUIInputModule>();

            var actionsAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(GeniesInputActionsPath)
                ?? AssetDatabase.LoadAssetAtPath<InputActionAsset>(FallbackInputActionsPath);
            if (actionsAsset != null)
            {
                uiModule.actionsAsset = actionsAsset;
                uiModule.point = InputActionReference.Create(actionsAsset.FindAction("UI/Point"));
                uiModule.leftClick = InputActionReference.Create(actionsAsset.FindAction("UI/Click"));
                uiModule.middleClick = InputActionReference.Create(actionsAsset.FindAction("UI/MiddleClick"));
                uiModule.rightClick = InputActionReference.Create(actionsAsset.FindAction("UI/RightClick"));
                uiModule.scrollWheel = InputActionReference.Create(actionsAsset.FindAction("UI/ScrollWheel"));
                uiModule.move = InputActionReference.Create(actionsAsset.FindAction("UI/Navigate"));
                uiModule.submit = InputActionReference.Create(actionsAsset.FindAction("UI/Submit"));
                uiModule.cancel = InputActionReference.Create(actionsAsset.FindAction("UI/Cancel"));
            }
        }

        private static void CreateSidePanelUI(DressingRoomAvatarController avatarController)
        {
            TMP_FontAsset fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpFontPath);
            Sprite fallbackSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            Sprite cardSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CardSpritePath) ?? fallbackSprite;
            Sprite buttonSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ButtonSpritePath) ?? fallbackSprite;

            var canvasGo = new GameObject("DressingRoomCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();
            var uiComponent = canvasGo.AddComponent<DressingRoomUI>();

            // Luxury dark-charcoal side panel anchored on the right edge.
            var panelGo = new GameObject("SideControlPanel");
            panelGo.transform.SetParent(canvasGo.transform, false);
            var panelRect = panelGo.AddComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(1f, 0.5f);
            panelRect.anchorMax = new Vector2(1f, 0.5f);
            panelRect.pivot = new Vector2(1f, 0.5f);
            panelRect.anchoredPosition = new Vector2(-44f, 0f);
            panelRect.sizeDelta = new Vector2(360f, 470f);

            var panelImage = panelGo.AddComponent<Image>();
            panelImage.sprite = cardSprite;
            panelImage.type = Image.Type.Sliced;
            panelImage.color = new Color(0.08f, 0.08f, 0.10f, 0.88f);

            var layout = panelGo.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(24, 24, 26, 24);
            layout.spacing = 16f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            // Header title
            CreateLabel("HeaderText", panelGo.transform, fontAsset, "VIRTUAL FIT STUDIO", 24f, FontStyles.Bold,
                new Color(0.88f, 0.74f, 0.42f, 1f), 34f);

            // Status readouts
            TMP_Text outfitStatusText = CreateLabel("OutfitStatusText", panelGo.transform, fontAsset,
                "Outfit 1/4: Urban Jacket", 19f, FontStyles.Bold, Color.white, 30f);

            TMP_Text sizeStatusText = CreateLabel("SizeStatusText", panelGo.transform, fontAsset,
                "Current Size: S", 18f, FontStyles.Normal, new Color(0.82f, 0.84f, 0.88f, 1f), 28f);

            // Three side buttons
            var prevBtn = CreateButton("PrevOutfitButton", panelGo.transform, buttonSprite, fontAsset,
                "<  Prev Outfit", new Color(0.20f, 0.22f, 0.27f, 1f), Color.white, 62f, out _);

            var nextBtn = CreateButton("NextOutfitButton", panelGo.transform, buttonSprite, fontAsset,
                "Next Outfit  >", new Color(0.20f, 0.22f, 0.27f, 1f), Color.white, 62f, out _);

            var sizeBtn = CreateButton("IncreaseSizeButton", panelGo.transform, buttonSprite, fontAsset,
                "Size +1 (S -> M)", new Color(0.76f, 0.60f, 0.24f, 1f), new Color(0.08f, 0.08f, 0.10f, 1f), 66f,
                out TMP_Text sizeBtnLabel);

            // Footer status
            TMP_Text loadingStatusText = CreateLabel("LoadingStatusText", panelGo.transform, fontAsset,
                "Loading male avatar...", 15f, FontStyles.Italic, new Color(0.70f, 0.72f, 0.76f, 1f), 26f);

            var uiSo = new SerializedObject(uiComponent);
            uiSo.FindProperty("_avatarController").objectReferenceValue = avatarController;
            uiSo.FindProperty("_previousOutfitButton").objectReferenceValue = prevBtn;
            uiSo.FindProperty("_nextOutfitButton").objectReferenceValue = nextBtn;
            uiSo.FindProperty("_increaseSizeButton").objectReferenceValue = sizeBtn;
            uiSo.FindProperty("_outfitStatusText").objectReferenceValue = outfitStatusText;
            uiSo.FindProperty("_sizeStatusText").objectReferenceValue = sizeStatusText;
            uiSo.FindProperty("_increaseSizeButtonLabel").objectReferenceValue = sizeBtnLabel;
            uiSo.FindProperty("_loadingStatusText").objectReferenceValue = loadingStatusText;
            uiSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static TMP_Text CreateLabel(
            string name,
            Transform parent,
            TMP_FontAsset fontAsset,
            string text,
            float fontSize,
            FontStyles fontStyle,
            Color color,
            float height)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(0f, height);

            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (fontAsset != null)
            {
                tmp.font = fontAsset;
            }
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = fontStyle;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            return tmp;
        }

        private static Button CreateButton(
            string name,
            Transform parent,
            Sprite sprite,
            TMP_FontAsset fontAsset,
            string labelText,
            Color backgroundColor,
            Color textColor,
            float height,
            out TMP_Text label)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(0f, height);

            var image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.color = backgroundColor;

            var button = go.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.65f);
            button.colors = colors;

            var labelGo = new GameObject("Label");
            labelGo.transform.SetParent(go.transform, false);
            var labelRect = labelGo.AddComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(12f, 4f);
            labelRect.offsetMax = new Vector2(-12f, -4f);

            label = labelGo.AddComponent<TextMeshProUGUI>();
            if (fontAsset != null)
            {
                label.font = fontAsset;
            }
            label.text = labelText;
            label.fontSize = 20f;
            label.fontStyle = FontStyles.Bold;
            label.color = textColor;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;

            return button;
        }

        private static void ConfigureBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(MainRoomScenePath, true)
            };
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void DestroyIfExists(string objectName)
        {
            GameObject existing = GameObject.Find(objectName);
            if (existing != null)
            {
                Object.DestroyImmediate(existing);
            }
        }
    }
}
