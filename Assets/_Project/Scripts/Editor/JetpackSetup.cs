#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using FlagBandits.Player;
using FlagBandits.UI;

namespace FlagBandits.Editor
{
    /// <summary>Makes the jetpack's sprites and flame material and puts them into UITheme and JetpackSettings. Re-runnable.</summary>
    public static class JetpackSetup
    {
        private const string ThemePath = "Assets/_Project/Settings/UITheme.asset";
        private const string SettingsPath = "Assets/_Project/Settings/JetpackSettings.asset";
        private const string FlameMaterialPath = "Assets/_Project/Materials/M_JetFlame.mat";
        private const string ParticleShader = "Universal Render Pipeline/Particles/Unlit";

        [MenuItem("Flag Bandits/Setup Jetpack Art")]
        public static void Run()
        {
            var theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath);
            var settings = AssetDatabase.LoadAssetAtPath<JetpackSettings>(SettingsPath);
            if (theme == null || settings == null)
            {
                Debug.LogError("[JetpackSetup] UITheme or JetpackSettings not found. Build the jetpack test scene once first.");
                return;
            }

            UIArtGenerator.GenerateJetpackSprites(theme);
            EditorUtility.SetDirty(theme);
            settings.flameMaterial = LoadOrCreateFlameMaterial();
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Debug.Log("[JetpackSetup] Jetpack sprites and flame material are ready.");
        }

        private static Material LoadOrCreateFlameMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(FlameMaterialPath);
            if (material != null) return material;

            material = new Material(Shader.Find(ParticleShader)); // solid, so it costs no overdraw on phones
            AssetDatabase.CreateAsset(material, FlameMaterialPath);
            return material;
        }
    }
}
#endif
