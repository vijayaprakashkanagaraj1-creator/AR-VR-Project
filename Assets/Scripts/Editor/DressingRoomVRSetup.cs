using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.UI;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;
using UnityEngine.XR.OpenXR.Features.Interactions;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;

namespace DressingRoom.Editor
{
    /// <summary>
    /// Automates full VR conversion of the Virtual Fit Dressing Room:
    /// OpenXR + Meta Quest configuration, Android Quest settings, XR Origin camera rig replacement,
    /// World Space UI conversion, Teleportation, and VR ray/turntable interaction.
    /// </summary>
    public static class DressingRoomVRSetup
    {
        private const string MainRoomScenePath = "Assets/Scenes/MainRoom.unity";
        private const string XrOriginPrefabPath = "Assets/ThirdParty/XRI Starter Assets/Prefabs/XR Origin (XR Rig).prefab";
        private const string XriActionsAssetPath = "Assets/ThirdParty/XRI Starter Assets/XRI Default Input Actions.inputactions";

        [MenuItem("Tools/Dressing Room/Setup VR (OpenXR + Quest + Scene)")]
        public static void RunFullVRSetup()
        {
            ConfigureXRManagementAndOpenXR();
            ConfigureAndroidPlayerSettings();
            ConvertMainRoomToVR();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[DressingRoomVR] Full VR setup completed cleanly.");
        }

        private static void ConfigureXRManagementAndOpenXR()
        {
            const string xrDir = "Assets/XR";
            const string generalSettingsPath = xrDir + "/XRGeneralSettingsPerBuildTarget.asset";

            if (!AssetDatabase.IsValidFolder(xrDir))
            {
                AssetDatabase.CreateFolder("Assets", "XR");
            }

            XRGeneralSettingsPerBuildTarget perBuildTarget = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(generalSettingsPath);
            if (perBuildTarget == null)
            {
                string[] guids = AssetDatabase.FindAssets("t:XRGeneralSettingsPerBuildTarget");
                if (guids != null && guids.Length > 0)
                {
                    perBuildTarget = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(
                        AssetDatabase.GUIDToAssetPath(guids[0]));
                }
            }

            if (perBuildTarget == null)
            {
                perBuildTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(perBuildTarget, generalSettingsPath);
            }

            EditorBuildSettings.AddConfigObject(XRGeneralSettings.settingsKey, perBuildTarget, true);

            ConfigurePlatformXR(perBuildTarget, BuildTargetGroup.Standalone);
            ConfigurePlatformXR(perBuildTarget, BuildTargetGroup.Android);

            EditorUtility.SetDirty(perBuildTarget);
            AssetDatabase.SaveAssets();
        }

        private static void ConfigurePlatformXR(XRGeneralSettingsPerBuildTarget perBuildTarget, BuildTargetGroup targetGroup)
        {
            if (!perBuildTarget.HasSettingsForBuildTarget(targetGroup))
            {
                perBuildTarget.CreateDefaultSettingsForBuildTarget(targetGroup);
            }

            if (!perBuildTarget.HasManagerSettingsForBuildTarget(targetGroup))
            {
                perBuildTarget.CreateDefaultManagerSettingsForBuildTarget(targetGroup);
            }

            XRGeneralSettings generalSettings = perBuildTarget.SettingsForBuildTarget(targetGroup);
            if (generalSettings == null)
            {
                return;
            }

            generalSettings.InitManagerOnStart = true;

            if (generalSettings.Manager != null)
            {
                bool hasOpenXr = generalSettings.Manager.activeLoaders != null &&
                                 generalSettings.Manager.activeLoaders.Any(l => l is OpenXRLoader);
                if (!hasOpenXr)
                {
                    XRPackageMetadataStore.AssignLoader(
                        generalSettings.Manager,
                        typeof(OpenXRLoader).FullName,
                        targetGroup);
                }

                EditorUtility.SetDirty(generalSettings.Manager);
            }

            EditorUtility.SetDirty(generalSettings);

            FeatureHelpers.RefreshFeatures(targetGroup);
            OpenXRSettings openXrSettings = OpenXRSettings.GetSettingsForBuildTargetGroup(targetGroup);
            if (openXrSettings != null)
            {
                openXrSettings.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced;

                EnableFeature<OculusTouchControllerProfile>(openXrSettings);
                EnableFeature<MetaQuestTouchPlusControllerProfile>(openXrSettings);
                EnableFeature<MetaQuestTouchProControllerProfile>(openXrSettings);

                if (targetGroup == BuildTargetGroup.Android)
                {
                    EnableFeature<MetaQuestFeature>(openXrSettings);
                }

                EditorUtility.SetDirty(openXrSettings);
            }
        }

        private static void EnableFeature<T>(OpenXRSettings settings) where T : OpenXRFeature
        {
            T feature = settings.GetFeature<T>();
            if (feature != null)
            {
                feature.enabled = true;
                EditorUtility.SetDirty(feature);
            }
        }

        private static void ConfigureAndroidPlayerSettings()
        {
            PlayerSettings.productName = "Virtual Fit Dressing Room VR";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.VirtualFit.DressingRoomVR");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            if (PlayerSettings.Android.minSdkVersion < AndroidSdkVersions.AndroidApiLevel29)
            {
                PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
            }

            PlayerSettings.colorSpace = ColorSpace.Linear;
        }

        private static void ConvertMainRoomToVR()
        {
            var scene = EditorSceneManager.OpenScene(MainRoomScenePath, OpenSceneMode.Single);

            // 1. Remove old flat-screen Main Camera(s) outside XR Origin
            foreach (GameObject camGo in GameObject.FindGameObjectsWithTag("MainCamera"))
            {
                if (camGo.GetComponentInParent<XROrigin>() == null)
                {
                    UnityEngine.Object.DestroyImmediate(camGo);
                }
            }

            GameObject leftoverMainCam = GameObject.Find("Main Camera");
            if (leftoverMainCam != null && leftoverMainCam.GetComponentInParent<XROrigin>() == null)
            {
                UnityEngine.Object.DestroyImmediate(leftoverMainCam);
            }

            // 2. Ensure XRInteractionManager exists
            XRInteractionManager interactionManager = UnityEngine.Object.FindFirstObjectByType<XRInteractionManager>();
            if (interactionManager == null)
            {
                var mgrGo = new GameObject("XR Interaction Manager");
                interactionManager = mgrGo.AddComponent<XRInteractionManager>();
            }

            // 3. Instantiate or update XR Origin (XR Rig) facing the center podium
            XROrigin existingOrigin = UnityEngine.Object.FindFirstObjectByType<XROrigin>();
            if (existingOrigin == null)
            {
                GameObject rigPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(XrOriginPrefabPath);
                if (rigPrefab == null)
                {
                    throw new FileNotFoundException($"Missing XR Origin prefab at {XrOriginPrefabPath}");
                }

                GameObject rigInstance = (GameObject)PrefabUtility.InstantiatePrefab(rigPrefab, scene);
                rigInstance.name = "XR Origin (XR Rig)";
                existingOrigin = rigInstance.GetComponent<XROrigin>();
            }

            existingOrigin.transform.SetPositionAndRotation(new Vector3(0f, 0f, -2.35f), Quaternion.identity);
            existingOrigin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
            existingOrigin.CameraYOffset = 1.6f;

            InputActionAsset xriActions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(XriActionsAssetPath);
            if (xriActions != null)
            {
                foreach (InputActionManager iam in existingOrigin.GetComponentsInChildren<InputActionManager>(true))
                {
                    iam.actionAssets = new List<InputActionAsset> { xriActions };
                    EditorUtility.SetDirty(iam);
                }
            }

            Camera xrCamera = existingOrigin.Camera;
            if (xrCamera == null)
            {
                xrCamera = existingOrigin.GetComponentInChildren<Camera>(true);
            }

            if (xrCamera != null)
            {
                xrCamera.tag = "MainCamera";
                xrCamera.nearClipPlane = 0.05f;
                xrCamera.farClipPlane = 200f;

                if (!xrCamera.TryGetComponent<UniversalAdditionalCameraData>(out var urpCamData))
                {
                    urpCamData = xrCamera.gameObject.AddComponent<UniversalAdditionalCameraData>();
                }
                urpCamData.renderPostProcessing = true;

                if (xrCamera.GetComponent<AudioListener>() == null)
                {
                    xrCamera.gameObject.AddComponent<AudioListener>();
                }
            }

            // 4. Enable Floor Teleportation on Marble_Floor
            GameObject marbleFloor = GameObject.Find("Marble_Floor");
            if (marbleFloor != null)
            {
                if (!marbleFloor.TryGetComponent<TeleportationArea>(out var teleportArea))
                {
                    teleportArea = marbleFloor.AddComponent<TeleportationArea>();
                }
                teleportArea.interactionManager = interactionManager;
                EditorUtility.SetDirty(teleportArea);
            }

            // 5. Convert EventSystem to XRUIInputModule (supports VR Controller Rays + Mouse)
            EventSystem eventSystem = UnityEngine.Object.FindFirstObjectByType<EventSystem>();
            if (eventSystem == null)
            {
                var esGo = new GameObject("EventSystem");
                eventSystem = esGo.AddComponent<EventSystem>();
            }

            if (eventSystem.TryGetComponent<InputSystemUIInputModule>(out var oldInputModule))
            {
                UnityEngine.Object.DestroyImmediate(oldInputModule);
            }

            if (!eventSystem.TryGetComponent<XRUIInputModule>(out var xrUiModule))
            {
                xrUiModule = eventSystem.gameObject.AddComponent<XRUIInputModule>();
            }
            xrUiModule.enableBuiltinActionsAsFallback = true;
            xrUiModule.enableXRInput = true;
            xrUiModule.enableMouseInput = true;
            xrUiModule.enableTouchInput = true;
            WireXriUiModuleActions(xrUiModule, xriActions);
            EditorUtility.SetDirty(xrUiModule);

            // 6. Convert DressingRoomCanvas to World Space VR Kiosk Panel beside the podium
            GameObject canvasGo = GameObject.Find("DressingRoomCanvas");
            if (canvasGo != null)
            {
                if (canvasGo.TryGetComponent<GraphicRaycaster>(out var oldRaycaster) && !(oldRaycaster is MouseFallbackGraphicRaycaster))
                {
                    UnityEngine.Object.DestroyImmediate(oldRaycaster);
                }

                if (!canvasGo.TryGetComponent<TrackedDeviceGraphicRaycaster>(out var trackedRaycaster))
                {
                    trackedRaycaster = canvasGo.AddComponent<TrackedDeviceGraphicRaycaster>();
                }

                if (!canvasGo.TryGetComponent<MouseFallbackGraphicRaycaster>(out var mouseRaycaster))
                {
                    mouseRaycaster = canvasGo.AddComponent<MouseFallbackGraphicRaycaster>();
                    mouseRaycaster.ignoreReversedGraphics = false;
                }

                Canvas canvas = canvasGo.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.WorldSpace;
                canvas.worldCamera = xrCamera;
                canvas.sortingOrder = 10;

                RectTransform canvasRect = canvasGo.GetComponent<RectTransform>();
                canvasRect.anchorMin = new Vector2(0.5f, 0.5f);
                canvasRect.anchorMax = new Vector2(0.5f, 0.5f);
                canvasRect.pivot = new Vector2(0.5f, 0.5f);
                canvasRect.sizeDelta = new Vector2(380f, 490f);
                canvasRect.position = new Vector3(1.12f, 1.35f, -0.55f);
                Vector3 viewerPos = new Vector3(0f, 1.35f, -2.35f);
                canvasRect.rotation = Quaternion.LookRotation(canvasRect.position - viewerPos, Vector3.up);
                canvasRect.localScale = Vector3.one * 0.0022f;

                Transform sidePanel = canvasGo.transform.Find("SideControlPanel");
                if (sidePanel is RectTransform panelRect)
                {
                    panelRect.anchorMin = Vector2.zero;
                    panelRect.anchorMax = Vector2.one;
                    panelRect.pivot = new Vector2(0.5f, 0.5f);
                    panelRect.anchoredPosition = Vector2.zero;
                    panelRect.sizeDelta = Vector2.zero;
                }

                EditorUtility.SetDirty(canvasGo);
            }

            // 7. Make Centre_Podium VR-interactive so pointing & holding Trigger rotates the avatar 360
            GameObject podiumGo = GameObject.Find("Centre_Podium");
            DressingRoomAvatarController avatarController = UnityEngine.Object.FindFirstObjectByType<DressingRoomAvatarController>();
            if (podiumGo != null && avatarController != null)
            {
                if (!podiumGo.TryGetComponent<XRSimpleInteractable>(out var podiumInteractable))
                {
                    podiumInteractable = podiumGo.AddComponent<XRSimpleInteractable>();
                }
                podiumInteractable.interactionManager = interactionManager;
                podiumInteractable.colliders.Clear();
                foreach (Collider col in podiumGo.GetComponentsInChildren<Collider>(true))
                {
                    podiumInteractable.colliders.Add(col);
                }

                SerializedObject so = new SerializedObject(avatarController);
                SerializedProperty prop = so.FindProperty("_podiumInteractable");
                if (prop != null)
                {
                    prop.objectReferenceValue = podiumInteractable;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                EditorUtility.SetDirty(podiumInteractable);
                EditorUtility.SetDirty(avatarController);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void WireXriUiModuleActions(XRUIInputModule xrUiModule, InputActionAsset xriActions)
        {
            if (xriActions == null)
            {
                return;
            }

            InputActionMap uiMap = xriActions.FindActionMap("UI", throwIfNotFound: false);
            if (uiMap == null)
            {
                return;
            }

            InputActionReference MakeRef(string actionName)
            {
                InputAction action = uiMap.FindAction(actionName, throwIfNotFound: false);
                if (action == null)
                {
                    return null;
                }

                UnityEngine.Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(XriActionsAssetPath);
                foreach (UnityEngine.Object obj in subAssets)
                {
                    if (obj is InputActionReference r && r.action != null && r.action.id == action.id)
                    {
                        return r;
                    }
                }
                return null;
            }

            SerializedObject so = new SerializedObject(xrUiModule);
            AssignActionRef(so, "m_PointAction", MakeRef("Point"));
            AssignActionRef(so, "m_LeftClickAction", MakeRef("Click"));
            AssignActionRef(so, "m_MiddleClickAction", MakeRef("MiddleClick"));
            AssignActionRef(so, "m_RightClickAction", MakeRef("RightClick"));
            AssignActionRef(so, "m_ScrollWheelAction", MakeRef("ScrollWheel"));
            AssignActionRef(so, "m_NavigateAction", MakeRef("Navigate"));
            AssignActionRef(so, "m_SubmitAction", MakeRef("Submit"));
            AssignActionRef(so, "m_CancelAction", MakeRef("Cancel"));
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AssignActionRef(SerializedObject so, string propName, InputActionReference value)
        {
            SerializedProperty prop = so.FindProperty(propName);
            if (prop != null && value != null)
            {
                prop.objectReferenceValue = value;
            }
        }
    }
}
