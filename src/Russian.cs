using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

public static class Russian {
    static Dictionary<int,string[]> originals = new Dictionary<int,string[]>();
    static bool enabled=PlayerPrefs.GetInt("BBRU.Language",1)!=0;
    public static void Menu(){
        EnsureAtlasPatched();
        if(!Alphabet.Current)return;
        var savedMatrix=GUI.matrix;
        GUI.matrix=DisplayRU.Matrix();
        var area=new Rect(18,642,260,40);
        bool clicked=GUI.Button(area,"",GUIStyle.none);
        if(Event.current.type==EventType.Repaint){
            var font=Alphabet.Current;
            float x=area.x;
            float y=area.y+(area.Contains(Event.current.mousePosition)?2:5);
            foreach(char ch in (enabled?"English (F2)":"Русский (F2)")){
                CharacterInfo c;
                if(ch==' '){x+=12;continue;}
                if(font.GetCharacterInfo(ch,out c)){
                    GUI.DrawTextureWithTexCoords(new Rect(x,y,c.vert.width*2,-c.vert.height*2),font.material.mainTexture,c.uv);
                    x+=c.width*2;
                }
            }
        }
        GUI.matrix=savedMatrix;
        if(clicked ||
           Event.current.type==EventType.KeyDown && Event.current.keyCode==KeyCode.F2){
            Switch();
        }
    }
    static Dictionary<int,Texture> origHelpTex = new Dictionary<int,Texture>();
    static Dictionary<string,Texture2D> ruHelpTex = new Dictionary<string,Texture2D>();
    public static Material PatchHelp(Material m){
        try{
            if(m==null || m.mainTexture==null)return m;
            int id=m.GetInstanceID();
            Texture orig;
            if(!origHelpTex.TryGetValue(id,out orig)){
                orig=m.mainTexture;
                origHelpTex[id]=orig;
            }
            if(!enabled){
                if(m.mainTexture!=orig)m.mainTexture=orig;
                return m;
            }
            string nm=orig.name;
            Texture2D ruTex;
            if(!ruHelpTex.TryGetValue(nm,out ruTex)){
                string p=Path.Combine(Path.Combine(Application.dataPath,"Managed/BBRU_Help"),nm+".png");
                if(File.Exists(p)){
                    byte[] bytes=File.ReadAllBytes(p);
                    ruTex=new Texture2D(2,2,TextureFormat.ARGB32,false);
                    ruTex.LoadImage(bytes);
                    ruTex.filterMode=FilterMode.Bilinear;
                    ruTex.wrapMode=TextureWrapMode.Clamp;
                }
                ruHelpTex[nm]=ruTex;
            }
            if(ruTex!=null && m.mainTexture!=ruTex)m.mainTexture=ruTex;
        }catch(Exception e){Debug.LogWarning(e.Message);}
        return m;
    }
    // Tight (x1, y1, x2, y2) bounds (top-down 1280x720 coords) of baked English labels on BB_Lukatt_COMPILED.
    // Only coordinates are stored — zero original game pixels are included in the mod.
    static readonly int[,] MapLabelRects = {
        {  8,  42, 244, 114}, {892,   0, 1122,  69}, {  4, 630, 178, 714},
        {232, 195, 328, 222}, {418, 110, 522, 146},  {577, 155, 675, 191},
        {794, 148, 882, 184}, {456, 215, 532, 241},  {508, 260, 592, 288},
        {837, 224, 916, 260}, {926, 272, 1014, 308}, {1018, 280, 1130, 308},
        {224, 308, 340, 344}, {357, 324, 447, 360},  { 22, 378, 148, 402},
        {176, 422, 248, 466}, {437, 403, 567, 445},  {613, 365, 683, 399},
        {698, 304, 774, 338}, {696, 412, 766, 446},  {820, 464, 896, 500},
        {972, 438, 1064, 474},{106, 568, 216, 592},  {302, 548, 398, 572},
        {452, 509, 536, 551}, {584, 548, 672, 572},  {760, 590, 856, 626},
        {909, 547, 1015, 577},{496, 656, 686, 680}
    };
    static Texture2D EraseMapLabels(Texture2D src){
        int W=src.width, H=src.height;
        Color32[] px=src.GetPixels32();
        float[] R=new float[W*H], G=new float[W*H], B=new float[W*H];
        for(int i=0;i<px.Length;i++){R[i]=px[i].r;G[i]=px[i].g;B[i]=px[i].b;}
        for(int ri=0;ri<MapLabelRects.GetLength(0);ri++){
            int x1=MapLabelRects[ri,0], y1=MapLabelRects[ri,1], x2=MapLabelRects[ri,2], y2=MapLabelRects[ri,3];
            bool isBig=(x2-x1>160 && y2-y1>60);
            int pad=8;
            int px1=x1-pad<0?0:x1-pad, py1=y1-pad<0?0:y1-pad;
            int px2=x2+pad>W?W:x2+pad, py2=y2+pad>H?H:y2+pad;
            int sw=px2-px1, sh=py2-py1;
            int ix1=x1-px1, iy1=y1-py1, ix2=x2-px1, iy2=y2-py1;
            float[] sr=new float[sw*sh], sg=new float[sw*sh], sb=new float[sw*sh];
            float[] L=new float[sw*sh], S=new float[sw*sh];
            for(int y=0;y<sh;y++){
                int sy=H-1-(py1+y); // Unity Texture2D is bottom-to-top
                for(int x=0;x<sw;x++){
                    int si=sy*W+(px1+x), di=y*sw+x;
                    float rv=R[si], gv=G[si], bv=B[si];
                    sr[di]=rv; sg[di]=gv; sb[di]=bv;
                    L[di]=0.299f*rv+0.587f*gv+0.114f*bv;
                    float mx=rv>gv?(rv>bv?rv:bv):(gv>bv?gv:bv);
                    float mn=rv<gv?(rv<bv?rv:bv):(gv<bv?gv:bv);
                    S[di]=mx-mn;
                }
            }
            // Fast integral-image box blur for local background estimate
            int rad=isBig?10:5;
            float[] bgL=new float[sw*sh], bgS=new float[sw*sh];
            float[] tmpL=new float[sw*sh], tmpS=new float[sw*sh];
            float inv=1f/(2*rad+1);
            for(int y=0;y<sh;y++){
                int row=y*sw;
                for(int x=0;x<sw;x++){
                    float sL=0f, sS=0f;
                    for(int k=-rad;k<=rad;k++){
                        int xx=x+k; if(xx<0)xx=0; else if(xx>=sw)xx=sw-1;
                        sL+=L[row+xx]; sS+=S[row+xx];
                    }
                    tmpL[row+x]=sL*inv; tmpS[row+x]=sS*inv;
                }
            }
            for(int y=0;y<sh;y++){
                for(int x=0;x<sw;x++){
                    float sL=0f, sS=0f;
                    for(int k=-rad;k<=rad;k++){
                        int yy=y+k; if(yy<0)yy=0; else if(yy>=sh)yy=sh-1;
                        sL+=tmpL[yy*sw+x]; sS+=tmpS[yy*sw+x];
                    }
                    bgL[y*sw+x]=sL*inv; bgS[y*sw+x]=sS*inv;
                }
            }
            bool[] m=new bool[sw*sh];
            for(int y=iy1;y<iy2;y++){
                for(int x=ix1;x<ix2;x++){
                    int i=y*sw+x;
                    float l=L[i], s=S[i], bl=bgL[i], bs=bgS[i];
                    if(isBig){
                        if((l>bl+10f && s<42f) || (l<bl-12f && s<36f) || (l>110f && s<32f) || (l<22f && s<30f))
                            m[i]=true;
                    } else {
                        float smB=bs+14f>38f?bs+14f:38f;
                        float smD=bs+12f>34f?bs+12f:34f;
                        if((l>bl+16f && s<smB) || (l<bl-16f && s<smD) || (l>140f && s<28f && l>bl+6f) || (l<42f && s<24f))
                            m[i]=true;
                    }
                }
            }
            // Dilate mask by 2px to catch anti-aliased fringe and thin dark drop shadows
            for(int d=0;d<2;d++){
                bool[] nm=(bool[])m.Clone();
                for(int y=0;y<sh;y++){
                    for(int x=0;x<sw;x++){
                        int i=y*sw+x;
                        if(m[i])continue;
                        if((y>0 && m[i-sw]) || (y<sh-1 && m[i+sw]) || (x>0 && m[i-1]) || (x<sw-1 && m[i+1]))
                            nm[i]=true;
                    }
                }
                m=nm;
            }
            // Wavefront fill strictly from unmasked neighbors (zero Coons streaking)
            bool[] known=new bool[sw*sh];
            for(int i=0;i<m.Length;i++) known[i]=!m[i];
            float[] fr=(float[])sr.Clone(), fg=(float[])sg.Clone(), fb=(float[])sb.Clone();
            for(int it=0;it<30;it++){
                bool any=false;
                bool[] nk=(bool[])known.Clone();
                float[] nr=(float[])fr.Clone(), ng=(float[])fg.Clone(), nb=(float[])fb.Clone();
                for(int y=0;y<sh;y++){
                    for(int x=0;x<sw;x++){
                        int i=y*sw+x;
                        if(known[i])continue;
                        float ws=0f, rs=0f, gs=0f, bs=0f;
                        for(int dy=-1;dy<=1;dy++){
                            int ny=y+dy; if(ny<0 || ny>=sh)continue;
                            for(int dx=-1;dx<=1;dx++){
                                if(dx==0 && dy==0)continue;
                                int nx=x+dx; if(nx<0 || nx>=sw)continue;
                                int ni=ny*sw+nx;
                                if(!known[ni])continue;
                                float w=(dx==0 || dy==0)?1f:0.7f;
                                ws+=w; rs+=fr[ni]*w; gs+=fg[ni]*w; bs+=fb[ni]*w;
                            }
                        }
                        if(ws>0.01f){
                            float iw=1f/ws;
                            nr[i]=rs*iw; ng[i]=gs*iw; nb[i]=bs*iw;
                            nk[i]=true; any=true;
                        }
                    }
                }
                known=nk; fr=nr; fg=ng; fb=nb;
                if(!any)break;
            }
            // 10 Laplace smoothing passes strictly over masked pixels
            for(int it=0;it<10;it++){
                float[] nr=(float[])fr.Clone(), ng=(float[])fg.Clone(), nb=(float[])fb.Clone();
                for(int y=0;y<sh;y++){
                    for(int x=0;x<sw;x++){
                        int i=y*sw+x;
                        if(!m[i])continue;
                        int y0=y>0?y-1:0, y1n=y<sh-1?y+1:sh-1, x0=x>0?x-1:0, x1n=x<sw-1?x+1:sw-1;
                        int n0=y0*sw+x, n1=y1n*sw+x, n2=y*sw+x0, n3=y*sw+x1n;
                        nr[i]=0.25f*(fr[n0]+fr[n1]+fr[n2]+fr[n3]);
                        ng[i]=0.25f*(fg[n0]+fg[n1]+fg[n2]+fg[n3]);
                        nb[i]=0.25f*(fb[n0]+fb[n1]+fb[n2]+fb[n3]);
                    }
                }
                fr=nr; fg=ng; fb=nb;
            }
            for(int y=0;y<sh;y++){
                int sy=H-1-(py1+y);
                for(int x=0;x<sw;x++){
                    int si=sy*W+(px1+x), di=y*sw+x;
                    if(!m[di])continue;
                    int rr=(int)(fr[di]+0.5f), gg=(int)(fg[di]+0.5f), bb=(int)(fb[di]+0.5f);
                    px[si]=new Color32(
                        (byte)(rr<0?0:(rr>255?255:rr)),
                        (byte)(gg<0?0:(gg>255?255:gg)),
                        (byte)(bb<0?0:(bb>255?255:bb)),
                        px[si].a);
                }
            }
        }
        Texture2D dst=new Texture2D(W,H,TextureFormat.ARGB32,false);
        dst.filterMode=src.filterMode;
        dst.wrapMode=src.wrapMode;
        dst.SetPixels32(px);
        dst.Apply(false);
        return dst;
    }
    static Dictionary<int,Texture> origAtlasMats = new Dictionary<int,Texture>();
    static Dictionary<int,Texture2D> ruAtlasByTex = new Dictionary<int,Texture2D>();
    static int lastAtlasLevel = -999;
    static bool lastAtlasEnabled;
    static float nextAtlasScan;
    static int atlasScansLeft;
    static void EnsureAtlasPatched(){
        try{
            int lvl=Application.loadedLevel;
            if(lvl!=lastAtlasLevel || enabled!=lastAtlasEnabled){
                lastAtlasLevel=lvl; lastAtlasEnabled=enabled;
                atlasScansLeft=6; nextAtlasScan=0f;
            }
            if(atlasScansLeft<=0 || Time.realtimeSinceStartup<nextAtlasScan)return;
            nextAtlasScan=Time.realtimeSinceStartup+0.6f;
            atlasScansLeft--;
            UnityEngine.Object[] objs=Resources.FindObjectsOfTypeAll(typeof(Material));
            bool hasUi=false, hasWorld=false, has128=false;
            string helpDir=Path.Combine(Application.dataPath,"Managed/BBRU_Help");
            string pUi=Path.Combine(helpDir,"BBRU_Atlas.png");
            string pW=Path.Combine(helpDir,"BBRU_Atlas4.png");
            string p128=Path.Combine(helpDir,"BBRU_Atlas128.png");
            for(int i=0;i<objs.Length;i++){
                Material m=objs[i] as Material;
                if(m==null || m.mainTexture==null)continue;
                int id=m.GetInstanceID();
                Texture orig;
                if(!origAtlasMats.TryGetValue(id,out orig)){
                    Texture t=m.mainTexture;
                    if(m.name=="Hidden/BlitCopy" || t.name!="atlas0")continue;
                    bool okSz=(t.width==1024 && t.height==1024)||(t.width==2048 && t.height==2048)||(t.width==128 && t.height==128);
                    if(!okSz)continue;
                    orig=t;
                    origAtlasMats[id]=orig;
                }
                if(!enabled){
                    if(m.mainTexture!=orig)m.mainTexture=orig;
                    continue;
                }
                int mode=orig.width==1024?0:(orig.width==2048?1:2);
                int tid=orig.GetInstanceID();
                Texture2D patched;
                if(!ruAtlasByTex.TryGetValue(tid,out patched)){
                    string pp=mode==0?pUi:(mode==1?pW:p128);
                    if(File.Exists(pp)) patched=BuildPatchedAtlas(orig,pp,mode);
                    ruAtlasByTex[tid]=patched;
                }
                if(patched!=null){
                    if(mode==0) hasUi=true; else if(mode==1) hasWorld=true; else has128=true;
                    if(m.mainTexture!=patched) m.mainTexture=patched;
                }
            }
            if(!enabled || (hasUi && hasWorld && has128)) atlasScansLeft=0;
        }catch(Exception e){Debug.LogWarning(e.Message);}
    }
    static void ClearTopRect(Color32[] dp,int W,int H,int x1,int y1,int x2,int y2){
        for(int y=y1;y<y2;y++){
            int row=(H-1-y)*W;
            for(int x=x1;x<x2;x++) dp[row+x]=new Color32(0,0,0,0);
        }
    }
    // mode: 0 = sharedassets0 UI atlas0 (1024->2048), 1 = world atlas0 (2048), 2 = sharedassets1 small atlas0 (128->256)
    static Texture2D BuildPatchedAtlas(Texture orig,string patchPath,int mode){
        int W=mode==2?256:2048, H=mode==2?256:2048;
        RenderTexture rt=RenderTexture.GetTemporary(W,H,0,RenderTextureFormat.ARGB32);
        FilterMode prevF=orig.filterMode;
        orig.filterMode=FilterMode.Point;
        Graphics.Blit(orig,rt);
        orig.filterMode=prevF;
        RenderTexture prevRt=RenderTexture.active;
        RenderTexture.active=rt;
        Texture2D dst=new Texture2D(W,H,TextureFormat.ARGB32,false);
        dst.ReadPixels(new Rect(0,0,W,H),0,0);
        RenderTexture.active=prevRt;
        RenderTexture.ReleaseTemporary(rt);
        Texture2D patch=new Texture2D(2,2,TextureFormat.ARGB32,false);
        patch.LoadImage(File.ReadAllBytes(patchPath));
        if(patch.width==W && patch.height==H){
            Color32[] dp=dst.GetPixels32();
            Color32[] pp=patch.GetPixels32();
            // Verify exact target atlas pixel signature so unrelated atlas0 textures are NEVER touched!
            if(mode==0){
                Color32 s=dp[(H-1-8*2)*W + 930*2]; // blue EXIT badge interior in sharedassets0 atlas0
                if(!(s.b>150 && s.r<100)){
                    UnityEngine.Object.Destroy(patch); UnityEngine.Object.Destroy(dst); return null;
                }
                ClearTopRect(dp,W,H,912*2,0,928*2,15*2);
            } else if(mode==1){
                Color32 s=dp[(H-1-1837)*W + 84]; // cyan EXIT diamond apex in world atlas0
                if(!(s.b>150 && s.g>110 && s.r<100)){
                    UnityEngine.Object.Destroy(patch); UnityEngine.Object.Destroy(dst); return null;
                }
                ClearTopRect(dp,W,H,74,1842,94,1849);
                ClearTopRect(dp,W,H,113,1842,134,1849);
                ClearTopRect(dp,W,H,1403,1658,1412,1679);
                ClearTopRect(dp,W,H,1403,1697,1412,1718);
            } else {
                Color32 s=dp[(H-1-10*2)*W + 25*2]; // gold-brown LOCK badge in sharedassets1 128x128 atlas0
                if(!(s.r>120 && s.g>80 && s.b<100)){
                    UnityEngine.Object.Destroy(patch); UnityEngine.Object.Destroy(dst); return null;
                }
                ClearTopRect(dp,W,H,17*2,5*2,37*2,12*2);
                ClearTopRect(dp,W,H,82*2,70*2,103*2,77*2);
                ClearTopRect(dp,W,H,15*2,24*2,23*2,42*2);
                ClearTopRect(dp,W,H,46*2,24*2,54*2,42*2);
                ClearTopRect(dp,W,H,44*2,99*2,52*2,118*2);
            }
            for(int i=0;i<pp.Length;i++){
                if(pp[i].a>0) dp[i]=pp[i];
            }
            dst.SetPixels32(dp);
        }
        UnityEngine.Object.Destroy(patch);
        dst.filterMode=FilterMode.Point;
        dst.wrapMode=TextureWrapMode.Clamp;
        dst.hideFlags=HideFlags.HideAndDontSave;
        dst.Apply(false);
        return dst;
    }
    public static void AttachMapLabels(MeshFilter mf){
        EnsureAtlasPatched();
        try{
            if(!enabled || mf==null || mf.sharedMesh==null)return;
            string p=Path.Combine(Path.Combine(Application.dataPath,"Managed/BBRU_Help"),"BB_Lukatt_LABELS.png");
            if(!File.Exists(p))return;
            // Clone & inpaint baked English labels in memory (never mutates sharedMaterial or disk assets)
            MeshRenderer baseMr=mf.GetComponent<MeshRenderer>();
            if(baseMr!=null && baseMr.sharedMaterial!=null){
                Texture2D srcTex=baseMr.sharedMaterial.mainTexture as Texture2D;
                if(srcTex!=null && srcTex.width==1280 && srcTex.height==720){
                    Texture2D cleanTex=EraseMapLabels(srcTex);
                    Material clonedMat=new Material(baseMr.sharedMaterial);
                    clonedMat.mainTexture=cleanTex;
                    baseMr.material=clonedMat;
                }
            }
            byte[] bytes=File.ReadAllBytes(p);
            Texture2D tex=new Texture2D(2,2,TextureFormat.ARGB32,false);
            tex.LoadImage(bytes);
            tex.filterMode=FilterMode.Bilinear;
            tex.wrapMode=TextureWrapMode.Clamp;
            GameObject go=new GameObject("BBRU_MapLabels");
            go.transform.parent=mf.transform;
            go.transform.localPosition=new Vector3(0f,0f,-0.01f);
            go.transform.localRotation=Quaternion.identity;
            go.transform.localScale=Vector3.one;
            MeshFilter cf=go.AddComponent<MeshFilter>();
            cf.sharedMesh=mf.sharedMesh;
            MeshRenderer mr=go.AddComponent<MeshRenderer>();
            Shader sh=Shader.Find("Particles/Alpha Blended");
            if(sh==null)sh=Shader.Find("Transparent/Diffuse");
            if(sh!=null){
                Material mat=new Material(sh);
                mat.mainTexture=tex;
                mat.SetColor("_TintColor",new Color(0.5f,0.5f,0.5f,1f));
                mr.material=mat;
            }
        }catch(Exception e){Debug.LogWarning(e.Message);}
    }
    public static Rect OverworldRect(int which){
        const float sx=1,sy=1;
        return which==0
            ? new Rect(1115f*sx,0f,165f*sx,40f*sy)
            : new Rect(990f*sx,0f,100f*sx,40f*sy);
    }
    public static void Switch(){
            enabled=!enabled;
            PlayerPrefs.SetInt("BBRU.Language",enabled?1:0);
            PlayerPrefs.Save();
            lastAtlasLevel=-999;
            EnsureAtlasPatched();
            Application.LoadLevel(Application.loadedLevel);
    }
    public static string Prepare(string s){
        EnsureAtlasPatched();
        try{return Translate(s);}catch(Exception e){Debug.LogWarning(e.Message);return s;}
    }
    // Keys contain the FNV-1a of the first five characters, length and
    // full hash. This keeps English game scripts out of the release.
    sealed class Entry {
        public int length;
        public ulong hash;
        public string value;
    }
    static readonly Dictionary<ulong,Entry> exact=new Dictionary<ulong,Entry>();
    static readonly Dictionary<ulong,List<Entry>> phrases=new Dictionary<ulong,List<Entry>>();
    static readonly Dictionary<string,string> cache=new Dictionary<string,string>();
    static bool loaded;
    static void Load(){
        foreach(string row in File.ReadAllLines(Application.dataPath+"/Managed/BBRussian.tsv",System.Text.Encoding.UTF8)){
            var p=row.Split('\t');
            if(p.Length<4)continue;
            var k=p[0].Split(':');
            if(k.Length!=3)continue;
            var e=new Entry();
            e.hash=Convert.ToUInt64(k[2],16);
            e.length=Int32.Parse(k[1]);
            e.value=p[1].Replace("\\n","\n");
            exact[e.hash]=e;
            if(p[3]!="F" || e.length<5)continue;
            ulong prefix=Convert.ToUInt64(k[0],16);
            List<Entry> group;
            if(!phrases.TryGetValue(prefix,out group))phrases[prefix]=group=new List<Entry>();
            group.Add(e);
        }
        foreach(var group in phrases.Values)
            group.Sort(delegate(Entry a,Entry b){return b.length.CompareTo(a.length);});
        loaded=true;
    }
    static ulong Hash(string s,int from,int count){
        ulong h=14695981039346656037UL;
        for(int i=from;i<from+count;i++)h=unchecked((h^s[i])*1099511628211UL);
        return h;
    }
    static bool Word(char c){return c>='a' && c<='z' || c>='0' && c<='9';}
    static string Lookup(string s){
        var b=new System.Text.StringBuilder(s.Length);
        int[] offsets=new int[s.Length+1];
        for(int i=0;i<s.Length;i++){
            char c=s[i];
            if(Char.IsWhiteSpace(c)){
                if(b.Length==0 || b[b.Length-1]==' ')continue;
                c=' ';
            }
            offsets[b.Length]=i;
            b.Append(c>='A' && c<='Z'?(char)(c+32):c);
        }
        string n=b.ToString().TrimEnd();
        if(n.Length<2)return s;
        offsets[n.Length]=s.TrimEnd().Length;
        Entry hit;
        if(exact.TryGetValue(Hash(n,0,n.Length),out hit) && hit.length==n.Length)
            return s.Substring(0,offsets[0])+hit.value+s.Substring(offsets[n.Length]);
        var output=new System.Text.StringBuilder();
        int last=0;
        for(int i=0;i<n.Length;){
            if(n[i]==' ' || (i>0 && Word(n[i-1]) && Word(n[i]))){i++;continue;}
            List<Entry> candidates;
            Entry match=null;
            if(i+5<=n.Length && phrases.TryGetValue(Hash(n,i,5),out candidates)){
                foreach(var e in candidates){
                    int end=i+e.length;
                    if(end>n.Length || (end<n.Length && Word(n[end-1]) && Word(n[end])))continue;
                    if(Hash(n,i,e.length)==e.hash){match=e;break;}
                }
            }
            if(match==null){
                int end=i;
                while(end<n.Length && Word(n[end]))end++;
                if(end>i && (i==0 || ", \n(:/+-".IndexOf(n[i-1])>=0)
                    && (end==n.Length || " :/),+-".IndexOf(n[end])>=0)
                    && (s.IndexOf('\n')>=0 || s.IndexOf(':')>=0 || s.IndexOf('+')>=0 || s.IndexOf('/')>=0)
                    && exact.TryGetValue(Hash(n,i,end-i),out hit) && hit.length==end-i)match=hit;
            }
            if(match==null){i++;continue;}
            output.Append(s,last,offsets[i]-last);
            output.Append(match.value);
            i+=match.length;
            last=offsets[i];
        }
        if(last==0){
            if(s.StartsWith("HP ") && s.Length>3 && Char.IsDigit(s[3]))return "ОЗ "+s.Substring(3);
            if(s.StartsWith("Level ") && s.Length>6 && Char.IsDigit(s[6]))return "Уровень "+s.Substring(6);
            return s;
        }
        string res=output.Append(s,last,s.Length-last).ToString();
        if(res.Length>1 && res[0]=='"' && (res.EndsWith("»") || res.EndsWith("».") || res.EndsWith("»!") || res.EndsWith("»?") || res.IndexOf("».")>=0 && res.IndexOf('«')<0))res="«"+res.Substring(1);
        if(res.Length>1 && res.IndexOf('«')>=0 && (res.EndsWith("?\"") || res.EndsWith("!\"") || res.EndsWith(".\"")))res=res.Substring(0,res.Length-1)+"»";
        if(res.StartsWith("«Defendant,"))res="«Подсудимый,"+res.Substring(11);
        else if(res.StartsWith("Defendant - "))res="Подсудимый — "+res.Substring(12);
        else if(res.StartsWith("Defendant — "))res="Подсудимый — "+res.Substring(12);
        else if(res.StartsWith("Defendant: "))res="Подсудимый: "+res.Substring(11);
        else if(res.StartsWith("HP ") && res.Length>3 && Char.IsDigit(res[3]))res="ОЗ "+res.Substring(3);
        else if(res.StartsWith("Level ") && res.Length>6 && Char.IsDigit(res[6]))res="Уровень "+res.Substring(6);
        res=res.Replace("Alleged-","Обвин. ").Replace("Alleged ","Обвин. ").Replace("Claim\nStronghold","Занять\nкрепость").Replace("Enter\nLocation","Войти в\nлокацию").Replace("У вас есть none.","У вас их нет.").Replace("У вас есть none","У вас их нет");
        res=res.Replace("— he говорит.","— говорит он.").Replace("— she говорит.","— говорит она.").Replace("— they говорят.","— говорят они.")
               .Replace("— he говорит,","— говорит он,").Replace("— she говорит,","— говорит она,")
               .Replace("— he says.","— говорит он.").Replace("— she says.","— говорит она.").Replace("— they say.","— говорят они.")
               .Replace("— he says,","— говорит он,").Replace("— she says,","— говорит она,")
               .Replace("— he добавляет.","— добавляет он.").Replace("— she добавляет.","— добавляет она.")
               .Replace(" he добавляет."," он добавляет.").Replace(" she добавляет."," она добавляет.")
               .Replace(" he говорит."," говорит он.").Replace(" she говорит."," говорит она.")
               .Replace(" he говорит,"," говорит он,").Replace(" she говорит,"," говорит она,")
               .Replace(" he спрашивает."," спрашивает он.").Replace(" she спрашивает."," спрашивает она.")
               .Replace("а he кажется,","а он, кажется,").Replace("а she кажется,","а она, кажется,")
               .Replace(" he кажется,"," он, кажется,").Replace(" she кажется,"," она, кажется,")
               .Replace("что he не ошибается.","что он прав.").Replace("что she не ошибается.","что она права.")
               .Replace("shakes his головой","качает головой").Replace("shakes her головой","качает головой").Replace("shakes their головой","качают головой")
               .Replace("дрожит his головой","качает головой").Replace("дрожит her головой","качает головой").Replace("дрожит their головой","качают головой")
               .Replace("ты and ","ты и ").Replace("Вы and ","Вы и ");
        const string brandPrefix="Отныне и навек вы — ";
        int br=res.IndexOf(brandPrefix);
        if(br>=0){
            int ci=br+brandPrefix.Length;
            while(ci<res.Length && res[ci]==' ')ci++;
            if(ci<res.Length && Char.IsUpper(res[ci]))
                res=res.Substring(0,ci)+Char.ToLower(res[ci])+res.Substring(ci+1);
        }
        const string markPrefix="отмечает тебя как ";
        int mk=res.IndexOf(markPrefix);
        if(mk>=0){
            int p=mk+markPrefix.Length;
            string rest=res.Substring(p);
            if(rest.StartsWith("a ") || rest.StartsWith("а "))rest=rest.Substring(2);
            else if(rest.StartsWith("an ") || rest.StartsWith("ан "))rest=rest.Substring(3);
            int end=rest.IndexOf(" навсегда");
            int endEn=rest.IndexOf(" forever");
            if(end<0 || (endEn>=0 && endEn<end))end=endEn;
            if(end>0){
                string crime=rest.Substring(0,end).Trim();
                if(crime.Length>0 && Char.IsUpper(crime[0]))
                    crime=Char.ToLower(crime[0])+crime.Substring(1);
                string tail=rest.Substring(end);
                if(tail.StartsWith(" forever"))tail=" навсегда"+tail.Substring(8);
                res=res.Substring(0,p)+"«"+crime+"»"+tail;
            } else {
                res=res.Substring(0,p)+rest;
            }
        }
        return res;
    }
    public static string Translate(string s){
        if(!enabled || String.IsNullOrEmpty(s))return s;
        bool latin=false;
        for(int i=0;i<s.Length;i++)if((s[i]>='a' && s[i]<='z') || (s[i]>='A' && s[i]<='Z')){latin=true;break;}
        if(!latin)return s;
        if(!loaded)Load();
        string value;
        if(cache.TryGetValue(s,out value))return value;
        if(cache.Count>=4096)cache.Clear();
        return cache[s]=Lookup(s);
    }
    public static string Get(TextMesh mesh){
        string s=mesh.text;
        string[] pair;
        return originals.TryGetValue(mesh.GetInstanceID(),out pair) && pair[1]==s ? pair[0] : s;
    }
    public static void Set(TextMesh mesh,string s){
        if(mesh==null)return;
        try {
            Alphabet.Extend(mesh.font);
            string ru=Translate(s);
            if(enabled && mesh!=null){
                string mn=mesh.name;
                if(mn=="DodgeLabel" && (ru=="Уворот" || s=="Dodge"))ru="Увор.";
                else if(mn=="ThwartLabel" && (ru=="Уловка" || s=="Thwart"))ru="Улов.";
                else if(mn=="WardLabel" && (ru=="Оберег" || s=="Ward"))ru="Обер.";
            }
            int id=mesh.GetInstanceID();
            if(s!=ru){
                originals[id]=new string[]{s,ru};
            } else originals.Remove(id);
            mesh.text=ru;

        } catch(Exception e){Debug.LogWarning(e.Message); mesh.text=s;}
    }
}
