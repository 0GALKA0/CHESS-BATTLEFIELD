#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class ChessBattlefieldBuild
{
    private const string BattleKnightModel = "Assets/Art/BattleKnight.glb";
    private const string BattleKnightPrefab = "Assets/Resources/BattleKnight.prefab";
    private static readonly string[] Factions = { "Ivory", "Obsidian" };
    private static readonly string[] PieceNames = { "Pawn", "Rook", "Knight", "Bishop", "Queen", "King" };

    private static void EnsureChessPiecePrefabs()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        if (!System.IO.Directory.Exists("Assets/Resources/ChessPieces"))
            System.IO.Directory.CreateDirectory("Assets/Resources/ChessPieces");

        foreach (string faction in Factions)
        foreach (string piece in PieceNames)
        {
            string modelPath = "Assets/Art/Generated/" + faction + "_" + piece + ".fbx";
            string prefabPath = "Assets/Resources/ChessPieces/" + faction + "_" + piece + ".prefab";
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (model == null)
                throw new System.Exception("Missing 3D chess figure: " + modelPath + ". Blender asset generation must complete before Unity build.");

            GameObject instance = PrefabUtility.InstantiatePrefab(model) as GameObject;
            if (instance == null) instance = UnityEngine.Object.Instantiate(model);
            instance.name = faction + "_" + piece;
            if (instance.GetComponent<BoardPiece>() == null) instance.AddComponent<BoardPiece>();
            if (instance.GetComponent<CapsuleCollider>() == null)
            {
                CapsuleCollider hit = instance.AddComponent<CapsuleCollider>();
                hit.center = new Vector3(0f, .52f, 0f);
                hit.height = 1.15f;
                hit.radius = .34f;
            }
            if (instance.GetComponent<ChessPieceIdleAnimator>() == null)
                instance.AddComponent<ChessPieceIdleAnimator>();
            PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
            UnityEngine.Object.DestroyImmediate(instance);
        }
        AssetDatabase.SaveAssets();
    }

    private static void EnsureBattleKnightPrefab()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(BattleKnightModel);
        if (model == null)
            throw new System.Exception("Rigged knight GLB was not imported. Confirm Assets/Art/BattleKnight.glb exists and glTFast imported it.");

        if (!System.IO.Directory.Exists("Assets/Resources")) System.IO.Directory.CreateDirectory("Assets/Resources");
        GameObject instance = PrefabUtility.InstantiatePrefab(model) as GameObject;
        if (instance == null) instance = UnityEngine.Object.Instantiate(model);
        instance.name = "BattleKnight";
        if (instance.GetComponent<BattleWarriorAnimator>() == null) instance.AddComponent<BattleWarriorAnimator>();
        PrefabUtility.SaveAsPrefabAsset(instance, BattleKnightPrefab);
        UnityEngine.Object.DestroyImmediate(instance);
        EnsureChessPiecePrefabs();
        AssetDatabase.SaveAssets();
    }

    private static void EnsureAppIcon()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/CHESS_BATTLEFIELD_ICON.png");
        if (icon != null)
            PlayerSettings.SetIcons(NamedBuildTarget.Android, new[] { icon }, IconKind.Application);
    }

    private static string[] EnabledScenes()
    {
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length == 0) throw new System.InvalidOperationException("No enabled scenes. Run CHESS BATTLEFIELD/Generate Main Scene first.");
        return scenes;
    }

    [MenuItem("CHESS BATTLEFIELD/Build Android APK")]
    public static void BuildAndroid()
    {
        ChessBattlefieldSceneSetup.EnsureMainScene();
        EnsureBattleKnightPrefab();
        EnsureAppIcon();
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
        ChessBattlefieldSceneSetup.EnsureMainScene();
        EnsureBattleKnightPrefab();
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