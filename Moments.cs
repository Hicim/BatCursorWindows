using System;
using System.IO;
using System.IO.Compression;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Drawing=System.Drawing;

namespace YarasaCursor {
internal static class Moments {
    static readonly int[] Palette={0,0x18181c,0x242832,0x8b385f,0x4f4e66,0xf782ac,0xc9c2e8,0xfcfdfe,0xffb8cc,0xff416e,0xffffff,0x391a39,0xffd7df,0xd04b83,0xa71f52,0xffce68};
    // Keep only six decoded timelines, including sticker variants.
    static readonly SpriteFrame[][] poses=new SpriteFrame[44][];
    static readonly int[] slots={-1,-1,-1,-1,-1,-1};
    static int cursor;
    static Moments(){
        for(int i=1;i<Palette.Length;i++)Palette[i]|=unchecked((int)0xff000000);
    }
    internal static SpriteFrame Frame(int model,int id,double t,bool sticker=false){
        int key=(id-63)*4+(PetController.Girl(model)?2:0)+(sticker?1:0);
        if(poses[key]==null){
            using(var stream=typeof(Moments).Assembly.GetManifestResourceStream("moments.bin"))
            using(var reader=new BinaryReader(stream)){
                for(int i=0;i<key;i++){int size=reader.ReadUInt16();stream.Position+=size;}
                reader.ReadUInt16();
                using(var zip=new GZipStream(stream,CompressionMode.Decompress))
                using(var input=new BinaryReader(zip)){
                    var frames=new SpriteFrame[24];
                    for(int i=0;i<24;i++)frames[i]=new SpriteFrame(64,64,Palette,input.ReadBytes(4096)){ScarfClip=id,ScarfIndex=i};
                    if(slots[cursor]>=0)poses[slots[cursor]]=null;
                    slots[cursor]=key;cursor=(cursor+1)%slots.Length;poses[key]=frames;
                }
            }
        }
        return poses[key][(int)(Math.Max(0,t)*20)%24];
    }
}
public partial class PetController {
    long _headUntil;bool _insideHead;
    long _heldAt,_pulseEnd,_wakeAt,_lastTurn,_nextStartle,_nextLook,_chaseEnd,_knockAt,_windowAt;
    int _moment,_turns,_direction,_strokes,_gift=-1;
    double _turnX;
    double _peekLine=-1;
    Point _pointer,_lookAt;
    IntPtr _lastWindow;
    string _response;
    bool _caught;
    internal void React(int pose,string clip,int duration){
        _ambientPulse=_ambientClip=false;StopSpecial();_moment=pose;_response=clip;_pulseEnd=_sw.ElapsedMilliseconds+duration;
        _idleSeconds=0;
        if(pose>=64&&pose<=67)Voice(clip,pose);
        SetPetAnim(clip,true);
    }
    internal void Interact(int action){
        if(_gamePaused||_petWin==null)return;
        if(!_settings.PetVisible){_settings.PetVisible=true;ApplySettingsToPet();}
        ReleaseMain();_spinFollowSec=0;_chaseEnd=0;_isFalling=false;EnableAutoMode();
        _groupIdleSince=_sw.ElapsedMilliseconds;_tapCount=0;if(_tapTimer!=null)_tapTimer.Stop();
        if(action==74){_chaseEnd=_groupIdleSince+15000;React(0,"21_greet",450);return;}
        if(action==75){PartnerCall(_groupIdleSince,true);return;}
        if(action>=64&&action<=66){
            _settings.Energy[MainBat]=Math.Min(100,_settings.Energy[MainBat]+12);SaveSettings();
        }
        React(action,action==63?"13_purr_and_turn":"01_idle",2400);
    }
    void Push(Vector delta,double amount){
        if(delta.Length<.01)return;
        delta.Normalize();
        var area=_gameWindow.Desktop.IsEmpty?System.Windows.Forms.Screen.PrimaryScreen.WorkingArea:_gameWindow.Desktop;
        Point a=ToDip(area.Left,area.Top),b=ToDip(area.Right,area.Bottom);
        double pad=_settings.Size*.3;
        _petX=Math.Max(a.X+pad,Math.Min(b.X-pad,_petX+delta.X*amount));
        _petY=Math.Max(a.Y+pad,Math.Min(b.Y-pad,_petY+delta.Y*amount));
    }
    Point _lastPetPoint;
    double _strokeAnchor;
    long _strokeTime;
    bool Gesture(Point p,long now){
        Vector d=p-new Point(_petX,_petY);
        double size=_settings.Size;
        // Acquire before the pointer reaches the face. Allow overshoot on the return stroke.
        double reach=Math.Max(32,size*.47);
        bool near=Math.Abs(d.X)<=reach && d.Y>=-Math.Max(24,size*.4) && d.Y<=Math.Max(12,size*.16);
        bool contact=Math.Abs(d.X)<=Math.Max(16,size*.31)&&d.Y>=-Math.Max(15,size*.32)&&d.Y<=Math.Max(5,size*.08);
        if(!near){_insideHead=false;_headUntil=0;_strokes=0;}
        if(near&&_headUntil!=0&&now>_headUntil){
            _insideHead=false;_strokes=0;
            if((p-_lastPetPoint).Length<2)return false;
        }
        _lastPetPoint=p;
        if(near&&(_insideHead||contact)){
            if(!_insideHead){
                _insideHead=true;_strokeAnchor=p.X;_strokeTime=now;
                _headUntil=now+1500;_direction=_turns=0;
            }
            if(now-_strokeTime>1000){_strokes=_direction=0;_strokeAnchor=p.X;_strokeTime=now;}
            if(contact){
                double dx=p.X-_strokeAnchor;
                if(Math.Abs(dx)>=Math.Max(4,size*.065)){
                    _strokeAnchor=p.X;_strokeTime=now;_headUntil=now+1500;
                    if(_direction!=Math.Sign(dx)){
                        _direction=Math.Sign(dx);
                        if(++_strokes>=3){
                            _strokes=0;_insideHead=false;React(63,"13_purr_and_turn",2300);
                        }
                    }
                }
            }else _strokeAnchor=p.X;
            _lastTurn=0;return true;
        }
        if(_isFollowingMove||d.Length>Math.Max(160,_settings.FollowDistance+24)){_turns=0;_lastTurn=0;return false;}
        if(_lastTurn==0||now-_lastTurn>850){_lastTurn=now;_direction=_turns=0;_turnX=p.X;return false;}
        double wave=p.X-_turnX;
        if(Math.Abs(wave)<34)return false;
        _turnX=p.X;_lastTurn=now;
        if(Math.Sign(wave)==_direction)return false;
        _direction=Math.Sign(wave);
        if(++_turns>=5&&d.Length<350){_turns=0;React(0,"21_greet",1450);return true;}
        return false;
    }
    static double EscapeSpeed(double distance){
        double pressure=Math.Max(0,Math.Min(1,(240-distance)/170));
        return Math.Max(0,320-distance)*(2+pressure);
    }
    void Escape(Vector gap,double dt){
        double step=EscapeSpeed(gap.Length)*Math.Min(.05,dt);
        if(step<=0){SetPetAnim("01_idle");return;}
        double x=_petX,y=_petY;
        Push(gap,step);
        // Turn along a wall instead of running in place.
        if(Math.Abs(_petX-x)+Math.Abs(_petY-y)<step*.45){
            Vector side=new Vector(-gap.Y,gap.X);
            Push(side,step*.55);
            if(Math.Abs(_petX-x)+Math.Abs(_petY-y)<step*.3)Push(-side,step*.55);
        }
        if(Math.Abs(_petX-x)>.5)_facingRight=(_petX>x)^Girl(MainBat);
        SetPetAnim("03_run");
    }
    long _nextAmbient;
    bool _ambientPulse,_ambientRoam,_ambientClip;
    bool CanImprovise(long now){
        return now-_groupIdleSince>=12000&&now>=_nextAmbient&&!_isFollowingMove&&
            !_isRoaming&&!Exploring&&_oneShotNextAnim==null&&_pulseEnd<=now&&_chaseEnd<=now;
    }
    void ResumeFollow(long now){
        if(now!=_groupIdleSince)return;
        _idleSeconds=0;
        if(Exploring)StopSpecial();
        if(_ambientClip&&_oneShotNextAnim==null)_ambientClip=false;
        if(_ambientPulse){_pulseEnd=0;_windowAt=0;_moment=0;_response=null;}
        if(_ambientRoam){_isRoaming=false;_roamTimeLeft=0;}
        if((_ambientPulse||_ambientRoam||_ambientClip)&&_manualLockAnim==null&&!_isDragging&&!_isFalling&&!_isRoaming)
            SetPetAnim("01_idle",true);
        _ambientPulse=_ambientRoam=_ambientClip=false;
    }
    bool Respond(long now,double dt){
        Point mouse=ToDip(_groupCursor.X,_groupCursor.Y);
        Vector motion=mouse-_pointer;_pointer=mouse;
        if(_isDragging||_menuOpen||_isFalling||_friends!=null||_queued>=0||_manualLockAnim!=null||_isRoaming||_spinFollowSec>0)return false;
        if(now<_pulseEnd){
            if(_response=="03_run"&&_windowAt>now&&GetForegroundWindow()!=_lastWindow){_windowAt=0;_pulseEnd=0;return false;}
            if(_response=="03_run"&&_windowAt>now){
                Vector to=_lookAt-new Point(_petX,_petY);
                if(to.Length<6){_windowAt=0;React(71,"28_curious",2000);_ambientPulse=true;}
                else Push(to,Math.Min(to.Length,dt*_settings.Speed*137));
            }
            return true;
        }
        if(_response!=null){_ambientPulse=false;_response=null;_moment=0;SetPetAnim("01_idle");}
        Vector gap=new Point(_petX,_petY)-mouse;
        if(now<_chaseEnd){
            if(gap.Length<_settings.Size*.27&&now>=_chaseEnd-14100){_chaseEnd=0;React(73,"60_win",1900);}
            else Escape(gap.Length<.01?new Vector(1,-1):gap,dt);
            return true;
        }
        if(!_settings.SmartReactions||!_settings.FollowMouse||Exploring)return false;
        if(_currentAnim=="06_sleep"||_currentAnim==HangingSleep||_currentAnim=="59_dream")return false;
        bool approaching=gap.Length<Math.Max(45,_settings.Size*.56)&&Vector.Multiply(motion,gap)>0;
        if(Gesture(mouse,now)||approaching){
            _isFollowingMove=false;_idleSeconds=0;
            _lastMouseX=mouse.X;_lastMouseY=mouse.Y;
            if(_currentAnim=="02_walk"||_currentAnim=="03_run")SetPetAnim("01_idle");
            return true;
        }
        if(!CanImprovise(now)||(_settings.Explore&&now-_groupIdleSince>=_settings.SoloSeconds*1000L))return false;
        if(now>_nextStartle&&_rng.Next(10)==0){
            _nextAmbient=now+45000;_nextStartle=now+180000;
            React(0,_rng.Next(2)==0?"49_gasp":"14_stretch",850);_ambientPulse=true;return true;
        }
        if(now>_nextStartle)_nextStartle=now+90000;
        if(now>_nextLook){
            _nextLook=now+750;
            var h=GetForegroundWindow();Drawing.Rectangle r;
            if(h!=IntPtr.Zero&&h!=_lastWindow&&_lastWindow!=IntPtr.Zero&&now>_windowAt+30000&&_gameWindow.FrontBounds(out r)){
                _lookAt=ToDip(r.Left+Math.Min(120,r.Width/3),r.Top+38);
                _windowAt=now+5000;_nextAmbient=now+45000;React(0,"03_run",5000);_ambientPulse=true;_lastWindow=h;return true;
            }
            _lastWindow=h;
        }
        if(now-_groupIdleSince>20000&&now>_knockAt&&_currentAnim!="06_sleep"){
            _knockAt=now+180000;_nextAmbient=now+45000;React(67,"10_both_paws",1800);_ambientPulse=true;return true;
        }
        return false;
    }
    PetWindow _guest;
    long _visitAt=120000,_arrival;
    int _visitorId,_host;
    Point _guestFrom;
    void EndVisit(){
        if(_guest!=null){var old=_guest;_guest=null;old.Close();}
    }
    void PartnerCall(long now,bool force){
        int mate=Mate(MainBat);
        if(_guest==null){
            if(_manualLockAnim!=null||_chaseEnd>now||_isDragging||_menuOpen||_isRoaming||Exploring||_queued>=0)return;
            if(mate<0||!_settings.PartnerVisits||(!force&&(now<_visitAt||!CanImprovise(now))))return;
            _nextAmbient=now+45000;_visitAt=now+300000+_rng.Next(300000);
            _visitorId=mate;_host=MainBat;_arrival=now;
            _guest=new PetWindow(this,true);_guest.ApplyVisualSettings(_settings,mate);
            _guestFrom=new Point(_petX+(_petX<_desktop.Left+210?180:-180),Math.Max(_desktop.Top+_settings.Size,_petY-90));
        }
        double t=(now-_arrival)*.001;
        if(now==_groupIdleSince||_queued>=0||t>=9||_host!=MainBat||mate!=_visitorId||!_settings.PartnerVisits){EndVisit();return;}
        var target=new Point(_petX+(_petX+_settings.Size*1.06>_desktop.Right?-1:1)*_settings.Size*.56,_petY);
        Point pos=Glide(_guestFrom,target,Math.Min(t,9-t)/1.8,24);
        bool near=t>1.8&&t<7.2;
        GroupFrame(_guest,Clip(mate,near?"22_heart":"03_run"),pos,near,t,Math.Min(1,Math.Min(t,9-t)),mate);
        if(near&&t<2.1&&!_isDragging&&_manualLockAnim==null&&_pulseEnd<now){React(0,"29_love",2000);_ambientPulse=true;}
    }
    void PairScene(Game g){
        _gift=-1;_party=-1;
        if(!_settings.Romance)return;
        if(g==Game.Hearts){
            LoveDates();
            for(int k=1;k<=3;k+=2){
                int girl=_order[k];
                if(Mate(girl)==_order[k-1]&&!_settings.HasScarf(girl)&&_rng.Next(4)==0){
                    _gift=girl;break;
                }
            }
        }
    }
    void LoveDates(){
        var s=_settings;long day=DateTime.Today.Ticks/TimeSpan.TicksPerDay;
        for(int i=1;i<=5;i+=4){
            if(s.Separated[i]>0&&day-s.Separated[i]>=7){
                s.Ex[i]=-1;s.Cool[i]=0;s.Separated[i]=0;
            }
            if(Mate(i)<0)continue;
            if(s.TogetherSince[i]<=0)s.TogetherSince[i]=day;
            long age=day-s.TogetherSince[i];
            if(age<=0)continue;
            var since=DateTime.MinValue.AddDays(s.TogetherSince[i]);
            int years=DateTime.Today.Year-since.Year;
            if(years>0&&since.AddYears(years)==DateTime.Today&&s.LastParty[i]!=day){
                s.LastParty[i]=day;_party=i;
                Note(NameOf(i)+" ♥ "+NameOf(Mate(i))+L.T(" · Yıl dönümü"," · Anniversary"));
            }
        }
    }
    int _party=-1;
}
public partial class ControlWindow {
    readonly Button[] _clothes=new Button[9];
    int _pinkShown=-1,_lilacShown=-1;
    CheckBox _smart,_visits;
    int _momentDemo=63;
    void BuildExtras(){
        var closet=_pages[7];var actions=_pages[8];
        Heading(closet,L.T("Gardırop","Wardrobe"),L.T("Tekrar seçerek çıkar. Seçimler her yarasa için ayrı saklanır.","Select again to remove. Each bat keeps her own outfit."));
        string[] names={"",L.T("Kırmızı","Red"),L.T("Mavi","Blue"),L.T("Sarı","Gold"),"",L.T("Kiraz tokası","Cherry clip"),L.T("Çiçek tacı","Flower crown"),L.T("Yıldız tokası","Star clip"),L.T("Kalpli gözlük","Heart glasses")};
        UniformGrid row=null;
        for(int k=1;k<9;k++){
            if(k==4)continue;
            if(k==1||k==5||k==8){
                LifeText(closet,k==1?L.T("Atkılar","Scarves"):k==5?L.T("Saç aksesuarları","Hair accessories"):L.T("Gözlük","Glasses"));
                row=new UniformGrid{Columns=k==8?1:3};closet.Children.Add(row);
            }
            int slot=k;
            _clothes[k]=ActionButton(row,names[k],delegate{
                if(!PetController.Girl(Model))return;
                _ctrl.Settings.Dress(Model,slot);_ctrl.SaveSettings();HighlightActiveAnim();EnterGlass(_previewImg,6);
            });
            _clothes[k].MinHeight=42;
        }
        Heading(actions,L.T("Etkileşim","Interact"),L.T("Masaüstündeki takipçinin başını tıklamadan sağa sola okşa. Biraz uzakta imleci salla, sana el sallasın.","Stroke your follower’s head back and forth without clicking. Wave the pointer nearby for a greeting."));
        LifeText(actions,L.T("Takipçiyi besle · +12 enerji","Feed your follower · +12 energy"));
        var fruit=new UniformGrid{Columns=3};actions.Children.Add(fruit);
        string[] foods={L.T("Çilek","Strawberry"),L.T("Kiraz","Cherry"),L.T("Muz","Banana")};
        for(int j=0;j<3;j++){int a=64+j;ActionButton(fruit,foods[j],delegate{_ctrl.Interact(a);ShowEnergy();});}
        var games=new UniformGrid{Columns=2};actions.Children.Add(games);
        ActionButton(games,L.T("Okşa","Pet"),delegate{_ctrl.Interact(63);});
        ActionButton(games,L.T("Yakalamaca · 15 sn","Chase · 15 s"),delegate{_ctrl.Interact(74);});
        LifeText(actions,L.T("Yakalamacada imleci yarasaya değdir. Uyurken iki kez tıkla veya taşırken birkaç saniye basılı tut.","Touch the bat to catch it. Double-click to wake it or hold it for a few seconds while carrying it."));
        LifeText(actions,L.T("Önizleme · Yalnızca soldaki yarasa","Preview · Left panel only"));
        var demos=new UniformGrid{Columns=3};actions.Children.Add(demos);
        var clips=new[]{L.T("Okşama","Petting"),foods[0],foods[1],foods[2],L.T("Tık tık","Knock"),L.T("Huysuz","Grumpy"),L.T("Battaniye","Blanket"),L.T("Şemsiye","Umbrella"),L.T("Merak","Curiosity"),L.T("Hediye","Gift"),L.T("Kutlama","Celebrate")};
        for(int i=0;i<clips.Length;i++){
            int pose=63+i;
            ActionButton(demos,clips[i],delegate{_momentDemo=pose;ShowWings();EnterGlass(_previewImg,6);});
        }
        _smart=AddCheck(actions,L.T("Fare ve pencere tepkileri","Pointer and window reactions"),delegate(bool v){_ctrl.Settings.SmartReactions=v;_ctrl.SaveSettings();});
        _visits=AddCheck(actions,L.T("Partnerin kısa ziyaretleri","Short partner visits"),delegate(bool v){_ctrl.Settings.PartnerVisits=v;_ctrl.SaveSettings();});
    }
    void RefreshCloset(){
        if(_smart==null)return;
        var s=_ctrl.Settings;
        bool guard=_updatingUI;_updatingUI=true;
        _smart.IsChecked=s.SmartReactions;_visits.IsChecked=s.PartnerVisits;_updatingUI=guard;
        if(_pinkShown!=s.Look(1)||_lilacShown!=s.Look(5)){
            _icons[1].Tag=_icons[5].Tag=_previewImg.Tag=null;
            _pinkShown=s.Look(1);_lilacShown=s.Look(5);
        }
        int v=s.Look(Model);
        for(int k=1;k<9;k++)if(_clothes[k]!=null){
            bool on=k<4?(v&3)==k:k==8?(v&16)!=0:((v>>2)&3)==k-4;
            _clothes[k].Background=on?_bgAccent:_bgPill;
            _clothes[k].Foreground=on?Brushes.White:_fgText;
        }
    }
}
}
