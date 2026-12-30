using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Win32;
using System.Text.RegularExpressions;
using System.Collections.Generic;

class Installer : Form {
    readonly Color gold=Color.FromArgb(245,193,101), paper=Color.FromArgb(245,237,221);
    TextBox path;
    Label state,feedback;
    Button install,remove,browse;
    [STAThread]
    static void Main(string[] args){
        Directory.SetCurrentDirectory(AppDomain.CurrentDomain.BaseDirectory);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new Installer(args.Length==0?FindGame():args[0]));
    }
    static IEnumerable<string> Locations(){
        yield return Path.GetFullPath("..");
        yield return Environment.CurrentDirectory;
        string steam=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath",null) as string;
        foreach(string home in new[]{steam,Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"Steam")}){
            if(String.IsNullOrEmpty(home))continue;
            yield return Path.Combine(home,@"steamapps\common\Bastard Bonds");
            string vdf=Path.Combine(home,@"steamapps\libraryfolders.vdf");
            if(!File.Exists(vdf))continue;
            foreach(string l in File.ReadLines(vdf)){
                var match=Regex.Match(l,"\"path\"\\s+\"([^\"]+)\"",RegexOptions.IgnoreCase);
                if(match.Success)yield return Path.Combine(match.Groups[1].Value.Replace(@"\\",@"\"),@"steamapps\common\Bastard Bonds");
            }
        }
    }
    static string FindGame(){
        try{return Locations().FirstOrDefault(p=>File.Exists(Path.Combine(p,"BB.exe")))??"";}
        catch(IOException){return "";}catch(UnauthorizedAccessException){return "";}
    }
    Label Caption(string text,int x,int y,int w,int h,float points,Color color,bool bold){
        var l=new Label{Text=text,ForeColor=color,Font=new Font("Segoe UI",points,bold?FontStyle.Bold:FontStyle.Regular),UseMnemonic=false};
        l.SetBounds(x,y,w,h);Controls.Add(l);return l;
    }
    Button ActionButton(string text,int x,int y,int w,bool accent,EventHandler click){
        var b=new Button{Text=text,FlatStyle=FlatStyle.Flat,BackColor=accent?gold:Color.FromArgb(54,50,53),
            ForeColor=accent?BackColor:paper,Cursor=Cursors.Hand,Font=new Font("Segoe UI",10,FontStyle.Bold)};
        b.FlatAppearance.BorderSize=0;b.SetBounds(x,y,w,42);b.Click+=click;Controls.Add(b);return b;
    }
    Installer(string initial){
        Text="Bastard Bonds RU  •  Установка";BackColor=Color.FromArgb(30,27,31);
        StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedSingle;
        MaximizeBox=false;AutoScaleMode=AutoScaleMode.Dpi;AutoScaleDimensions=new SizeF(96,96);
        ClientSize=new Size(678,417);
        Caption("BASTARD BONDS     /     RU     •     "+Setup.Version,30,24,610,24,10,gold,true);
        Caption("Русификатор",28,50,620,55,26,paper,true);
        Caption("Steam 1.2.9    ·    Язык меняется по F2 в главном меню",32,109,610,30,11,paper,false);
        Caption("Папка игры с BB.exe",32,163,610,24,10,paper,true);
        path=new TextBox{Font=new Font("Segoe UI",11),BackColor=Color.FromArgb(49,45,50),ForeColor=paper,BorderStyle=BorderStyle.FixedSingle};
        path.SetBounds(32,201,489,35);Controls.Add(path);
        browse=ActionButton("Выбрать…",535,193,111,false,delegate{
            using(var fd=new OpenFileDialog{Title="Выберите BB.exe",Filter="Bastard Bonds|BB.exe",FileName="BB.exe"}){
                if(fd.ShowDialog()==DialogResult.OK)path.Text=Path.GetDirectoryName(fd.FileName);
            }
        });
        state=Caption("",32,244,615,28,10,gold,true);
        feedback=Caption("",32,278,615,58,10,paper,false);
        install=ActionButton("Установить",32,346,275,true,delegate{Apply(false);});
        remove=ActionButton("Удалить перевод",322,346,194,false,delegate{Apply(true);});
        ActionButton("Закрыть",531,346,115,false,delegate{Close();});
        path.TextChanged+=delegate{RefreshState();};path.Text=initial;RefreshState();
    }
    void RefreshState(){
        bool valid=false,active=false;
        try{
            valid=path.Text.Trim().Length>0 && File.Exists(Path.Combine(path.Text.Trim(),"BB.exe"));
            active=valid && Setup.Installed(path.Text.Trim());
        }catch(ArgumentException){}
        state.Text=!valid?"Выберите папку установленной игры":active?"Обнаружена резервная копия оригинала":"Игра найдена";
        install.Enabled=valid;remove.Enabled=active;
        install.Text=active?"Обновить перевод":"Установить перевод";
        feedback.Text="Закройте игру перед установкой. Сохранения останутся на месте.";
    }
    void Apply(bool uninstall){
        if(uninstall && MessageBox.Show(this,"Восстановить оригинал и удалить русификатор?",Text,MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
        try{
            UseWaitCursor=true;feedback.Text="Проверяем файлы…";feedback.Refresh();
            string result=Setup.Run(Path.GetFullPath(path.Text.Trim()),uninstall?"remove":"install");
            RefreshState();feedback.Text=result+" Можно запускать игру через Steam.";
        }catch(Exception e){MessageBox.Show(this,e.Message,Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);RefreshState();}
        finally{UseWaitCursor=false;}
    }
}
