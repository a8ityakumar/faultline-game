#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Faultline.Editor
{
    /// <summary>
    /// Headless CI/CLI build entry points for FAULTLINE Android APK and App Bundle builds.
    /// Example:
    ///   unity -batchmode -quit -projectPath . -executeMethod Faultline.Editor.BuildScript.BuildAndroidApk
    /// </summary>
    public static class BuildScript
    {
        private const string AtriumScenePath = "Assets/_Project/Scenes/AtriumSector.unity";
        private const string VaultScenePath = "Assets/_Project/Scenes/ContainmentVault.unity";
        private const string SpireScenePath = "Assets/_Project/Scenes/ApexSpire.unity";
        private const string OutputDir = "Builds/Android";

        [MenuItem("FAULTLINE/Build Android APK (ARM64)")]
        public static void BuildAndroidApk()
        {
            BuildAndroid(isAppBundle: false, outputFileName: "FAULTLINE-arm64.apk");
        }

        [MenuItem("FAULTLINE/Build Android AAB (ARM64)")]
        public static void BuildAndroidAab()
        {
            BuildAndroid(isAppBundle: true, outputFileName: "FAULTLINE-arm64.aab");
        }

        private static void BuildAndroid(bool isAppBundle, string outputFileName)
        {
            ProjectSetupEditor.ConfigureAndroid();

            if (!File.Exists(AtriumScenePath) || !File.Exists(VaultScenePath) || !File.Exists(SpireScenePath))
            {
                ProjectSetupEditor.BuildAtriumScene();
            }

            Directory.CreateDirectory(OutputDir);
            string outputPath = Path.Combine(OutputDir, outputFileName);
            EditorUserBuildSettings.buildAppBundle = isAppBundle;

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { AtriumScenePath, VaultScenePath, SpireScenePath },
                locationPathName = outputPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[FAULTLINE Build] SUCCESS: {outputPath} ({summary.totalSize / (1024 * 1024):F1} MB, {summary.totalTime.TotalSeconds:F1}s)");
            }
            else
            {
                string msg = $"[FAULTLINE Build] FAILED: {summary.result} ({summary.totalErrors} errors)";
                Debug.LogError(msg);
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }
            }
        }
    }
}
#endif
