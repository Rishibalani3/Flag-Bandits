using UnityEngine;

namespace FlagBandits.UI
{
    /// <summary>Copies text so the player can paste it outside the game. A web page needs the browser's clipboard.</summary>
    public static class SystemClipboard
    {
        public static void Copy(string text)
        {
            GUIUtility.systemCopyBuffer = text;
#if UNITY_WEBGL && !UNITY_EDITOR
            FlagBanditsCopyText(text);
#endif
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void FlagBanditsCopyText(string text);
#endif
    }
}
