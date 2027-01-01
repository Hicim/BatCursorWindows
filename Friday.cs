using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Runtime.InteropServices;

namespace YarasaCursor {
public partial class PetController {
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    int fridayIndex,held;
    long fridayDeadline,fridayStart,fridayPaint;
    PlayCircleWindow friday;
    readonly Image[] rows=new Image[20];
    Border call;
    double unit;
    int previousPose;
    static readonly int[] pelts={0x242832,0x3884d3,0x35b691,0xe98c39,0xb35771,0x6858ad,0x496580,0x51aec1,0xb78053,
        0x884c6d,0x387966,0x655394,0xc5604f,0x498bc1,0xbb843e,0x39848f,0x614760,0x272839,0xffb8cc,0xdcc0ff};

    bool FridayKeys(bool ctrl,int mask,long now){
        if(!ctrl){fridayIndex=held=0;return false;}
        if(now>fridayDeadline)fridayIndex=0;
        int press=mask&~held;held=mask;
        if(press==0)return false;
        fridayIndex=press==(1<<fridayIndex)?fridayIndex+1:press==1?1:0;
        fridayDeadline=now+1700;
        if(fridayIndex!=4)return false;
        fridayIndex=0;return true;
    }
    bool FridayTick(long now){
        if(friday==null){
            if(!_settings.PetVisible||_isDragging||_menuOpen||_petWin==null)return false;
            bool ctrl=GetAsyncKeyState(17)<0;
            int keys=0;
            if(ctrl)for(int i=0;i<4;i++)if(GetAsyncKeyState("CUMA"[i])<0)keys|=1<<i;
            if(!FridayKeys(ctrl,keys,now))return false;
            BeginFriday(now);
        }
        if(now-fridayStart>=15000){EndFriday();return false;}
        if(now>=fridayPaint){fridayPaint=now+33;PaintFriday((now-fridayStart)*.001);}
        return true;
    }
    void BeginFriday(long now){
        CloseGroup();EndVisit();StopSpecial();ClearNight();
        _pulseEnd=_chaseEnd=0;_moment=0;_grip=IntPtr.Zero;_drop=0;
        _petWin.Hide();
        fridayStart=fridayPaint=now;previousPose=-1;
        unit=Math.Min(Math.Max(48,_settings.Size),Math.Min(84,Math.Min(_desktop.Width/11,_desktop.Height/6)));
        var panel=new Canvas();
        friday=new PlayCircleWindow{Content=panel,Width=11*unit,Height=5*unit,
            Left=_desktop.Left+(_desktop.Width-11*unit)/2,Top=_desktop.Top+(_desktop.Height-5*unit)/2};
        for(int i=0;i<20;i++){
            var img=rows[i]=new Image{Width=unit,Height=unit};
            RenderOptions.SetBitmapScalingMode(img,BitmapScalingMode.NearestNeighbor);
            panel.Children.Add(img);
        }
        call=new Border{Background=Brushes.White,CornerRadius=new CornerRadius(6),Padding=new Thickness(7,3,7,3),
            Child=new TextBlock{Text=L.T("Kamet","Iqamah"),Foreground=Brushes.Black,FontWeight=FontWeights.Bold}};
        Canvas.SetLeft(call,9*unit);Canvas.SetTop(call,.52*unit);panel.Children.Add(call);
        PaintFriday(0);friday.Show();
    }
    void EndFriday(){
        if(friday==null)return;
        friday.Close();friday=null;call=null;Array.Clear(rows,0,rows.Length);
        _groupIdleSince=_sw.ElapsedMilliseconds;_idleSeconds=0;
        if(!_gamePaused&&!_isExiting&&_settings.PetVisible){_petWin.Show();_petWin.ApplyWin32Styles(_settings.ClickThrough);}
    }
    static double SmoothFriday(double x){
        x=Math.Max(0,Math.Min(1,x));return x*x*(3-2*x);
    }
    void PaintFriday(double t){
        bool speaking=t>=1&&t<4;
        call.Visibility=speaking?Visibility.Visible:Visibility.Hidden;
        int pose=t<1?0:t<4?1:t<5.6?2:t<6.3?3:t<7.5?2:t<8?4:t<9?5:t<9.7?2:
            t<10.2?6:t<11.5?7:t<12.25?6:t<13.65?7:6;
        for(int i=0;i<20;i++){
            bool imam=i==4;
            if(previousPose==pose&&t>1.1&&t<14.15&&(!imam||t<4||t>5.3))continue;
            double x=i<18?i%9+1:4.5+i-18;
            double y=i<18?1.4+i/9:3.4;
            double enter=SmoothFriday((t-(i%5)*.07)/.7);
            double exit=SmoothFriday((t-14.15)/.85);
            x+=(x<5?-11:11)*(1-enter+exit);
            if(imam)y-=.88*SmoothFriday((t-4)/1.2);
            var img=rows[i];
            Canvas.SetLeft(img,x*unit);Canvas.SetTop(img,y*unit);
            if(previousPose!=pose)img.Source=FridaySprite(i,pose);
        }
        previousPose=pose;
        friday.Opacity=Math.Min(1,Math.Min(t*4,(15-t)*3))*_settings.Opacity/100;
    }
    // Small independent pixel poses, never applied to the saved wardrobe or sprite cache.
    static BitmapSource FridaySprite(int i,int pose){
        var pixels=new int[32*32];
        Action<int,int,int,int,int> box=(x,y,w,h,c)=>{
            for(int r=y;r<y+h;r++)for(int k=x;k<x+w;k++)pixels[32*r+k]=unchecked((int)0xff000000)|c;
        };
        bool veil=i>=18,down=pose==7;
        int fur=pelts[i],cloth=veil?0x282336:fur,edge=veil?0x131321:(fur&0xfefefe)>>1;
        int head=down?20:pose==5?15:pose==4||pose==6?11:7;
        int top=down?15:pose==6?19:14;
        for(int y=top;y<28;y++){
            int w=down?10:Math.Min(11,6+(y-top)/3+(veil?1:0));
            box(16-w,y,w*2,1,edge);box(17-w,y,w*2-2,1,cloth);
        }
        if(!veil){box(10,27,4,2,edge);box(18,27,4,2,edge);}
        if(pose==1&&i==8||pose==3||pose==0){
            for(int side=-1;side<=1;side+=2){
                if(pose==1&&side==1)continue;
                for(int k=0;k<9;k++){
                    int x=side<0?8-k:23+k,y=(pose==0?13:10)-k/2;
                    box(x,y,1,10-k/2,edge);box(x,y+1,1,7-k/2,cloth);
                }
            }
        }
        if(veil){
            box(7,head-2,18,12,edge);box(9,head-4,14,3,edge);
            box(8,head-1,16,11,cloth);box(10,head-3,12,2,cloth);
        }else for(int x=9;x<=19;x+=10){
            box(x,head-3,4,5,edge);box(x+1,head-5,2,6,fur);
        }
        box(9,head,14,9,edge);box(10,head+1,12,7,down?cloth:fur);
        if(!down){
            int eye=veil?0x492644:0xfffaf0;
            for(int x=12;x<=18;x+=6)box(x,head+(pose==5?6:4),2,pose>=3?1:2,eye);
            if(pose==1&&i==8)box(15,head+7,2,2,0xff86a1);
            if(pose==2){box(10,18,12,2,edge);box(12,20,8,1,edge);}
        }
        var result=BitmapSource.Create(32,32,96,96,PixelFormats.Bgra32,null,pixels,128);
        result.Freeze();return result;
    }
}
}