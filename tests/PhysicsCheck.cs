using System;
using System.Collections.Generic;
using System.Drawing;

internal static class PhysicsCheck {
    static int checks,slips,scenarios;
    static string description;
    static void Need(bool ok,string why){
        ++checks;
        if(!ok)throw new InvalidOperationException("Physics: "+description+", "+why);
    }
    static Rail Shelf(int id,int left,int top,int width,int height){
        return new Rail{Id=(IntPtr)id,Left=left,Top=top,Right=left+width,Bottom=top+height,
            Spans=new List<Rectangle>{new Rectangle(left,top,width,1)}};
    }
    static List<Rail> Bars(params Rail[] rails){return new List<Rail>(rails);}
    static World Setup(Rectangle area,int h,List<Rail> rails){
        return new World(area,h,401){Bars=rails,Auto=false};
    }
    static void UntilTouch(World w,Chick bird,List<Rail> rails,double dt,Rail target){
        int initial=w.Landings;
        for(int k=0;k<3/dt&&!bird.Grounded;k++){
            w.Step(dt,rails);
            Need(bird.Y>=w.Area.Top+w.H-.001&&bird.Y<=w.Area.Bottom&&
                 bird.X>=w.Area.Left+w.Pad&&bird.X<=w.Area.Right-w.Pad,"escaped area");
        }
        Need(w.Landings==initial+1&&bird.P==Pose.Touch,"did not land");
        Need(bird.On==(target==null?IntPtr.Zero:target.Id),"wrong support");
        Need(bird.Y==(target==null?w.Floor:target.Top),"ground height");
        w.Step(dt,rails);Need(bird.Foot>0&&bird.Foot<=.16*w.H,"touch settling");
    }
    static void Simulate(int rate,double scale,int origin){
        int h=(int)Math.Round(84*scale);
        Rectangle area=new Rectangle(origin*20*h,origin*12*h,20*h,12*h);
        int x=area.Left+8*h,y=area.Top+3*h;
        double dt=1.0/rate;
        ++scenarios;
        description=rate+" Hz x"+scale+" origin "+origin;
        Rail top=Shelf(1,x-4*h,y,8*h,2*h);
        Rail lower=Shelf(2,x-5*h,y+4*h,10*h,h);
        Rail bottom=Shelf(3,x-6*h,y+7*h,12*h,h);
        // Fresh immutable frame snapshots, including subpixel step rounding.
        var w=Setup(area,h,Bars(top));var b=w.Add(0,x,top);b.Set(Pose.Idle,20);
        for(int j=1;j<=rate;++j){
            int dx=(int)Math.Round(2.4*h*j*dt),dy=(int)Math.Round(1.1*h*j*dt);
            var moved=Shelf(1,top.Left+dx,y+dy,8*h,2*h);
            w.Step(dt,Bars(moved));
            Need(b.On==top.Id&&b.X==x+dx&&b.Y==moved.Top&&w.Falls==0,"slow follow");
        }
        // A 12-body-length/s fling must work at 30 Hz as well as 60/120.
        foreach(int sign in new[]{-1,1}){
            w=Setup(area,h,Bars(top));b=w.Add(1,x,top);
            Rail moved=top;
            for(int i=1;i<=Math.Ceiling(.14*rate)&&w.Slips==0;i++){
                int dx=(int)Math.Round(sign*12*h*i*dt);
                moved=Shelf(1,top.Left+dx,y,8*h,2*h);
                w.Step(dt,Bars(moved));
            }
            Need(b.P==Pose.Drop&&w.Slips==1&&w.Falls==1&&b.Ignore==top.Id,"missed fast drag");
            Need(b.Vx*sign>0&&b.Vy<0&&b.On==IntPtr.Zero,"inertia after slip");
            ++slips;UntilTouch(w,b,Bars(moved),dt,null);
        }
        // Polling ledges at 30 Hz while integrating a faster monitor must not
        // mistake one coalesced, modest displacement for an intentional fling.
        w=Setup(area,h,Bars(top));b=w.Add(6,x,top);b.Set(Pose.Idle,20);
        int stride=rate/30;
        for(int i=0;i<rate;i++){
            int dx=(int)Math.Round(Math.Sin((i/stride)*Math.PI/15)*h*.55);
            var moved=Shelf(1,top.Left+dx,y,8*h,2*h);
            w.Step(dt,Bars(moved));
            Need(b.X==x+dx&&b.On==top.Id&&w.Falls==0,"sampled drag");
        }
        // Resizing at the left edge preserves screen x until the perch no
        // longer fits, then it drops rather than teleporting sideways.
        w=Setup(area,h,Bars(top));b=w.Add(6,x,top);
        var resized=Shelf(1,top.Left+2*h,y,6*h,2*h);
        w.Step(dt,Bars(resized));Need(b.X==x&&b.On==top.Id,"resize translated occupant");
        var narrow=Shelf(1,x-h/4,y,top.Right-x+h/4,2*h);
        w.Step(dt,Bars(narrow));Need(b.P==Pose.Drop&&w.Slips==0,"narrow support");
        UntilTouch(w,b,Bars(narrow),dt,null);
        // A vertical jerk can also unseat a bird and must not cause it to
        // immediately reattach to the same newly lowered rail.
        w=Setup(area,h,Bars(top));b=w.Add(6,x,top);
        var down=Shelf(1,top.Left,y+h,8*h,2*h);
        w.Step(dt,Bars(down));Need(b.P==Pose.Drop&&w.Slips==1,"vertical jerk");
        UntilTouch(w,b,Bars(down),dt,null);
        // The lower window may appear last in Z order.
        w=Setup(area,h,Bars(top,bottom,lower));b=w.Add(2,x,top);
        w.Step(dt,Bars(bottom,lower));
        Need(b.P==Pose.Drop&&w.Slips==0,"removed support");
        UntilTouch(w,b,Bars(bottom,lower),dt,lower);
        w.Step(dt,Bars());UntilTouch(w,b,Bars(),dt,null);
        // Partial occlusion at the landing point must let the bird fall through.
        var cut=Shelf(2,lower.Left,lower.Top,10*h,h);
        cut.Spans=BarsToSpans(cut,x,h);
        w=Setup(area,h,Bars(top,bottom,cut));b=w.Add(3,x,top);
        w.Drop(b,0,0,false);UntilTouch(w,b,Bars(top,bottom,cut),dt,bottom);
        // A pointer hold supersedes a jump, moves by grip offset, and snaps
        // only when released close enough to the visible ledge.
        w=Setup(area,h,Bars(top));b=w.Add(4,x-2*h);
        Need(w.Jump(b,top,x),"initial jump");
        w.Step(dt,w.Bars);
        w.Hold(b,b.X+5,b.Y-h*.5);
        w.Move(x+5,y-h*.4,dt);
        w.Step(dt,w.Bars);
        Need(b.P==Pose.Gripped&&b.X==x&&Math.Abs(b.Y-y-.1*h)<.001&&w.Held==b&&!w.Jump(b,top,x),"grip offset");
        w.Release();
        Need(w.Held==null&&b.On==top.Id&&b.Y==y&&b.P==Pose.Touch,"snap after release");
        w.Hold(b,b.X,b.Y);w.Move(x,area.Top+2*h,dt);
        w.Step(dt,Bars());w.Release();
        Need(b.P==Pose.Drop,"off-ledge release");
        UntilTouch(w,b,Bars(),dt,null);
        w.Step(dt,Bars(top));
        Need(w.Climb(b)&&b.P==Pose.Up,"climb");UntilTouch(w,b,Bars(top),dt,top);
        Need(w.Jump(b,null,x),"jump to floor");UntilTouch(w,b,Bars(top),dt,null);
        Need(w.Jump(b,top,x),"jump to disappearing target");
        for(int k=0;k<rate/4;k++)w.Step(dt,Bars(top));
        w.Step(dt,Bars());Need(b.P==Pose.Drop,"lost jump target");
        UntilTouch(w,b,Bars(),dt,null);
    }
    static List<Rectangle> BarsToSpans(Rail r,int x,int h){
        return new List<Rectangle>{Rectangle.FromLTRB(r.Left,r.Top,x-h,r.Top+1),
            Rectangle.FromLTRB(x+h,r.Top,r.Right,r.Top+1)};
    }
    public static void Run(){
        checks=slips=scenarios=0;
        foreach(int hz in new[]{30,60,120}){
            int prior=slips;
            foreach(double scale in new[]{1.0,1.25,1.5,1.75,2.0})foreach(int origin in new[]{-1,0,1})
                Simulate(hz,scale,origin);
            Console.WriteLine("OK "+hz+" Hz: "+(slips-prior)+" fast drags dropped; slow drags retained");
        }
        Console.WriteLine("Physics OK: "+scenarios+" scenarios; "+checks+" checks.");
    }
#if PHYSICS_CHECK
    public static int Main(){try{Run();return 0;}catch(Exception e){Console.WriteLine(e);return 1;}}
#endif
}
