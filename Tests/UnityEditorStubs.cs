using System;
namespace UnityEditor
{
 [AttributeUsage(AttributeTargets.Class)] public sealed class InitializeOnLoadAttribute:Attribute{}
 [AttributeUsage(AttributeTargets.Method)] public sealed class MenuItemAttribute:Attribute{public MenuItemAttribute(string path){}}
 public static class EditorApplication{public static Action delayCall;}
 public sealed class EditorBuildSettingsScene{public EditorBuildSettingsScene(string path,bool enabled){}}
 public static class EditorBuildSettings{public static EditorBuildSettingsScene[] scenes;}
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