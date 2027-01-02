using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace YarasaCursor {
public partial class AppSettings {
    public bool[] Pups=new bool[36];
    public bool[] Activities={true,true,true,true};
    public int[] Birthdays={101,214,321,606,1010,1212},Celebrated=new int[6];
    internal void ValidateActivities(){
        if(Pups==null||Pups.Length!=36)Pups=new bool[36];
        if(Activities==null||Activities.Length!=4)Activities=new[]{true,true,true,true};
        if(Celebrated==null||Celebrated.Length!=6)Celebrated=new int[6];
        if(Birthdays==null||Birthdays.Length!=6)Birthdays=new AppSettings().Birthdays;
        for(int i=0;i<6;i++){
            int m=Birthdays[i]/100,d=Birthdays[i]%100;
            if(m<1||m>12||d<1||d>DateTime.DaysInMonth(2000,m))Birthdays[i]=101;
        }
    }
}

public partial class ControlWindow {
    readonly CheckBox[] activityChecks=new CheckBox[4];
    DatePicker birthday;
    bool syncingActivity;
    void ActivityControls(StackPanel panel,string[] names){
        for(int i=0;i<4;i++){
            int k=i;
            activityChecks[k]=AddCheck(panel,names[10+k],delegate(bool value){
                if(syncingActivity)return;
                _ctrl.Settings.Activities[k]=value;_ctrl.SaveSettings();
            });
        }
    }
    void BirthdayControls(StackPanel panel){
        var label=new TextBlock{Text=L.T("Seçili yarasanın doğum günü · Her yıl aynı gün","Selected bat’s birthday · Repeats yearly"),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,10,0,5)};
        panel.Children.Add(label);_primaryTexts.Add(label);
        birthday=new DatePicker{Margin=new Thickness(0,0,0,12)};
        birthday.SelectedDateChanged+=delegate{
            if(syncingActivity||!birthday.SelectedDate.HasValue)return;
            var day=birthday.SelectedDate.Value;
            _ctrl.Settings.Birthdays[Model]=day.Month*100+day.Day;
            _ctrl.SaveSettings();
        };
        panel.Children.Add(birthday);
    }
    void RefreshActivities(){
        if(birthday==null)return;
        syncingActivity=true;
        var s=_ctrl.Settings;
        int date=s.Birthdays[Model];
        int year=DateTime.Today.Year;
        if(date==229&&!DateTime.IsLeapYear(year))year+=4-year%4;
        if(!DateTime.IsLeapYear(year)&&date==229)year+=4;
        birthday.SelectedDate=new DateTime(year,date/100,date%100);
        for(int i=0;i<4;i++)if(activityChecks[i]!=null)activityChecks[i].IsChecked=s.Activities[i];
        syncingActivity=false;
    }
}

public partial class PetController {
    int BirthdayToday(){
        var today=DateTime.Today;
        for(int i=0;i<6;i++)if(_settings.Birthdays[i]==today.Month*100+today.Day&&_settings.Celebrated[i]!=today.Year)return i;
        return -1;
    }
    void Lead(int model,int slot){
        int old=_rank[model],swap=_order[slot];
        _order[old]=swap;_rank[swap]=old;_order[slot]=model;_rank[model]=slot;
    }
    double wipeWidth,_nextActivityFrame;
    bool PlanActivity(Game g){
        double size=_settings.Size;
        _duration=16;
        if(g==Game.Picnic){
            var b=_monitorPixels;var w=_gameWindow.Desktop;
            bool vertical=w.Left>b.Left||w.Right<b.Right;
            double span=Math.Min(size*6,vertical?_range.Height:_range.Width);
            double edge=vertical?(w.Left>b.Left?_range.Left:_range.Right):(w.Top>b.Top?_range.Top:_range.Bottom);
            double mid=vertical?_range.Top+_range.Height*.5:_range.Left+_range.Width*.5;
            _center=vertical?new Point(edge,mid):new Point(mid,edge);
            for(int k=0;k<6;k++){
                double along=(k-2.5)*span/6;
                _places[k]=_center+(vertical?new Vector(0,along):new Vector(along,0));
            }
            return true;
        }
        if(g==Game.Clean){
            if(!CanHang())return false;
            _checkBounds=_groupAge+.3;
            var a=ToDip(_front.Left,_front.Top);var b=ToDip(_front.Right,_front.Bottom);
            wipeWidth=Math.Min(size*1.3,(b.X-a.X)*.25);
            _center=Inside((a.X+b.X)*.5,a.Y+(b.Y-a.Y)*.35);
            _places[0]=_center;
            for(int k=1;k<6;k++)_places[k]=_friends[_order[k]].Position;
            return true;
        }
        if(g==Game.Birthday){
            int who=_testing?PreviewModel:BirthdayToday();
            if(who<0)return false;
            Lead(who,0);
        }else{
            int mother=Mate(1)>=0&&(_rng.Next(2)==0||Mate(5)<0)?1:5;
            int father=Mate(mother);
            if(father<0&&!_testing)return false;
            Lead(mother,0);Lead(father<0?0:father,1);
        }
        double radius=Math.Min(size*1.65,Math.Min(_range.Width,_range.Height)*.42);
        for(int k=0;k<6;k++){
            double angle=g==Game.Family?(k==0?Math.PI:k==1?0:(k-2+(k<4?1:2))*Math.PI/3):k*Math.PI/3-Math.PI/2;
            _places[k]=Inside(_center.X+radius*Math.Cos(angle),_center.Y+radius*.86*Math.Sin(angle));
        }
        return true;
    }
    Point Cleaner(double t){
        return Inside(_center.X+wipeWidth*Math.Sin(t*1.6),_center.Y+_settings.Size*.29*Math.Sin(t*3.2));
    }
    string ActivityPose(int i,int k,double t,ref Point pos,ref bool flip){
        flip=pos.X<_center.X;
        if(_game==Game.Clean){
            if(k!=0)return "35_watch";
            pos=Cleaner(t);flip=false;
            return "09_right_paw";
        }
        if(_game==Game.Picnic)return t<10?"04_sit":k%2==0?"36_laugh":"15_talk";
        if(_game==Game.Birthday)return k==0?(t<4?"34_wow":"32_party"):t<5?"21_greet":t<10?"24_dance":"23_high_five";
        return k<2?(t<5?"29_love":"10_both_paws"):"35_watch";
    }
    void FinishActivity(){
        if(_testing)return;
        if(_game==Game.Birthday){
            _settings.Celebrated[_order[0]]=DateTime.Today.Year;
            Note(NameOf(_order[0])+L.T(" doğum gününü kutladı."," celebrated a birthday."));
        }
        if(_game==Game.Family){
            int key=_order[0]*6+_order[1];
            if(!_settings.Pups[key])Note(NameOf(_order[0])+" & "+NameOf(_order[1])+L.T(" bir yavru sahibi oldu."," welcomed a pup."));
            _settings.Pups[key]=true;
        }
    }
    double PropSize(){return _settings.Size*(_game==Game.Picnic?1.55:_game==Game.Clean?.56:.85);}
    void Block(int x,int y,int w,int h,int color){
        for(int a=x;a<x+w;a++)for(int b=y;b<y+h;b++)Dot(a,b,color);
    }
    Point ActivityProp(double t){
        if(_game==Game.Birthday){
            Block(4,25,24,2,0x99d6ed);Block(6,15,20,10,0xc25a75);Block(6,19,20,3,0xffdfac);
            Block(5,13,22,4,0xfff2da);
            for(int i=9;i<=23;i+=7){Block(i,8,2,5,0x80ceea);Spark(i,5,0xffad37,1+(int)(t*6)%2);}
            return _center;
        }
        if(_game==Game.Picnic){
            for(int x=1;x<31;x++)for(int y=12;y<23;y++)Dot(x,y,(x/4+y/4)%2==0?0xf06069:0xffe7ce);
            Block(10,8,12,9,0xa55633);Block(9,9,14,3,0xe69b4d);
            for(int i=0;i<3;i++){Block(9+i*5,6,4,4,i==1?0xffcc55:0xe94156);Block(10+i*5,4,2,2,0x559941);}
            Vector inward=(_center.X==_range.Left||_center.X==_range.Right)?new Vector(_center.X==_range.Left?1:-1,0):new Vector(0,_center.Y==_range.Top?1:-1);
            return _center+inward*(_settings.Size*.68);
        }
        if(_game==Game.Clean){
            Block(14,12,4,17,0x496488);Block(3,8,26,6,0xb1eef6);Block(3,13,26,2,0x395478);
            Spark(6,5,0xffffff,1+(int)(t*5)%3);Spark(24,19,0x89eaff,2);
            return Cleaner(t)+new Vector(_settings.Size*.26,-_settings.Size*.1);
        }
        int color=_order[0]==1?0xff95bc:0xb196ef;
        int wing=_order[1]==2?0x28569b:_order[1]==3?0x216454:_order[1]==4?0x9d5428:0x463559;
        int lift=(int)(3*Math.Sin(t*13));
        for(int x=0;x<9;x++){
            int y=13+x/2+lift*(9-x)/9;
            Block(x+1,y,1,4+x/3,wing);Block(30-x,y,1,4+x/3,wing);
            Block(x+1,y+1,1,2,color);Block(30-x,y+1,1,2,color);
        }
        Block(9,11,14,13,0x463559);Block(10,12,12,11,color);
        Block(10,8,3,5,color);Block(19,8,3,5,color);Block(12,15,2,2,0x281e40);Block(18,15,2,2,0x281e40);
        Block(13,19,6,4,0xffebdf);
        return _center+new Vector(Math.Sin(t*1.5)*_settings.Size*.69,Math.Cos(t*3)*_settings.Size*.22);
    }
}
}