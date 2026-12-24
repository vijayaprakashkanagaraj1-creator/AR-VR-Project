using Cysharp.Threading.Tasks;

namespace Genies.Sdk.Samples.Common
{
    /// <summary>
    /// Exposes the internal SDK demo-mode initialization entry point so project scenes
    /// can load Genies avatars cleanly without requiring user authentication.
    /// </summary>
    public static class GeniesDemoBridge
    {
        public static UniTask<bool> InitializeDemoModeAsync()
        {
            return AvatarSdk.InitializeDemoModeAsync();
        }
    }
}
