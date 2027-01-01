using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Windows.Forms;
using System.Globalization;

[assembly:AssemblyVersion("1.7.10.0")]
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
    [STAThread] static int Main(){
        string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs",Name);
        try{
            if(MessageBox.Show(T("Bat Cursor Windows kurulsun mu?\n\nMasaüstüne kısayol eklenecek ve uygulama açılacak. İlk kurulumda Windows ile başlatma açıktır. Bu ayarı Sistem bölümünden değiştirebilirsin.",
              "Install Bat Cursor Windows?\n\nSetup will add a desktop shortcut and launch the app. Windows startup is enabled on first install. You can change it under System."),
              Name+" 1.7.10",MessageBoxButtons.OKCancel,MessageBoxIcon.Information)!=DialogResult.OK)return 0;
            System.Threading.Mutex running;
            while(System.Threading.Mutex.TryOpenExisting("YarasaCursor_SingleInstance_Mutex",out running)){
                running.Dispose();
                if(MessageBox.Show(T("Önce tepsideki yarasaya sağ tıklayıp Çıkış seçeneğini kullan. Sonra Yeniden Dene’ye bas.",
                    "Right-click the bat in the system tray and choose Exit. Then click Retry."),Name,MessageBoxButtons.RetryCancel)!=DialogResult.Retry)return 0;
            }
            Install(dir,Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory));
            using(var launched=Process.Start(new ProcessStartInfo(Path.Combine(dir,Name+".exe")){WorkingDirectory=dir,UseShellExecute=false})){
                if(launched==null)throw new InvalidOperationException(T("Uygulama açılamadı.","Could not launch the app."));
            }
            return 0;
        }catch(Exception ex){MessageBox.Show(ex.Message,Name);return 1;}
    }
    public static void Install(string dir,string desktop){
        string exe=Path.Combine(dir,Name+".exe");
        string stage=dir+"-"+Guid.NewGuid().ToString("N");
        try{
            Extract(stage);
            if(Directory.Exists(dir)){
                if(!File.Exists(exe))throw new IOException(T("Hedef klasör kullanımda.","Destination folder in use."));
                string config=Path.Combine(dir,"settings.json");
                if(File.Exists(config))File.Copy(config,Path.Combine(stage,"settings.json"));
                string backup=dir+".backup-"+DateTime.Now.ToString("yyyyMMddHHmmss");
                Directory.Move(dir,backup);
                try{Directory.Move(stage,dir);}catch{Directory.Move(backup,dir);throw;}
            }else Directory.Move(stage,dir);
            dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
            dynamic link=shell.CreateShortcut(Path.Combine(desktop,Name+".lnk"));
            link.TargetPath=exe;link.WorkingDirectory=dir;link.IconLocation=exe+",0";link.Save();
        }finally{if(Directory.Exists(stage))Directory.Delete(stage,true);}
    }
}