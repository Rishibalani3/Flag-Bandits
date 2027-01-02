using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Fusion.Editor;
using Fusion.Photon.Realtime;

/// <summary>
/// Copied into Assets/Editor/CI/ only during GitHub Actions builds so the open local editor never compiles it.
/// Injects Photon Fusion settings from CI secrets (if not already restored from PHOTON_APP_SETTINGS_B64)
/// and guarantees an APK is never built with an empty AppIdFusion.
/// </summary>
public sealed class CIPhotonSetup : IPreprocessBuildWithReport
{
    private const string ConfigPath = "Assets/Editor/CI/photon-config.txt";

    public int callbackOrder => -1000;

    public void OnPreprocessBuild(BuildReport report)
    {
        if (report.summary.platform != BuildTarget.Android) return;

        FusionGlobalScriptableObjectUtils.EnsureAssetExists<PhotonAppSettings>();
        PhotonAppSettings settings = PhotonAppSettings.Global;
        if (settings == null || settings.AppSettings == null)
        {
            throw new BuildFailedException("[CIPhotonSetup] Failed to load PhotonAppSettings.Global.");
        }

        if (File.Exists(ConfigPath))
        {
            string[] lines = File.ReadAllLines(ConfigPath);
            string appId = lines.Length > 0 ? lines[0].Trim() : string.Empty;
            string region = lines.Length > 1 ? lines[1].Trim() : string.Empty;

            if (!string.IsNullOrEmpty(appId))
            {
                settings.AppSettings.AppIdFusion = appId;
            }
            if (!string.IsNullOrEmpty(region))
            {
                settings.AppSettings.FixedRegion = region;
            }

            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Debug.Log($"[CIPhotonSetup] Configured PhotonAppSettings (region='{settings.AppSettings.FixedRegion}').");
        }

        if (string.IsNullOrWhiteSpace(settings.AppSettings.AppIdFusion))
        {
            throw new BuildFailedException(
                "[CIPhotonSetup] Photon AppIdFusion is empty. Set PHOTON_APP_SETTINGS_B64 or PHOTON_FUSION_APP_ID in GitHub Secrets.");
        }

        Debug.Log($"[CIPhotonSetup] Verified Photon AppIdFusion (region='{settings.AppSettings.FixedRegion}').");
    }
}
