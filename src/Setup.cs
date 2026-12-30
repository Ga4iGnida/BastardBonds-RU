using System;
using System.IO;
using System.Security.Cryptography;
using Mono.Cecil;
using Mono.Cecil.Cil;
using System.Linq;

class Setup {
    public const string Version = "1.0.1";
    const string hash="EDD7989499A1CC1FA035B720D5C50E4CAF819ACA8F7071A6D3E153AA4DC8EA21";
    static string Hash(string path){
        using(var h=SHA256.Create()) using(var f=File.OpenRead(path))
            return BitConverter.ToString(h.ComputeHash(f)).Replace("-","");
    }
    static void Check(bool ok,string msg){if(!ok)throw new Exception(msg);}
    public static bool Installed(string root){
        return File.Exists(Path.Combine(root,@"BB_Data\Managed\Assembly-CSharp.dll.bbru-original"));
    }
    static int Main(string[] args){
        try {
            string root=Path.GetFullPath(args.Length>0?args[0]:"..");
            Directory.SetCurrentDirectory(AppDomain.CurrentDomain.BaseDirectory);
            string action=args.Length>1?args[1]:"install";
            if(action=="verify"){Verify();Console.WriteLine("OK");return 0;}
            Console.WriteLine(Run(root,action));return 0;
        }catch(Exception e){Console.Error.WriteLine(e.Message);return 1;}
    }
    static void Verify(){
        Check(File.Exists("ru.tsv") && File.Exists("BBRussian.dll") && File.Exists("Mono.Cecil.dll"),
              "Распакуйте архив целиком. Отсутствует словарь или библиотека.");
        foreach(var p in Art.Files){
            string f=Path.Combine("help",p[0]);
            Check(File.Exists(f) && Hash(f)==p[1],"Нет файла или повреждён "+f+". Распакуйте архив заново.");
        }
        Check(File.ReadLines("ru.tsv").Take(10000).Count()==10000,"Словарь неполный.");
    }
    public static string Run(string root,string action){
        bool remove=action=="remove";
        Check(remove || action=="install","Неизвестная операция.");
        string dir=Path.Combine(root,@"BB_Data\Managed");
        string game=Path.Combine(dir,"Assembly-CSharp.dll"), backup=game+".bbru-original",stamp=game+".bbru-sha256";
        string dll=Path.Combine(dir,"BBRussian.dll"), data=Path.Combine(dir,"BBRussian.tsv");
        string help=Path.Combine(dir,"BBRU_Help");
        Check(File.Exists(game) && File.Exists(Path.Combine(root,"BB.exe")),"Укажите папку с BB.exe.");
        foreach(var p in System.Diagnostics.Process.GetProcessesByName("BB")){
            using(p)Check(!String.Equals(p.MainModule.FileName,Path.GetFullPath(Path.Combine(root,"BB.exe")),StringComparison.OrdinalIgnoreCase),
                "Сначала закройте Bastard Bonds.");
        }
        Check(!Directory.Exists(help)||(File.GetAttributes(help)&FileAttributes.ReparsePoint)==0,"BBRU_Help является ссылкой. Отмена.");
        bool installed=File.Exists(backup);
        string current=Hash(game);
        if(installed){
            Check(Hash(backup)==hash,"Резервная копия отличается от оригинала.");
            Check(current==hash || (File.Exists(stamp) && current==File.ReadAllText(stamp)),"Игра изменена. Проверьте файлы в Steam.");
        }else{
            Check(!remove,"Нет резервной копии для удаления.");
            Check(current==hash && !File.Exists(stamp) && !File.Exists(dll) && !File.Exists(data),
                "Нужна чистая Steam-версия 1.2.9 или установленный патч с резервной копией.");
        }
        if(!remove){
            Verify();
            Check(Hash(Path.Combine(root,@"BB_Data\sharedassets0.assets"))=="F61EEF613A523C732C94A6E9E1B3331F6B6F745F4D2075C549B49641AADF89CA","Неизвестная версия шрифта.");
        }
        var files=new System.Collections.Generic.Dictionary<string,string>();
        files.Add(dll,"BBRussian.dll");files.Add(data,"ru.tsv");
        foreach(var p in Art.Files){
            string f=Path.Combine(help,p[0]);
            if(File.Exists(f) && (!installed || !p.Skip(1).Contains(Hash(f)))){
                if(remove)continue;
                throw new IOException("Сохраните изменённый файл в другом месте перед установкой:\n"+f);
            }
            files.Add(f,Path.Combine("help",p[0]));
        }
        string temp=Path.Combine(dir,".bbru-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        string tmp=Path.Combine(temp,"new.dll");
        bool created=!Directory.Exists(help),done=false;
        var undo=new System.Collections.Generic.Stack<Action>();
        try{
            if(!remove){
                Patch(dir,installed?backup:game,tmp);
                var digest=Path.Combine(temp,"hash.txt");
                File.WriteAllText(digest,Hash(tmp));files.Add(stamp,digest);
                if(created)Directory.CreateDirectory(help);
            }else{
                File.Copy(backup,tmp);
                files.Add(stamp,null);
            }
            int serial=0;
            foreach(var pair in files){
                string target=pair.Key;
                if(File.Exists(target)){
                    string saved=Path.Combine(temp,(serial++).ToString());
                    File.Move(target,saved);
                    undo.Push(delegate{File.Move(saved,target);});
                }
                if(!remove){
                    File.Copy(pair.Value,target);
                    undo.Push(delegate{File.Delete(target);});
                }
            }
            File.Replace(tmp,game,installed?null:backup);
            done=true;
            if(remove)File.Delete(backup);
        }finally{
            if(!done)while(undo.Count>0)undo.Pop()();
            foreach(string f in Directory.GetFiles(temp))File.Delete(f);
            Directory.Delete(temp);
            if((remove||(!done && created)) && Directory.Exists(help) && !Directory.EnumerateFileSystemEntries(help).Any())Directory.Delete(help);
        }
        return remove?"Оригинал восстановлен.":installed?"Перевод обновлён до "+Version+".":"Перевод "+Version+" установлен.";
    }
    static void Patch(string dir,string game,string tmp){
        int n=0;
                using(var resolver=new DefaultAssemblyResolver()){resolver.AddSearchDirectory(dir);
                using(var mod=ModuleDefinition.ReadModule(game,new ReaderParameters{AssemblyResolver=resolver}))
                using(var ru=ModuleDefinition.ReadModule("BBRussian.dll")){
                    var display=ru.GetType("DisplayRU").Methods.ToDictionary(x=>x.Name,x=>mod.ImportReference(x));
                    int names=0;
                    foreach(var type in mod.GetTypes()){
                        string owner=type.FullName.Split('/')[0];
                        if(owner=="tk2dCamera"){
                            var update=type.Methods.Single(x=>x.Name=="UpdateCameraMatrix");
                            var il=update.Body.GetILProcessor();
                            foreach(var read in update.Body.Instructions.Where(x=>x.OpCode==OpCodes.Ldfld &&
                                x.Operand.ToString().Contains("tk2dCameraSettings::rect")).ToArray())
                                il.InsertAfter(read,il.Create(OpCodes.Call,display["Fit"]));
                        }
                        if(type.Namespace.Length!=0 || owner.StartsWith("tk2d") || owner=="MapEditor" || owner=="MapCreation")continue;
                        foreach(var method in type.Methods.Where(x=>x.HasBody)){
                            foreach(var ins in method.Body.Instructions){
                                if((owner=="CharacterCreation3" || owner=="CharacterCreationLight") &&
                                   ins.OpCode==OpCodes.Ldstr && (string)ins.Operand=="[^a-zA-Z]"){
                                    ins.Operand="[^a-zA-ZА-Яа-яЁё]";names++;
                                }
                                var mr=ins.Operand as MethodReference;
                                if(mr==null)continue;
                                string key=null;
                                switch(mr.DeclaringType.FullName+"."+mr.Name){
                                    case "UnityEngine.Screen.SetResolution":key="Resolution";break;
                                    case "UnityEngine.Screen.get_width":key="Width";break;
                                    case "UnityEngine.Screen.get_height":key="Height";break;
                                    case "UnityEngine.Input.get_mousePosition":
                                        // Unity cameras consume physical screen pixels. Only HUD math
                                        // and the virtual cursor use the translated 1280x720 coordinates.
                                        var next=ins.Next;
                                        while(next!=null && next.OpCode==OpCodes.Nop)next=next.Next;
                                        var consumer=next==null?null:next.Operand as MethodReference;
                                        if(consumer!=null && consumer.DeclaringType.FullName=="UnityEngine.Camera" &&
                                           consumer.Name=="ScreenPointToRay")break;
                                        key="Mouse";break;
                                    case "UnityEngine.Camera.WorldToScreenPoint":key="Project";break;
                                }
                                if(key!=null){ins.OpCode=OpCodes.Call;ins.Operand=display[key];}
                            }
                        }
                    }
                    Check(names==2,"Не найдены оба поля имени.");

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
                    // Attach pure transparent 2560x1440 Russian map labels overlay to OverworldMapBase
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
                    mod.Write(tmp);
                }
                }
                using(var test=ModuleDefinition.ReadModule(tmp)) Check(test.AssemblyReferences.Any(x=>x.Name=="BBRussian"),"Ошибка проверки.");
    }
}
