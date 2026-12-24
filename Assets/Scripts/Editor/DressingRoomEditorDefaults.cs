using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.XR.Management;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Management;

namespace DressingRoom.Editor
{
    /// <summary>
    /// Keeps the Unity Editor clean and error-free on startup and Play Mode:
    /// - Suppresses auto-opening Genies SDK Bootstrap Wizard & XR Project Validation popups
    /// - Fixes all OpenXR / XRI Project Validation rules automatically
    /// - Prevents Standalone OpenXR init errors when testing on a laptop without Quest Link runtime
    /// - Hides Editor gizmos in Game View and defaults Quality to PC
    /// </summary>
    [InitializeOnLoad]
    public static class DressingRoomEditorDefaults
    {
        private const string ShowWizardKey = "Genies.Sdk.Bootstrap.Editor.ShowWizardOnStartup";
        private const string CheckPrereqsKey = "Genies.Sdk.Bootstrap.Editor.CheckPrerequisitesOnLoad";
        private const string InputSettingsPath = "Assets/Config/Input/ProjectInputSettings.inputsettings.asset";

        static DressingRoomEditorDefaults()
        {
            SuppressStartupPopups();
            EditorApplication.delayCall += ApplyCleanDefaults;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode || state == PlayModeStateChange.ExitingEditMode)
            {
                DisableGameViewGizmos();
                SuppressStartupPopups();
                CloseAutoPopupWindows();
            }
        }

        [MenuItem("Tools/Dressing Room/Apply Clean Editor Defaults")]
        public static void ApplyCleanDefaults()
        {
            SuppressStartupPopups();
            CloseAutoPopupWindows();
            FixProjectValidationRules();
            ConfigureStandaloneXrInit();
            DisableGameViewGizmos();

            int pcIndex = Array.IndexOf(QualitySettings.names, "PC");
            if (pcIndex >= 0 && QualitySettings.GetQualityLevel() != pcIndex)
            {
                QualitySettings.SetQualityLevel(pcIndex, applyExpensiveChanges: true);
            }
        }

        private static void SuppressStartupPopups()
        {
            if (EditorUserSettings.GetConfigValue(ShowWizardKey) != "false")
            {
                EditorUserSettings.SetConfigValue(ShowWizardKey, "false");
            }

            if (EditorUserSettings.GetConfigValue(CheckPrereqsKey) != "false")
            {
                EditorUserSettings.SetConfigValue(CheckPrereqsKey, "false");
            }
        }

        private static void CloseAutoPopupWindows()
        {
            try
            {
                foreach (EditorWindow win in Resources.FindObjectsOfTypeAll<EditorWindow>())
                {
                    if (win == null)
                    {
                        continue;
                    }

                    string title = win.titleContent != null ? win.titleContent.text : string.Empty;
                    string typeName = win.GetType().FullName ?? string.Empty;
                    if (typeName.Contains("GeniesSdkBootstrapWizard") ||
                        title == "Genies SDK Bootstrap Wizard")
                    {
                        win.Close();
                    }
                }
            }
            catch (Exception)
            {
                // Ignore transient window close issues during domain reload.
            }
        }

        private static void FixProjectValidationRules()
        {
            // 1. Run In Background + editable InputSettings background behavior
            if (!PlayerSettings.runInBackground)
            {
                PlayerSettings.runInBackground = true;
            }

            EnsureEditableInputSettingsBehavior();

            // 2. OpenXR recommended Input System defines for both Standalone & Android
            EnsureScriptingDefine(NamedBuildTarget.Standalone, "USE_INPUT_SYSTEM_POSE_CONTROL");
            EnsureScriptingDefine(NamedBuildTarget.Standalone, "USE_STICK_CONTROL_THUMBSTICKS");
            EnsureScriptingDefine(NamedBuildTarget.Android, "USE_INPUT_SYSTEM_POSE_CONTROL");
            EnsureScriptingDefine(NamedBuildTarget.Android, "USE_STICK_CONTROL_THUMBSTICKS");

            // 3. XRI Starter Assets Interaction Layer 31 = 'Teleport'
            string[] layerGuids = AssetDatabase.FindAssets("InteractionLayerSettings");
            if (layerGuids != null && layerGuids.Length > 0)
            {
                string layerPath = AssetDatabase.GUIDToAssetPath(layerGuids[0]);
                ScriptableObject layerSettings = AssetDatabase.LoadAssetAtPath<ScriptableObject>(layerPath);
                if (layerSettings != null)
                {
                    SerializedObject so = new SerializedObject(layerSettings);
                    SerializedProperty layersProp = so.FindProperty("m_LayerNames");
                    if (layersProp != null && layersProp.arraySize >= 32)
                    {
                        SerializedProperty layer31 = layersProp.GetArrayElementAtIndex(31);
                        if (layer31 != null && layer31.stringValue != "Teleport")
                        {
                            layer31.stringValue = "Teleport";
                            so.ApplyModifiedPropertiesWithoutUndo();
                            EditorUtility.SetDirty(layerSettings);
                        }
                    }
                }
            }
        }

        private static void EnsureEditableInputSettingsBehavior()
        {
            InputSettings settings = InputSystem.settings;
            if (settings == null || (settings.hideFlags & HideFlags.HideAndDontSave) != 0)
            {
                string dir = Path.GetDirectoryName(InputSettingsPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                InputSettings asset = AssetDatabase.LoadAssetAtPath<InputSettings>(InputSettingsPath);
                if (asset == null)
                {
                    asset = ScriptableObject.CreateInstance<InputSettings>();
                    AssetDatabase.CreateAsset(asset, InputSettingsPath);
                }

                InputSystem.settings = asset;
                settings = asset;
            }

            if (settings != null && settings.backgroundBehavior != InputSettings.BackgroundBehavior.IgnoreFocus)
            {
                SerializedObject so = new SerializedObject(settings);
                SerializedProperty bgProp = so.FindProperty("m_BackgroundBehavior");
                if (bgProp != null)
                {
                    bgProp.intValue = (int)InputSettings.BackgroundBehavior.IgnoreFocus;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                else
                {
                    settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                }

                EditorUtility.SetDirty(settings);
            }
        }

        private static void ConfigureStandaloneXrInit()
        {
            // Keep Android InitManagerOnStart = true (for Meta Quest APK),
            // disable automatic Standalone InitManagerOnStart so DressingRoomVRRuntimeGuard
            // only starts OpenXR on Windows when an OpenXR runtime actually exists.
            XRGeneralSettings standalone = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Standalone);
            if (standalone != null && standalone.InitManagerOnStart)
            {
                standalone.InitManagerOnStart = false;
                EditorUtility.SetDirty(standalone);
            }
        }

        private static void EnsureScriptingDefine(NamedBuildTarget target, string define)
        {
            PlayerSettings.GetScriptingDefineSymbols(target, out string[] existing);
            if (existing != null && existing.Contains(define))
            {
                return;
            }

            var updated = existing != null ? existing.ToList() : new System.Collections.Generic.List<string>();
            updated.Add(define);
            PlayerSettings.SetScriptingDefineSymbols(target, updated.ToArray());
        }

        private static void DisableGameViewGizmos()
        {
            try
            {
                Type gameViewType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
                if (gameViewType == null)
                {
                    return;
                }

                UnityEngine.Object[] windows = Resources.FindObjectsOfTypeAll(gameViewType);
                if (windows == null)
                {
                    return;
                }

                PropertyInfo gizmosProp = gameViewType.GetProperty(
                    "gizmos",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                FieldInfo gizmosField = gameViewType.GetField(
                    "m_Gizmos",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

                foreach (UnityEngine.Object window in windows)
                {
                    if (window == null)
                    {
                        continue;
                    }

                    if (gizmosProp != null && gizmosProp.CanWrite)
                    {
                        gizmosProp.SetValue(window, false);
                    }
                    else if (gizmosField != null)
                    {
                        gizmosField.SetValue(window, false);
                    }

                    if (window is EditorWindow editorWindow)
                    {
                        editorWindow.Repaint();
                    }
                }
            }
            catch (Exception)
            {
                // Ignore if Unity internals differ across minor Editor revisions.
            }
        }
    }
}
