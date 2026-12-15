using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Utilidad de Editor para configurar PlayerSettings/BuildSettings y compilar el build Windows x64
public static class BuildWindowsTool
{
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";
    private const string OutputDirectory = "Builds/Windows";
    private const string OutputExecutablePath = "Builds/Windows/LlegandoACasa.exe";

    [MenuItem("Build/Build Windows x64")]
    public static void BuildWindows64()
    {
        // Configurar parámetros requeridos de PlayerSettings y escena activa en índice 0
        PlayerSettings.productName = "Llegando a Casa";
        PlayerSettings.companyName = "MatiasSuil";
        PlayerSettings.defaultScreenWidth = 1920;
        PlayerSettings.defaultScreenHeight = 1080;
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(ScenePath, true)
        };

        AssetDatabase.SaveAssets();

        if (!Directory.Exists(OutputDirectory))
        {
            Directory.CreateDirectory(OutputDirectory);
        }

        BuildPlayerOptions buildOptions = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = OutputExecutablePath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(buildOptions);
        BuildSummary summary = report.summary;

        if (summary.result == BuildResult.Succeeded)
        {
            Debug.Log($"[BuildWindowsTool] BuildResult.Succeeded | Output: {OutputExecutablePath} | TotalSize: {summary.totalSize} bytes");
        }
        else
        {
            Debug.LogError($"[BuildWindowsTool] Build failed: {summary.result} (Errors: {summary.totalErrors})");
        }
    }
}
