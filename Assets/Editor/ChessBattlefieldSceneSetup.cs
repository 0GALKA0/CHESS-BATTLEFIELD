#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class ChessBattlefieldSceneSetup
{
    static ChessBattlefieldSceneSetup() { EditorApplication.delayCall += EnsureMainScene; }
    [MenuItem("CHESS BATTLEFIELD/Generate Main Scene")]
    public static void EnsureMainScene()
    {
        const string scenePath = "Assets/Scenes/Main.unity";
        if (!Directory.Exists("Assets/Scenes")) Directory.CreateDirectory("Assets/Scenes");
        if (!File.Exists(scenePath))
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("CHESS BATTLEFIELD"); root.AddComponent<ChessBattlefieldGame>();
            EditorSceneManager.SaveScene(scene, scenePath);
        }
        var scenes = new EditorBuildSettingsScene[] { new EditorBuildSettingsScene(scenePath, true) };
        EditorBuildSettings.scenes = scenes;
    }
}
#endif