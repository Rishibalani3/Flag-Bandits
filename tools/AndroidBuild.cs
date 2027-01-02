using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Builds the Android APK without the Unity window. tools/build-android.ps1 copies this file into the build
/// copy of the project before each build. It lives outside Assets so the project you work in never compiles it.
/// </summary>
public static class AndroidBuild
{
    /// <summary>Called by "unity build --execute-method AndroidBuild.Run". An exception makes the build fail.</summary>
    public static void Run()
    {
        string output = GetArgument("-buildOutput");
        string commit = GetArgument("-gameCommit");
        int versionCode = int.Parse(GetArgument("-gameVersionCode"));

        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length == 0) throw new BuildFailedException("No scenes are enabled in Build Settings.");

        // Only changes the build copy. Photon matchmaking does not use this version, so builds can still meet.
        PlayerSettings.bundleVersion = $"{PlayerSettings.bundleVersion} ({commit})";
        PlayerSettings.Android.bundleVersionCode = versionCode;
        EditorUserBuildSettings.buildAppBundle = false;
        // Test APKs use the debug key. With a release key set in Player Settings, this build would stop for a password.
        PlayerSettings.Android.useCustomKeystore = false;

        Directory.CreateDirectory(Path.GetDirectoryName(output));
        Debug.Log($"[AndroidBuild] {PlayerSettings.bundleVersion}, code {versionCode}, scenes: {string.Join(", ", scenes)}");

        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = output,
            targetGroup = BuildTargetGroup.Android,
            target = BuildTarget.Android,
            options = BuildOptions.None
        });

        if (report.summary.result != BuildResult.Succeeded)
        {
            throw new BuildFailedException($"Build {report.summary.result} with {report.summary.totalErrors} errors.");
        }
        Debug.Log($"[AndroidBuild] Done in {report.summary.totalTime:mm\\:ss}");
    }

    private static string GetArgument(string name)
    {
        string[] args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, name);
        if (index < 0 || index + 1 >= args.Length) throw new BuildFailedException($"Missing argument {name}.");
        return args[index + 1];
    }
}
