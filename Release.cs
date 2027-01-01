using System;
using System.IO;
using System.Diagnostics;
using System.Net;
using System.Windows;
using System.Web.Script.Serialization;
using System.Collections.Generic;

namespace YarasaCursor
{
    internal static class L
    {
        internal static bool English;
        internal static string T(string tr,string en){return English?en:tr;}
    }
    public partial class PetController
    {
        internal void ChangeLanguage()
        {
            if(MessageBox.Show(L.T("İngilizceye geçmek için uygulama yeniden başlatılsın mı?",
                "Restart the app in Turkish?"),"Bat Cursor Windows",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
            _settings.English=!L.English;
            string exe=System.Reflection.Assembly.GetExecutingAssembly().Location;
            ExitApp();
            Process.Start(exe);
        }
        internal static bool Newer(string tag,string current)
        {
            Version v;
            return !String.IsNullOrEmpty(tag)&&Version.TryParse(tag.TrimStart('v','V'),out v)&&v>new Version(current);
        }
        const string ReleaseApi="https://api.github.com/repos/Hicim/BatCursorWindows/releases/latest";
        internal static bool Matches(string file,string digest){
            using(var sha=System.Security.Cryptography.SHA256.Create())
            using(var stream=File.OpenRead(file)){
                return String.Equals("sha256:"+BitConverter.ToString(sha.ComputeHash(stream)).Replace("-",""),digest,StringComparison.OrdinalIgnoreCase);
            }
        }
        static HttpWebRequest Request(string url){
            ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
            var req=(HttpWebRequest)WebRequest.Create(url);
            req.UserAgent="BatCursorWindows/"+System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
            req.Timeout=req.ReadWriteTimeout=15000;req.AllowAutoRedirect=false;
            return req;
        }
        internal static string Fetch(string tag,string digest,long size){
            if(!System.Text.RegularExpressions.Regex.IsMatch(tag,@"^v\d+\.\d+\.\d+$")||
               String.IsNullOrEmpty(digest)||size<1||size>67108864)return null;
            var uri=new Uri("https://github.com/Hicim/BatCursorWindows/releases/download/"+tag+"/Setup.exe");
            for(int hop=0;hop<4;hop++){
                if(uri.Scheme!="https"||!uri.IsDefaultPort||uri.UserInfo!=""||
                    (uri.Host!="github.com"&&uri.Host!="release-assets.githubusercontent.com"&&uri.Host!="objects.githubusercontent.com"))return null;
                using(var res=(HttpWebResponse)Request(uri.AbsoluteUri).GetResponse()){
                    if((int)res.StatusCode>=300&&(int)res.StatusCode<400){uri=new Uri(uri,res.Headers["Location"]);continue;}
                    if(res.StatusCode!=HttpStatusCode.OK)return null;
                    string path=Path.Combine(Path.GetTempPath(),"BatUpdate-"+Guid.NewGuid().ToString("N")+".exe");
                    bool valid=false;
                    try{
                        using(var stream=res.GetResponseStream())
                        using(var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write)){
                            byte[] buf=new byte[65536];int read;
                            while((read=stream.Read(buf,0,buf.Length))>0){
                                if(output.Length+read>size)return null;
                                output.Write(buf,0,read);
                            }
                            if(output.Length!=size)return null;
                        }
                        if(!Matches(path,digest))return null;
                        var expected=new Version(tag.Substring(1)+".0");
                        if(new Version(FileVersionInfo.GetVersionInfo(path).FileVersion)!=expected)return null;
                        valid=true;return path;
                    }finally{if(!valid)File.Delete(path);}
                }
            }
            return null;
        }
        private void CheckRelease(){
            string installed=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","Bat Cursor Windows","Bat Cursor Windows.exe");
            if(!String.Equals(installed,System.Reflection.Assembly.GetExecutingAssembly().Location,StringComparison.OrdinalIgnoreCase))return;
            System.Threading.ThreadPool.QueueUserWorkItem(delegate{
                try{

                    ReleaseData data;
                    using(var response=Request(ReleaseApi).GetResponse())
                    using(var reader=new StreamReader(response.GetResponseStream()))
                        data=new JavaScriptSerializer().Deserialize<ReleaseData>(reader.ReadToEnd());
                    if(data==null||data.draft||data.prerelease||data.assets==null||!Newer(data.tag_name,System.Reflection.Assembly.GetExecutingAssembly().GetName().Version.ToString(3)))return;
                    foreach(var file in data.assets){
                        if(file.name!="Setup.exe")continue;
                        string path=Fetch(data.tag_name,file.digest,file.size);
                        if(path==null)return;
                        _app.Dispatcher.BeginInvoke(new Action(delegate{
                            try{
                                if(_isExiting||!_settings.UpdateAlerts){File.Delete(path);return;}
                                using(var lockFile=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read)){
                                    if(!Matches(path,file.digest))return;
                                    bool tray=_ctrlWin==null||!_ctrlWin.IsVisible||_ctrlWin.WindowState==WindowState.Minimized;
                                    using(var p=Process.Start(new ProcessStartInfo(path,tray?"--update --tray":"--update"){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(path)})){
                                        if(p!=null)ExitApp();
                                    }
                                }
                            }catch(Exception ex){Debug.WriteLine(ex.Message);}
                        }));
                        return;
                    }
                }catch(Exception ex){Debug.WriteLine(ex.Message);}
            });
        }
        public sealed class ReleaseData{
            public string tag_name;public bool draft,prerelease;public Asset[] assets;
        }
        public sealed class Asset{
            public string name,digest;public long size;
        }
    }
}