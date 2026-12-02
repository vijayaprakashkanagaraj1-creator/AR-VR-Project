using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace DressingRoom.Editor
{
    /// <summary>
    /// Ensures the Game View stays free of editor gizmo lines/icons and defaults to high-quality PC rendering.
    /// </summary>
    [InitializeOnLoad]
    public static class DressingRoomEditorDefaults
    {
        static DressingRoomEditorDefaults()
        {
            EditorApplication.delayCall += ApplyCleanDefaults;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode || state == PlayModeStateChange.ExitingEditMode)
            {
                DisableGameViewGizmos();
            }
        }

        [MenuItem("Tools/Dressing Room/Hide Game View Gizmos")]
        public static void ApplyCleanDefaults()
        {
            DisableGameViewGizmos();

            int pcIndex = Array.IndexOf(QualitySettings.names, "PC");
            if (pcIndex >= 0 && QualitySettings.GetQualityLevel() != pcIndex)
            {
                QualitySettings.SetQualityLevel(pcIndex, applyExpensiveChanges: true);
            }
        }

        private static void DisableGameViewGizmos()
        {
            try
            {
                var gameViewType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
                if (gameViewType == null)
                {
                    return;
                }

                var windows = Resources.FindObjectsOfTypeAll(gameViewType);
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
