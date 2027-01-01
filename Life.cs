using System;
using System.IO;
using Path=System.IO.Path;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Forms=System.Windows.Forms;
using Drawing=System.Drawing;

namespace YarasaCursor {
internal static class ScarfMasks {
    static readonly Dictionary<int,ushort[][]> Cache=new Dictionary<int,ushort[][]>();
    static readonly ushort[] Empty=new ushort[0];
    // UI thread only. Share identical masks across both models and both styles.
    internal static ushort[] Get(int clip,int index){
        ushort[][] frames;
        if(!Cache.TryGetValue(clip,out frames))Cache[clip]=frames=Load(clip);
        return index<frames.Length ? frames[index]??Empty : Empty;
    }
    static ushort[][] Load(int clip){
        using(var stream=typeof(ScarfMasks).Assembly.GetManifestResourceStream("scarf.bin"))
        using(var reader=new BinaryReader(stream)){
            while(stream.Position<stream.Length){
                int id=reader.ReadUInt16(),bytes=reader.ReadUInt16();
                if(clip!=id){stream.Position+=bytes;continue;}
                int count=reader.ReadUInt16(),gif=reader.ReadUInt16(),unique=reader.ReadUInt16();
                var map=new int[count+gif];
                for(int i=0;i<map.Length;i++)map[i]=reader.ReadUInt16();
                var masks=new ushort[unique][];
                for(int i=0;i<unique;i++){
                    var m=masks[i]=new ushort[reader.ReadUInt16()];
                    for(int j=0;j<m.Length;j++)m[j]=reader.ReadUInt16();
                }
                var result=new ushort[256+gif][];
                for(int i=0;i<map.Length;i++)result[i<count?i:256+i-count]=masks[map[i]];
                return result;
            }
        }
        return new ushort[0][];
    }
}
public partial class AppSettings {
    public bool PinkScarf=true,LilacScarf=true;
    public int PinkLook=40,LilacLook=76;
    public long[] TogetherSince=new long[6],LastParty=new long[6],Separated=new long[6];
    public bool SmartReactions=true,PartnerVisits=true;
    internal int Look(int i){
        if(!PetController.Girl(i))return 0;
        int value=(i==1?PinkLook:LilacLook)&124;
        return (value&28)|(HasScarf(i)?Math.Min(3,1+(value>>5)):0);
    }
    internal void Dress(int i,int slot){
        if(!PetController.Girl(i))return;
        int v=Look(i);
        if(slot<5)v=(v&28)|(slot==0||(v&3)==slot?0:slot);
        else if(slot==8)v^=16;
        else v=(v&19)|((v&12)==(slot-4)*4?0:(slot-4)*4);
        if(i==1){PinkScarf=(v&3)!=0;PinkLook=(v&28)+Math.Max(0,(v&3)-1)*32;}
        else{LilacScarf=(v&3)!=0;LilacLook=(v&28)+Math.Max(0,(v&3)-1)*32;}
    }
    internal bool HasScarf(int model){return model==1?PinkScarf:model==5&&LilacScarf;}
    public bool Economy=true,Adaptive=true,DaySky=true,Typing=true,RestNotice=true,Living=true,Grab=true,TrailStars;
    public int[] Energy=new[]{85,85,85,85,85,85},Corners=new int[24],Crush={1,2,5,1,5,0};
    public int Playful,Quiet,Visits;
    public List<string> Journal=new List<string>();
    public void NormalizeLife(){
        if(TogetherSince==null||TogetherSince.Length!=6)TogetherSince=new long[6];
        if(LastParty==null||LastParty.Length!=6)LastParty=new long[6];
        if(Separated==null||Separated.Length!=6)Separated=new long[6];
        if(Energy==null||Energy.Length!=6)Energy=new[]{85,85,85,85,85,85};
        if(Corners==null||Corners.Length!=24)Corners=new int[24];
        if(Crush==null||Crush.Length!=6)Crush=new[]{1,2,5,1,5,0};
        for(int i=0;i<6;i++){
            Energy[i]=Math.Max(0,Math.Min(100,Energy[i]));
            if(Crush[i]<0||Crush[i]>=6||Crush[i]==i)Crush[i]=(i+1)%6;
        }
        if(Journal==null)Journal=new List<string>();
        if(Journal.Count>40)Journal.RemoveRange(40,Journal.Count-40);
    }
    public int Favorite(int i){
        int k=i*4;
        for(int j=i*4;j<i*4+4;j++)if(Corners[j]>Corners[k])k=j;
        return k%4;
    }
}
internal static class LifeArt {
    internal static void Log(Exception ex){
        try{
            var path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Bat Cursor Windows","crash.log");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            if(File.Exists(path)&&new FileInfo(path).Length>256000)File.WriteAllText(path,"");
            File.AppendAllText(path,DateTime.Now.ToString("s")+" "+typeof(LifeArt).Assembly.GetName().Version+" "+ex+"\r\n");
        }catch(Exception){}
    }
}
public partial class PetController {
    [StructLayout(LayoutKind.Sequential)] struct LastInput {public uint size,time;}
    [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LastInput info);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool IsWindow(IntPtr hwnd);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr hwnd);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hwnd,out Bounds b);
    [StructLayout(LayoutKind.Sequential)] struct Bounds {public int l,t,r,b;}
    long _lifeAt,_nextBreak=2700000,_typeUntil,_nextMovePoll;
    int _typingHits,_effectiveFps,_late,_framesSeen,_visitKind;
    uint _lastInput;
    IntPtr _grip;
    bool _latched;
    [DllImport("dwmapi.dll",EntryPoint="DwmGetWindowAttribute")]
    static extern int VisibleFrame(IntPtr hwnd,int attribute,out Bounds frame,int bytes);
    bool _peek;
    int _skyHour=-1;
    internal int EffectiveRate { get{return _effectiveFps>0?Math.Min(_settings.Fps,_effectiveFps):_settings.Fps;} }
    internal void Note(string value){
        _settings.Journal.Insert(0,DateTime.Now.ToString("dd.MM HH:mm")+"   "+value);
        if(_settings.Journal.Count>40)_settings.Journal.RemoveAt(40);
    }
    internal string Mood(int i){
        
        if((_currentAnim=="06_sleep"||_currentAnim=="59_dream")&&i==MainBat||_settings.Energy[i]<24)return L.T("Uykulu","Sleepy");
        if(_settings.Romance)for(int j=0;j<6;j++){
            if(_settings.Ex[j]==i)return L.T("Üzgün","Sad");
            if(_settings.Ex[i]==j)return L.T("Sinirli","Angry");
        }
        if(_settings.Romance&&_settings.Drama&&Mate(i)<0&&Mate(_settings.Crush[i])>=0)return L.T("Kıskanç","Jealous");
        if(_settings.Energy[i]>85)return L.T("Heyecanlı","Excited");
        return L.T("Mutlu","Happy");
    }
    void LifePulse(long now,double dt){
        _framesSeen++;
        if(dt>1.6/_settings.Fps)_late++;
        if(now<_lifeAt)return;
        _lifeAt=now+1000;
        int cap=_settings.Fps;
        if(_settings.Adaptive&&_settings.Fps>30&&_framesSeen>=20&&_late*3>_framesSeen)cap=cap>60?60:Math.Min(30,cap);
        if(_settings.Economy&&Forms.SystemInformation.PowerStatus.PowerLineStatus==Forms.PowerLineStatus.Offline)cap=Math.Min(cap,30);
        _effectiveFps=cap;_framesSeen=_late=0;
        if(_ctrlWin!=null&&_ctrlWin.IsVisible){
            if(_skyHour!=DateTime.Now.Hour){_skyHour=DateTime.Now.Hour;_ctrlWin.ClockSky();}
            _ctrlWin.ShowEnergy();
        }
        var info=new LastInput{size=8};
        if(GetLastInputInfo(ref info)){
            long idle=now-_groupIdleSince;
            if(info.time!=_lastInput&&idle>=1000&&idle<60000){
                if(++_typingHits>=2&&_settings.Typing)_typeUntil=now+1250;
            }else _typingHits=0;
            _lastInput=info.time;
            if(idle<900)_settings.Playful=Math.Min(100000,_settings.Playful+1);
            else if(idle>8000)_settings.Quiet=Math.Min(100000,_settings.Quiet+1);
            if(unchecked((uint)Environment.TickCount-info.time)>300000)_nextBreak=now+2700000;
        }
        if(_settings.RestNotice&&now>=_nextBreak&&_tray!=null){
            _tray.ShowBalloonTip(5000,"Bat Cursor Windows",L.T("Biraz esnemek ve gözlerini dinlendirmek ister misin?","Time to stretch and rest your eyes?"),Forms.ToolTipIcon.Info);
            _nextBreak=now+2700000;
        }
        if(!_settings.Living)return;
        for(int i=0;i<6;i++){
            if(!Together&&i!=MainBat)continue;
            bool asleep=Together?(_game==Game.Nap||_game==Game.Hang):_currentAnim=="06_sleep"||_currentAnim=="59_dream";
            bool running=Together?_friends[i].Running||_game==Game.Trail:_isFollowingMove||_isRoaming;
            _settings.Energy[i]=Math.Max(0,Math.Min(100,_settings.Energy[i]+(asleep?5:running?-2:1)));
            if(now%4000<1000&&(!running||asleep)){
                Point p=Together?_friends[i].Position:new Point(_petX,_petY);
                var center=Together?_center:new Point(SystemParameters.WorkArea.Left+SystemParameters.WorkArea.Width*.5,SystemParameters.WorkArea.Top+SystemParameters.WorkArea.Height*.5);
                int key=i*4+(p.X>center.X?1:0)+(p.Y>center.Y?2:0);
                if(_settings.Corners[key]<1000000)_settings.Corners[key]++;
            }
        }
    }
    private static readonly string[] Habits={"53_read","44_blush","60_win","47_groom","54_music","55_photo"};
    private static readonly string[] Faces={"41_sneeze","42_scratch","43_hiccup","46_laugh","49_gasp","56_rain","57_star"};
    string Personality(){
        int i=MainBat;
        if(_settings.Energy[i]<24)return "59_dream";
        if(_settings.Romance)for(int j=0;j<6;j++){
            if(_settings.Ex[j]==i)return "45_cry";
            if(_settings.Ex[i]==j)return "52_sulk";
        }
        if(_settings.Romance&&_settings.Drama&&Mate(i)<0&&Mate(_settings.Crush[i])>=0&&_rng.Next(2)==0)return "52_sulk";
        if(_settings.Personalities&&_rng.Next(3)==0)return Habits[i];
        if(_rng.Next(4)==0)return _settings.Playful>_settings.Quiet?"60_win":"53_read";
        return Faces[_rng.Next(Faces.Length)];
    }
    [StructLayout(LayoutKind.Sequential)] struct ThreadGui{
        public int size,flags;
        public IntPtr active,focus,capture,menu,moving,caret;
        public Bounds caretBounds;
    }
    [DllImport("user32.dll")] static extern bool GetGUIThreadInfo(uint thread,ref ThreadGui info);
    int _leftPeace,_rightPeace;
    double _peaceEnd;
    Point _meeting;
    readonly Point[] _origins=new Point[6];
    void StartPeace(int i,int j){
        _leftPeace=i;_rightPeace=j;_peaceEnd=_groupAge+3;
        _meeting=_center;
        for(int n=0;n<6;n++)_origins[n]=_friends[n].Position;
    }
    bool PeaceFrame(int i,Friend f){
        if(_game!=Game.Free||!_settings.Romance||_groupAge>=_peaceEnd||(i!=_leftPeace&&i!=_rightPeace&&i!=_helper))return false;
        double t=3-(_peaceEnd-_groupAge);
        var dest=_meeting+new Vector((i==_helper?0:i==_leftPeace?-1:1)*_settings.Size*.8,i==_helper?-_settings.Size*.45:0);
        f.Position=Glide(_origins[i],dest,t/1.35,18);
        f.Velocity=new Vector();
        string action=t<1.35?"03_run":i==_helper?"50_flower":"44_blush";
        GroupFrame(f.Window,Clip(i,action),f.Position,i==_rightPeace,t,1,i);
        if(i==MainBat){_petX=f.Position.X;_petY=f.Position.Y;}
        return true;
    }
    private IntPtr _perchHandle;
    private long _drop;
    private Point _dropFrom;
    Point GripPoint(Point left,Point right,Point mouse){
        double size=_settings.Size,side=size*.62;
        double inset=Math.Min(size*.32,(right.X-left.X)/2);
        double x=mouse.X+side<=right.X-inset?mouse.X+side:mouse.X-side;
        return new Point(Math.Max(left.X+inset,Math.Min(right.X-inset,x)),left.Y+size*17/64.0);
    }
    void ApproachGrip(Point at,double dt){
        Vector delta=at-new Point(_petX,_petY);
        double gap=delta.Length;
        dt=Math.Min(.05,dt);
        double speed=_settings.Speed*dt/.016;
        double limit=speed*2.2*CatchUp(gap,dt);
        // Keep a firm grip during ordinary motion. Re-approach after a snap or maximize.
        if(gap<=1||(_latched&&gap<=Math.Max(28,dt*2300))){
            _petX=at.X;_petY=at.Y;_latched=true;SetPetAnim("62_swing");return;
        }
        _latched=false;
        double step=Math.Min(limit,Math.Max(Math.Min(gap,speed*.45),gap*Math.Min(.45,speed*.014)));
        _petX+=delta.X*step/gap;_petY+=delta.Y*step/gap;
        if(Math.Abs(delta.X)>15)_facingRight=delta.X>0;
        SetPetAnim(gap>145?"03_run":"02_walk");
    }
    bool WindowRide(long now,double dt){
        if(!_settings.Grab||_menuOpen||_friends!=null||_queued>=0||_isDragging||_isFalling||_manualLockAnim!=null||_isRoaming){
            _drop=0;_grip=IntPtr.Zero;return false;
        }
        if(_grip!=IntPtr.Zero||now>=_nextMovePoll){
            _nextMovePoll=now+55;
            var g=new ThreadGui{size=Marshal.SizeOf(typeof(ThreadGui))};
            Bounds r; Native.POINT mouse;
            if((Forms.Control.MouseButtons&Forms.MouseButtons.Left)!=0&&GetGUIThreadInfo(0,ref g)
                &&(g.flags&2)!=0&&g.moving!=IntPtr.Zero&&!IsIconic(g.moving)&&Native.GetCursorPos(out mouse)
                &&(VisibleFrame(g.moving,9,out r,16)==0||GetWindowRect(g.moving,out r))&&r.r>r.l){
                Point cursor=ToDip(mouse.X,mouse.Y),left=ToDip(r.l,r.t),right=ToDip(r.r,r.t);
                // Side and bottom resizing must not pull the bat up to the title bar.
                if(cursor.Y>=left.Y-12&&cursor.Y<=left.Y+64&&cursor.X>=left.X-12&&cursor.X<=right.X+12){
                    if(g.moving!=_grip){
                        StopSpecial();_drop=0;_grip=g.moving;_latched=false;
                    }
                    _idleSeconds=0;_lastMouseX=cursor.X;_lastMouseY=cursor.Y;
                    ApproachGrip(GripPoint(left,right,cursor),dt);
                    return true;
                }
            }
            if(_grip!=IntPtr.Zero){
                if(_latched&&(!IsWindow(_grip)||IsIconic(_grip)))BeginDrop(now);
                _grip=IntPtr.Zero;_latched=false;SetPetAnim("01_idle");
            }
        }
        if(_tripStart>=0&&_hasWindow&&_perchHandle!=IntPtr.Zero&&_currentAnim=="39_cling"&&(!IsWindow(_perchHandle)||IsIconic(_perchHandle)))BeginDrop(now);
        if(_drop>0){
            double t=(now-_drop)*.001;
            if(t>1.15){_drop=0;SetPetAnim("01_idle");return false;}
            _petY=Math.Min(SystemParameters.VirtualScreenTop+SystemParameters.VirtualScreenHeight-24,_dropFrom.Y+105*Math.Pow(Math.Sin(t*Math.PI/1.15),2));
            SetPetAnim(t<.52?"12_spin_and_fall":"10_both_paws");return true;
        }
        if(now<_typeUntil&&_settings.Typing&&now-_groupIdleSince<_settings.SoloSeconds*1000L&&CanImprovise(now)){
            React(0,"61_type",1250);_ambientPulse=true;_nextAmbient=now+45000;return true;
        }
        if((_currentAnim=="61_type"&&now>=_pulseEnd)||_currentAnim=="62_swing")SetPetAnim("01_idle");
        return false;
    }
    void BeginDrop(long now){
        StopSpecial();_dropFrom=new Point(_petX,_petY);_drop=now;
    }
    internal void Transfer(bool export){
        Microsoft.Win32.FileDialog dlg=export?(Microsoft.Win32.FileDialog)new Microsoft.Win32.SaveFileDialog():new Microsoft.Win32.OpenFileDialog();
        dlg.Filter="Bat Life (*.json)|*.json";dlg.FileName="Bat-Life.json";
        if(dlg.ShowDialog(_ctrlWin)!=true)return;
        try{
            if(export){File.WriteAllText(dlg.FileName,_json.Serialize(_settings));return;}
            if(new FileInfo(dlg.FileName).Length>1000000)throw new InvalidDataException();
            string text=File.ReadAllText(dlg.FileName);
            if(!text.Contains("\"Follower\"")||!text.Contains("\"Names\""))throw new InvalidDataException();
            var candidate=_json.Deserialize<AppSettings>(text);
            if(candidate==null||candidate.Names==null||candidate.Names.Length!=6||candidate.Bonds==null||candidate.Bonds.Length!=36||candidate.Rounds==null||candidate.Rounds.Length!=6)throw new InvalidDataException();
            if(MessageBox.Show(_ctrlWin,L.T("Ayarlar ve anılar içe aktarılsın mı?","Import settings and memories?"),"Bat Life",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
            for(int j=0;j<36;j++)candidate.Bonds[j]=Math.Max(0,Math.Min(10000,candidate.Bonds[j]));
            if(candidate.HiddenMenuItems==null)candidate.HiddenMenuItems=new string[0];
            candidate.RunAtStartup=_settings.RunAtStartup;candidate.English=_settings.English;
            candidate.TourComplete=_settings.TourComplete;candidate.TourIndex=_settings.TourIndex;candidate.TourMilliseconds=_settings.TourMilliseconds;
            candidate.UpdateAlerts=_settings.UpdateAlerts;
            SaveSettings();File.Copy(_settingsPath,_settingsPath+".bak",true);
            CloseGroup();ResetGroupTimer();
            File.WriteAllText(_settingsPath,_json.Serialize(candidate));LoadSettings();
            EnableAutoMode();ApplySettingsToPet();_ctrlWin.RefreshUI();SaveSettings();
        }catch(Exception ex){MessageBox.Show(_ctrlWin,ex.Message,"Bat Life");}
    }
}
public partial class ControlWindow {
    private TextBlock _energy,_history;
    private Canvas _map;
    private CheckBox _clockSky,_stars,_eco,_adaptive,_rest,_live,_keys,_ride;
    private TextBlock LifeText(Panel panel,string title){
        var label=new TextBlock{Text=title,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,10,0,8),FontSize=13};
        panel.Children.Add(label);_primaryTexts.Add(label);return label;
    }
    private Button ActionButton(Panel p,string text,Action click){
        var b=MakePillButton(text,delegate{click();},new Thickness(10,6,10,6));
        b.Margin=new Thickness(0,3,6,3);_staticButtons.Add(b);p.Children.Add(b);return b;
    }
    void LifePanel(){
        var look=_pages[0];var sys=_pages[3];var team=_pages[4];var move=_pages[1];
        BuildExtras();
        _clockSky=AddCheck(look,L.T("Manzarayı saate göre değiştir","Scenery by time of day"),delegate(bool v){_ctrl.Settings.DaySky=v;FitLandscape();_ctrl.SaveSettings();});
        _stars=AddCheck(move,L.T("Takipte yıldız izi","Star trail"),delegate(bool v){_ctrl.Settings.TrailStars=v;_ctrl.SaveSettings();});
        _ride=AddCheck(move,L.T("Taşınan pencereye tutun","Swing from moving windows"),delegate(bool v){_ctrl.Settings.Grab=v;_ctrl.SaveSettings();});
        _keys=AddCheck(move,L.T("Yazı yazma tepkisi","Typing reaction"),delegate(bool v){_ctrl.Settings.Typing=v;_ctrl.SaveSettings();});
        _eco=AddCheck(sys,L.T("Pilde 30 FPS sınırı","Limit to 30 FPS on battery"),delegate(bool v){_ctrl.Settings.Economy=v;_ctrl.SaveSettings();});
        _adaptive=AddCheck(sys,L.T("Yük altında FPS’i azalt","Adapt FPS under load"),delegate(bool v){_ctrl.Settings.Adaptive=v;_ctrl.SaveSettings();});
        _rest=AddCheck(sys,L.T("45 dakikada bir mola hatırlat","Break reminder every 45 minutes"),delegate(bool v){_ctrl.Settings.RestNotice=v;_ctrl.SaveSettings();});
        var tools=new WrapPanel();sys.Children.Add(tools);
        ActionButton(tools,L.T("Ayarları dışa aktar","Export settings"),delegate{_ctrl.Transfer(true);});
        ActionButton(tools,L.T("İçe aktar","Import settings"),delegate{_ctrl.Transfer(false);});
        _live=AddCheck(team,L.T("Enerji ve alışkanlıklar","Energy and habits"),delegate(bool v){_ctrl.Settings.Living=v;_ctrl.SaveSettings();ShowEnergy();});
        _energy=LifeText(team,"");
        LifeText(team,L.T("İlişki haritası  ·  Çift / Hayran / Kırgın","Relationships  ·  Couple / Crush / Hurt")).FontWeight=FontWeights.Bold;
        _map=new Canvas{Width=326,Height=198};
        team.Children.Add(new Viewbox{Child=_map,Height=198,Stretch=Stretch.Uniform});
        LifeText(team,L.T("Pembe çizgi çiftleri, kesikli mor çizgi hayranlığı, turuncu çizgi kırgınlığı gösterir.","Pink links are couples, dashed purple links are crushes and orange links are hurt feelings."));
        _history=LifeText(team,"");
    }
    internal void ClockSky(){if(_ctrl.Settings.DaySky)FitLandscape();}
    internal void ShowEnergy(){
        if(_energy==null)return;
        var s=_ctrl.Settings;
        _energy.Text=s.Living?_names[Model]+"  ·  "+_ctrl.Mood(Model)+"  ·  "+L.T("Enerji ","Energy ")+s.Energy[Model]+"%  ·  "+new[]{L.T("Sol üst","Top left"),L.T("Sağ üst","Top right"),L.T("Sol alt","Bottom left"),L.T("Sağ alt","Bottom right")}[s.Favorite(Model)]:"";
    }
    void LifeRefresh(){
        if(_map==null)return;
        var s=_ctrl.Settings;RefreshCloset();
        ShowEnergy();
        _history.Text=L.T("Anı defteri","Memories")+"\n"+(s.Romance?_names[Model]+" → "+_names[s.Crush[Model]]+"\n":"")+string.Join("\n",s.Journal.ToArray());
        var pts=new Point[6];_map.Children.Clear();
        for(int i=0;i<6;i++){double a=i*Math.PI/3;pts[i]=new Point(163+119*Math.Cos(a),99+88*Math.Sin(a));}
        if(s.Romance)for(int k=0;k<3;k++)for(int i=0;i<6;i++){
            int j=k==0?s.Crush[i]:k==1?s.Pair[i]:s.Ex[i];
            if(j<0||k==1&&j<i)continue;
            var edge=new Line{X1=pts[i].X,Y1=pts[i].Y,X2=pts[j].X,Y2=pts[j].Y,StrokeThickness=k==0?1.6:3,Stroke=BrushFromHex(k==0?"#9F85EF":k==1?"#F25490":"#EC963A")};
            if(k==0)edge.StrokeDashArray=new DoubleCollection{3,4};_map.Children.Add(edge);
        }
        for(int i=0;i<6;i++){
            var b=new Border{Width=84,Height=28,CornerRadius=new CornerRadius(10),Background=i==Model?_bgAccent:_bgPill,Child=new TextBlock{Text=_names[i],Foreground=i==Model?Brushes.White:_fgText,TextAlignment=TextAlignment.Center,VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis}};
            Canvas.SetLeft(b,pts[i].X-42);Canvas.SetTop(b,pts[i].Y-14);_map.Children.Add(b);
        }
    }
}
}
