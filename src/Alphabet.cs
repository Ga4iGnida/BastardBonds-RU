using System;
using System.Collections.Generic;
using UnityEngine;

public static class Alphabet {
    // Decimal bit masks, top to bottom. Letter shapes with a Latin twin use
    // the game's own UVs. No original font images are stored in the patch.
    const string glyphs=@"Б 254 98 96 96 124 102 99 99 99 254
Г 127 49 48 48 48 48 48 48 48 120
Д 126 34 34 34 34 34 66 66 66 255 129 129
Ж 1831 546 546 292 248 248 292 546 546 1911
З 124 198 198 6 28 6 3 195 198 124
И 231 99 99 103 107 115 99 99 99 231
Й 231 99 99 103 107 115 99 99 99 231
Л 127 35 35 35 35 35 35 67 195 199
П 255 99 99 99 99 99 99 99 99 231
У 231 98 100 52 60 24 24 48 224 192
Ф 120 48 252 438 435 435 438 252 48 120
Ц 462 198 198 198 198 198 198 198 198 255 1 1
Ч 231 99 99 99 99 63 3 3 3 7
Ш 1911 819 819 819 819 819 819 819 819 1023
Щ 3822 1638 1638 1638 1638 1638 1638 1638 1638 2047 1 1
Ъ 496 304 48 48 62 51 51 51 51 126
Ы 910 390 390 390 486 438 438 438 438 1007
Ь 240 96 96 96 124 102 99 99 99 254
Э 124 198 3 3 63 3 3 195 198 124
Ю 926 435 417 417 481 417 417 417 435 926
Я 126 198 198 198 126 54 102 102 198 231
б 3 30 48 48 62 51 51 51 51 30
в 62 27 27 30 27 27 62
г 31 13 12 12 12 12 30
д 62 18 18 18 34 34 127 65 65
ж 403 146 124 56 124 146 403
з 30 51 3 14 3 51 30
и 99 71 75 91 115 99 99
й 99 71 75 91 115 99 99
к 119 50 52 56 52 54 119
л 31 11 11 11 11 43 103
м 195 103 107 107 83 67 231
н 119 51 51 63 51 51 119
п 127 51 51 51 51 51 119
т 127 89 24 24 24 24 60
у 99 50 50 20 28 8 24 112 96
ф 24 24 24 126 219 219 219 219 219 126 24 24
ц 238 102 102 102 102 102 127 1 1
ч 119 51 51 31 3 3 7
ш 511 219 219 219 219 219 255
щ 1022 438 438 438 438 438 511 1 1
ъ 112 80 30 19 19 19 62
ы 462 198 246 222 222 222 503
ь 56 24 30 27 27 27 62
э 30 51 3 15 3 51 30
ю 238 91 89 121 89 91 238
я 31 51 51 31 11 19 55
ё 30 51 51 60 48 51 30
Ё 254 98 96 104 120 104 96 96 97 255
« 0 0 0 9 18 36 36 18 9 0
» 0 0 0 36 18 9 9 18 36 0
— 0 0 0 0 0 255 0 0 0 0
… 0 0 0 0 0 0 0 0 292 292";
    static Font current;
    public static Font Current { get {return current;} }
    public static void Extend(Font f){
        if(!f || f==current || f.name!="FONT_XBOX_PRE")return;
        CharacterInfo[] old=f.characterInfo;
        var list=new List<CharacterInfo>();
        var lookup=new Dictionary<int,CharacterInfo>();
        foreach(var c in old){
            if(c.index=='А'){current=f;return;}
            var d=c; var r=c.uv;
            d.uv=new Rect(r.x,r.y/2,r.width,r.height/2);
            list.Add(d);lookup[c.index]=d;
        }
        string twins="АAВBЕEКKМMНHОOРPСCТTХXаaеeоoрpсcхx";
        for(int i=0;i<twins.Length;i+=2){
            var d=lookup[twins[i+1]];d.index=twins[i];list.Add(d);
        }
        Texture src=f.material.mainTexture;
        int w=src.width,h=src.height;
        var tex=new Texture2D(w,h*2,TextureFormat.RGBA32,false);
        var pixels=new Color32[w*h*2];
        using(var file=new System.IO.FileStream(Application.dataPath+"/sharedassets0.assets",System.IO.FileMode.Open,System.IO.FileAccess.Read,System.IO.FileShare.ReadWrite))
        using(var reader=new System.IO.BinaryReader(file)){
            file.Position=4372816; // FONT_XBOX, 585x48 ARGB32, Windows 1.2.9
            byte[] raw=reader.ReadBytes(w*h*4);
            for(int i=0;i<w*h;i++)pixels[i]=new Color32(raw[i*4+1],raw[i*4+2],raw[i*4+3],raw[i*4]);
        }
        int x=1,y=h*2-1;
        int[] colors={0xffdc79,0xffee93,0xd69f3f,0xffcf59,0xffffa2,0xffffc8,0xffffdb,0xffffd0,0xffffb2,0xfffa98,0xfff193,0xffffad,0xffdc79,0xd69f3f};
        foreach(string line in glyphs.Split('\n')){
            string[] a=line.Trim().Split(' ');
            char ch=a[0][0];
            int[] rows=new int[14];
            int start=Char.IsLower(ch)&&ch!='б'&&ch!='ф'?5:2;
            for(int j=1;j<a.Length;j++)rows[start+j-1]=Int32.Parse(a[j]);
            if(ch=='Ё'||ch=='ё') rows[start-2]=ch=='Ё'?36:18;
            if(ch=='й'||ch=='Й'){rows[start-2]=18;rows[start-1]=12;}
            int width=1;
            foreach(int row in rows)while(row>=(1<<width))width++;
            if(x+width+3>=w){x=1;y-=16;}
            for(int pass=0;pass<2;pass++)for(int j=0;j<14;j++)for(int k=0;k<width;k++){
                if((rows[j]&(1<<(width-k-1)))==0)continue;
                int p=(y-j)*w+x+k+1;
                if(pass==0){
                    for(int i=-1;i<=1;i++)for(int l=-1;l<=1;l++) if(p+i*w+l<pixels.Length)
                        pixels[p+i*w+l]=new Color32(82,47,34,255);
                }else{
                    int v=colors[j];pixels[p]=new Color32((byte)(v>>16),(byte)(v>>8),(byte)v,255);
                }
            }
            var info=lookup['A']; info.index=ch; info.width=width+1;
            info.vert=new Rect(-1,0,width+2,-15);
            info.uv=new Rect((float)x/w,(float)(y-14)/(2*h),(float)(width+2)/w,15f/(2*h));
            list.Add(info);x+=width+3;
        }
        tex.SetPixels32(pixels);tex.filterMode=FilterMode.Point;tex.wrapMode=src.wrapMode;tex.Apply();
        f.material.mainTexture=tex; f.characterInfo=list.ToArray();current=f;
    }
}

