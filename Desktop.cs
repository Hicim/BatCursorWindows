using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Forms=System.Windows.Forms;

[assembly: AssemblyCompany("Hicim")]
[assembly: AssemblyTitle("Bat Cursor Windows")]
[assembly: AssemblyProduct("Bat Cursor Windows")]
[assembly: AssemblyDescription("Bat Cursor Windows")]
[assembly: AssemblyVersion("2.1.3.0")]
[assembly: AssemblyFileVersion("2.1.3.0")]

namespace YarasaCursor
{
    // Keep the middle of the desktop untouched. Only allocate these windows while sleeping.
    internal sealed class NightCorner : Window
    {
        internal NightCorner(Rect screen,int number)
        {
            bool right=(number&1)!=0, bottom=(number&2)!=0;
            WindowStyle=WindowStyle.None;
            AllowsTransparency=true;
            ResizeMode=ResizeMode.NoResize;
            ShowActivated=ShowInTaskbar=Focusable=IsHitTestVisible=false;
            Topmost=true;
            Width=Math.Min(570,screen.Width*.32);
            Height=Math.Min(395,screen.Height*.39);
            Left=right?screen.Right-Width:screen.Left;
            Top=bottom?screen.Bottom-Height:screen.Top;
            Point origin=new Point(right?1:0,bottom?1:0);
            var shade=new RadialGradientBrush{Center=origin,GradientOrigin=origin,RadiusX=1,RadiusY=1};
            shade.GradientStops.Add(new GradientStop(Color.FromArgb(255,9,13,69),0));
            shade.GradientStops.Add(new GradientStop(Color.FromArgb(177,18,32,103),.49));
            shade.GradientStops.Add(new GradientStop(Color.FromArgb(0,26,41,116),1));
            shade.Freeze();
            Background=shade;
            SourceInitialized+=delegate {
                IntPtr h=new WindowInteropHelper(this).Handle;
                int style=Native.GetWindowLong(h,Native.GWL_EXSTYLE);
                Native.SetWindowLong(h,Native.GWL_EXSTYLE,style|Native.WS_EX_TRANSPARENT|Native.WS_EX_TOOLWINDOW|0x08000000);
            };
        }
    }

    public partial class PetController
    {
        private NightCorner[] _night;
        private double _nightAlpha;
        private long _lastShade;
        private void ClearNight()
        {
            var old=_night;
            _night=null;_nightAlpha=0;
            if(old!=null)foreach(var corner in old)if(corner!=null)corner.Close();
        }
        private bool _shading;
        private void Shade(bool asleep,long now){
            if(_shading)return;
            _shading=true;
            try{UpdateNight(asleep,now);}finally{_shading=false;}
        }
        private void UpdateNight(bool asleep,long now)
        {
            if(_settings.Darkness==0||!_settings.NightCorners||!_settings.PetVisible||_gamePaused||_isExiting){
                ClearNight();return;
            }
            if(_night==null){
                if(!asleep)return;
                var bounds=Forms.Screen.FromHandle(new WindowInteropHelper(_petWin).Handle).Bounds;
                var screen=new Rect(ToDip(bounds.Left,bounds.Top),ToDip(bounds.Right,bounds.Bottom));
                var pending=new NightCorner[4];
                try{
                    for(int i=0;i<4;i++){
                        pending[i]=new NightCorner(screen,i){Opacity=0};
                        pending[i].Show();
                    }
                    if(_gamePaused||_isExiting||!_settings.PetVisible||!_settings.NightCorners)return;
                    _night=pending;
                    _lastShade=now;
                }finally{
                    if(_night!=pending)foreach(var win in pending)if(win!=null)win.Close();
                }
            }
            double intensity=_settings.Darkness/100.0;
            intensity*=.25+.75*intensity;
            if(asleep&&_nightAlpha>=1&&Math.Abs(_night[0].Opacity-intensity)<.001){_lastShade=now;return;}
            long dt=now-_lastShade;
            if(dt<40)return;
            _lastShade=now;
            _nightAlpha=Math.Max(0,Math.Min(1,_nightAlpha+Math.Min(dt,120)*(asleep?.00072:-.0025)));
            if(_nightAlpha==0){ClearNight();return;}
            double fade=_nightAlpha*_nightAlpha*(3-2*_nightAlpha);
            foreach(var win in _night)win.Opacity=fade*intensity;
        }
    }

    public partial class ControlWindow
    {
        private CheckBox _nightToggle;
        // Give short waits more space on the slider. Arrow keys can reach every tick.
        internal static int WaitSeconds(int step)
        {
            if(step<=24)return Math.Max(1,step)*5;
            if(step<=40)return 120+(step-24)*30;
            if(step<=90)return 600+(step-40)*60;
            return Math.Min(10800,3600+(step-90)*300);
        }
        internal static int WaitStep(int seconds)
        {
            int step=1;
            while(step<114 && WaitSeconds(step)<seconds)step++;
            if(step>1 && seconds-WaitSeconds(step-1)<WaitSeconds(step)-seconds)step--;
            return step;
        }
    }
    internal sealed class ProjectInfo
    {
        public string Creator="",Discord="",Profile="",Repository="",Release="";
        internal string Version {get{return Assembly.GetExecutingAssembly().GetName().Version.ToString(3);}}
        internal static ProjectInfo Load(string root)
        {
            try{
                string file=Path.Combine(root,"project.json");
                if(File.Exists(file))return new JavaScriptSerializer().Deserialize<ProjectInfo>(File.ReadAllText(file))??new ProjectInfo();
            }catch(Exception ex){Debug.WriteLine(ex.Message);}
            return new ProjectInfo();
        }
        internal string WebLink(bool discord,bool profile=false)
        {
            Uri u;
            if(!Uri.TryCreate(discord?Discord:profile?Profile:Repository,UriKind.Absolute,out u)||u.Scheme!="https"||
                !u.IsDefaultPort||!String.IsNullOrEmpty(u.UserInfo)||u.Query!=""||u.Fragment!="")return null;
            string path=u.AbsolutePath.TrimEnd('/');
            if(discord){
                if(!((u.Host=="discord.gg"&&path.Length>1)||((u.Host=="discord.com"||u.Host=="www.discord.com")&&
                    (path.StartsWith("/invite/")||path.StartsWith("/users/")))))return null;
            }else if(u.Host!="github.com"||!System.Text.RegularExpressions.Regex.IsMatch(path,profile?@"^/[a-zA-Z0-9-]+$":@"^/[a-zA-Z0-9-]+/[a-zA-Z0-9_.-]+$"))return null;
            return "https://"+u.Host+path;
        }
        internal string Issue(bool bug,string title,string body)
        {
            string root=WebLink(false);
            if(root==null)return null;
            return root+"/issues/new?title="+Uri.EscapeDataString((bug?L.T("[Hata] ", "[Bug] "):L.T("[İstek] ", "[Feature] "))+title.Trim())+
                "&body="+Uri.EscapeDataString(body.Trim()+"\n\nBat Cursor Windows v"+Version);
        }
    }

    public partial class ControlWindow
    {
        private readonly ProjectInfo _info=ProjectInfo.Load(AppDomain.CurrentDomain.BaseDirectory);
        private TextBox _subject,_body;
        private TextBlock _instructions,_receipt;
        private Button _bug,_request,_openIssue;
        private bool _bugMode=true;
        private readonly string[] _titles=new string[2],_notes=new string[2];
        private void Information()
        {
            var panel=_pages[5];
            Heading(panel,"Bat Cursor Windows",L.T("Sürüm ", "Version ")+_info.Version+(String.IsNullOrWhiteSpace(_info.Release)?"":"  ·  "+_info.Release));
            var by=new TextBlock{Text=L.T("Yapımcı   ", "Created by   ")+(String.IsNullOrWhiteSpace(_info.Creator)?L.T("Henüz belirtilmedi", "Not set"):_info.Creator),
                FontWeight=FontWeights.SemiBold,FontSize=14,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,12)};
            panel.Children.Add(by);_primaryTexts.Add(by);
            var links=new WrapPanel();
            for(int i=0;i<2;i++){
                string address=_info.WebLink(i==0,i==1)??_info.WebLink(i==0);
                Button link=MakePillButton(i==0?"Discord":"GitHub",delegate{OpenWeb(address);},new Thickness(15,7,15,7));
                link.IsEnabled=address!=null;link.Opacity=link.IsEnabled?1:.5;
                link.ToolTip=address??L.T("Bağlantı henüz eklenmedi.", "No link configured.");
                ToolTipService.SetShowOnDisabled(link,true);
                links.Children.Add(link);_staticButtons.Add(link);
            }
            panel.Children.Add(links);
            var releases=MakePillButton(L.T("Sürümler","Releases"),delegate{OpenWeb(_info.WebLink(false)+"/releases");},new Thickness(10,7,10,7));
            links.Children.Add(releases);_staticButtons.Add(releases);
            bool wasUpdating=_updatingUI;_updatingUI=true;
            var alerts=AddCheck(panel,L.T("Açılışta yeni sürümü otomatik indir ve kur","Download and install updates on startup"),delegate(bool v){_ctrl.Settings.UpdateAlerts=v;_ctrl.SaveSettings();});
            alerts.IsChecked=_ctrl.Settings.UpdateAlerts;_updatingUI=wasUpdating;
            var modes=new System.Windows.Controls.Primitives.UniformGrid{Columns=2,Rows=1,Margin=new Thickness(0,13,0,4)};
            _bug=MakePillButton(L.T("Hata bildir", "Report a bug"),delegate{Mode(true);},new Thickness(5,9,5,9));
            _request=MakePillButton(L.T("İstekler", "Requests"),delegate{Mode(false);},new Thickness(5,9,5,9));
            modes.Children.Add(_bug);modes.Children.Add(_request);panel.Children.Add(modes);
            _instructions=Hint(panel);
            _subject=new TextBox{MaxLength=90,Padding=new Thickness(8),Margin=new Thickness(0,4,0,7),FontSize=13};
            _body=new TextBox{MaxLength=1500,Height=98,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,
                VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Padding=new Thickness(8),FontSize=13};
            System.Windows.Automation.AutomationProperties.SetName(_subject,L.T("Konu", "Subject"));
            System.Windows.Automation.AutomationProperties.SetName(_body,L.T("Açıklama", "Description"));
            _subject.ToolTip=L.T("Kısa başlık", "Short title");_body.ToolTip=L.T("Açıklama", "Description");
            panel.Children.Add(_subject);panel.Children.Add(_body);
            var actions=new WrapPanel{Margin=new Thickness(0,10,0,0)};
            _openIssue=MakePillButton(L.T("GitHub’da aç", "Open on GitHub"),delegate{
                if(!ValidNote())return;
                string address=_info.Issue(_bugMode,_subject.Text,_body.Text);
                if(address==null)return;
                if(address.Length>1900){
                    try{Clipboard.SetText(_body.Text);}
                    catch(Exception){_receipt.Text=L.T("Açıklama kopyalanamadı. Metni kısaltıp yeniden dene.", "Could not copy the text. Shorten it and try again.");return;}
                    address=_info.Issue(_bugMode,_subject.Text,"");
                    _receipt.Text=L.T("Uzun açıklama panoya kopyalandı. GitHub formuna yapıştırıp kontrol et.", "Long text copied. Paste it in the GitHub form and review.");
                }else _receipt.Text=L.T("Gönderimi GitHub’da tamamla. Bu pencere yalnızca formu hazırlar.", "Complete submission on GitHub. This window only prepares the form.");
                OpenWeb(address);
            },new Thickness(12,8,12,8));
            _openIssue.IsEnabled=_info.WebLink(false)!=null;_openIssue.Opacity=_openIssue.IsEnabled?1:.5;
            actions.Children.Add(_openIssue);
            Button save=MakePillButton(L.T("Dosyaya kaydet", "Save to file"),delegate{SaveNote();},new Thickness(12,8,12,8));
            actions.Children.Add(save);_staticButtons.Add(save);panel.Children.Add(actions);
            var notice=Hint(panel);
            notice.Text=_openIssue.IsEnabled?L.T("GitHub kaydı herkese açık olabilir. Kişisel bilgi yazma. Göndermeden önce tarayıcıda kontrol et.", "GitHub issues may be public. Avoid personal data and review before submitting."):
                L.T("GitHub depo adresi henüz eklenmedi. Kaydettiğin dosya yalnızca senin cihazında kalır.", "No repository configured. Saved files remain on this device.");
            _receipt=Hint(panel);
            Mode(true);
        }
        private TextBlock Hint(Panel panel)
        {
            var t=new TextBlock{TextWrapping=TextWrapping.Wrap,FontSize=12,Margin=new Thickness(0,3,0,5)};
            _mutedTexts.Add(t);panel.Children.Add(t);return t;
        }
        private void Mode(bool bug)
        {
            int prior=_bugMode?0:1;
            _titles[prior]=_subject.Text;_notes[prior]=_body.Text;
            _bugMode=bug;
            _subject.Text=_titles[bug?0:1]??"";_body.Text=_notes[bug?0:1]??"";
            _instructions.Text=bug?L.T("Kısa bir başlık yaz. Alta hatanın nasıl oluştuğunu ve beklediğin sonucu ekle.", "Give a short title, steps to reproduce and expected behavior."):
                L.T("İsteğine bir başlık ver. Alta ne eklenmesini istediğini ve nasıl kullanacağını yaz.", "Give a title and explain the feature and how you would use it.");
            SetPillActive(_bug,bug);SetPillActive(_request,!bug);
            SetPillActive(_openIssue,_openIssue.IsEnabled);
            _receipt.Text="";
        }
        private bool ValidNote()
        {
            if(!String.IsNullOrWhiteSpace(_subject.Text)&&!String.IsNullOrWhiteSpace(_body.Text))return true;
            _receipt.Text=L.T("Başlık ve açıklama alanlarını doldur.", "Enter a title and description.");return false;
        }
        private void OpenWeb(string address)
        {
            if(address==null)return;
            try{Process.Start(new ProcessStartInfo(address){UseShellExecute=true});}
            catch(Exception){_receipt.Text=L.T("Tarayıcı açılamadı. Metni dosyaya kaydedebilirsin.", "Could not open a browser. You can save a local copy.");}
        }
        internal string NoteText()
        {
            return "Bat Cursor Windows v"+_info.Version+" · "+(_bugMode?L.T("Hata bildirimi", "Bug report"):L.T("Özellik isteği", "Feature request"))+
                Environment.NewLine+_subject.Text.Trim()+Environment.NewLine+Environment.NewLine+_body.Text.Trim();
        }
        private void SaveNote()
        {
            if(!ValidNote())return;
            var dialog=new Microsoft.Win32.SaveFileDialog{Filter=L.T("Metin dosyası (*.txt)|*.txt", "Text file (*.txt)|*.txt"),
                FileName="BatCursor-"+(_bugMode?"hata":"istek")+"-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".txt"};
            if(dialog.ShowDialog(this)!=true)return;
            try{File.WriteAllText(dialog.FileName,NoteText(),Encoding.UTF8);_receipt.Text=L.T("Dosya kaydedildi. Yapımcıya gönderilmedi.", "Saved locally. Nothing was sent.");}
            catch(Exception){_receipt.Text=L.T("Dosya kaydedilemedi. Başka bir klasör seç.", "Could not save. Choose a different folder.");}
        }
        private void AboutTheme()
        {
            foreach(var box in new[]{_subject,_body}){
                box.Background=_bgPill;box.Foreground=_fgText;box.CaretBrush=_fgText;box.BorderBrush=_borderSoft;
            }
            Mode(_bugMode);
        }
    }
}

