// Compile-time declarations only. Never distribute the temporary UnityEngine.dll.
// Keep field vs property, numeric constants and method signatures compatible with Steam 1.2.9.
#pragma warning disable 0626, 0660, 0661, 0824
namespace UnityEngine {
    public enum KeyCode { F2=283 }
    public enum EventType { KeyDown=4, Repaint=7 }
    public enum TextureFormat { RGBA32=4, ARGB32=5 }
    public enum RenderTextureFormat { ARGB32=0 }
    public enum FilterMode { Point=0, Bilinear=1 }
    public enum TextureWrapMode { Clamp=1 }
    public enum HideFlags { HideAndDontSave=13 }

    public struct Vector2 { public float x,y; }
    public struct Vector3 {
        public float x,y,z;
        public extern Vector3(float x,float y,float z);
        public static Vector3 one {get { throw new System.NotSupportedException(); }}
    }
    public struct Quaternion { public static Quaternion identity {get { throw new System.NotSupportedException(); }} }
    public struct Matrix4x4 {
        public static extern Matrix4x4 TRS(Vector3 p,Quaternion q,Vector3 s);
    }
    public struct Rect {
        public extern Rect(float x,float y,float w,float h);
        public float x {get { throw new System.NotSupportedException(); }}
        public float y {get { throw new System.NotSupportedException(); }}
        public float width {get { throw new System.NotSupportedException(); }}
        public float height {get { throw new System.NotSupportedException(); }}
        public Vector2 center {get { throw new System.NotSupportedException(); }}
        public extern bool Contains(Vector2 p);
    }
    public struct Color32 {
        public byte r,g,b,a;
        public extern Color32(byte r,byte g,byte b,byte a);
    }
    public struct Color {
        public extern Color(float r,float g,float b,float a);
        public static Color black {get { throw new System.NotSupportedException(); }}
    }
    public struct CharacterInfo { public int index; public Rect vert,uv; public float width; }
    public struct Resolution {
        public int width {get { throw new System.NotSupportedException(); }}
        public int height {get { throw new System.NotSupportedException(); }}
    }
    public class Object {
        public string name {get { throw new System.NotSupportedException(); }}
        public HideFlags hideFlags {set { throw new System.NotSupportedException(); }}
        public extern int GetInstanceID();
        public static extern implicit operator bool(Object o);
        public static extern bool operator ==(Object a,Object b);
        public static extern bool operator !=(Object a,Object b);
        public static extern void Destroy(Object o);
        public static extern void DontDestroyOnLoad(Object o);
    }
    public class Component : Object {
        public Transform transform {get { throw new System.NotSupportedException(); }}
        public extern T GetComponent<T>() where T:Component;
    }
    public class MonoBehaviour : Component {}
    public class GameObject : Object {
        public extern GameObject(string name);
        public Transform transform {get { throw new System.NotSupportedException(); }}
        public extern T AddComponent<T>() where T:Component;
    }
    public class Transform : Component {
        public Transform parent {set { throw new System.NotSupportedException(); }}
        public Vector3 localPosition {set { throw new System.NotSupportedException(); }}
        public Vector3 localScale {set { throw new System.NotSupportedException(); }}
        public Quaternion localRotation {set { throw new System.NotSupportedException(); }}
    }
    public class Camera : Component {
        public static int allCamerasCount {get { throw new System.NotSupportedException(); }}
        public static Camera[] allCameras {get { throw new System.NotSupportedException(); }}
        public extern Vector3 WorldToScreenPoint(Vector3 p);
        public Rect rect {get { throw new System.NotSupportedException(); }set { throw new System.NotSupportedException(); }}
        public float aspect {set { throw new System.NotSupportedException(); }}
        public RenderTexture targetTexture {get { throw new System.NotSupportedException(); }}
    }
    public class Mesh : Object {}
    public class MeshFilter : Component { public Mesh sharedMesh {get { throw new System.NotSupportedException(); }set { throw new System.NotSupportedException(); }} }
    public class Renderer : Component {
        public Material sharedMaterial {get { throw new System.NotSupportedException(); }}
        public Material material {set { throw new System.NotSupportedException(); }}
    }
    public class MeshRenderer : Renderer {}
    public class TextMesh : Component {
        public Font font {get { throw new System.NotSupportedException(); }}
        public string text {get { throw new System.NotSupportedException(); }set { throw new System.NotSupportedException(); }}
    }
    public class Font : Object {
        public Material material {get { throw new System.NotSupportedException(); }}
        public CharacterInfo[] characterInfo {get { throw new System.NotSupportedException(); }set { throw new System.NotSupportedException(); }}
        public extern bool GetCharacterInfo(char c,out CharacterInfo info);
    }
    public class Texture : Object {
        public int width {get { throw new System.NotSupportedException(); }}
        public int height {get { throw new System.NotSupportedException(); }}
        public FilterMode filterMode {get { throw new System.NotSupportedException(); }set { throw new System.NotSupportedException(); }}
        public TextureWrapMode wrapMode {get { throw new System.NotSupportedException(); }set { throw new System.NotSupportedException(); }}
    }
    public class Texture2D : Texture {
        public extern Texture2D(int w,int h,TextureFormat f,bool mip);
        public static Texture2D whiteTexture {get { throw new System.NotSupportedException(); }}
        public extern bool LoadImage(byte[] b);
        public extern Color32[] GetPixels32();
        public extern void SetPixels32(Color32[] p);
        public extern void Apply(bool mip);
        public extern void Apply();
        public extern void ReadPixels(Rect r,int x,int y);
    }
    public class RenderTexture : Texture {
        public static RenderTexture active {get { throw new System.NotSupportedException(); }set { throw new System.NotSupportedException(); }}
        public static extern RenderTexture GetTemporary(int w,int h,int d,RenderTextureFormat f);
        public static extern void ReleaseTemporary(RenderTexture t);
    }
    public class Shader : Object { public static extern Shader Find(string name); }
    public class Material : Object {
        public extern Material(Material m);
        public extern Material(Shader s);
        public Texture mainTexture {get { throw new System.NotSupportedException(); }set { throw new System.NotSupportedException(); }}
        public extern void SetColor(string name,Color c);
    }
    public class GUIStyle { public static GUIStyle none {get { throw new System.NotSupportedException(); }} }
    public class Event {
        public static Event current {get { throw new System.NotSupportedException(); }}
        public EventType type {get { throw new System.NotSupportedException(); }}
        public KeyCode keyCode {get { throw new System.NotSupportedException(); }}
        public Vector2 mousePosition {get { throw new System.NotSupportedException(); }}
    }
    public static class GUI {
        public static Matrix4x4 matrix {get { throw new System.NotSupportedException(); }set { throw new System.NotSupportedException(); }}
        public static Color color {get { throw new System.NotSupportedException(); }set { throw new System.NotSupportedException(); }}
        public static extern bool Button(Rect r,string s,GUIStyle style);
        public static extern void DrawTexture(Rect r,Texture t);
        public static extern void DrawTextureWithTexCoords(Rect r,Texture t,Rect uv);
    }
    public static class Graphics { public static extern void Blit(Texture t,RenderTexture rt); }
    public static class Resources { public static extern Object[] FindObjectsOfTypeAll(System.Type t); }
    public static class Time { public static float realtimeSinceStartup {get { throw new System.NotSupportedException(); }} }
    public static class Input { public static Vector3 mousePosition {get { throw new System.NotSupportedException(); }} }
    public static class Screen {
        public static int width {get { throw new System.NotSupportedException(); }}
        public static int height {get { throw new System.NotSupportedException(); }}
        public static Resolution currentResolution {get { throw new System.NotSupportedException(); }}
        public static extern void SetResolution(int w,int h,bool full);
    }
    public static class Mathf {
        public static extern float Abs(float x);
        public static extern float Min(float a,float b);
        public static extern int Min(int a,int b);
    }
    public static class Application {
        public static int loadedLevel {get { throw new System.NotSupportedException(); }}
        public static string dataPath {get { throw new System.NotSupportedException(); }}
        public static extern void LoadLevel(int i);
    }
    public static class Debug { public static extern void LogWarning(object message); }
    public static class PlayerPrefs {
        public static extern void SetInt(string key,int value);
        public static extern int GetInt(string key,int fallback);
        public static extern void Save();
    }
}
