using System;
using System.Windows.Forms;
using System.Drawing;
using System.Diagnostics;
using System.Runtime.InteropServices;

static class LiveCheck{
    [DllImport("user32.dll")]static extern uint GetWindowLongW(IntPtr w,int key);
    [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr win,out Rectangle rect);
    [STAThread] public static int Main(){
        Platform.Setup();
        if(Environment.GetEnvironmentVariable("FIRST_CUT")=="yes"){using(var h=new PerchHost(null))h.RenderChapters();return 0;}
        try{
            if(Environment.GetEnvironmentVariable("LAYER_ONLY")!="yes"){
                BeatTest.Run();PhysicsCheck.Run();FloatTests.Run();QuietCheck.Run();using(var signal=new System.Threading.AutoResetEvent(false))
                using(var host=new PerchHost(signal))host.PanelTests();
            }
            var a=new Rectangle(-22700,-6700,1600,901);
            foreach(var s in Screen.AllScreens)if(s.Bounds.IntersectsWith(a))return 2;
            var w=new World(a,138,1657){Auto=false};
            var rails=Rails.Read(a,149,0);
            w.Spawn(1|8|1024,rails);
            var bird=w.Birds[0];var old=GetForegroundWindow();
            using(var x=new PerchSprite(w,bird)){
                x.Present();x.Show();Application.DoEvents();
                uint ex=GetWindowLongW(x.Handle,-20);
                Console.WriteLine("Layered HWND "+x.Bounds+" styles "+ex.ToString("X"));
                if(!x.Visible||x.Bounds.IntersectsWith(Screen.PrimaryScreen.Bounds)||(ex&0x08080088u)!=0x08080088u)return 3;
                if(old!=GetForegroundWindow())throw new Exception("stole activation");
                x.SetThrough(true);if((GetWindowLongW(x.Handle,-20)&0x20)==0)return 4;
                x.SetThrough(false);if((GetWindowLongW(x.Handle,-20)&0x20)!=0)return 5;
                var hwnd=x.Handle;
                for(int j=0;j<96;j++){
                    w.H=36+324*((j%24)/23.0);
                    x.SyncScale();x.Present();
                    Rectangle rect;GetWindowRect(x.Handle,out rect);int nativeWidth=rect.Width-rect.X;
                    int expected=(int)Math.Ceiling(w.H*.98)*2;
                    if(j<4||nativeWidth!=expected)Console.WriteLine("Layer {0} expected {1}, managed {2}, native {3}, handle stable {4}",j,expected,x.Width,nativeWidth,x.Handle==hwnd);
                    if(x.Handle!=hwnd||nativeWidth!=expected||x.Width!=expected)throw new Exception("resize changed window or stale size");
                }
                w.H=138;x.SyncScale();x.Present();
                Console.WriteLine("96 layered-window resizes with handle retained OK");
                var sw=Stopwatch.StartNew();
                for(int n=0;n<237;n++){
                    if(n==1)w.Jump(bird,null,bird.X+204);
                    if(n==49)w.Hold(bird,bird.X,bird.Y-60);
                    if(n>=49&&n<=128)w.Move(bird.X+3,a.Top+242,.016);
                    if(n==129)w.Release();
                    w.Step(.016,rails);x.Present();
                    if(n%9==0)Application.DoEvents();
                }
                Console.WriteLine("237 individual layered updates: "+sw.ElapsedMilliseconds+" ms, foot "+bird.Y+" expected "+a.Bottom);
                if(bird.Y!=a.Bottom||!bird.Grounded)return 6;
            }
            return 0;
        }catch(Exception ex){Console.WriteLine(ex);return 9;}
    }
}
