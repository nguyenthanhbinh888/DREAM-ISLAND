using System;
using System.IO;
using DreamIsland.Core;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace DreamIsland.Editor
{
    /// <summary>
    /// M9.1 Build Pipeline utility configuring standalone scenes/player settings and producing Builds/Windows/DREAM ISLAND.exe.
    /// </summary>
    public static class BuildPipelineTool
    {
        public const string WindowsBuildDirectory = "Builds/Windows";
        public const string WindowsExePath = WindowsBuildDirectory + "/DREAM ISLAND.exe";

        [MenuItem("Tools/DreamIsland/Build/Build Windows x64 Release (M9)")]
        public static void BuildWindowsMenu()
        {
            BuildWindowsPlayer();
        }

        public static void ExecuteCli()
        {
            try
            {
                BuildReport report = BuildWindowsPlayer();
                EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorApplication.Exit(1);
            }
        }

        public static BuildReport BuildWindowsPlayer()
        {
            PlayerSettings.productName = "DREAM ISLAND";
            PlayerSettings.companyName = "DreamIslandStudio";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);

            string[] buildScenes =
            {
                SceneFlowController.MainMenuScenePath,
                DreamIslandValidator.GameScenePath
            };

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(buildScenes[0], true),
                new EditorBuildSettingsScene(buildScenes[1], true)
            };

            Directory.CreateDirectory(WindowsBuildDirectory);

            var options = new BuildPlayerOptions
            {
                scenes = buildScenes,
                locationPathName = WindowsExePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result != BuildResult.Succeeded || summary.totalErrors > 0)
            {
                throw new InvalidOperationException(
                    $"[BuildPipelineTool] Windows x64 build failed: result={summary.result}, errors={summary.totalErrors}");
            }

            Debug.Log(
                $"[BuildPipelineTool] Windows x64 build SUCCEEDED -> '{WindowsExePath}' " +
                $"({summary.totalSize / (1024f * 1024f):0.0} MB, errors={summary.totalErrors}, warnings={summary.totalWarnings}).");

            return report;
        }
    }
}
