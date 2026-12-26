#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class ChessBattlefieldBuild
{
    private static string[] EnabledScenes()
    {
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length == 0) throw new System.InvalidOperationException("No enabled scenes. Run CHESS BATTLEFIELD/Generate Main Scene first.");
        return scenes;
    }

    [MenuItem("CHESS BATTLEFIELD/Build Android APK")]
    public static void BuildAndroid()
    {
        PlayerSettings.companyName = "CHESS BATTLEFIELD";
        PlayerSettings.productName = "CHESS: BATTLEFIELD";
        PlayerSettings.applicationIdentifier = "com.chessbattlefield.game";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        var options = new BuildPlayerOptions
        {
            scenes = EnabledScenes(),
            locationPathName = "Build/Android/CHESS-BATTLEFIELD.apk",
            target = BuildTarget.Android,
            options = BuildOptions.None
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
            throw new System.Exception("Android APK build failed: " + report.summary.result + " (" + report.summary.totalErrors + " errors).");
        Debug.Log("CHESS: BATTLEFIELD APK created at " + options.locationPathName);
    }

    [MenuItem("CHESS BATTLEFIELD/Build Windows x64")]
    public static void BuildWindows()
    {
        PlayerSettings.companyName = "CHESS BATTLEFIELD";
        PlayerSettings.productName = "CHESS: BATTLEFIELD";
        PlayerSettings.applicationIdentifier = "com.chessbattlefield.game";
        var options = new BuildPlayerOptions
        {
            scenes = EnabledScenes(),
            locationPathName = "Build/Windows/CHESS-BATTLEFIELD.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
            throw new System.Exception("Windows build failed: " + report.summary.result + " (" + report.summary.totalErrors + " errors).");
        Debug.Log("CHESS: BATTLEFIELD Windows build created at " + options.locationPathName);
    }
}
#endif
