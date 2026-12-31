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
        private void CheckRelease()
        {
            var info=ProjectInfo.Load(_baseDir);
            string repo=info.WebLink(false);
            if(repo==null)return;
            System.Threading.ThreadPool.QueueUserWorkItem(delegate{
                try{
                    var req=(HttpWebRequest)WebRequest.Create("https://api.github.com/repos"+new Uri(repo).AbsolutePath+"/releases/latest");
                    req.UserAgent="BatCursorWindows/"+info.Version;
                    req.Timeout=req.ReadWriteTimeout=6000;
                    req.AllowAutoRedirect=false;
                    using(var response=req.GetResponse())
                    using(var reader=new StreamReader(response.GetResponseStream())){
                        var data=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(reader.ReadToEnd());
                        string tag=data["tag_name"] as string;
                        if(!Newer(tag,info.Version))return;
                        _app.Dispatcher.BeginInvoke(new Action(delegate{
                            if(_tray==null||_isExiting||!_settings.UpdateAlerts||_gamePaused)return;
                            _tray.BalloonTipClicked+=delegate{
                                try{Process.Start(new ProcessStartInfo(repo+"/releases/latest"){UseShellExecute=true});}
                                catch(Exception e){Debug.WriteLine(e.Message);}
                            };
                            _tray.ShowBalloonTip(8000,"Bat Cursor Windows "+tag,
                                L.T("Yeni sürüm hazır. Ayrıntılar için tıkla.","Update available. Click for release notes."),
                                System.Windows.Forms.ToolTipIcon.Info);
                        }));
                    }
                }catch(Exception e){Debug.WriteLine(e.Message);}
            });
        }
    }
}