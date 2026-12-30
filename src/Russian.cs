using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

public static class Russian {
    static Dictionary<int,string[]> originals = new Dictionary<int,string[]>();
    static bool enabled=PlayerPrefs.GetInt("BBRU.Language",1)!=0;
    public static void Menu(){
        if(!Alphabet.Current)return;
        var area=new Rect(18,Screen.height-78,260,40);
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
    public static void AttachMapLabels(MeshFilter mf){
        try{
            if(!enabled || mf==null || mf.sharedMesh==null)return;
            string p=Path.Combine(Path.Combine(Application.dataPath,"Managed/BBRU_Help"),"BB_Lukatt_LABELS.png");
            if(!File.Exists(p))return;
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
        float sx=Screen.width/1280f, sy=Screen.height/720f;
        return which==0
            ? new Rect(1115f*sx,0f,165f*sx,40f*sy)
            : new Rect(990f*sx,0f,100f*sx,40f*sy);
    }
    public static void Switch(){
            enabled=!enabled;
            PlayerPrefs.SetInt("BBRU.Language",enabled?1:0);
            PlayerPrefs.Save();
            Application.LoadLevel(Application.loadedLevel);
    }
    public static string Prepare(string s){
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

