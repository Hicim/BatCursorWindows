using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace YarasaCursor {
public partial class AppSettings {
    public bool Sounds=true;
    public int SoundVolume=10, SoundPack=0;
}

internal enum Cue { Left, Right, Purr, Bite, Hello, Love, Win, Knock, Sleep, Curious, Ball }

// Short mono effects. Synthesis and audio device access stay off the WPF thread.
internal sealed class BatAudio {
    [DllImport("winmm.dll",EntryPoint="PlaySoundW")]
    static extern bool PlaySound(byte[] wave,IntPtr module,uint flags);
    const int Rate=22050;
    static void Chirp(double[] pcm,int start,int ms,double from,double to,double gain,int pack,double trill){
        int count=ms*Rate/1000,offset=start*Rate/1000;
        double phase=0, pitch=pack==1?1.22:pack==2?.78:1;
        for(int i=0;i<count&&offset+i<pcm.Length;i++){
            double t=(double)i/count,sec=(double)i/Rate;
            double pulse=Math.Sin(2*Math.PI*sec*trill);
            phase+=2*Math.PI*pitch*(from+(to-from)*t)*(1+.046*pulse)/Rate;
            double v=Math.Sin(phase);
            if(pack==1)v=.78*v+.16*Math.Sin(phase*3)+.06*Math.Sin(phase*5);
            else if(pack==0)v=.84*v+.16*Math.Sin(phase*2);
            double env=Math.Min(1,sec*185)*(1-t)*(1-t)*(.94+.06*pulse);
            pcm[offset+i]+=gain*env*v;
        }
    }
    internal static byte[] Render(Cue cue,int pack,int volume){
        int ms=cue==Cue.Purr?590:cue==Cue.Sleep?490:cue==Cue.Left||cue==Cue.Right?90:360;
        double[] pcm=new double[ms*Rate/1000];
        Action<int,int,double,double,double,double> tone=(at,len,a,b,g,r)=>Chirp(pcm,at,len,a,b,g,pack,r);
        switch(cue){
            case Cue.Left:case Cue.Right:
                double f=cue==Cue.Left?365:430;
                tone(0,90,f*.78,132,.125,0);break;
            case Cue.Purr:
                for(int i=0;i<5;i++)tone(i*86,220,330+i*24,265+i*20,.48,24);
                tone(38,435,610,845,.21,7);break;
            case Cue.Bite:
                tone(0,72,845,250,.48,32);tone(96,88,655,172,.53,25);tone(210,137,440,690,.33,9);break;
            case Cue.Hello:
                tone(0,135,650,1020,.47,11);tone(128,220,810,1360,.4,10);break;
            case Cue.Love:
                tone(0,230,530,880,.48,5);tone(119,230,830,1050,.34,7);break;
            case Cue.Win:
                for(int i=0;i<3;i++)tone(i*84,175,450+i*180,740+i*195,.46,9);break;
            case Cue.Ball:
                tone(0,135,410,154,.27,0);tone(12,77,554,321,.08,0);break;
            case Cue.Knock:
                tone(0,73,290,125,.6,0);tone(144,76,355,156,.5,0);break;
            case Cue.Sleep:
                tone(0,470,378,135,.41,8);tone(75,355,205,94,.28,17);break;
            case Cue.Curious:
                tone(0,210,510,1200,.48,6);break;
        }
        using(var output=new MemoryStream())
        using(var w=new BinaryWriter(output)){
            w.Write(0x46464952);w.Write(36+pcm.Length*2);w.Write(0x45564157);
            w.Write(0x20746D66);w.Write(16);w.Write((short)1);w.Write((short)1);
            w.Write(Rate);w.Write(Rate*2);w.Write((short)2);w.Write((short)16);
            w.Write(0x61746164);w.Write(pcm.Length*2);
            foreach(double sample in pcm)w.Write((short)(Math.Max(-1,Math.Min(1,sample))*32767*volume/100));
            return output.ToArray();
        }
    }
    readonly byte[][] cache=new byte[(int)Cue.Ball+1][];
    readonly object gate=new object();
    int cached=-1,generation,pack,volume;
    bool running;
    Cue? pending;
    long until;
    internal void Stop(){
        lock(gate){
            generation++;pending=null;until=0;
            if(!running)return;
        }
        PlaySound(null,IntPtr.Zero,0);
    }
    internal void Play(Cue cue,AppSettings s,long now){
        if(!s.Sounds||s.SoundVolume<=0)return;
        lock(gate){
            // Steps never queue behind a reaction. Keep only the newest voice.
            if(cue==Cue.Left||cue==Cue.Right){
                if(running||now<until)return;
            }else until=now+550;
            pending=cue;pack=s.SoundPack;volume=s.SoundVolume;
            if(running)return;
            running=true;
            ThreadPool.QueueUserWorkItem(Drain);
        }
    }
    void Drain(object unused){
        while(true){
            int variant,gain,token,i;
            lock(gate){
                if(!pending.HasValue){running=false;return;}
                i=(int)pending.Value;pending=null;
                variant=pack;gain=volume;token=generation;
            }
            int key=variant*101+gain;
            if(key!=cached){Array.Clear(cache,0,cache.Length);cached=key;}
            var data=cache[i]??(cache[i]=Render((Cue)i,variant,gain));
            if(token==Volatile.Read(ref generation))PlaySound(data,IntPtr.Zero,6); // MEMORY | NODEFAULT, synchronous
        }
    }
}
public partial class PetController {
    internal readonly BatAudio Audio=new BatAudio();
    internal bool SoundPaused {get{return _gamePaused||_isExiting;} }
    internal long NowForSound { get{return _sw.ElapsedMilliseconds;} }
    long nextStep;
    bool rightStep;
    int lastGroupBeat;
    void GroupSound(){
        if(!_settings.Sounds||_settings.SoundVolume<=0)return;
        double t=_sceneTime-_travel;
        if(t<0)return;
        int beat=0;
        Cue cue;
        switch(_game){
            case Game.Ball:beat=(int)(t/1.12);cue=Cue.Ball;break;
            case Game.Nap:if(t<1.32)return;beat=_sceneTime>=_duration-1.4?1:0;cue=beat==0?Cue.Sleep:Cue.Hello;break;
            case Game.Hang:cue=Cue.Sleep;break;
            case Game.Hearts:cue=Cue.Love;break;
            case Game.Family:cue=Cue.Purr;break;
            case Game.Clean:cue=Cue.Curious;break;
            case Game.Picnic:beat=Math.Min(5,(int)(t/1.3));cue=Cue.Bite;break;
            case Game.Birthday:case Game.Rare:cue=Cue.Win;break;
            case Game.Butterfly:case Game.Orbit:cue=Cue.Curious;break;
            case Game.Season:cue=Cue.Purr;break;
            case Game.Wave:case Game.Trail:cue=Cue.Hello;break;
            default:return;
        }
        if(lastGroupBeat==beat)return;
        lastGroupBeat=beat;
        Audio.Play(cue,_settings,_sw.ElapsedMilliseconds);
    }
    void Footsteps(long now){
        if(!_settings.Sounds||_settings.SoundVolume==0||now<nextStep||_isDragging)return;
        bool run=_currentAnim=="03_run";
        if(!run&&_currentAnim!="02_walk")return;
        Audio.Play(rightStep?Cue.Right:Cue.Left,_settings,now);
        nextStep=now+(rightStep?1450:run?155:235);
        rightStep=!rightStep;
    }
    void Voice(string clip,int pose){
        if(!_settings.Sounds||!_settings.PetVisible||_gamePaused||_isExiting)return;
        Cue c;
        if(pose>=64&&pose<=66)c=Cue.Bite;
        else if(pose==67)c=Cue.Knock;
        else switch(clip){
            case "13_purr_and_turn":c=Cue.Purr;break;
            case "21_greet":case "07_wake_up":c=Cue.Hello;break;
            case "29_love":case "33_hug":case "22_heart":c=Cue.Love;break;
            case "60_win":c=Cue.Win;break;
            case HangingSleep:case "06_sleep":c=Cue.Sleep;break;
            case "28_curious":case "49_gasp":c=Cue.Curious;break;
            default:return;
        }
        Audio.Play(c,_settings,_sw.ElapsedMilliseconds);
    }
}
public partial class ControlWindow {
    Button speaker;
    Button[] packs=new Button[3];
    Border soundCard;
    Slider volume;
    TextBlock level;
    void SyncAudio(){
        var s=_ctrl.Settings;
        bool on=s.Sounds&&s.SoundVolume>0;
        speaker.Content=on?(s.SoundVolume<34?"\uE993":s.SoundVolume<67?"\uE994":"\uE995"):"\uE74F";
        System.Windows.Automation.AutomationProperties.SetName(speaker,on?L.T("Sesi kapat","Mute"):L.T("Sesi aç","Unmute"));
        soundCard.Background=_bgCard;soundCard.BorderBrush=_borderSoft;
        level.Foreground=_fgText;level.Text=(on?s.SoundVolume:0)+"%";
        volume.Value=on?s.SoundVolume:0;
        for(int i=0;i<packs.Length;i++)SetPillActive(packs[i],s.SoundPack==i);
    }
    void SoundPacks(Panel panel){
        var s=_ctrl;
        var title=new TextBlock{Text=L.T("Ses paketi","Sound pack"),Margin=new Thickness(0,12,0,6),FontWeight=FontWeights.SemiBold};
        _primaryTexts.Add(title);panel.Children.Add(title);
        var row=new UniformGrid{Columns=3};panel.Children.Add(row);
        var labels=new[]{L.T("Paytak","Waddle"),L.T("Piksel","Pixel"),L.T("Pofuduk","Fluffy")};
        for(int i=0;i<3;i++){
            int n=i;
            var b=MakePillButton(labels[n],delegate{
                s.Settings.SoundPack=n;s.Audio.Stop();SyncAudio();s.SaveSettings();
                if(!s.SoundPaused)s.Audio.Play(Cue.Purr,s.Settings,s.NowForSound);
            },new Thickness(3,6,3,6));
            b.Margin=new Thickness(2,0,2,0);packs[i]=b;row.Children.Add(b);
        }

    }
    Button SoundButton(){
        var s=_ctrl;
        var panel=new DockPanel();
        soundCard=new Border{Width=234,Padding=new Thickness(12,8,10,8),CornerRadius=new CornerRadius(14),BorderThickness=new Thickness(1),Child=panel};
        var popup=new Popup{Child=soundCard,Placement=PlacementMode.Bottom,AllowsTransparency=true,VerticalOffset=4,StaysOpen=true};
        var leave=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(290)};
        var apply=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(230)};
        apply.Tick+=delegate{
            apply.Stop();s.SaveSettings();
            if(popup.IsOpen&&!s.SoundPaused)s.Audio.Play(Cue.Hello,s.Settings,s.NowForSound);
        };
        speaker=MakePillButton("",delegate{
            var a=s.Settings;
            a.Sounds=!a.Sounds||a.SoundVolume==0;
            if(a.Sounds&&a.SoundVolume==0)a.SoundVolume=10;
            s.Audio.Stop();SyncAudio();s.SaveSettings();
            if(a.Sounds&&!s.SoundPaused)s.Audio.Play(Cue.Hello,a,s.NowForSound);
        },new Thickness(8,6,8,6));
        speaker.FontFamily=new FontFamily("Segoe MDL2 Assets");speaker.FontSize=17;
        speaker.FontWeight=FontWeights.Normal;speaker.Width=36;
        _staticButtons.Add(speaker);
        popup.PlacementTarget=speaker;
        level=new TextBlock{FontFamily=new FontFamily("Segoe UI"),FontSize=13,Width=44,TextAlignment=TextAlignment.Right,VerticalAlignment=VerticalAlignment.Center,FontWeight=FontWeights.SemiBold};
        DockPanel.SetDock(level,Dock.Right);panel.Children.Add(level);
        volume=new Slider{Template=_sliderTemplate,Maximum=100,TickFrequency=1,IsSnapToTickEnabled=true,IsMoveToPointEnabled=true,Cursor=Cursors.Hand};
        System.Windows.Automation.AutomationProperties.SetName(volume,L.T("Ses seviyesi","Volume"));
        panel.Children.Add(volume);
        volume.ValueChanged+=delegate{
            double v=volume.Value;
            if(_updatingUI||v==(s.Settings.Sounds?s.Settings.SoundVolume:0))return;
            s.Settings.SoundVolume=(int)v;s.Settings.Sounds=v>0;
            if(v==0)s.Audio.Stop();
            SyncAudio();apply.Stop();apply.Start();
        };
        leave.Tick+=delegate{
            if(volume.IsMouseCaptureWithin)return;
            leave.Stop();
            if(!speaker.IsMouseOver&&!soundCard.IsMouseOver)popup.IsOpen=false;
        };
        speaker.MouseEnter+=delegate{leave.Stop();popup.IsOpen=true;};
        speaker.MouseLeave+=delegate{leave.Start();};
        soundCard.MouseEnter+=delegate{leave.Stop();};
        soundCard.MouseLeave+=delegate{leave.Start();};
        speaker.PreviewKeyDown+=delegate(object sender,KeyEventArgs e){
            if(e.Key==Key.Down){popup.IsOpen=true;volume.Focus();e.Handled=true;}
        };
        soundCard.PreviewKeyDown+=delegate(object sender,KeyEventArgs e){
            if(e.Key==Key.Escape){popup.IsOpen=false;speaker.Focus();e.Handled=true;}
        };
        Deactivated+=delegate{popup.IsOpen=false;};
        LocationChanged+=delegate{popup.IsOpen=false;};
        speaker.IsVisibleChanged+=delegate{if(!speaker.IsVisible)popup.IsOpen=false;};
        popup.Closed+=delegate{leave.Stop();if(apply.IsEnabled){apply.Stop();s.SaveSettings();}};
        return speaker;
    }
}
}
