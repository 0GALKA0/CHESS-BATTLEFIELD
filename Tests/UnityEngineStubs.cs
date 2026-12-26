// Compile-time Unity API surface used by the runtime controller. Not a game runtime.
using System;
using System.Collections;
using System.Collections.Generic;
namespace UnityEngine
{
 [AttributeUsage(AttributeTargets.Field)] public sealed class SerializeField:Attribute{}
 [AttributeUsage(AttributeTargets.Field)] public sealed class HeaderAttribute:Attribute{public HeaderAttribute(string s){}}
 [AttributeUsage(AttributeTargets.Field)] public sealed class RangeAttribute:Attribute{public RangeAttribute(float a,float b){}}
 public enum RuntimeInitializeLoadType{AfterSceneLoad}
 [AttributeUsage(AttributeTargets.Method)] public sealed class RuntimeInitializeOnLoadMethodAttribute:Attribute{public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t){}}
 public class Object { public string name; public static void Destroy(Object value){} public static void DestroyImmediate(Object value){} public static T Instantiate<T>(T original, Vector3 position, Quaternion rotation) where T:Object=>original; public static T Instantiate<T>(T original) where T:Object=>original; public static T FindObjectOfType<T>() where T:class=>null; }
 public class Component:Object { public GameObject gameObject{get;internal set;} public Transform transform=>gameObject.transform; public T GetComponent<T>() where T:class=>gameObject.GetComponent<T>(); public T GetComponentInParent<T>() where T:class=>gameObject.GetComponentInParent<T>(); public T[] GetComponentsInChildren<T>(bool includeInactive=false) where T:class=>Array.Empty<T>(); }
 public class Behaviour:Component{public bool enabled=true;}
 public class MonoBehaviour:Behaviour { protected Coroutine StartCoroutine(IEnumerator r)=>new Coroutine(); protected void StopAllCoroutines(){} }
 public sealed class Coroutine{}
 public class GameObject:Object {
  readonly List<Component> components=new List<Component>(); public string tag; public Transform transform{get;}
  public GameObject(string name="GameObject"){this.name=name;transform=new Transform();transform.gameObject=this;}
  public T AddComponent<T>() where T:Component,new(){var c=new T();c.gameObject=this;components.Add(c);if(c is Camera cam)Camera.main=cam;return c;}
  public T GetComponent<T>() where T:class{foreach(var c in components)if(c is T t)return t;return null;}
  public T GetComponentInParent<T>() where T:class=>GetComponent<T>();
  public T[] GetComponentsInChildren<T>(bool includeInactive=false) where T:class=>Array.Empty<T>();
  public static GameObject CreatePrimitive(PrimitiveType type)=>new GameObject(type.ToString());
 }
 public class Transform:Component { public Vector3 position,localPosition,localScale=new Vector3(1,1,1);public Quaternion localRotation=Quaternion.identity,rotation=Quaternion.identity;public Vector3 forward=>Vector3.forward;public void SetParent(Transform p,bool worldPositionStays=true){}public void LookAt(Vector3 p){} }
 public struct Vector2 { public float x,y;public Vector2(float x,float y){this.x=x;this.y=y;}public static Vector2 operator +(Vector2 a,Vector2 b)=>new Vector2(a.x+b.x,a.y+b.y);public static Vector2 operator -(Vector2 a,Vector2 b)=>new Vector2(a.x-b.x,a.y-b.y);public static Vector2 operator *(Vector2 a,float b)=>new Vector2(a.x*b,a.y*b);public static float Distance(Vector2 a,Vector2 b)=>(float)Math.Sqrt((a.x-b.x)*(a.x-b.x)+(a.y-b.y)*(a.y-b.y)); }
 public struct Vector3 { public float x,y,z;public Vector3(float x,float y,float z){this.x=x;this.y=y;this.z=z;}public static Vector3 zero=>new Vector3(0,0,0);public static Vector3 one=>new Vector3(1,1,1);public static Vector3 forward=>new Vector3(0,0,1);public Vector3 normalized=>this;public static Vector3 up=>new Vector3(0,1,0);public static Vector3 down=>new Vector3(0,-1,0);public static Vector3 back=>new Vector3(0,0,-1);public static Vector3 operator +(Vector3 a,Vector3 b)=>new Vector3(a.x+b.x,a.y+b.y,a.z+b.z);public static Vector3 operator -(Vector3 a,Vector3 b)=>new Vector3(a.x-b.x,a.y-b.y,a.z-b.z);public static Vector3 operator *(Vector3 a,float b)=>new Vector3(a.x*b,a.y*b,a.z*b);public static Vector3 Lerp(Vector3 a,Vector3 b,float t)=>a+(b-a)*t;public static Vector3 Cross(Vector3 a,Vector3 b)=>new Vector3(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x); }
 public struct Quaternion { public static Quaternion identity=>new Quaternion();public static Quaternion Euler(float x,float y,float z)=>new Quaternion();public static Quaternion operator *(Quaternion a,Quaternion b)=>new Quaternion();public static Vector3 operator *(Quaternion q,Vector3 v)=>v; }
 public struct Color { public float r,g,b,a;public Color(float r,float g,float b,float a=1){this.r=r;this.g=g;this.b=b;this.a=a;}public static Color white=>new Color(1,1,1,1);public static Color Lerp(Color a,Color b,float t)=>new Color(a.r+(b.r-a.r)*t,a.g+(b.g-a.g)*t,a.b+(b.b-a.b)*t,a.a+(b.a-a.a)*t); }
 public static class Mathf { public const float PI=(float)Math.PI,Deg2Rad=(float)(Math.PI/180.0),Rad2Deg=(float)(180.0/Math.PI);public static float Clamp(float v,float min,float max)=>Math.Max(min,Math.Min(max,v));public static int Clamp(int v,int min,int max)=>Math.Max(min,Math.Min(max,v));public static float Clamp01(float v)=>Clamp(v,0,1);public static float Max(float a,float b)=>Math.Max(a,b);public static float Min(float a,float b)=>Math.Min(a,b);public static float Abs(float v)=>Math.Abs(v);public static float Sin(float v)=>(float)Math.Sin(v);public static float Atan(float v)=>(float)Math.Atan(v);public static float Tan(float v)=>(float)Math.Tan(v); }
 public enum PrimitiveType { Sphere,Capsule,Cylinder,Cube,Plane } public enum TouchPhase { Began,Moved,Stationary,Ended,Canceled }
 public struct Touch { public Vector2 position,deltaPosition;public TouchPhase phase; }
 public static class Input { public static int touchCount;public static Vector2 mousePosition,mouseScrollDelta;public static Touch GetTouch(int i)=>new Touch();public static bool GetMouseButtonDown(int b)=>false;public static bool GetMouseButtonUp(int b)=>false;public static float GetAxis(string n)=>0; }
 public struct Ray{} public struct RaycastHit{public Collider collider;} public static class Physics{public static bool Raycast(Ray r,out RaycastHit h,float d){h=default;return false;}}
 public class Collider:Component{} public class CapsuleCollider:Collider{public Vector3 center;public float height,radius;}
 public static class Resources{public static T Load<T>(string path) where T:class=>null;}
 public class Renderer:Component{public Material sharedMaterial;public Material material{get=>sharedMaterial;set=>sharedMaterial=value;}} public class Shader:Object{public static Shader Find(string n)=>new Shader();}
 public class Material:Object{public Color color;public Material(Shader s){}public bool HasProperty(string n)=>true;public void SetFloat(string n,float v){}}
 public enum CameraClearFlags{Skybox,SolidColor,Depth,Nothing} public class Camera:Behaviour{public static Camera main;public float fieldOfView;public CameraClearFlags clearFlags;public Color backgroundColor;public Ray ScreenPointToRay(Vector2 p)=>new Ray();}
 public enum LightType{Directional,Point,Spot,Area} public enum LightShadows{None,Hard,Soft} public class Light:Behaviour{public LightType type;public float intensity;public Color color;public LightShadows shadows;public float shadowStrength;}
 public static class Debug{public static void Log(object message){}}
 public static class RenderSettings{public static Color ambientLight,fogColor;public static bool fog;public static float fogDensity;}
 public static class Screen{public static int width=1280,height=720;} public static class Time{public static float deltaTime=.016f;public static float time;}
 public class Texture2D:Object{} public class WaitForSeconds{public WaitForSeconds(float s){}}
 public struct Rect{public Rect(float x,float y,float w,float h){}}
 public struct Matrix4x4{public static Matrix4x4 TRS(Vector3 p,Quaternion q,Vector3 s)=>new Matrix4x4();}
 public enum FontStyle{Normal,Bold,Italic} public enum TextAnchor{MiddleLeft,MiddleRight}
 public class GUIStyleState{public Color textColor;} public class GUIStyle{public int fontSize;public FontStyle fontStyle;public TextAnchor alignment;public GUIStyleState normal=new GUIStyleState();public GUIStyle(){}public GUIStyle(GUIStyle o){}}
 public class GUIContent{public static GUIContent none=new GUIContent();} public class GUISkin{public GUIStyle label=new GUIStyle();}
 public static class GUI{public static Matrix4x4 matrix;public static Color color;public static GUISkin skin=new GUISkin();public static void Box(Rect r,GUIContent c){}public static void Label(Rect r,string s){}public static void Label(Rect r,string s,GUIStyle g){}public static bool Button(Rect r,string s)=>false;public static Vector2 BeginScrollView(Rect r,Vector2 p,Rect v)=>p;public static void EndScrollView(){}}
 public static class PlayerPrefs
 {
  static readonly Dictionary<string,string> strings=new Dictionary<string,string>();
  static readonly Dictionary<string,int> ints=new Dictionary<string,int>();
  public static bool HasKey(string key)=>strings.ContainsKey(key)||ints.ContainsKey(key);
  public static string GetString(string key,string fallback="")=>strings.TryGetValue(key,out var value)?value:fallback;
  public static void SetString(string key,string value)=>strings[key]=value;
  public static int GetInt(string key,int fallback=0)=>ints.TryGetValue(key,out var value)?value:fallback;
  public static void SetInt(string key,int value)=>ints[key]=value;
  public static void DeleteKey(string key){strings.Remove(key);ints.Remove(key);}
  public static void Save(){}
 }
 public static class GUIUtility { public static string systemCopyBuffer; }
}
