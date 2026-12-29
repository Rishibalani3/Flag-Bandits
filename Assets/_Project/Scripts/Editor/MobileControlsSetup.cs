using UnityEditor;
using UnityEngine;
using FlagBandits.UI;

namespace FlagBandits.Editor
{
    public static class MobileControlsSetup
    {
        public const string SettingsAssetPath = "Assets/_Project/Settings/MobileControlsSettings.asset";

        [MenuItem("Flag Bandits/Create Mobile Controls Settings Asset")]
        public static MobileControlsSettings EnsureSettingsAsset()
        {
            var existing = AssetDatabase.LoadAssetAtPath<MobileControlsSettings>(SettingsAssetPath);
            if (existing != null)
            {
                Selection.activeObject = existing;
                return existing;
            }

            var asset = ScriptableObject.CreateInstance<MobileControlsSettings>();
            asset.presets = MobileControlsSettings.CreateDefaultPresets();
            AssetDatabase.CreateAsset(asset, SettingsAssetPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeObject = asset;
            Debug.Log($"[MobileControlsSetup] Created {SettingsAssetPath}");
            return asset;
        }
    }
}
