using System;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;

internal enum Pose { Idle, Pace, Peer, Peck, Shake, Up, Drop, Touch, Gripped }
internal sealed class Chick{
    public int Id,Dir=1;
    public double X,Y,Vx,Vy,Age,Span,Phase,Goal,Pace,Tilt,Shock,Balance,BeginX,BeginY,EndX,EndY,Arc,Bounce,RestAfter,Foot;
    public Pose P;
    public IntPtr On,Ignore,Dest;
    public double Immune,Home;
    public bool Grounded{get{return P!=Pose.Up&&P!=Pose.Drop&&P!=Pose.Gripped;}}
    public void Set(Pose p,double duration){P=p;Age=0;Span=duration;}
    public Chick(int id){Id=id;}
}
internal sealed class World{
    public Rectangle Area;
    public double H,Clock,Next;
    public bool Auto=true,Quiet,SpreadLandings;
    bool floating;
    public bool Floating{
        get{return floating;}
        set{
            if(floating==value)return;
            floating=value;
            foreach(var b in Birds){
                // Changing modes never takes the bird out of the user's hand.
                if(b==Held)continue;
                if(floating)Pin(b,b.X,b.Y);
                else if(b.Y<Floor)Drop(b,0,0,false);
            }
            if(!floating)Next=Math.Max(Next,Clock+2.5);
        }
    }
    public int Falls,Landings,Leaps,Slips;
    public Chick Held;
    public List<Chick> Birds=new List<Chick>();
    public List<Rail> Bars=new List<Rail>();
    public static readonly string[] Names={"原味虾鸡","白玉虾鸡","蛋挞虾鸡","可颂虾鸡","薯条虾鸡","冰晶虾鸡","白钻虾鸡","红钻虾鸡","珠光虾鸡","圣诞虾鸡","薄荷虾鸡","爆米花虾鸡"};
    readonly Random rng;double dx,dy;
    public static double Clip(double x,double a,double b){return Math.Max(a,Math.Min(b,x));}
    static int Sign(double x){return x>0?1:-1;}
    double R(double a,double b){return a+rng.NextDouble()*(b-a);}
    public World(Rectangle a,double h,int seed){Area=a;H=h;rng=new Random(seed);Next=2.5;}
    public int Floor{get{return Area.Bottom;}}
    public double Pad{get{return H*.42;}}
    // Screen-space coordinates relative to the soles, including on monitors
    // left of or above the primary one. Allow room for a curious head tilt.
    void FitPin(Chick b,double x,double y){
        double mx=Math.Min(H*.58+1,Area.Width*.5);
        b.X=Clip(x,Area.Left+mx,Area.Right-mx);
        b.Y=Clip(y,Math.Min(Area.Top+H*1.18+1,Floor),Floor);
    }
    public void Pin(Chick b,double x,double y){
        FitPin(b,x,y);
        b.Home=b.Goal=b.X;
        b.On=b.Ignore=b.Dest=IntPtr.Zero;
        b.Vx=b.Vy=b.Foot=b.Balance=b.Shock=b.Bounce=b.Tilt=b.Immune=0;
        if(b==Held)return;
        b.Set(Pose.Idle,R(2.8,6.4));
    }
    void Hover(Chick b){
        FitPin(b,b.X,b.Y);
        if(b.On!=IntPtr.Zero||b.P==Pose.Up||b.P==Pose.Drop||b.P==Pose.Pace||b.P==Pose.Touch){
            Pin(b,b.X,b.Y);return;
        }
        if(b.Age<b.Span)return;
        if(b.P!=Pose.Idle)b.Set(Pose.Idle,R(3.6,8.2));
        else if(R(0,1)<.8)b.Set(Pose.Peer,1.42);
        else b.Set(Pose.Shake,.56);
    }
    public static Rail Find(List<Rail> bars,IntPtr id){
        if(id!=IntPtr.Zero)foreach(var r in bars)if(r.Id==id)return r;
        return null;
    }
    public bool Space(Rail r,double x,out double left,out double right){
        if(r==null){left=Area.Left+Pad;right=Area.Right-Pad;return true;}
        foreach(var s in r.Spans){
            if(s.Width<Pad*2+5||x<s.Left+Pad-1||x>s.Right-Pad+1)continue;
            left=s.Left+Pad;right=s.Right-Pad;return true;
        }
        left=right=0;return false;
    }
    bool Free(Chick owner,double x,double y){
        foreach(var h in Birds)if(h!=owner&&((Math.Abs(h.X-x)<H*.94&&Math.Abs(h.Y-y)<H*.96)||
            (h.P==Pose.Up&&Math.Abs(h.EndY-y)<H*.96&&Math.Abs(h.EndX-x)<H*.98)))return false;
        return true;
    }
    public Chick Add(int id,double x,Rail r=null){
        var b=new Chick(id);
        b.X=Clip(x,Area.Left+Pad,Area.Right-Pad);b.Home=b.X;b.Dir=x<Area.Left+Area.Width*.5?1:-1;
        b.Y=r==null?Floor:r.Top;b.On=r==null?IntPtr.Zero:r.Id;b.Goal=b.X;
        b.Phase=R(0,1);b.Set(Pose.Idle,R(.5,2));Birds.Add(b);
        if(floating)Pin(b,b.X,b.Y);
        return b;
    }
    public void Spawn(int mask,List<Rail> rails){
        if(mask==0)return;
        Held=null;Bars=rails;Birds.Clear();
        int count=Enumerable.Range(0,Names.Length).Count(k=>(mask&(1<<k))!=0);
        if(Quiet){
            int i=0;
            double margin=Math.Min(H*1.52,Area.Width*.12);
            double gap=Math.Min(1.43*H,(Area.Width-2*margin)/Math.Max(1,count-1));
            for(int id=0;id<Names.Length;id++)if((mask&(1<<id))!=0){
                var c=Add(id,Area.Right-margin-i++*gap);c.Set(Pose.Idle,R(5,10));
            }
            Next=Clock+15;return;
        }
        int rank=0;var slots=new List<Tuple<Rail,double>>();
        foreach(var r in rails)foreach(var s in r.Spans.OrderByDescending(q=>q.Width)){
            if(s.Width<H*1.26)continue;
            slots.Add(Tuple.Create(r,s.Left+s.Width*.46));break;
        }
        if(slots.Count==1&&count>3){
            var s=slots[0].Item1.Spans.OrderByDescending(p=>p.Width).First();
            if(s.Width>4*H)slots.Add(Tuple.Create(slots[0].Item1,s.Left+s.Width*.78));
        }
        int high=Math.Min(slots.Count,Math.Max(1,count-1));
        for(int id=0;id<Names.Length;id++){
            if((mask&(1<<id))==0)continue;
            if(rank<high)Add(id,slots[rank].Item2,slots[rank].Item1);
            else Add(id,Area.Left+Area.Width*(rank-high+.5)/Math.Max(1,count-high));
            rank++;
        }
        Next=Clock+R(3,6);
    }
    public void Hold(Chick b,double x,double y){
        if(Held!=null)Release();
        dx=b.X-x;dy=b.Y-y;Held=b;b.On=b.Ignore=IntPtr.Zero;b.Immune=b.Shock=0;
        b.Vx=b.Vy=0;b.Foot=0;b.Set(Pose.Gripped,1);
    }
    public void Move(double x,double y,double dt){
        if(Held==null)return;var b=Held;
        double old=b.X;
        if(floating)FitPin(b,x+dx,y+dy);
        else{
            b.X=Clip(x+dx,Area.Left+Pad,Area.Right-Pad);
            b.Y=Clip(y+dy,Area.Top+H,Floor);
        }
        b.Vx=Clip((b.X-old)/Math.Max(.009,dt),-H*6,H*6);
        b.Tilt=Clip(b.Tilt*.71+b.Vx/H*2.8,-26,26);
    }
    public void Release(){
        if(Held==null)return;
        var b=Held;Held=null;double l,r;
        if(floating){Pin(b,b.X,b.Y);return;}
        Rail snap=null;double best=H*.29;
        foreach(var rail in Bars){
            double gap=Math.Abs(rail.Top-b.Y);
            if(gap<best&&Space(rail,b.X,out l,out r)){snap=rail;best=gap;}
        }
        if(snap!=null)Land(b,snap);
        else Drop(b,b.Vx*.27,0,false);
    }
    public void Drop(Chick b,double vx,double vy,bool slip){
        if(floating)return;
        b.Ignore=b.On;b.Immune=Clock+.52;b.On=IntPtr.Zero;
        b.Vx=Clip(vx,-H*3.4,H*3.4);b.Vy=vy;b.Foot=b.Shock=b.Balance=0;
        b.Set(Pose.Drop,1);Falls++;if(slip)Slips++;
        if(b==Held)Held=null;
    }
    // Only move the newcomer. A crowded ledge may have less than one body
    // width left, in which case favour the widest remaining gap.
    void MakeRoom(Chick b,Rail bar){
        double left,right;
        if(!Space(bar,b.X,out left,out right))return;
        var occupied=new List<double>();
        foreach(var other in Birds)
            if(other!=b&&other.Grounded&&other.On==b.On&&other.X>=left&&other.X<=right)
                occupied.Add(other.X);
        if(occupied.Count==0)return;
        occupied.Sort();
        double best=double.MaxValue,point=b.X,space=H*.85,room=-1,fallback=b.X;
        for(int i=0;i<=occupied.Count;i++){
            double lo=i==0?left:occupied[i-1]+space;
            double hi=i==occupied.Count?right:occupied[i]-space;
            if(lo<=hi){
                double x=Clip(b.X,lo,hi),d=Math.Abs(x-b.X);
                if(d<best){best=d;point=x;}
            }
            double gap=i==0?occupied[0]-left:i==occupied.Count?right-occupied[i-1]:(occupied[i]-occupied[i-1])*.5;
            if(gap>room){room=gap;fallback=i==0?left:i==occupied.Count?right:occupied[i-1]+gap;}
        }
        b.X=best<double.MaxValue?point:fallback;
    }
    void Land(Chick b,Rail bar){
        b.Y=bar==null?Floor:bar.Top;b.On=bar==null?IntPtr.Zero:bar.Id;
        if(SpreadLandings)MakeRoom(b,bar);
        b.Home=b.X;
        b.Bounce=Clip(Math.Abs(b.Vy)*.009,H*.025,H*.16);
        b.Vx=b.Vy=b.Shock=b.Balance=b.Foot=0;b.Tilt*=.24;
        b.Set(Pose.Touch,.37);b.Goal=b.X;b.RestAfter=Clock+R(1.4,2.6);Landings++;
    }
    public bool Jump(Chick b,Rail target,double tx){
        if(floating||!b.Grounded||b==Held)return false;
        double l,r;
        if(!Space(target,tx,out l,out r))return false;
        b.BeginX=b.X;b.BeginY=b.Y;b.EndX=Clip(tx,l,r);b.EndY=target==null?Floor:target.Top;
        b.Dest=target==null?IntPtr.Zero:target.Id;
        double travel=Math.Abs(b.EndX-b.X),high=Math.Abs(b.EndY-b.Y);
        double seconds=Clip(.41+travel/H*.061+high/H*.057,.47,1.27);
        b.Arc=Math.Min(H*1.6+high*.27,Math.Max(H*.76,travel*.32+high*.068));
        b.Dir=Sign(b.EndX-b.X);b.Set(Pose.Up,seconds);b.Shock=b.Foot=0;b.On=IntPtr.Zero;Leaps++;return true;
    }
    public bool Climb(Chick selected=null){
        if(floating)return false;
        Chick chosen=null;double goal=0,best=-1;Rail ledge=null;
        foreach(var bar in Bars)foreach(var span in bar.Spans){
            if(span.Width<Pad*2.3)continue;
            int occupied=Birds.Count(p=>(p.On==bar.Id&&p.Grounded)||(p.Dest==bar.Id&&p.P==Pose.Up));
            foreach(var b in Birds){
                if(selected!=null&&b!=selected||!b.Grounded||b.On==bar.Id||selected==null&&(Clock<b.RestAfter||b.On!=IntPtr.Zero))continue;
                for(int i=0;i<6;i++){
                    double x=span.Left+Pad+(span.Width-2*Pad)*R(.03,.97);
                    if(!Free(b,x,bar.Top))continue;
                    double score=25-occupied*8-Math.Abs(x-b.X)/H+R(.2,2.1);
                    if(score>best){best=score;goal=x;chosen=b;ledge=bar;}
                }
            }
        }
        return chosen!=null&&Jump(chosen,ledge,goal);
    }
    public void Stride(Chick b,double goal,double speed){
        if(floating)return;
        b.Goal=goal;b.Dir=Sign(goal-b.X);b.Pace=speed;b.Set(Pose.Pace,1+Math.Abs(goal-b.X)/speed*1.44);
    }
    void Decide(Chick b,double l,double r){
        double p=R(0,1);b.Vx=0;
        if(Quiet){
            if(p<.19){
                double where=Clip(b.Home+R(-.79,.79)*H,l,r);
                if(Math.Abs(where-b.X)>.24*H&&Free(b,where,b.Y)){
                    Stride(b,where,H*R(.43,.63));return;
                }
            }
            if(p<.39)b.Set(Pose.Peer,1.83);
            else if(p<.51)b.Set(Pose.Peck,1.05);
            else b.Set(Pose.Idle,R(4.5,11.5));
            return;
        }
        if(p<.56&&r-l>H*.4){
            int dir=b.Dir;
            if(b.X-l<.61*H)dir=1;else if(r-b.X<.61*H)dir=-1;else if(R(0,1)<.32)dir=-dir;
            double x=Clip(b.X+dir*R(.66,3.48)*H,l,r);
            foreach(var q in Birds){
                if(q==b||!q.Grounded||q.On!=b.On||(q.X-b.X)*dir<0)continue;
                if((x-q.X)*dir>-H*.88)x=q.X-dir*H*.96;
            }
            if((x-b.X)*dir>H*.37){Stride(b,Clip(x,l,r),H*R(.69,1.4)*(R(0,1)<.25?2.4:1));return;}
        }
        if(p<.2&&r-l>H*1.38){Jump(b,Find(Bars,b.On),Clip(b.X+b.Dir*.71*H,l,r));return;}
        if(p<.5)b.Set(Pose.Peer,1.4);
        else if(p<.68)b.Set(Pose.Peck,.68);
        else if(p<.83)b.Set(Pose.Shake,.58);
        else b.Set(Pose.Idle,R(.6,2));
    }
    void Ground(Chick b,double dt,List<Rail> previous){
        var bar=Find(Bars,b.On);double l,r;
        if(b.On!=IntPtr.Zero){
            var prior=Find(previous,b.On);
            if(prior==null||bar==null){Drop(b,0,0,false);return;}
            double sx=bar.Left-prior.Left,sy=bar.Top-prior.Top;
            // Integrate a short burst of movement. A single slow UI frame must not eject the bird.
            if(bar.Right==prior.Right&&bar.Left!=prior.Left)sx=0;
            double shock=Math.Sqrt(sx*sx+sy*sy*1.22);
            b.Shock=Math.Max(0,b.Shock+shock-dt*H*5.35);
            if(b.Shock>H*.36||shock>H*1.25){
                Drop(b,sx/dt*.17,-H*1.31,true);b.Tilt=Sign(sx)*-19;return;
            }
            b.Balance=Clip((b.Balance+sx)*Math.Exp(-12*dt),-H*.12,H*.12);
            b.X+=sx;b.Home+=sx;b.Y=bar.Top;b.Goal+=sx;
            b.Tilt=Clip(-b.Balance/H*86,-13,13);
        }else {b.Y=Floor;b.Tilt*=Math.Exp(-10*dt);}
        if(!Space(bar,b.X,out l,out r)){Drop(b,0,0,false);return;}
        b.X=Clip(b.X,l,r);b.Foot=0;
        if(b.P==Pose.Touch){
            double f=Clip(b.Age/b.Span,0,1);
            b.Foot=b.Bounce*Math.Sin(f*Math.PI)*(1-f*.42);b.Tilt*=.84;
        }
        if(b.P==Pose.Pace){
            double gap=Clip(b.Goal,l,r)-b.X;
            if(Math.Abs(gap)>.9&&b.Age<b.Span){
                double speed=Math.Min(b.Pace,Math.Sqrt(20*H*Math.Abs(gap)));
                b.Vx+=(Sign(gap)*speed-b.Vx)*(1-Math.Exp(-14*dt));
                double advance=Sign(gap)*Math.Min(Math.Abs(gap),Math.Abs(b.Vx)*dt);
                foreach(var q in Birds)if(q!=b&&q.Grounded&&b.On==q.On&&(q.X-b.X)*advance>0&&Math.Abs(q.X-b.X)<H*.79){
                    b.Vx=0;b.Set(Pose.Peer,.85);return;
                }
                b.X+=advance;b.Dir=Sign(gap);b.Phase=(b.Phase+Math.Abs(advance)/(H*(Math.Abs(b.Vx)>1.48*H?.91:.47)))%1;return;
            }
            b.Vx=0;b.Set(Pose.Idle,Quiet?R(6,12):R(.26,1.13));
        }else if(b.Age>=b.Span){
            if(b.P==Pose.Touch){b.Foot=0;b.Set(Quiet?Pose.Idle:Pose.Shake,Quiet?R(5,10):.53);}
            else if(b.P!=Pose.Idle)b.Set(Pose.Idle,Quiet?R(6,14):R(.32,1.56));
            else Decide(b,l,r);
        }
    }
    void Airborne(Chick b,double dt){
        if(b.P==Pose.Up){
            var target=Find(Bars,b.Dest);double l,r;
            if(b.Dest!=IntPtr.Zero&&(target==null||Math.Abs(target.Top-b.EndY)>.22*H||!Space(target,b.EndX,out l,out r))){
                Drop(b,b.Vx*.5,0,false);return;
            }
            if(target!=null)b.EndY=target.Top;
            double f=Clip(b.Age/b.Span,0,1),mix=f*(1.25-.25*f);
            double x=b.BeginX+(b.EndX-b.BeginX)*mix;
            b.Vx=(x-b.X)/dt;b.X=x;
            double dy=b.EndY-b.BeginY;
            double y=b.BeginY+dy*f-(4*b.Arc+Math.Abs(dy)*.85)*f*(1-f);
            y=Math.Max(Area.Top+H,y);
            b.Vy=(y-b.Y)/dt;b.Y=y;b.Tilt=-b.Dir*14*Math.Sin(Math.PI*2*f);
            if(f>=1)Land(b,target);
            return;
        }
        b.Tilt*=Math.Exp(-4*dt);b.Vx*=Math.Exp(-1.58*dt);
        b.X=Clip(b.X+dt*b.Vx,Area.Left+Pad,Area.Right-Pad);
        b.Vy+=dt*H*25.5;double last=b.Y;
        b.Y=Math.Max(Area.Top+H,b.Y+b.Vy*dt);
        if(b.Vy<=0)return;
        Rail below=null;double stop=Floor;
        foreach(var rail in Bars){
            if(rail.Id==b.Ignore&&Clock<b.Immune||rail.Top<last-.2||rail.Top>stop||rail.Top>b.Y)continue;
            double left,right;if(!Space(rail,b.X,out left,out right))continue;
            below=rail;stop=rail.Top;
        }
        if(b.Y>=stop)Land(b,below);
    }
    public void Step(double dt,List<Rail> current){
        if(dt<=0)return;
        var prev=Bars;Bars=current;
        Clock+=dt;
        foreach(var b in Birds){
            b.Age+=dt;
            if(b.P==Pose.Gripped){b.Tilt*=Math.Exp(-dt*5);b.Vx*=Math.Exp(-dt*9);continue;}
            if(floating){Hover(b);continue;}
            if(b.Grounded)Ground(b,dt,prev);else Airborne(b,dt);
        }
        if(!floating&&!Quiet&&Auto&&Held==null&&Clock>=Next){
            int up=Birds.Count(p=>p.Grounded&&p.On!=IntPtr.Zero);
            var on=Birds.FirstOrDefault(p=>p.Grounded&&p.On!=IntPtr.Zero&&p.RestAfter<Clock);
            if(up==0&&Bars.Count>0||up<Birds.Count-1&&R(0,1)<.39)Climb();
            else if(on!=null&&R(0,1)<.22)Drop(on,on.Dir*1.9*H,-H*2,false);
            Next=Clock+(up==0?R(2.9,5.12):R(7.6,15.8));
        }
    }
}
