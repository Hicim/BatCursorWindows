using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Drawing=System.Drawing;

namespace YarasaCursor
{
    public partial class PetController
    {
        private int _helper;
        internal int MainBat { get { return _settings.Follower; } }
        internal string NameOf(int i) { return _settings.Names[i]; }
        private static readonly string[] Defaults={"Gece","Pembe","Mavi","Nane","Tarçın","Leylak"};
        private static class ModelKeys
        {
            internal static readonly System.Collections.Generic.Dictionary<string,string> Pink=BuildKeys();
        }
        private static System.Collections.Generic.Dictionary<string,string> BuildKeys()
        {
            var keys=new System.Collections.Generic.Dictionary<string,string>();
            foreach(var d in Defs)keys[d.Id]="pink_"+d.Id;
            return keys;
        }
        internal static string Clip(int model,string id){return Girl(model)?ModelKeys.Pink[id]:id;}
        private void ReadTeam()
        {
            var s=_settings;s.NormalizeLife();s.ValidateActivities();
            s.SoundVolume=Math.Max(0,Math.Min(100,s.SoundVolume));s.SoundPack=Math.Max(0,Math.Min(2,s.SoundPack));
            if(s.Fps==120)s.Fps=90;
            if(s.Fps!=24&&s.Fps!=30&&s.Fps!=60&&s.Fps!=90)s.Fps=30;
            if(s.Pair==null||s.Ex==null||s.Cool==null||s.Pair.Length!=6||s.Ex.Length!=6||s.Cool.Length!=6)s.ClearPairs();
            for(int i=0;i<6;i++){
                int j=s.Pair[i],ex=s.Ex[i];
                if(j < -1||j>=6||(j>=0&&(s.Pair[j]!=i||Girl(i)==Girl(j)))||
                    ex < -1||ex>=6||(ex>=0&&(!Girl(i)||Girl(ex)||ex==j||s.Cool[i]<=0)))s.ClearPairs();
            }
            if(s.Names==null||s.Names.Length!=6)s.Names=(string[])Defaults.Clone();
            _settings.Names[0]="Gece";
            for(int i=1;i<6;i++)
                if(String.IsNullOrWhiteSpace(NameOf(i))||NameOf(i).Length>14)_settings.Names[i]=Defaults[i];
            if(_settings.Bonds==null||_settings.Bonds.Length!=36)_settings.Bonds=new int[36];
            if(_settings.Follower<0||_settings.Follower>5)_settings.Follower=0;
            if(_settings.Weather<0||_settings.Weather>5)_settings.Weather=0;
            if(_settings.Extras==null||_settings.Extras.Length!=5)_settings.Extras=new[]{true,true,true,false,true};
            PreviewModel=MainBat;
        }
        internal bool Rename(int i,string value)
        {
            value=value.Trim();
            if(i<=0||i>=6||value.Length<1||value.Length>14)return false;
            foreach(char ch in value)if(Char.IsControl(ch))return false;
            for(int k=0;k<6;k++)if(i!=k&&String.Equals(NameOf(k),value,StringComparison.CurrentCultureIgnoreCase))return false;
            _settings.Names[i]=value;
            SaveSettings(); UpdateStatusLabel();return true;
        }
        internal void FollowWith(int model)
        {
            if(model<0||model>=6)return;
            CloseGroup();ResetGroupTimer();
            _settings.Follower=PreviewModel=model;
            _settings.FollowMouse=true;
            _settings.PetVisible=true;
            _queued=-1;
            ApplySettingsToPet();
            EnableAutoMode();
            SetPetAnim("01_idle",true);
            SaveSettings();
        }

        internal int BestFriend(int i)
        {
            int best=-1,score=0;
            for(int j=0;j<6;j++)if(i!=j&&_settings.Bonds[i*6+j]>score){
                best=j;score=_settings.Bonds[i*6+j];
            }
            return best;
        }
        private int Partner(int i)
        {
            int best=BestFriend(i);
            if(_settings.Memory&&best>=0&&_rng.Next(100)<55)return best;
            return (i+_rng.Next(1,6))%6;
        }

        private int _queued=-1, _season, _rareKind;
        private PetWindow _effect;
        private readonly int[] _pixels=new int[32*32];
        private WriteableBitmap _bitmap;
        private static readonly Game[] Extras={Game.Butterfly,Game.Ball,Game.Hang,Game.Season,Game.Rare,Game.Trail,Game.Nap,Game.Wave,Game.Orbit,Game.Hearts,Game.Birthday,Game.Family,Game.Clean,Game.Picnic};
        internal bool QueueScene(int which)
        {
            if(_gamePaused)CheckGamePause();
            if(_gamePaused||_isDragging||which<0||which>=Extras.Length)return false;
            if((which==2||which==8||which==12)&&!CanHang())return false;
            CloseGroup();
            if(!_settings.PetVisible)TogglePetVisible();
            ResetGroupTimer();_queued=which;
            return true;
        }
        private bool _testing;
        private bool CanHang()
        {
            Drawing.Rectangle bounds;
            if(!_gameWindow.FrontBounds(out bounds))return false;
            _front=bounds;
            return true;
        }
        private Point Inside(double x,double y)
        {
            return new Point(Math.Min(_range.Right,Math.Max(_range.Left,x)),
                             Math.Min(_range.Bottom,Math.Max(_range.Top,y)));
        }
        private double Travel(int i,Point target)
        {
            return Math.Max(.75,(_friends[i].Position-target).Length/240);
        }
        private readonly int[] _order=new int[6],_rank=new int[6];
        private readonly Point[] _places=new Point[6];
        private double _span,_sceneStep;
        private readonly Vector[] _arrivalVelocity=new Vector[6];
        private static double EasePhase(double u){
            u=Math.Max(0,Math.Min(1,u));return u*u*(3-2*u);
        }
        private Point Pursue(Friend f,int k,double t){
            double reaction=EasePhase((t-.28-k*.17)/.85);
            Vector aim=Route(_game,k,t)-f.Position;
            double speed=_game==Game.Butterfly?335:310;
            Vector desired=aim*Math.Min(4.5,speed/Math.Max(1,aim.Length));
            f.Velocity+=(desired*reaction-f.Velocity)*(1-Math.Exp(-_sceneStep*4.8));
            Point next=f.Position+f.Velocity*_sceneStep;
            return Inside(next.X,next.Y);
        }
        private Point Route(Game g,int k,double t)
        {
            double a=t*.73-k*.45;
            if(g==Game.Butterfly||g==Game.Trail){
                double width=Math.Min(340,_range.Width*.40);
                double drift=0;
                if(g==Game.Butterfly){
                    a=t*.64-.095*(k+1);
                    if(k>=0)drift=(k%2==0?-1:1)*(28+8*k)+12*Math.Sin(t*2+k);
                }
                return Inside(_center.X+width*Math.Sin(a)+drift*Math.Sin(a),
                    _center.Y+Math.Min(158,_range.Height*.32)*Math.Cos(a)+22*Math.Sin(a*3)+drift*Math.Cos(a));
            }
            if(g==Game.Orbit)return Circle(t+k*.4);
            if(g==Game.Rare)return StarOrbit(k,t);
            return _places[k];
        }
        private int _betrayed=-1;
        private readonly int[] _bestOrder=new int[6];
        private bool Hurt(int i,int j){
            return _settings.Romance && (_settings.Ex[i]==j || _settings.Ex[j]==i);
        }
        private int Mate(int i){return _settings.Romance?_settings.Pair[i]:-1;}
        private void SocialOrder(Game game){
            _betrayed=-1;
            if(!_settings.Romance)return;
            if(game==Game.Hearts){
                int a=_rng.Next(2)==0?1:5,b=6-a;
                int n=4;
                foreach(int i in new[]{a,b}){
                    int old=Mate(i),chosen=old;
                    bool stray=old>=0 && _betrayed<0 && _settings.Drama &&
                        _settings.Ex[i]<0 && _settings.Ex[6-i]<0 && _rng.Next(100)<18;
                    if(old<0||stray){
                        int best=-1;
                        for(int j=0;j<6;j++){
                            if(Girl(j)||Mate(j)>=0||Hurt(i,j)||Hurt(6-i,j)||(i==b&&j==_order[0]))continue;
                            int score=_rng.Next(30)+(_settings.Memory?Math.Min(40,_settings.Bonds[i*6+j]):0);
                            if(_settings.Crush[i]==j)score+=12;
                            if(score>best){best=score;chosen=j;}
                        }
                    }
                    if(old>=0&&chosen!=old)_betrayed=old;
                    int slot=i==a?0:2;
                    _order[slot]=chosen;_order[slot+1]=i;
                }
                for(int j=0;j<6;j++)if(!Girl(j)&&j!=_order[0]&&j!=_order[2])_order[n++]=j;
                return;
            }
            // Six bats give only 120 circular arrangements. Plan once per scene.
            int top=int.MinValue;
            Seat(1,ref top);
            Array.Copy(_bestOrder,_order,6);
        }
        private void Seat(int k,ref int top){
            if(k==6){
                int score=0;
                for(int x=0;x<5;x++)for(int y=x+1;y<6;y++){
                    int d=Math.Min(y-x,6-y+x);
                    if(Hurt(_order[x],_order[y]))score+=100*d;
                    if(Mate(_order[x])==_order[y])score-=d;
                }
                if(score>top){top=score;Array.Copy(_order,_bestOrder,6);}
                return;
            }
            for(int j=k;j<6;j++){
                int tmp=_order[k];_order[k]=_order[j];_order[j]=tmp;
                Seat(k+1,ref top);
                _order[j]=_order[k];_order[k]=tmp;
            }
        }
        private void FinishRomance(){
            if(!_settings.Romance)return;
            var s=_settings;
            for(int i=0;i<6;i++)if(s.Cool[i]>0 && --s.Cool[i]==0){
                int ex=s.Ex[i];
                if(ex>=0)StartPeace(i,ex);
                if(ex>=0)Note(NameOf(i)+" + "+NameOf(ex)+L.T(" barıştı. Çiçeği getiren "," made peace. Flowers from ")+NameOf(_helper));
                s.Ex[i]=-1;
            }
            if(_game!=Game.Hearts)return;
            for(int k=0;k<4;k+=2){
                int i=_order[k+1],j=_order[k],old=Mate(i);
                if(old>=0 && old!=j){
                    Note(NameOf(old)+L.T(" kırıldı. Yeni çift "," was hurt. New couple ")+NameOf(i)+" ♥ "+NameOf(j));
                    s.Pair[old]=-1;s.Ex[i]=old;s.Cool[i]=4;
                    _friends[old].SoloUntil=_groupAge+5;
                    _friends[old].Goal=Inside(_friends[i].Position.X<_center.X?_range.Right:_range.Left,_range.Top+_range.Height*.23);
                    _friends[old].NextGoal=_groupAge+5;
                }
                if(old<0)Note(NameOf(j)+" ♥ "+NameOf(i));
                if(old!=j){s.TogetherSince[i]=DateTime.Today.Ticks/TimeSpan.TicksPerDay;s.LastParty[i]=0;}
                if(old>=0&&old!=j)s.Separated[i]=DateTime.Today.Ticks/TimeSpan.TicksPerDay;
                if(i==_gift&&old==j){
                    s.Dress(i,1);Note(NameOf(j)+" → "+NameOf(i)+L.T(" · Kırmızı atkı hediye etti"," · Red scarf gift"));
                }
                s.Pair[i]=j;s.Pair[j]=i;
            }
        }
        private void Avoid(int i,Friend f,ref Vector desired){
            for(int j=0;j<6;j++){
                var other=_friends[j];
                if(i==j||_groupAge<other.Delay)continue;
                Vector gap=f.Position-other.Position;
                double d=gap.Length;
                bool hurt=Hurt(i,j);
                double space=_settings.Size*(hurt?3.8:Mate(i)==j?.68:.94);
                if(d>=space)continue;
                Vector normal=d<.01?new Vector(i<j?-1:1,0):gap/d;
                desired+=normal*((hurt?480:280)*(1-d/space));
                if(!_settings.Collisions||d>_settings.Size*.62||_groupAge<f.BumpUntil||_groupAge<other.BumpUntil)continue;
                if(Vector.Multiply(f.Velocity-other.Velocity,normal)>-25)continue;
                f.Velocity=normal*172;other.Velocity=-f.Velocity;
                f.BumpUntil=other.BumpUntil=_groupAge+.85;
            }
        }
        private void DrawHeart(double t,ref Point point){
            bool split=_betrayed>=0;
            int k=t<2.16?0:2;
            point=split?_places[_rank[_betrayed]]:_places[k]+(_places[k+1]-_places[k])*.5;
            point.Y-=_settings.Size*.65+10*Math.Sin(t*3);
            int gap=split?(int)(Math.Min(1,t*.85)*6):0;
            for(int y=-7;y<=7;y++)for(int x=-8;x<=8;x++){
                double a=x/7.0,b=-y/7.0;
                if(Math.Pow(a*a+b*b-1,3)>a*a*b*b*b)continue;
                bool left=x<((y+8)/3%2==0?1:-1);
                Dot(16+x+(left?-gap:gap),16+y+(left?0:gap/2),y<-2&&x<-2?0xffb3cd:0xf34b83);
            }
        }
        private bool Arrange(Game g)
        {
            for(int i=0;i<6;i++)_order[i]=i;
            for(int i=5;i>0;i--){
                int j=_rng.Next(i+1);
                int tmp=_order[i];_order[i]=_order[j];_order[j]=tmp;
            }
            if(g==Game.Hearts){
                int girl=_rng.Next(2)==0?1:5;
                int boy=0;
                for(int i=0;i<6;i++)if(!Girl(_order[i]))_rank[boy++]=_order[i];
                _order[0]=_rank[0];_order[1]=girl;_order[2]=_rank[1];_order[3]=6-girl;
                _order[4]=_rank[2];_order[5]=_rank[3];
            }else if(_settings.Memory&&_rng.Next(100)<65){
                int mate=BestFriend(_order[0]);
                for(int i=2;i<6;i++)if(_order[i]==mate){_order[i]=_order[1];_order[1]=mate;break;}
            }
            if(g==Game.Season){
                // Short hops for the particles, no rearrangement of the bats.
                _betrayed=-1;
                for(int k=1;k<6;k++){
                    Point last=_friends[_order[k-1]].Position;
                    for(int j=k+1;j<6;j++)
                        if((_friends[_order[j]].Position-last).LengthSquared<(_friends[_order[k]].Position-last).LengthSquared){
                            int tmp=_order[k];_order[k]=_order[j];_order[j]=tmp;
                        }
                }
            }else SocialOrder(g);
            PairScene(g);
            _helper=_order[0];
            for(int girl=1;girl<=5;girl+=4)if(_settings.Ex[girl]>=0){
                foreach(int who in _order)if(who!=girl&&who!=_settings.Ex[girl]&&who!=Mate(girl)){_helper=who;break;}
            }
            for(int i=0;i<6;i++)_rank[_order[i]]=i;

            _travel=0;
            _span=Math.Min(_range.Width*.87,Math.Max(380,_settings.Size*6));
            // Anchor shared routes near a participant, keeping their full footprint on screen.
            var anchor=_friends[_order[0]].Position;
            double mx=Math.Min(_range.Width*.49,Math.Max(_span*.48,Math.Min(340,_range.Width*.4)));
            double my=Math.Min(_range.Height*.49,Math.Max(180,_span*.32));
            _center=new Point(Math.Max(_range.Left+mx,Math.Min(_range.Right-mx,anchor.X)),
                Math.Max(_range.Top+my,Math.Min(_range.Bottom-my,anchor.Y)));
            _duration=15;
            for(int i=0;i<6;i++)_arrivalVelocity[i]=_friends[i].Velocity;
            if(g>=Game.Birthday){if(!PlanActivity(g))return false;}
            else if(g==Game.Hang){
                if(!CanHang())return false;
                Point a=ToDip(_front.Left,_front.Top),b=ToDip(_front.Right,_front.Bottom);
                double left=Math.Max(a.X,_range.Left),right=Math.Min(b.X,_range.Right);
                double y=a.Y+_settings.Size*.29;
                if(y<_range.Top-_settings.Size*.5||y>_range.Bottom||right-left<100)return false;
                _span=Math.Min(_span,right-left);
                for(int i=0;i<6;i++)_places[i]=new Point((left+right)*.5+_span*((i+.5)/6-.5),y);
                _checkBounds=_groupAge+.3;
            }else if(g==Game.Orbit){
                if(!PlanOrbit())return false;
                _duration=12;
            }else if(g==Game.Rare){
                _rareKind=_rng.Next(2);_duration=12;
                _radius=Math.Min(Math.Min(_range.Width,_range.Height)*.37,Math.Max(110,_settings.Size*1.35));
            }else if(g==Game.Ball){
                _duration=18*1.12;
                for(int i=0;i<6;i++){
                    double a=i*Math.PI/3;
                    _places[i]=_center+new Vector(_span*.47*Math.Cos(a),Math.Min(_span*.32,_range.Height*.32)*Math.Sin(a));
                }
            }else if(g==Game.Butterfly||g==Game.Trail){
                _duration=g==Game.Butterfly?24:20;
                double x=0,y=0;
                foreach(var f in _friends){x+=f.Position.X/6;y+=f.Position.Y/6;}
                _center=Inside(_center.X*.8+x*.2,_center.Y*.8+y*.2);
            }else if(g==Game.Wave){_duration=10.6;}
            else{
                if(g==Game.Hearts)_duration=8.64;
                if(g==Game.Nap){
                    _duration=16+_rng.Next(5);
                    for(int k=0;k<6;k++)_places[k]=_friends[_order[k]].Position;
                    return true;
                }
                if(g==Game.Season){
                    _duration=18;
                    int m=DateTime.Now.Month;
                    _season=_settings.Weather;
                    if(_season==0)_season=m==12||m<=2?1:m<=5?(_rng.Next(3)==0?5:2):m<=8?3:(_rng.Next(3)==0?5:4);
                }
                for(int i=0;i<6;i++){
                    double x=(i-2.5)*_span/6;
                    if(g==Game.Hearts){
                        Point a=_friends[_order[i&~1]].Position,b=_friends[_order[i|1]].Position;
                        double gap=Math.Min(_settings.Size*.46,_span/14);
                        double mid=Math.Max(_range.Left+gap,Math.Min(_range.Right-gap,(a.X+b.X)*.5));
                        _places[i]=Inside(mid+(i%2==0?-gap:gap),(a.Y+b.Y)*.5);
                        if(_order[i]==_betrayed)_places[i]=a.X<b.X?Inside(_range.Left+gap,a.Y):Inside(_range.Right-gap,a.Y);
                        continue;
                    }
                    _places[i]=g==Game.Season?_friends[_order[i]].Position:_center+new Vector(x,0);

                }
            }
            if(g!=Game.Wave&&g!=Game.Season&&g!=Game.Trail&&g!=Game.Butterfly)
                for(int i=0;i<6;i++)_travel=Math.Max(_travel,.14*_rank[i]+Travel(i,Route(g,_rank[i],0)));
            _duration+=_travel;
            return true;
        }
        private void Ensemble(int i,Friend f,out Point pos,out string id,out bool flip,out double t)
        {
            int k=_rank[i];
            t=_sceneTime-_travel;
            flip=f.Flip;
            bool moving=t<0||_game==Game.Orbit||_game==Game.Butterfly||_game==Game.Trail;
            if(_game==Game.Butterfly||_game==Game.Trail){
                pos=Pursue(f,k,t);
                if(Math.Abs(f.Velocity.X)>14)flip=Girl(i)?f.Velocity.X<0:f.Velocity.X>0;
                id=Clip(i,f.Velocity.Length>165?"03_run":f.Velocity.Length>25?"02_walk":"01_idle");
                t+=k*.15;return;
            }
            pos=Route(_game,k,Math.Max(0,t));
            if(t<0){
                double delay=.14*k;
                double u=Math.Max(0,(_sceneTime-delay)/(_travel-delay));
                pos=Glide(f.Origin,pos,u,Math.Max(0,Math.Min(24,Math.Min(f.Origin.Y,pos.Y)-_range.Top)));
                pos+=_arrivalVelocity[i]*(_sceneTime*Math.Exp(-4*_sceneTime)*(1-u));
                if(_sceneTime<delay){id=Clip(i,"02_walk");t=_sceneTime;return;}
                t=_sceneTime;
            }
            if(moving){
                if(Math.Abs(pos.X-f.Position.X)>.1)flip=Girl(i)?pos.X<f.Position.X:pos.X>f.Position.X;
                id=_game==Game.Trail?"02_walk":"03_run";
            }else if(_game>=Game.Birthday){id=ActivityPose(i,k,t,ref pos,ref flip);}
            else if(_game==Game.Hang){id=HangingSleep;flip=false;}
            else if(_game==Game.Nap){
                int mate=NapPartner(i);
                if(mate>=0)flip=pos.X>_places[_rank[mate]].X;
                if(t<1.32)id="14_stretch";
                else if(_sceneTime<_duration-1.4){id=mate>=0?"51_embrace":"59_dream";t-=1.32;}
                else{id="07_wake_up";t=_sceneTime-_duration+1.4;}
            }else if(_game==Game.Hearts){
                int beat=(int)(t/1.44)%3;t%=1.44;
                flip=k%2!=0;
                pos.X+=(flip?-1:1)*_settings.Size*.06*Math.Pow(Math.Sin(t*Math.PI/1.44),2);
                if(_settings.Romance&&i==_betrayed){
                    flip=false;id=beat==0?"45_cry":"52_sulk";
                    pos.Y+=18*Math.Min(1,(_sceneTime-_travel)/2);
                }else if(_settings.Romance&&k<4){
                    double phase=(_sceneTime-_travel)*Math.PI/2.16;
                    pos.Y-=Math.Min(36,_settings.Size*.48)*Math.Pow(Math.Sin(phase),2);
                    pos.X+=(flip?-1:1)*_settings.Size*.09*Math.Sin(phase);
                    id=beat==0?"29_love":beat==1?"24_dance":"25_hearts";
                }else id=k>=4?(_betrayed>=0?"21_greet":beat==1?"23_high_five":"24_dance"):beat==2?"25_hearts":beat==k%2?"22_heart":"21_greet";
            }else if(_game==Game.Ball){
                int pass=(int)(t/1.12)%6;t%=1.12;
                bool hit=k==pass||k==(pass+1)%6;
                pos.Y-=Math.Sin(Math.PI*t/1.12)*(hit?9:3);
                double ballX=_places[pass].X+(_places[(pass+1)%6].X-_places[pass].X)*(t/1.12);
                // Both palettes raise the screen-left wing in the original 08 clip.
                id=hit?"08_left_paw":"10_both_paws";
                flip=ballX>pos.X;
            }else if(_game==Game.Season){
                // Follow the passing weather front without a gathering formation.
                double local=t-3*k;
                double active=EasePhase(local/.65)*EasePhase((3-local)/.65);
                pos+=_arrivalVelocity[i]*(t*Math.Exp(-4*t));
                t=Math.Max(0,local)%1.5;
                int partner=Mate(i);
                if(partner>=0&&_season==5){
                    Point other=_places[_rank[partner]];
                    var middle=pos+(other-pos)*.5;
                    var place=middle+new Vector((Girl(i)?1:-1)*_settings.Size*.21875,0);
                    pos=Glide(pos,place,Math.Min(_sceneTime,_duration-_sceneTime)/2,0);
                    flip=Girl(i);
                    active=0;
                }
                pos.Y-=active*Math.Pow(Math.Sin(Math.PI*t/1.5),2)*(_season==5?6:22);
                double bob=Math.Sin(_sceneTime*1.7+k);
                pos=Inside(pos.X,pos.Y+bob*6*EasePhase(_sceneTime)*EasePhase((_duration-_sceneTime)));
                id=active<.04?"01_idle":_season==5?"10_both_paws":_season==4?"16_roll":"20_hop";
            }else id=_rareKind==0?"32_party":"30_flip";
            if(!moving&&_settings.Romance&&_game!=Game.Hang){
                for(int girl=1;girl<=5;girl+=4){
                    int ex=_settings.Ex[girl];
                    if(ex<0)continue;
                    if(_settings.Cool[girl]==1&&_game==Game.Hearts){
                        if(i==_helper)id="50_flower";
                        if(i==ex||i==girl)id="44_blush";
                    }else if(i==ex&&_game==Game.Hearts)id="52_sulk";
                }
                if(_settings.Drama&&_game==Game.Hearts&&k>=4&&_betrayed<0&&Mate(_settings.Crush[i])>=0)
                    id=_sceneTime-_travel>2.6?"52_sulk":"44_blush";
            }
            if(_settings.Romance&&_game==Game.Hearts&&_betrayed>=0&&_sceneTime-_travel>4.4){
                int listener=_order[4]==_betrayed?_order[5]:_order[4];
                if(i==listener){
                    pos=Glide(pos,Inside(_places[_rank[_betrayed]].X-_settings.Size*.65,_places[_rank[_betrayed]].Y+18),(_sceneTime-_travel-4.4)/2.4,15);
                    id=_sceneTime-_travel<6.8?"03_run":"21_greet";
                }
                if(i==_betrayed&&_sceneTime-_travel>=6.8)id="15_talk";
            }
            id=Clip(i,id);
        }
        private int NapPartner(int i){
            int mate=Mate(i);
            if(mate<0)return -1;
            Vector gap=_places[_rank[mate]]-_places[_rank[i]];
            return Math.Abs(gap.X)<=_settings.Size*.85&&Math.Abs(gap.Y)<=_settings.Size*.36?mate:-1;
        }
        private void FinishMemory()
        {
            if(_testing&&_game>=Game.Birthday)return;
            FinishActivity();
            FinishRomance();
            if(_settings.Drama&&_game==Game.Hearts&&_settings.Romance&&_betrayed<0){
                int admirer=_order[4],target=_settings.Crush[admirer];
                if(Mate(target)>=0)Note(NameOf(admirer)+L.T(" kıskandı. Gizli hayranlık → "," felt jealous. Secret crush → ")+NameOf(target));
            }
            if(_game==Game.Nap&&_settings.Romance)for(int k=1;k<6;k+=4)if(NapPartner(k)>=0)Note(NameOf(k)+" ♥ "+NameOf(Mate(k))+L.T(" birlikte uyudu."," fell asleep together."));
            if(_settings.Memory)
            for(int k=0;k<6;k++){
                int i=_order[k],j=_order[(k+1)%6];
                _settings.Rounds[i]++;
                if(Hurt(i,j)||(_game==Game.Hearts&&(k%2==1||(_betrayed>=0&&k>=4))))continue;
                int points=_game==Game.Hearts?3:_game==Game.Ball?2:1;
                _settings.Bonds[i*6+j]=_settings.Bonds[j*6+i]=Math.Min(10000,_settings.Bonds[i*6+j]+points);
            }
            SaveSettings();
            if(_ctrlWin!=null)_ctrlWin.ShowBonds();
        }
        internal void ResetMotion()
        {
            EndVisit();_pulseEnd=_chaseEnd=0;_moment=0;
            RenderClock(false);_tickTimer.Stop();
            _tapTimer.Stop();_tapCount=0;
            CloseGroup();EndEffect();ClearNight();
            _queued=-1;_pendingScrollFlag=0;_isDragging=_isFalling=false;
            _petWin.ReleaseMouseCapture();
            _spinFollowSec=_scrollRollHoldSec=_boost=_idleSeconds=0;
            _previewFrameIndex=0;_previewElapsedMs=0;
            _currentOpacity=_settings.Opacity/100.0;
            _petWin.SetRuntimeOpacity(_currentOpacity);
            ResetGroupTimer();ReloadAnimations();EnableAutoMode();ApplySettingsToPet();
            if(!_gamePaused){
                UninstallMouseHook();
                _tickTimer.Interval=TimeSpan.FromMilliseconds(15);
                ResumeAnimationClock();
            }
        }

        private Point StarOrbit(int i,double t)
        {
            double angle=i*Math.PI/3+t*Math.PI/3;
            double r=_radius*(_rareKind==0?1:.78+.22*Math.Cos(t*2.0944+i*Math.PI));
            return _center+new Vector(Math.Cos(angle),Math.Sin(angle))*r;
        }
        private void EndEffect()
        {
            if(_effect!=null){_effect.Close();_effect=null;}
            _bitmap=null;
        }
        private void Dot(int x,int y,int rgb)
        {
            if(x>=0&&y>=0&&x<32&&y<32)_pixels[x+y*32]=rgb|unchecked((int)0xff000000);
        }
        private void Spark(int x,int y,int color,int r)
        {
            for(int j=-r;j<=r;j++){Dot(x+j,y,color);Dot(x,y+j,color);}
            Dot(x,y,0xffffff);
        }
        private void DrawEffect()
        {
            double t=_sceneTime-_travel;
            if(t<0||(_game<Game.Birthday&&_game!=Game.Ball&&_game!=Game.Butterfly&&_game!=Game.Rare&&_game!=Game.Season&& !(_game==Game.Hearts&&_settings.Romance)))return;
            if(_game>=Game.Birthday&&_effect!=null&&t<_nextActivityFrame)return;
            if(_game>=Game.Birthday)_nextActivityFrame=t+1.0/30;
            if(_effect==null){
                _effect=new PetWindow(this,true);
                _bitmap=new WriteableBitmap(32,32,96,96,PixelFormats.Pbgra32,null);
                _effect.SetProp(_bitmap,_game>=Game.Birthday?PropSize():_game==Game.Season?Math.Max(104,_settings.Size*1.7):
                    _game==Game.Rare?80:Math.Max(36,_settings.Size*.62),_settings.AlwaysOnTop);
            }
            Point point=_center;
            Array.Clear(_pixels,0,_pixels.Length);
            if(_game>=Game.Birthday)point=ActivityProp(t);
            else if(_game==Game.Hearts)DrawHeart(t%4.32,ref point);
            else if(_game==Game.Ball){
                double p=t/1.12,u=p%1;
                int pass=(int)p%6;
                point=_places[pass]+(_places[(pass+1)%6]-_places[pass])*u;
                point.Y-=_settings.Size*.1+Math.Min(120,_range.Height*.34)*4*u*(1-u);
                for(int y=-6;y<=6;y++)for(int k=-6;k<=6;k++){
                    int d=k*k+y*y;
                    if(d<=38)Dot(k+16,y+16,d>26?0x442748:y>2?0xc23767:
                        Math.Sin(t*11+k*.48+y*.18)>0?0xff6d7c:0xffdb76);
                }
                Spark(14,13,0xfff4cf,1);
            }else if(_game==Game.Butterfly){
                point=Route(Game.Butterfly,-1,t);point.Y-=8*Math.Sin(t*6);
                int spread=3+(int)(6*(1+Math.Cos(t*16))*.5);
                for(int d=-1;d<=1;d+=2){
                    for(int y=-7;y<=5;y++){
                        int w=(int)(spread*(y<0?Math.Sin((y+8)*.38):.72*Math.Sin((y+1)*.48)));
                        for(int x=1;x<=w;x++)Dot(16+d*x,16+y,x==w?0x472644:y<0?0xff9b45:0xff547e);
                    }
                    Dot(16+d*2,10,0x48234a);Dot(16+d,11,0x48234a);
                    Dot(16+d*(spread/2),12,0xfff5c3);
                }
                for(int k=12;k<=19;k++)Dot(16,k,0x36233b);
            }else if(_game==Game.Rare){
                for(int i=0;i<5;i++){
                    double a=t*2+i*Math.PI*.4;
                    Spark(16+(int)(10*Math.Cos(a)),16+(int)(10*Math.Sin(a)),_rareKind==0?0xffcd5f:0x8ceafa,2);
                }
                Spark(16,16,0xff90ce,4);
            }else{
                int slot=Math.Min(5,(int)(t/3));
                point=Glide(_places[slot],_places[Math.Min(5,slot+1)],(t%3-1.5)/1.5,14);
                point.Y-=Math.Max(24,_settings.Size*.43);
                for(int i=0;i<7;i++){
                    double p=(t*(_season==5?1.6:.588235)+i*.163)%1;
                    int y=(int)(p*31),x=3+(i*11)%26+(int)(Math.Sin(t*3+i)*2);
                    if(_season==1)Spark(x,y,0xace5ff,1);
                    else if(_season==2){Dot(x,y,0xff639d);Dot(x+1,y,0xffdded);Dot(x,y+1,0xffc3d0);}
                    else if(_season==3)Spark(x,29-y,0xffc64a,Math.Sin(t*7+i)>0?1:0);
                    else if(_season==4){Dot(x,y,0xc55333);Dot(x+1,y,0xff9436);Dot(x+1,y-1,0xffce66);Dot(x-1,y+1,0x9f492e);}
                    else for(int k=0;k<4;k++)Dot(x-k/2,y+k,k<2?0x68a7ff:0xbdeafe);
                }
            }
            _bitmap.WritePixels(new Int32Rect(0,0,32,32),_pixels,128,0);
            _effect.SetPosition(point.X,point.Y);
            _effect.SetRuntimeOpacity(Math.Min(1,Math.Min(t,_duration-_sceneTime)*5)*_settings.Opacity/100.0);
            if(!_effect.IsVisible)_effect.Show();
        }
    }

    public partial class ControlWindow
    {
        private readonly TextBlock[] _labels=new TextBlock[6];
        private readonly CheckBox[] _social=new CheckBox[6];
        private TextBox _rename;
        private TextBlock _profile,_notice,_gameNotice;
        private StackPanel _friendship;
        private Button _follow,_saveName;
        private ComboBox _weather,_demo;
        private int _editing=-1;
        private void ProfileControls(StackPanel panel)
        {
            var line=new DockPanel();
            panel.Children.Add(line);
            var row=new DockPanel();
            Button save=MakePillButton(L.T("Kaydet", "Save"),delegate{SaveName();},new Thickness(15,8,15,8));
            _saveName=save;_staticButtons.Add(save);DockPanel.SetDock(save,Dock.Right);row.Children.Add(save);
            _rename=new TextBox{FontSize=14,MaxLength=14,Padding=new Thickness(9,6,9,6),Margin=new Thickness(0,0,7,7)};
            _rename.KeyDown+=delegate(object sender,System.Windows.Input.KeyEventArgs e){
                if(e.Key==System.Windows.Input.Key.Enter){SaveName();e.Handled=true;}
            };
            row.Children.Add(_rename);
            _notice=new TextBlock{FontSize=11,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,4)};
            _mutedTexts.Add(_notice);panel.Children.Add(_notice);
            _follow=MakePillButton(L.T("Takipçi yap", "Set follower"),delegate{
                _ctrl.FollowWith(Model);RefreshUI();
            },new Thickness(8,10,8,10));
            DockPanel.SetDock(_follow,Dock.Right);line.Children.Add(_follow);line.Children.Add(row);
        }
        private CheckBox _love,_drama,_bumps;
        private TextBlock _couples;
        private void TeamPage(){
            StackPanel panel=_pages[4];
            Heading(panel,L.T("Ekip","Team"),L.T("Kalpli buluşmalarda çiftler oluşur. Kırgınlık dört grup oyunu sürer.","Heart encounters form couples. Heartbreak lasts four group games."));
            _love=AddCheck(panel,L.T("Flörtleşme","Romance"),delegate(bool v){
                _ctrl.Settings.Romance=v;_ctrl.SaveSettings();ShowBonds();
            });
            _drama=AddCheck(panel,L.T("Aldatma ve kalp kırılması","Cheating and heartbreak"),delegate(bool v){_ctrl.Settings.Drama=v;_ctrl.SaveSettings();});
            _bumps=AddCheck(panel,L.T("Çarpışınca sek","Bounce on collision"),delegate(bool v){_ctrl.Settings.Collisions=v;_ctrl.SaveSettings();});
            _couples=new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,6,0,10)};
            _primaryTexts.Add(_couples);panel.Children.Add(_couples);
            var date=MakePillButton(L.T("Kalpli buluşmayı dene","Try heart encounter"),delegate{
                _couples.Text=_ctrl.QueueScene(9)?L.T("Fareyi 2 saniye sabit tut.","Keep your mouse still for 2 seconds."):L.T("Grup şu anda müsait değil.","Group unavailable.");
            },new Thickness(10,7,10,7));
            _staticButtons.Add(date);panel.Children.Add(date);
            _profile=new TextBlock{FontSize=15,FontWeight=FontWeights.Bold,Margin=new Thickness(0,12,0,10)};
            _primaryTexts.Add(_profile);
            _social[0]=AddCheck(panel,L.T("Arkadaşlık hafızası", "Friendship memory"),delegate(bool v){
                _ctrl.Settings.Memory=v;_ctrl.SaveSettings();ShowBonds();
            });
            BirthdayControls(panel);
            panel.Children.Add(_profile);
            _friendship=new StackPanel();panel.Children.Add(_friendship);
            var clear=MakePillButton(L.T("Arkadaşlık hafızasını sıfırla", "Reset friendships"),delegate{
                if(MessageBox.Show(this,L.T("Arkadaşlık puanları, oyun sayıları ve ilişkiler silinsin mi?","Clear friendship scores, game counts and relationships?"),
                    L.T("Arkadaşlık hafızası", "Friendship memory"),MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
                Array.Clear(_ctrl.Settings.Bonds,0,36);Array.Clear(_ctrl.Settings.Rounds,0,6);_ctrl.Settings.ClearPairs();Array.Clear(_ctrl.Settings.Pups,0,36);_ctrl.Settings.Journal.Clear();
                _ctrl.SaveSettings();ShowBonds();
            },new Thickness(12,9,12,9));
            _staticButtons.Add(clear);panel.Children.Add(clear);
        }
        private void SaveName()
        {
            if(Model==0)return;
            if(!_ctrl.Rename(Model,_rename.Text)){_notice.Text=L.T("Boş olmayan ve başka bir yarasanın kullanmadığı bir ad seç.", "Choose a unique, non-empty name.");return;}
            _editing=-1;
            HighlightActiveAnim();
            _notice.Text=L.T("Ad kaydedildi.", "Name saved.");
        }
        internal void ShowBonds()
        {
            LifeRefresh();var s=_ctrl.Settings;RefreshActivities();
            _drama.IsEnabled=s.Romance;
            string info="";
            foreach(int girl in new[]{1,5}){
                int mate=s.Pair[girl],ex=s.Ex[girl];
                if(mate>=0)info+=_names[girl]+"   ♥   "+_names[mate]+(s.Pups[girl*6+mate]?L.T("   ·   1 yavru","   ·   1 pup"):"")+"\n";
                if(ex>=0)info+=_names[ex]+L.T(" kırgın · "," heartbroken · ")+s.Cool[girl]+L.T(" oyun kaldı"," games left")+"\n";
            }
            _couples.Text=!s.Romance?L.T("Flörtleşme kapalı","Romance off"):info==""?L.T("Henüz çift yok.","No couples yet."):info.TrimEnd();
            _profile.Text=_names[Model]+"   ·   "+s.Rounds[Model]+L.T(" oyun", " games");
            _friendship.Children.Clear();
            var ids=new System.Collections.Generic.List<int>();
            for(int i=0;i<6;i++)if(i!=Model)ids.Add(i);
            ids.Sort(delegate(int a,int b){return s.Bonds[Model*6+b].CompareTo(s.Bonds[Model*6+a]);});
            foreach(int i in ids){
                int score=s.Bonds[Model*6+i];
                string level=score>=50?L.T("Ayrılmaz", "Inseparable"):score>=20?L.T("Sıkı dost", "Close friends"):score>=5?L.T("Arkadaş", "Friends"):score>0?L.T("Tanışıyor", "Acquainted"):L.T("Yeni", "New");
                var line=new DockPanel();
                var value=new TextBlock{Text=level+"  ·  "+score+L.T(" puan", " pts"),Foreground=_fgMuted,FontSize=12};
                DockPanel.SetDock(value,Dock.Right);line.Children.Add(value);
                string star=_ctrl.BestFriend(Model)==i?(_ctrl.BestFriend(i)==Model?L.T("  ★ Karşılıklı", "  ★ Mutual"):L.T("  ★ Favori", "  ★ Favorite")):"";
                line.Children.Add(new TextBlock{Text=_names[i]+star,Foreground=_fgText,FontWeight=FontWeights.SemiBold,TextTrimming=TextTrimming.CharacterEllipsis});
                _friendship.Children.Add(line);
                var track=new Grid{Background=_bgPill,Height=5,Margin=new Thickness(0,6,0,16)};
                int progress=Math.Min(50,score);
                track.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(progress,GridUnitType.Star)});
                track.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(50-progress,GridUnitType.Star)});
                track.Children.Add(new Border{Background=_bgAccent,CornerRadius=new CornerRadius(3)});
                _friendship.Children.Add(track);
            }
        }
        private void RefreshTeam()
        {
            for(int i=0;i<6;i++){
                _labels[i].Text=_names[i];
                _faces[i].ToolTip=_names[i]+" · "+_traits[i]+(i==_ctrl.MainBat?L.T(" · Takipçi", " · Follower"):"");
                System.Windows.Automation.AutomationProperties.SetName(_faces[i],_names[i]);
            }
            if(_editing!=Model){
                _saveName.IsEnabled=Model!=0;_saveName.Opacity=Model==0?.45:1;
                _editing=Model;_rename.Text=_names[Model];_rename.IsReadOnly=Model==0;
                _notice.Text="";
            }
            _rename.ToolTip=Model==0?L.T("Gece’nin adı sabit", "Gece has a fixed name"):L.T("En fazla 14 karakter", "Up to 14 characters");
            _follow.Content=Model==_ctrl.MainBat?(_ctrl.Settings.FollowMouse?L.T("Takipçi   ·   ", "Follower   ·   "):L.T("Takibi başlat   ·   ", "Follow   ·   "))+_names[Model]:_names[Model]+L.T(" imleci takip etsin", " follows cursor");
            SetPillActive(_follow,true);
            ShowBonds();
        }
        private void GameControls(StackPanel panel)
        {
            string[] names={L.T("Kelebek kovalamaca", "Butterfly chase"),L.T("Altılı paslaşma", "Pass the ball"),L.T("Pencerede baş aşağı uyku", "Hang asleep on a window"),L.T("Mevsimsel hareketler", "Seasonal activities"),L.T("Nadir sürprizler", "Rare surprises"),L.T("Peş peşe uçuş", "Fly in formation"),L.T("Birlikte uyku", "Group nap"),L.T("Zıplama dalgası", "Jump wave"),L.T("Pencere turu", "Window orbit"),L.T("Kalpli buluşmalar", "Heart exchanges"),L.T("Doğum günü","Birthday"),L.T("Yavru yarasa","Baby bat"),L.T("Pencere temizliği","Window cleaning"),L.T("Görev çubuğunda piknik","Taskbar picnic")};
            var row=new DockPanel{Margin=new Thickness(0,8,0,6)};
            var play=MakePillButton(L.T("Dene", "Try"),delegate{
                bool ok=_ctrl.QueueScene(_demo.SelectedIndex);
                _gameNotice.Text=ok?L.T("Fareyi 2 saniye sabit tut. Hareket edince deneme biter.", "Keep the mouse still for 2 seconds. Move it to end the test."):L.T("Açık bir pencere olduğundan ve oyunun duraklatılmadığından emin ol.", "Check that a window is open and game pause is inactive.");
            },new Thickness(15,7,15,7));
            _staticButtons.Add(play);DockPanel.SetDock(play,Dock.Right);row.Children.Add(play);
            _demo=new ComboBox{ItemsSource=names,SelectedIndex=0,Margin=new Thickness(0,0,8,7),Padding=new Thickness(7)};
            row.Children.Add(_demo);panel.Children.Add(row);
            _gameNotice=new TextBlock{Text=L.T("Bekleme süresini değiştirmeden bir hareket dene.", "Try an activity without changing your idle time."),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,12)};
            _mutedTexts.Add(_gameNotice);panel.Children.Add(_gameNotice);
            for(int i=0;i<5;i++){
                int k=i;
                _social[i+1]=AddCheck(panel,names[i],delegate(bool v){_ctrl.Settings.Extras[k]=v;_ctrl.SaveSettings();});
            }
            ActivityControls(panel,names);
            var label=new TextBlock{Text=L.T("Mevsim efekti", "Seasonal effect"),Margin=new Thickness(0,12,0,6)};
            _primaryTexts.Add(label);panel.Children.Add(label);
            _weather=new ComboBox{ItemsSource=new[]{L.T("Takvime göre", "By calendar"),L.T("Kar", "Snow"),L.T("Bahar yaprakları", "Spring leaves"),L.T("Ateş böcekleri", "Fireflies"),L.T("Sonbahar yaprakları", "Autumn leaves"),L.T("Yağmur", "Rain")},Padding=new Thickness(6),Margin=new Thickness(0,0,0,12)};
            _weather.SelectionChanged+=delegate{if(!_updatingUI&&_weather.SelectedIndex>=0){_ctrl.Settings.Weather=_weather.SelectedIndex;_ctrl.SaveSettings();}};
            panel.Children.Add(_weather);
        }
    }
}

