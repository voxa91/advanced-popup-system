using UnityEngine;

namespace Popups.Unity
{
    /// <summary>
    /// Auto-registers the <see cref="DefaultPopupBackdropFactory"/> as the static fallback
    /// on <c>PopupServiceConfig.DefaultBackdropFactory</c>, so a consumer using just
    /// <c>new PopupService()</c> still gets backdrop support. A custom factory passed via
    /// <c>PopupServiceConfig.BackdropFactory</c> takes precedence.
    /// </summary>
    public static class PopupsUnityBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            if (PopupServiceConfig.DefaultBackdropFactory == null)
            {
                PopupServiceConfig.DefaultBackdropFactory = new DefaultPopupBackdropFactory();
            }
        }

#if UNITY_EDITOR
        // Editor entry point — runs at editor load AND when entering Play Mode, so
        // EditMode tests have the default factory available too.
        [UnityEditor.InitializeOnLoadMethod]
        private static void EditorRegister() => Register();
#endif
    }
}
