using UnityEngine;

namespace FlagBandits.UI
{
    /// <summary>
    /// Small pointer kept in a Resources folder so UI created from code can reach the real theme and
    /// strings in a build. UITheme.asset itself stays in Settings/, where Resources.Load cannot see it.
    /// </summary>
    public class UIThemeLocator : ScriptableObject
    {
        private const string ResourceName = "UIThemeLocator";

        public UITheme theme;
        public UIStrings strings;

        private static UIThemeLocator cached;

        public static UIThemeLocator Load()
        {
            if (cached == null) cached = Resources.Load<UIThemeLocator>(ResourceName);
            return cached;
        }
    }
}
