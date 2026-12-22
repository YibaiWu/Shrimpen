using System;
using System.Collections.Generic;
using System.Drawing;

internal static class FloatTests {
    static void Check(bool ok,string message){
        if(!ok)throw new InvalidOperationException("Floating: "+message);
    }
    static void Stable(Chick b,double x,double y){
        Check(b.X==x&&b.Y==y&&b.Foot==0,"anchor drift");
        Check(b.On==IntPtr.Zero&&b.Dest==IntPtr.Zero&&b.Vx==0&&b.Vy==0,"rail or velocity retained");
        Check(b.P==Pose.Idle||b.P==Pose.Peer||b.P==Pose.Shake,"moving while pinned");
    }
    static void RunScreen(int x,int y,int hz){
        var box=new Rectangle(x,y,1840,1060);
        var none=new List<Rail>();
        var shelf=new Rail{Id=(IntPtr)162,Left=x+140,Right=x+1690,Top=y+415,Bottom=y+900,
            Spans=new List<Rectangle>{new Rectangle(x+140,y+415,1550,1)}};
        var bars=new List<Rail>{shelf};
        double dt=1d/hz;
        var world=new World(box,110,862){Bars=bars};
        var floor=world.Add(0,x+870);
        var window=world.Add(1,x+400,shelf);
        var jumping=world.Add(6,x+1160);
        Check(world.Jump(jumping,shelf,x+1080),"jump precondition");
        world.Step(.205,bars);
        double ax=jumping.X,ay=jumping.Y;
        world.Floating=true;
        int falls=world.Falls,leaps=world.Leaps;
        world.Drop(window,774,-332,true);
        Check(!world.Jump(floor,shelf,x+470)&&!world.Climb(window),"accepted a jump");
        world.Stride(floor,x+470,661);
        bool animated=false;
        for(int i=0;i<600*hz;i++){
            world.Step(dt,(i/300)%2==0?bars:none);
            Stable(floor,x+870,box.Bottom);
            Stable(window,x+400,shelf.Top);
            Stable(jumping,ax,ay);
            if(floor.P!=Pose.Idle)animated=true;
        }
        Check(animated&&world.Falls==falls&&world.Leaps==leaps&&world.Landings==0,"long hover");
        // A release inside the ordinary snap radius stays exactly at the grab offset.
        world.Hold(window,window.X+6,window.Y-58);
        world.Move(x+620,y+368,dt);
        world.Step(dt,bars);
        Check(world.Held==window&&window.P==Pose.Gripped&&window.Age>0,"grip animation");
        world.Release();Stable(window,x+614,y+426);
        world.Step(dt,bars);Stable(window,x+614,y+426);
        world.Hold(window,window.X,window.Y);
        world.Floating=false;
        Check(world.Held==window&&window.P==Pose.Gripped&&jumping.P==Pose.Drop&&floor.Grounded,"release gravity");
        world.Move(x+540,y+685,dt);world.Floating=true;
        Check(world.Held==window&&window.P==Pose.Gripped,"lost held bird");
        world.Release();Stable(window,x+540,y+685);
        world.Floating=false;
        Check(window.P==Pose.Drop&&window.Y==y+685,"teleported at toggle");
        world.Step(dt,none);
        Check(window.Y>y+685&&window.Y<box.Bottom,"gravity did not accelerate");
        for(int i=0;i<2*hz;i++)world.Step(dt,none);
        Check(window.Y==box.Bottom&&window.Grounded,"failed to return to floor");
        world.Floating=true;
        foreach(double height in new[]{32d,93.5d,340d}){
            world.H=height;world.Pin(floor,box.Left-9000,box.Top-9000);
            Check(floor.X>=box.Left+height*.58&&floor.Y>=box.Top+height*1.18,"top left clipped");
            world.Hold(floor,floor.X,floor.Y);
            world.Move(box.Right+9000,box.Bottom+9000,dt);
            double right=floor.X;world.Release();Stable(floor,right,box.Bottom);
            Check(right<=box.Right-height*.58&&right>box.Right-height,"right clipped");
        }
        world.H=95;world.Spawn(4095,bars);
        Check(world.Birds.Count==12&&world.Floating,"spawn");
        foreach(var b in world.Birds)Stable(b,b.X,b.Y);
    }
    public static void Run(){
        RunScreen(0,0,30);
        RunScreen(-1940,-1080,60);
        RunScreen(1840,-240,120);
        Console.WriteLine("Floating OK: fixed anchors for 600s at 30/60/120Hz, three displays, grip, gravity, resize and spawn");
    }
}
