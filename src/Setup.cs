using System;
using System.IO;
using System.Security.Cryptography;
using Mono.Cecil;
using Mono.Cecil.Cil;
using System.Linq;

class Setup {
    const string hash="EDD7989499A1CC1FA035B720D5C50E4CAF819ACA8F7071A6D3E153AA4DC8EA21";
    static string Hash(string path){
        using(var h=SHA256.Create()) using(var f=File.OpenRead(path))
            return BitConverter.ToString(h.ComputeHash(f)).Replace("-","");
    }
    static void Check(bool ok,string msg){if(!ok)throw new Exception(msg);}
    static int Main(string[] args){
        try {
            string root=args.Length>0?args[0]:Path.GetFullPath("..");
            string dir=Path.Combine(root,@"BB_Data\Managed");
            string game=Path.Combine(dir,"Assembly-CSharp.dll"), backup=game+".bbru-original",stamp=game+".bbru-sha256";
            string dll=Path.Combine(dir,"BBRussian.dll"), data=Path.Combine(dir,"BBRussian.tsv");
            Check(File.Exists(game),"Укажите папку с BB.exe. Можно перетащить её на Install.cmd.");
            if(args.Length>1 && args[1]=="remove"){
                Check(File.Exists(backup)&&Hash(backup)==hash,"Не найдена проверенная копия оригинала.");
                Check(Hash(game)==hash||File.Exists(stamp)&&Hash(game)==File.ReadAllText(stamp),"Игра изменена. Отмена во избежание перезаписи.");
                File.Replace(backup,game,null);
                File.Delete(stamp); File.Delete(dll); File.Delete(data);
                string helpRm=Path.Combine(dir,"BBRU_Help");
                if(Directory.Exists(helpRm))Directory.Delete(helpRm,true);
                Console.WriteLine("Восстановлен оригинал."); return 0;
            }
            Check(Hash(Path.Combine(root,@"BB_Data\sharedassets0.assets"))=="F61EEF613A523C732C94A6E9E1B3331F6B6F745F4D2075C549B49641AADF89CA","Неизвестная версия шрифта.");
            Check(Hash(game)==hash,"Нужна чистая Steam-версия 1.2.9. Если перевод уже установлен, сначала удалите его.");
            Check(!File.Exists(backup)&&!File.Exists(stamp)&&!File.Exists(dll)&&!File.Exists(data),"Есть файлы старой установки. Проверьте BB_Data/Managed.");
            string tmp=game+"."+Guid.NewGuid()+".tmp";
            int n=0;
            try {
                using(var resolver=new DefaultAssemblyResolver()){resolver.AddSearchDirectory(dir);
                using(var mod=ModuleDefinition.ReadModule(game,new ReaderParameters{AssemblyResolver=resolver}))
                using(var ru=ModuleDefinition.ReadModule("BBRussian.dll")){
                    var methods=ru.GetType("Russian").Methods;
                    var set=mod.ImportReference(methods.Single(x=>x.Name=="Set"));
                    var get=mod.ImportReference(methods.Single(x=>x.Name=="Get"));
                    var prep=mod.ImportReference(methods.Single(x=>x.Name=="Prepare"));
                    var menu=mod.ImportReference(methods.Single(x=>x.Name=="Menu"));
                    foreach(var fn in mod.GetType("PixelGUI").Methods.Where(x=>x.Name=="MakeScrollLabel"||x.Name=="MakeLabel")){
                        var il=fn.Body.GetILProcessor(); var first=fn.Body.Instructions[0];
                        il.InsertBefore(first,il.Create(OpCodes.Ldarg_3));
                        il.InsertBefore(first,il.Create(OpCodes.Call,prep));
                        il.InsertBefore(first,il.Create(OpCodes.Starg,fn.Parameters[2]));
                    }
                    var panel=mod.GetType("PixelGUI").Methods.Single(x=>x.Name=="MakeGUIMessagePanel");
                    var editor=panel.Body.GetILProcessor();
                    var start=panel.Body.Instructions[0];
                    editor.InsertBefore(start,editor.Create(OpCodes.Ldarg,panel.Parameters[3]));
                    editor.InsertBefore(start,editor.Create(OpCodes.Call,prep));
                    editor.InsertBefore(start,editor.Create(OpCodes.Starg,panel.Parameters[3]));
                    var title=mod.GetType("TitlePage").Methods.Single(x=>x.Name=="OnGUI");
                    title.Body.Instructions.Insert(0,Instruction.Create(OpCodes.Call,menu));
                    var owRect=mod.ImportReference(methods.Single(x=>x.Name=="OverworldRect"));
                    var patchHelp=mod.ImportReference(methods.Single(x=>x.Name=="PatchHelp"));
                    var attachMap=mod.ImportReference(methods.Single(x=>x.Name=="AttachMapLabels"));
                    // Attach pure transparent 1920x1080 Russian map labels overlay to OverworldMapBase
                    var owMapIter=mod.GetType("OverworldScript").NestedTypes.FirstOrDefault(x=>x.Name.StartsWith("<CreateMap>"));
                    if(owMapIter!=null){
                        var om=owMapIter.Methods.FirstOrDefault(x=>x.Name=="MoveNext");
                        if(om!=null && om.HasBody){
                            var oi=om.Body.Instructions;
                            var op=om.Body.GetILProcessor();
                            for(int k=0;k<oi.Count-40;k++){
                                if(oi[k].OpCode==OpCodes.Ldstr && (oi[k].Operand as string)=="OverworldMapBase"){
                                    for(int j=k;j<k+40;j++){
                                        var mr=oi[j].Operand as MethodReference;
                                        if(mr!=null && mr.Name=="set_mesh" && mr.DeclaringType.FullName=="UnityEngine.MeshFilter"){
                                            // Stack just before set_mesh: [MeshFilter, Mesh]. Duplicate MeshFilter via field load right after set_mesh!
                                            var mfField=oi[j-3].Operand as FieldReference;
                                            if(mfField!=null){
                                                op.InsertAfter(oi[j],op.Create(OpCodes.Call,attachMap));
                                                op.InsertAfter(oi[j],op.Create(OpCodes.Ldfld,mfField));
                                                op.InsertAfter(oi[j],op.Create(OpCodes.Ldarg_0));
                                            }
                                            break;
                                        }
                                    }
                                    break;
                                }
                            }
                        }
                    }
                    // Swap embedded F1/H helpScreen textures at runtime with crisp HD Russian PNGs
                    foreach(var hTypeName in new string[]{"MapExplore","OverworldScript"}){
                        var hIter=mod.GetType(hTypeName).NestedTypes.FirstOrDefault(x=>x.Name.StartsWith("<UpdateHelpPage>"));
                        if(hIter==null)continue;
                        var hMove=hIter.Methods.FirstOrDefault(x=>x.Name=="MoveNext");
                        if(hMove==null || !hMove.HasBody)continue;
                        var hi=hMove.Body.Instructions;
                        var hp=hMove.Body.GetILProcessor();
                        for(int k=0;k<hi.Count;k++){
                            var mr=hi[k].Operand as MethodReference;
                            if(mr!=null && mr.Name=="set_material" && mr.DeclaringType.FullName=="UnityEngine.Renderer"){
                                hp.InsertBefore(hi[k],hp.Create(OpCodes.Call,patchHelp));
                                k++;
                            }
                        }
                    }
                    // Align Overworld top-right Save & Party ClickRect hitboxes with shifted Cyrillic labels (scaled for any 16:9 resolution)
                    var owUpd=mod.GetType("OverworldScript").Methods.FirstOrDefault(x=>x.Name=="Update");
                    if(owUpd!=null && owUpd.HasBody){
                        var ui=owUpd.Body.Instructions;
                        var uproc=owUpd.Body.GetILProcessor();
                        for(int k=0;k<ui.Count-5;k++){
                            if(ui[k].OpCode==OpCodes.Ldc_R4 && ui[k+4].OpCode==OpCodes.Newobj &&
                               ui[k+4].Operand.ToString().Contains("UnityEngine.Rect::.ctor")){
                                float x=(float)ui[k].Operand, y=(float)ui[k+1].Operand, w=(float)ui[k+2].Operand, h=(float)ui[k+3].Operand;
                                int which=-1;
                                if(Math.Abs(x-1200f)<1f && Math.Abs(y)<1f && Math.Abs(w-80f)<1f && Math.Abs(h-36f)<1f)which=0;
                                else if(Math.Abs(x-1100f)<1f && Math.Abs(y)<1f && Math.Abs(w-100f)<1f && Math.Abs(h-36f)<1f)which=1;
                                if(which>=0){
                                    ui[k].OpCode=OpCodes.Ldc_I4; ui[k].Operand=which;
                                    ui[k+1].OpCode=OpCodes.Call; ui[k+1].Operand=owRect;
                                    ui[k+2].OpCode=OpCodes.Nop; ui[k+2].Operand=null;
                                    ui[k+3].OpCode=OpCodes.Nop; ui[k+3].Operand=null;
                                    ui[k+4].OpCode=OpCodes.Nop; ui[k+4].Operand=null;
                                }
                            }
                        }
                    }
                    // Shift Overworld top-right Party & Save buttons so Cyrillic labels don't overlap
                    var owIter=mod.GetType("OverworldScript").NestedTypes.FirstOrDefault(x=>x.Name.StartsWith("<CreateMap>"));
                    if(owIter!=null){
                        var owMove=owIter.Methods.FirstOrDefault(x=>x.Name=="MoveNext");
                        if(owMove!=null){
                            var ii=owMove.Body.Instructions;
                            for(int k=0;k<ii.Count-8;k++){
                                if(ii[k].OpCode==OpCodes.Ldstr){
                                    string nm=ii[k].Operand as string;
                                    if(nm=="Save" || nm=="Party"){
                                        for(int j=k+1;j<=k+8;j++){
                                            if(ii[j].OpCode==OpCodes.Ldc_R4){
                                                float val=(float)ii[j].Operand;
                                                if(nm=="Save" && Math.Abs(val-1.9f)<0.01f){ii[j].Operand=1.78f;break;}
                                                if(nm=="Party" && Math.Abs(val-1.6f)<0.01f){ii[j].Operand=1.28f;break;}
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                    foreach(var type in mod.GetTypes()) foreach(var m in type.Methods.Where(x=>x.HasBody))
                    foreach(var i in m.Body.Instructions){
                        var target=i.Operand as MethodReference;
                        if(target==null || target.DeclaringType.FullName!="UnityEngine.TextMesh" ||
                            (target.Name!="set_text" && target.Name!="get_text")) continue;
                        i.OpCode=OpCodes.Call; i.Operand=target.Name=="set_text"?set:get; n++;
                    }
                    Check(n>0,"Не найдены вызовы TextMesh.");
                    mod.Write(tmp);}
                }
                using(var test=ModuleDefinition.ReadModule(tmp)) Check(test.AssemblyReferences.Any(x=>x.Name=="BBRussian"),"Ошибка проверки.");
                File.Copy("BBRussian.dll",dll);
                try {
                    File.Copy("ru.tsv",data);
                    string helpSrc=Path.GetFullPath("help"), helpDst=Path.Combine(dir,"BBRU_Help");
                    if(Directory.Exists(helpSrc)){
                        Directory.CreateDirectory(helpDst);
                        foreach(string f in Directory.GetFiles(helpSrc,"*.png"))
                            File.Copy(f,Path.Combine(helpDst,Path.GetFileName(f)),true);
                    }
                    using(var f=new StreamWriter(new FileStream(stamp,FileMode.CreateNew))) f.Write(Hash(tmp));
                    File.Replace(tmp,game,backup);
                }catch{if(!File.Exists(backup)){File.Delete(dll);File.Delete(data);File.Delete(stamp);}throw;}
            }finally{if(File.Exists(tmp))File.Delete(tmp);}
            Console.WriteLine("Перевод установлен. Вызовов TextMesh: "+n);return 0;
        }catch(Exception e){Console.Error.WriteLine(e.Message);return 1;}
    }
}




