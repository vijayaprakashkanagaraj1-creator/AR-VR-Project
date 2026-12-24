using System;
using System.IO;
using UnityEngine;
using UnityEngine.XR.Management;

namespace DressingRoom
{
    /// <summary>
    /// Initializes OpenXR on Windows Editor / PC Standalone only when an OpenXR runtime JSON
    /// exists on disk, preventing XR_ERROR_RUNTIME_UNAVAILABLE console errors when previewing
    /// on a PC without Meta Quest Link or SteamVR installed.
    /// Android (Meta Quest APK) initializes OpenXR directly via XR Plug-in Management at startup.
    /// </summary>
    public static class DressingRoomVRRuntimeGuard
    {
        private static readonly string[] KnownWindowsOpenXrRuntimes =
        {
            @"C:\Program Files\Meta Horizon\Support\oculus-runtime\oculus_openxr_64.json",
            @"C:\Program Files\Oculus\Support\oculus-runtime\oculus_openxr_64.json",
            @"C:\Program Files (x86)\Steam\steamapps\common\SteamVR\steamxr_win64.json",
            @"C:\Program Files\Virtual Desktop Streamer\OpenXR\virtualdesktop-openxr.json",
            @"C:\Windows\System32\MixedRealityRuntime.json",
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitializeDesktopOpenXRIfAvailable()
        {
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
            XRGeneralSettings settings = XRGeneralSettings.Instance;
            if (settings == null || settings.Manager == null || settings.Manager.activeLoader != null)
            {
                return;
            }

            if (!HasInstalledWindowsOpenXRRuntime())
            {
                return;
            }

            try
            {
                settings.Manager.InitializeLoaderSync();
                if (settings.Manager.activeLoader != null)
                {
                    settings.Manager.StartSubsystems();
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[DressingRoomVR] Skipped optional desktop OpenXR startup: {ex.Message}");
            }
#endif
        }

        private static bool HasInstalledWindowsOpenXRRuntime()
        {
            string envRuntime = Environment.GetEnvironmentVariable("XR_RUNTIME_JSON");
            if (!string.IsNullOrWhiteSpace(envRuntime) && File.Exists(envRuntime))
            {
                return true;
            }

            foreach (string runtimePath in KnownWindowsOpenXrRuntimes)
            {
                if (File.Exists(runtimePath))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
