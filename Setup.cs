using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Windows.Forms;
using System.Globalization;

[assembly:AssemblyVersion("1.8.8.0")]
[assembly:AssemblyTitle("Bat Cursor Windows Setup")]
[assembly:AssemblyDescription("Bat Cursor Windows Setup")]
[assembly:AssemblyCompany("Hicim")]
[assembly:AssemblyProduct("Bat Cursor Windows")]
class Setup {
    const string Name="Bat Cursor Windows";
    static bool tr=CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="tr";
    static string T(string a,string b){return tr?a:b;}
    public static void Extract(string folder){
        using(var input=Assembly.GetExecutingAssembly().GetManifestResourceStream("payload.zip"))
        using(var zip=new ZipArchive(input,ZipArchiveMode.Read)){
            foreach(var e in zip.Entries){
                string path=Path.GetFullPath(Path.Combine(folder,e.FullName));
                if(!path.StartsWith(Path.GetFullPath(folder)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException();
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                using(var source=e.Open())
                using(var file=new FileStream(path,FileMode.CreateNew,FileAccess.Write)) source.CopyTo(file);
            }
        }
    }
    const string Key=@"Software\Microsoft\Windows\CurrentVersion\Uninstall\Hicim.BatCursorWindows";
    const string Startup=@"Software\Microsoft\Windows\CurrentVersion\Run";
    const string Signal="Hicim.BatCursorWindows.Exit";
    static string Root{get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs",Name);}}
    static string Desktop{get{return Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);}}
    static string Self{get{return Assembly.GetExecutingAssembly().Location;}}
    static string VersionText{get{return Assembly.GetExecutingAssembly().GetName().Version.ToString(3);}}
    static string Exe(string dir){return Path.Combine(dir,Name+".exe");}
    static bool CloseApp(){
        System.Threading.EventWaitHandle stop;
        if(System.Threading.EventWaitHandle.TryOpenExisting(Signal,out stop)){
            using(stop)stop.Set();
            System.Threading.Thread.Sleep(450);
        }
        for(int i=0;i<60;i++){
            System.Threading.Mutex active;
            if(!System.Threading.Mutex.TryOpenExisting("YarasaCursor_SingleInstance_Mutex",out active)){
                System.Threading.Thread.Sleep(250);return true;
            }
            active.Dispose();System.Threading.Thread.Sleep(100);
        }
        return false;
    }
    static void Register(string dir,string desktop,bool shortcut){
        string exe=Exe(dir);
        using(var key=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(Key)){
            key.SetValue("DisplayName",Name);
            key.SetValue("Publisher","Hicim");
            key.SetValue("DisplayVersion",VersionText);
            key.SetValue("InstallLocation",dir);
            key.SetValue("DisplayIcon","\""+exe+"\",0");
            key.SetValue("UninstallString","\""+Path.Combine(dir,"Uninstall.exe")+"\" --remove");
            key.SetValue("NoModify",1);key.SetValue("NoRepair",1);
        }
        if(shortcut){
            dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
            dynamic link=shell.CreateShortcut(Path.Combine(desktop,Name+".lnk"));
            link.TargetPath=exe;link.WorkingDirectory=dir;link.IconLocation=exe+",0";link.Save();
        }
    }
    static bool PlainDir(string dir){
        return Directory.Exists(dir)&&(File.GetAttributes(dir)&FileAttributes.ReparsePoint)==0;
    }
    // Only remove files shipped by the installer. Leave unrelated user files intact.
    static void Clean(string dir){
        if(!PlainDir(dir))return;
        var folders=new System.Collections.Generic.HashSet<string>();
        using(var input=Assembly.GetExecutingAssembly().GetManifestResourceStream("payload.zip"))
        using(var zip=new ZipArchive(input,ZipArchiveMode.Read)){
            foreach(var entry in zip.Entries){
                string path=Path.GetFullPath(Path.Combine(dir,entry.FullName));
                if(!path.StartsWith(dir+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException();
                string parent=Path.GetDirectoryName(path);
                bool safe=true;
                while(parent!=dir){
                    if(!PlainDir(parent)){safe=false;break;}
                    folders.Add(parent);parent=Path.GetDirectoryName(parent);
                }
                if(safe)File.Delete(path);
            }
        }
        File.Delete(Path.Combine(dir,"Uninstall.exe"));
        File.Delete(Path.Combine(dir,"settings.json"));
        var ordered=new System.Collections.Generic.List<string>(folders);
        ordered.Sort((a,b)=>b.Length.CompareTo(a.Length));
        ordered.Add(dir);
        foreach(string folder in ordered)if(PlainDir(folder)&&Directory.GetFileSystemEntries(folder).Length==0)Directory.Delete(folder);
    }
    static void Remove(){
        string dir=Root;
        if(!CloseApp())throw new IOException(T("Önce uygulamayı kapat.","Close the app first."));
        using(var key=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(Startup,true)){
            if(key!=null&&Convert.ToString(key.GetValue(Name)).StartsWith("\""+Exe(dir)+"\"",StringComparison.OrdinalIgnoreCase))key.DeleteValue(Name,false);
        }
        string link=Path.Combine(Desktop,Name+".lnk");
        if(File.Exists(link)){
            dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
            if(String.Equals((string)shell.CreateShortcut(link).TargetPath,Exe(dir),StringComparison.OrdinalIgnoreCase))File.Delete(link);
        }
        Clean(dir);
        Microsoft.Win32.Registry.CurrentUser.DeleteSubKey(Key,false);
    }
    static void Launch(bool tray){
        using(var p=Process.Start(new ProcessStartInfo(Exe(Root),tray?"--tray":""){WorkingDirectory=Root,UseShellExecute=false})){
            if(p==null)throw new InvalidOperationException(T("Uygulama açılamadı.","Could not launch app."));
        }
    }
    [STAThread] static int Main(string[] args){
        bool update=args.Length>0&&args[0]=="--update";
        bool tray=args.Length>1&&args[1]=="--tray";
        try{
            if(args.Length>0&&args[0]=="--remove"){

                if(String.Equals(Self,Path.Combine(Root,"Uninstall.exe"),StringComparison.OrdinalIgnoreCase)){
                    string temp=Path.Combine(Path.GetTempPath(),"BatRemove-"+Guid.NewGuid().ToString("N")+".exe");
                    File.Copy(Self,temp);
                    Process.Start(new ProcessStartInfo(temp,"--remove-confirmed "+Process.GetCurrentProcess().Id){UseShellExecute=false});
                    return 0;
                }
                if(MessageBox.Show(T("Bat Cursor Windows, ayarları ve masaüstü kısayolu kaldırılsın mı?","Remove Bat Cursor Windows, settings and desktop shortcut?"),Name,MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return 0;
                Remove();return 0;
            }
            if(args.Length==2&&args[0]=="--remove-confirmed"){
                int id=int.Parse(args[1]);
                try{using(var parent=Process.GetProcessById(id))parent.WaitForExit(4000);}catch(ArgumentException){}
                if(MessageBox.Show(T("Bat Cursor Windows, ayarları ve masaüstü kısayolu kaldırılsın mı?","Remove Bat Cursor Windows, settings and desktop shortcut?"),Name,MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return 0;
                Remove();return 0;
            }
            if(!update&&MessageBox.Show(T("Bat Cursor Windows kurulsun mu?\n\nMasaüstü kısayolu, Windows ile başlatma ve otomatik güncellemeler ilk kurulumda açıktır.",
              "Install Bat Cursor Windows?\n\nDesktop shortcut, startup and automatic updates are enabled on first install."),Name+" "+VersionText,MessageBoxButtons.OKCancel,MessageBoxIcon.Information)!=DialogResult.OK)return 0;
            if(update){
                if(!File.Exists(Exe(Root))||new Version(FileVersionInfo.GetVersionInfo(Exe(Root)).FileVersion)>=Assembly.GetExecutingAssembly().GetName().Version)return 0;
            }
            if(!CloseApp())throw new IOException(T("Uygulamayı kapatıp yeniden dene.","Close the app and retry."));
            Install(Root,Desktop,!update);
            Launch(tray);
            return 0;
        }catch(Exception ex){
            if(update&&File.Exists(Exe(Root)))try{Process.Start(new ProcessStartInfo(Exe(Root),tray?"--tray --skip-check":"--skip-check"){UseShellExecute=false,WorkingDirectory=Root});}catch{}
            MessageBox.Show(ex.Message,Name);return 1;
        }
    }
    public static void Install(string dir,string desktop,bool shortcut){
        string stage=dir+"-"+Guid.NewGuid().ToString("N");
        string backup=stage+".previous";
        try{
            Extract(stage);
            File.Copy(Self,Path.Combine(stage,"Uninstall.exe"));
            if(Directory.Exists(dir)){
                if(!PlainDir(dir)||!File.Exists(Exe(dir)))throw new IOException(T("Hedef klasör kullanımda.","Destination folder in use."));
                string config=Path.Combine(dir,"settings.json");
                if(File.Exists(config))File.Copy(config,Path.Combine(stage,"settings.json"));
                Directory.Move(dir,backup);
            }
            try{
                Directory.Move(stage,dir);
                Register(dir,desktop,shortcut);
            }catch{
                if(!Directory.Exists(stage)&&Directory.Exists(dir))Directory.Move(dir,stage);
                if(Directory.Exists(backup))Directory.Move(backup,dir);
                throw;
            }
            if(Directory.Exists(backup))try{Clean(backup);}catch(IOException){}
        }finally{if(Directory.Exists(stage))Directory.Delete(stage,true);}
    }
}