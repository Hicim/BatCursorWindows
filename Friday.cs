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
    readonly Image[] rows=new Image[30];
    Border call;
    double unit;
    readonly int[] poses=new int[30];
    readonly Border[] replies=new Border[30];
    static readonly int[] pelts={0x242832,0x3884d3,0x35b691,0xe98c39,0xb35771,0x6858ad,0x496580,0x51aec1,0xb78053,
        0x884c6d,0x387966,0x655394,0xc5604f,0x498bc1,0xbb843e,0x39848f,0x614760,0x272839,0x6c9282,0xbc6669,0x554879,0x4d739a,0xb78848,0x8b495f,0x415a77,0xffb8cc,0xdcc0ff,0xffcea0,0xbfefff,0xff9ac2};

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
        if(now-fridayStart>=60000){EndFriday();return false;}
        if(now>=fridayPaint){fridayPaint=now+33;PaintFriday((now-fridayStart)*.001);}
        return true;
    }
    void BeginFriday(long now){
        CloseGroup();EndVisit();StopSpecial();ClearNight();
        _pulseEnd=_chaseEnd=0;_moment=0;_grip=IntPtr.Zero;_drop=0;
        _petWin.Hide();
        fridayStart=fridayPaint=now;
        unit=Math.Min(Math.Max(48,_settings.Size),Math.Min(84,Math.Min(_desktop.Width/12,_desktop.Height/8)));
        var panel=new Canvas();
        friday=new PlayCircleWindow{Content=panel,Width=12*unit,Height=8*unit,
            Left=_desktop.Left+(_desktop.Width-12*unit)/2,Top=_desktop.Top+(_desktop.Height-8*unit)/2};
        var hall=new Image{Width=12*unit,Height=8*unit,Source=Hall()};
        RenderOptions.SetBitmapScalingMode(hall,BitmapScalingMode.NearestNeighbor);
        panel.Children.Add(hall);
        for(int i=0;i<rows.Length;i++){
            poses[i]=-1;
            var img=rows[i]=new Image{Width=unit,Height=unit};
            RenderOptions.SetBitmapScalingMode(img,BitmapScalingMode.NearestNeighbor);
            panel.Children.Add(img);
        }
        for(int i=0;i<rows.Length;i++){
            replies[i]=new Border{Background=Brushes.White,CornerRadius=new CornerRadius(5),Padding=new Thickness(4,0,4,1),
                Child=new TextBlock{Text=L.T("Âmin","Amin"),FontFamily=new FontFamily("Segoe UI"),FontSize=unit*.19,FontWeight=FontWeights.Bold,Foreground=Brushes.Black}};
            panel.Children.Add(replies[i]);
        }
        call=new Border{Background=Brushes.White,CornerRadius=new CornerRadius(6),Padding=new Thickness(7,3,7,3),
            Child=new TextBlock{Text=L.T("Kamet","Iqamah"),Foreground=Brushes.Black,FontWeight=FontWeights.Bold}};
        Canvas.SetLeft(call,9*unit);Canvas.SetTop(call,1.57*unit);panel.Children.Add(call);
        PaintFriday(0);friday.Show();
    }
    void EndFriday(){
        if(friday==null)return;
        friday.Close();friday=null;call=null;Array.Clear(rows,0,rows.Length);Array.Clear(replies,0,replies.Length);
        _groupIdleSince=_sw.ElapsedMilliseconds;_idleSeconds=0;
        if(!_gamePaused&&!_isExiting&&_settings.PetVisible){_petWin.Show();_petWin.ApplyWin32Styles(_settings.ClickThrough);}
    }
    static double SmoothFriday(double x){
        x=Math.Max(0,Math.Min(1,x));return x*x*(3-2*x);
    }
    // Static tiled prayer hall. The doorway and the aisle share the same centre line.
    static BitmapSource Hall(){
        var p=new int[240*160];
        Action<int,int,int,int,int> rect=(x,y,w,h,c)=>{
            for(int r=y;r<y+h;r++)for(int col=x;col<x+w;col++)p[r*240+col]=unchecked((int)0xff000000)|c;
        };
        rect(3,2,234,155,0x162735);rect(5,4,230,151,0xc9a762);
        rect(6,5,228,149,0x225455);
        for(int k=0;k<7;k++){
            int cx=20+30*k;
            for(int y=0;y<15;y++){
                int w=Math.Min(13,2+y*2);
                rect(cx-w,7+y,2*w,1,0xe5bd75);
                if(y>=2)rect(cx-w+2,7+y,2*w-4,y==14?7:1,k==3?0x297f78:0x182f44);
            }
            rect(cx-13,22,2,6,0xe5bd75);rect(cx+11,22,2,6,0xe5bd75);
            if(k!=3){rect(cx,10,1,6,0xbba36d);rect(cx-2,16,5,6,0xffdb85);rect(cx-1,17,3,4,0xfff1ba);}
        }
        rect(10,30,190,116,0x143f48);
        for(int r=0;r<5;r++){
            int y=32+r*22;
            rect(12,y,186,21,0x803843);rect(12,y+1,186,1,0xd69b6a);
            rect(12,y+3,186,16,0x642f41);rect(12,y+19,186,1,0xdbac74);
            for(int x=20;x<196;x+=10){rect(x,y+5,1,1,0xad6160);rect(x,y+16,1,1,0xad6160);}
        }
        rect(204,31,12,99,0x32716a);
        for(int y=0;y<7;y++){
            int w=Math.Min(13,3+y*2);
            rect(210-w,119+y,2*w,38-y,0xe4bc78);rect(211-w,120+y,2*w-2,37-y,0x101927);
        }
        rect(199,151,22,2,0x87623f);
        var image=BitmapSource.Create(240,160,96,96,PixelFormats.Bgra32,null,p,960);
        image.Freeze();return image;
    }

    static int PrayerPose(double t){
        if(t>=42)return t<43.5?8:t<45?9:6;
        double u=t<28?t-15:t-28;
        return u<1?3:u<4?2:u<4.5?4:u<6?5:u<7?2:u<7.5?6:u<9?7:u<10?6:u<11.5?7:6;
    }
    // Reverse doorway order after the two bats have stepped into the vacant places.
    static readonly int[] exitRank={1,2,3,4,0,6,7,8,9,10,11,12,13,5,15,16,17,18,19,20,21,14,22,23,24,25,26,27,28,29};
    void PaintFriday(double t){
        bool salute=t>=42&&t<45;
        if(salute&&poses[4]!=8&&poses[4]!=9){
            ((TextBlock)call.Child).Text=L.T("Esselâmü aleyküm ve rahmetullah","Peace and mercy be upon you");
            Canvas.SetLeft(call,3.65*unit);Canvas.SetTop(call,.34*unit);
        }
        call.Visibility=(t>=5&&t<13)||salute?Visibility.Visible:Visibility.Hidden;
        for(int i=0;i<rows.Length;i++){

            int row=i<18?i/9:i<25?2:3;
            double x=row<2?1+i%9:row==2?2+i-18:3+i-25;
            double y=1.96+row*1.1;
            // Fill the imam's vacancy from the row behind, then close the rear gap.
            if(i==4||i==13||i==21)y-=1.1*SmoothFriday((t-13-(i==4?0:i==13?.32:.64))/.68);
            if(row==2&&i!=21)x+=(i<21?.5:-.5)*SmoothFriday((t-14.2)/.65);
            bool leaving=t>=46;
            int order=leaving?exitRank[i]:i;
            double distance=((leaving?60-t:t)-.25-order*.36)*5.25;
            var img=rows[i];
            bool visible=distance>=0;
            img.Visibility=visible?Visibility.Visible:Visibility.Hidden;
            if(!visible)continue;
            double vertical=6.6-y;
            bool walking=distance<vertical+10-x;
            if(walking){
                x=10-Math.Max(0,distance-vertical);y=6.6-Math.Min(distance,vertical);
                y-=.045*Math.Abs(Math.Sin(distance*4));
            }
            int pose=walking?((int)(distance*2)%2==0?0:2):t<15?(i==8&&t>=5&&t<13?1:2):PrayerPose(t);
            if(leaving&&!walking)pose=6;
            Canvas.SetLeft(img,x*unit);Canvas.SetTop(img,y*unit);
            img.Opacity=Math.Min(1,distance*2);
            if(poses[i]!=pose){img.Source=FridaySprite(i,pose);poses[i]=pose;}
            double a=t-(t<28?17.2:30.2)-(i%4)*.06;
            var reply=replies[i];
            reply.Visibility=a>=0&&a<1.35?Visibility.Visible:Visibility.Hidden;
            if(reply.IsVisible){Canvas.SetLeft(reply,(x+.17)*unit);Canvas.SetTop(reply,(y-.19)*unit);}
        }
        friday.Opacity=Math.Min(1,Math.Min(t*4,(60-t)*4))*_settings.Opacity/100;
    }
    // Small independent pixel poses, never applied to the saved wardrobe or sprite cache.
    static BitmapSource FridaySprite(int i,int pose){
        var pixels=new int[32*32];
        Action<int,int,int,int,int> box=(x,y,w,h,c)=>{
            for(int r=y;r<y+h;r++)for(int k=x;k<x+w;k++)pixels[32*r+k]=unchecked((int)0xff000000)|c;
        };
        bool veil=i>=25,down=pose==7;
        int fur=pelts[i],cloth=veil?0x282336:fur,edge=veil?0x131321:(fur&0xfefefe)>>1;
        int head=down?20:pose==5?15:pose==4||pose>=6?11:7;
        if(i==4){cloth=0x155040;edge=0x092f2b;}
        int top=down?15:pose==6?19:14;
        for(int y=top;y<28;y++){
            int w=down?10:Math.Min(11,6+(y-top)/3+(veil?1:0));
            box(16-w,y,w*2,1,edge);box(17-w,y,w*2-2,1,cloth);
        }
        if(i==4){box(13,top,1,28-top,0xf0c271);box(18,top,1,28-top,0xf0c271);}
        if(!veil&&!down&&pose!=0&&pose!=3){
            for(int k=0;k<6;k++){
                int y=top+1+k;
                box(5-k,y,5,2,edge);box(22+k,y,5,2,edge);
                box(6-k,y,3,1,fur);box(23+k,y,3,1,fur);
            }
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
        int turn=pose==8?-2:pose==9?2:0;
        if(i==4){box(9,head-4,14,5,0xf7f1df);box(11,head-6,10,2,0xf7f1df);box(9,head-2,14,1,0xcba35f);}
        box(9+turn,head,14,9,edge);box(10+turn,head+1,12,7,down?cloth:fur);
        if(!down){
            int eye=veil?0x492644:0xfffaf0;
            for(int x=12;x<=18;x+=6)box(x+turn*2,head+(pose==5?6:4),2,pose>=3&&pose<8?1:2,eye);
            if(pose==1&&i==8)box(15,head+7,2,2,0xff86a1);
            if(pose==2){box(10,18,12,2,edge);box(12,20,8,1,edge);}
        }
        var result=BitmapSource.Create(32,32,96,96,PixelFormats.Bgra32,null,pixels,128);
        result.Freeze();return result;
    }
}
}