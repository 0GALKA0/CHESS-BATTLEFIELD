using System;
namespace UnityEditor
{
 [AttributeUsage(AttributeTargets.Class)] public sealed class InitializeOnLoadAttribute:Attribute{}
 [AttributeUsage(AttributeTargets.Method)] public sealed class MenuItemAttribute:Attribute{public MenuItemAttribute(string path){}}
 public static class EditorApplication{public static Action delayCall;}
 public sealed class EditorBuildSettingsScene{public bool enabled;public string path;public EditorBuildSettingsScene(string path,bool enabled){this.path=path;this.enabled=enabled;}}
 public static class EditorBuildSettings{public static EditorBuildSettingsScene[] scenes;}
 public enum ImportAssetOptions{ForceSynchronousImport}
 public static class AssetDatabase{public static void Refresh(ImportAssetOptions options){}public static T LoadAssetAtPath<T>(string path) where T:class=>null;public static void SaveAssets(){}}
 public static class PrefabUtility{public static UnityEngine.Object InstantiatePrefab(UnityEngine.Object asset)=>asset;public static UnityEngine.GameObject SaveAsPrefabAsset(UnityEngine.GameObject root,string path)=>root;}
 public enum UIOrientation{AutoRotation}
 public enum AndroidArchitecture{ARM64}
 public enum AndroidSdkVersions{AndroidApiLevel26}
 public sealed class AndroidPlayerSettings{public AndroidArchitecture targetArchitectures;public AndroidSdkVersions minSdkVersion;}
 public static class PlayerSettings{public static string companyName,productName,applicationIdentifier;public static UIOrientation defaultInterfaceOrientation;public static AndroidPlayerSettings Android=new AndroidPlayerSettings();public static void SetIcons(NamedBuildTarget t,UnityEngine.Texture2D[] icons,IconKind kind){}} public struct NamedBuildTarget{public static NamedBuildTarget Android=>new NamedBuildTarget();} public enum IconKind{Application}
 public enum BuildTarget{Android,StandaloneWindows64}
 public enum BuildOptions{None}
 public sealed class BuildPlayerOptions{public string[] scenes;public string locationPathName;public BuildTarget target;public BuildOptions options;}
 public static class BuildPipeline{public static UnityEditor.Build.Reporting.BuildReport BuildPlayer(BuildPlayerOptions options)=>new UnityEditor.Build.Reporting.BuildReport();}
}
namespace UnityEditor.SceneManagement
{
 public enum NewSceneSetup{EmptyScene} public enum NewSceneMode{Single}
 public struct Scene{}
 public static class EditorSceneManager
 {
  public static Scene NewScene(NewSceneSetup setup,NewSceneMode mode)=>new Scene();
  public static bool SaveScene(Scene scene,string path)=>true;
 }
}
namespace UnityEditor.Build.Reporting
{
 public enum BuildResult{Succeeded,Failed}
 public sealed class BuildSummary{public BuildResult result;public int totalErrors;}
 public sealed class BuildReport{public BuildSummary summary=new BuildSummary();}
}
