using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Builds the web (WebGL) version without the Unity window. tools/build-web.ps1 copies this file into
/// Assets/Editor before each build and removes it afterwards, so the project you work in never keeps it.
/// </summary>
public static class WebBuild
{
    /// <summary>Called by "unity build --execute-method WebBuild.Run". An exception makes the build fail.</summary>
    public static void Run()
    {
        string output = GetArgument("-buildOutput");
        string commit = GetArgument("-gameCommit");
        bool development = Environment.GetCommandLineArgs().Contains("-gameDevelopment");

        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length == 0) throw new BuildFailedException("No scenes are enabled in Build Settings.");

        // Put back after the build: this is the folder people work in, not a throwaway copy.
        string oldVersion = PlayerSettings.bundleVersion;
        PlayerSettings.bundleVersion = $"{oldVersion} ({commit})";
        try
        {
            Directory.CreateDirectory(output);
            Debug.Log($"[WebBuild] {PlayerSettings.bundleVersion}, scenes: {string.Join(", ", scenes)}");
            Debug.Log($"[WebBuild] compression {PlayerSettings.WebGL.compressionFormat}, decompression fallback {PlayerSettings.WebGL.decompressionFallback}, "
                + $"exceptions {PlayerSettings.WebGL.exceptionSupport}, maximum memory {PlayerSettings.WebGL.maximumMemorySize} MB, development {development}");

            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = output,
                targetGroup = BuildTargetGroup.WebGL,
                target = BuildTarget.WebGL,
                options = development ? BuildOptions.Development : BuildOptions.None
            });

            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new BuildFailedException($"Build {report.summary.result} with {report.summary.totalErrors} errors.");
            }
            Debug.Log($"[WebBuild] Done in {report.summary.totalTime:mm\\:ss}");
        }
        finally
        {
            PlayerSettings.bundleVersion = oldVersion;
            AssetDatabase.SaveAssets();
        }
    }

    private static string GetArgument(string name)
    {
        string[] args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, name);
        if (index < 0 || index + 1 >= args.Length) throw new BuildFailedException($"Missing argument {name}.");
        return args[index + 1];
    }
}
