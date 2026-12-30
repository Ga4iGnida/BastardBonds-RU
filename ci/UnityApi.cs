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
        public static extern Vector3 one {get;}
    }
    public struct Quaternion { public static extern Quaternion identity {get;} }
    public struct Matrix4x4 {
        public static extern Matrix4x4 TRS(Vector3 p,Quaternion q,Vector3 s);
    }
    public struct Rect {
        public extern Rect(float x,float y,float w,float h);
        public extern float x {get;}
        public extern float y {get;}
        public extern float width {get;}
        public extern float height {get;}
        public extern Vector2 center {get;}
        public extern bool Contains(Vector2 p);
    }
    public struct Color32 {
        public byte r,g,b,a;
        public extern Color32(byte r,byte g,byte b,byte a);
    }
    public struct Color {
        public extern Color(float r,float g,float b,float a);
        public static extern Color black {get;}
    }
    public struct CharacterInfo { public int index; public Rect vert,uv; public float width; }
    public struct Resolution {
        public extern int width {get;}
        public extern int height {get;}
    }
    public class Object {
        public extern string name {get;}
        public extern HideFlags hideFlags {set;}
        public extern int GetInstanceID();
        public static extern implicit operator bool(Object o);
        public static extern bool operator ==(Object a,Object b);
        public static extern bool operator !=(Object a,Object b);
        public static extern void Destroy(Object o);
        public static extern void DontDestroyOnLoad(Object o);
    }
    public class Component : Object {
        public extern Transform transform {get;}
        public extern T GetComponent<T>() where T:Component;
    }
    public class MonoBehaviour : Component {}
    public class GameObject : Object {
        public extern GameObject(string name);
        public extern Transform transform {get;}
        public extern T AddComponent<T>() where T:Component;
    }
    public class Transform : Component {
        public extern Transform parent {set;}
        public extern Vector3 localPosition {set;}
        public extern Vector3 localScale {set;}
        public extern Quaternion localRotation {set;}
    }
    public class Camera : Component {
        public static extern int allCamerasCount {get;}
        public static extern Camera[] allCameras {get;}
        public extern Vector3 WorldToScreenPoint(Vector3 p);
        public extern Rect rect {get;set;}
        public extern float aspect {set;}
        public extern RenderTexture targetTexture {get;}
    }
    public class Mesh : Object {}
    public class MeshFilter : Component { public extern Mesh sharedMesh {get;set;} }
    public class Renderer : Component {
        public extern Material sharedMaterial {get;}
        public extern Material material {set;}
    }
    public class MeshRenderer : Renderer {}
    public class TextMesh : Component {
        public extern Font font {get;}
        public extern string text {get;set;}
    }
    public class Font : Object {
        public extern Material material {get;}
        public extern CharacterInfo[] characterInfo {get;set;}
        public extern bool GetCharacterInfo(char c,out CharacterInfo info);
    }
    public class Texture : Object {
        public extern int width {get;}
        public extern int height {get;}
        public extern FilterMode filterMode {get;set;}
        public extern TextureWrapMode wrapMode {get;set;}
    }
    public class Texture2D : Texture {
        public extern Texture2D(int w,int h,TextureFormat f,bool mip);
        public static extern Texture2D whiteTexture {get;}
        public extern bool LoadImage(byte[] b);
        public extern Color32[] GetPixels32();
        public extern void SetPixels32(Color32[] p);
        public extern void Apply(bool mip);
        public extern void Apply();
        public extern void ReadPixels(Rect r,int x,int y);
    }
    public class RenderTexture : Texture {
        public static extern RenderTexture active {get;set;}
        public static extern RenderTexture GetTemporary(int w,int h,int d,RenderTextureFormat f);
        public static extern void ReleaseTemporary(RenderTexture t);
    }
    public class Shader : Object { public static extern Shader Find(string name); }
    public class Material : Object {
        public extern Material(Material m);
        public extern Material(Shader s);
        public extern Texture mainTexture {get;set;}
        public extern void SetColor(string name,Color c);
    }
    public class GUIStyle { public static extern GUIStyle none {get;} }
    public class Event {
        public static extern Event current {get;}
        public extern EventType type {get;}
        public extern KeyCode keyCode {get;}
        public extern Vector2 mousePosition {get;}
    }
    public static class GUI {
        public static extern Matrix4x4 matrix {get;set;}
        public static extern Color color {get;set;}
        public static extern bool Button(Rect r,string s,GUIStyle style);
        public static extern void DrawTexture(Rect r,Texture t);
        public static extern void DrawTextureWithTexCoords(Rect r,Texture t,Rect uv);
    }
    public static class Graphics { public static extern void Blit(Texture t,RenderTexture rt); }
    public static class Resources { public static extern Object[] FindObjectsOfTypeAll(System.Type t); }
    public static class Time { public static extern float realtimeSinceStartup {get;} }
    public static class Input { public static extern Vector3 mousePosition {get;} }
    public static class Screen {
        public static extern int width {get;}
        public static extern int height {get;}
        public static extern Resolution currentResolution {get;}
        public static extern void SetResolution(int w,int h,bool full);
    }
    public static class Mathf {
        public static extern float Abs(float x);
        public static extern float Min(float a,float b);
        public static extern int Min(int a,int b);
    }
    public static class Application {
        public static extern int loadedLevel {get;}
        public static extern string dataPath {get;}
        public static extern void LoadLevel(int i);
    }
    public static class Debug { public static extern void LogWarning(object message); }
    public static class PlayerPrefs {
        public static extern void SetInt(string key,int value);
        public static extern int GetInt(string key,int fallback);
        public static extern void Save();
    }
}
