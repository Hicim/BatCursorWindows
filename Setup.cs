using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Windows.Forms;
using System.Globalization;

[assembly:AssemblyVersion("1.7.3.0")]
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
        string exe=Path.Combine(dir,Name+".exe");
        string stage=dir+"-"+Guid.NewGuid().ToString("N");
        try{
            if(MessageBox.Show(T("Uygulamayı kapattıktan sonra kurulumu başlat. Masaüstüne kısayol eklenecek.",
              "Close the app before installing. A desktop shortcut will be added.")+"\n\n"+dir,Name+" 1.7.3",MessageBoxButtons.OKCancel)!=DialogResult.OK)return 0;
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
            dynamic link=shell.CreateShortcut(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),Name+".lnk"));
            link.TargetPath=exe;link.WorkingDirectory=dir;link.IconLocation=exe+",0";link.Save();
            if(MessageBox.Show(T("Kurulum tamamlandı. Şimdi açılsın mı?","Installed. Launch now?"),Name,MessageBoxButtons.YesNo)==DialogResult.Yes)
                Process.Start(new ProcessStartInfo(exe){WorkingDirectory=dir});
            return 0;
        }catch(Exception ex){MessageBox.Show(ex.Message,Name);return 1;}
        finally{if(Directory.Exists(stage))Directory.Delete(stage,true);}
    }
}