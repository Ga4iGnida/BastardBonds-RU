using UnityEngine;

// The scripts lay out their HUD and hit tests on a fixed 1280 x 720 canvas.
// Keep Unity's real screen coordinates for tk2d raycasts and IMGUI.
public static class DisplayRU {
    static int desktopW, desktopH;
    // Unity 4 sometimes reports its 720p startup window as currentResolution.
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern System.IntPtr GetDC(System.IntPtr hwnd);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern int ReleaseDC(System.IntPtr hwnd,System.IntPtr dc);
    [System.Runtime.InteropServices.DllImport("gdi32.dll")]
    static extern int GetDeviceCaps(System.IntPtr dc,int index);
    static float Scale {get{return Mathf.Min(Screen.width/1280f,Screen.height/720f);}}
    public static int Width(){return 1280;}
    public static int Height(){return 720;}
    public static Vector3 Logical(Vector3 p){
        float s=Scale;
        return new Vector3((p.x-Screen.width*.5f)/s+640,(p.y-Screen.height*.5f)/s+360,p.z);
    }
    public static Vector3 Mouse(){return Logical(Input.mousePosition);}
    public static Vector3 Project(Camera camera,Vector3 position){return Logical(camera.WorldToScreenPoint(position));}
    public static Rect Fit(Rect r){
        float w=1280f*Scale/Screen.width,h=720f*Scale/Screen.height;
        return new Rect((1-w)*.5f+r.x*w,(1-h)*.5f+r.y*h,r.width*w,r.height*h);
    }
    public static void Resolution(int w,int h,bool full){
        if(desktopW==0){
            var frame = new GameObject("BBRU.Frame");
            UnityEngine.Object.DontDestroyOnLoad(frame);
            frame.AddComponent<FrameRU>();
            desktopW=Screen.currentResolution.width;
            desktopH=Screen.currentResolution.height;
            var dc=GetDC(System.IntPtr.Zero);
            if(dc!=System.IntPtr.Zero){
                try{
                    int x=GetDeviceCaps(dc,118),y=GetDeviceCaps(dc,117);
                    if(x>=800 && y>=600){desktopW=x;desktopH=y;}
                }finally{ReleaseDC(System.IntPtr.Zero,dc);}
            }
        }
        if(full && desktopW>=800 && desktopH>=600){w=desktopW;h=desktopH;}
        else if(!full && desktopW<1280){w=desktopW;h=Mathf.Min(desktopH,720);}
        Screen.SetResolution(w,h,full);
    }
    public static void Begin(){
        if(Event.current.type==EventType.Repaint){
            Color old=GUI.color;
            GUI.color=Color.black;
            Rect r=Fit(new Rect(0,0,1,1));
            float x=r.x*Screen.width,y=r.y*Screen.height;
            if(y>0){
                GUI.DrawTexture(new Rect(0,0,Screen.width,y),Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(0,Screen.height-y,Screen.width,y),Texture2D.whiteTexture);
            }
            if(x>0){
                GUI.DrawTexture(new Rect(0,0,x,Screen.height),Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(Screen.width-x,0,x,Screen.height),Texture2D.whiteTexture);
            }
            GUI.color=old;
        }
    }
    public static Matrix4x4 Matrix(){
        float s=Scale;
        return Matrix4x4.TRS(new Vector3(Screen.width*.5f-640*s,Screen.height*.5f-360*s,0),
            Quaternion.identity,new Vector3(s,s,1));
    }
}

public sealed class FrameRU : MonoBehaviour {
    int w,h,scene=-1,count;
    void LateUpdate(){
        int n=Camera.allCamerasCount;
        if(w==Screen.width && h==Screen.height && scene==Application.loadedLevel && n==count)return;
        var full=new Rect(0,0,1,1);
        var fit=DisplayRU.Fit(full);
        foreach(Camera c in Camera.allCameras){
            if(c.targetTexture!=null)continue;
            var r=c.rect;
            if(Mathf.Abs(r.center.x-.5f)<.001f && Mathf.Abs(r.center.y-.5f)<.001f &&
               (r.width>.999f || r.height>.999f)){
                c.rect=fit;
                c.aspect=16f/9f;
            }
        }
        w=Screen.width;h=Screen.height;scene=Application.loadedLevel;count=n;
    }
    void OnGUI(){DisplayRU.Begin();}
}
