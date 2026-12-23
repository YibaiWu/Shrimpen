using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Diagnostics;
using System.Runtime.InteropServices;
internal sealed partial class PerchHost{
    [DllImport("user32.dll")]static extern uint GetGuiResources(IntPtr process,uint type);
    sealed partial class PanelWindow{
        protected override bool ShowWithoutActivation{get{return true;}}
        public void SetupTest(float zoom){
            area=new Rectangle(-15840,-14840,2700,1840);
            foreach(var s in Screen.AllScreens)QuietCheck.Need(!s.Bounds.IntersectsWith(area),"panel test must be offscreen");
            if(scale!=zoom){scale=zoom;UpdateLayout();ClearImages();}else Location=new Point(area.Left,area.Top);
            Show();Refresh();
        }
        public void Snap(string name){
            using(var photo=new Bitmap(Width,Height,PixelFormat.Format32bppArgb)){
                DrawToBitmap(photo,ClientRectangle);
                photo.Save(name+".png",ImageFormat.Png);
            }
            foreach(var h in hits){
                QuietCheck.Need(h.Box.Left>=0&&h.Box.Right<=WidthUnits&&h.Box.Top>=0&&h.Box.Bottom<=heightUnits,"offscreen "+h.Id);
                foreach(var h2 in hits)if(h2!=h)QuietCheck.Need(!h.Box.IntersectsWith(h2.Box),"overlap "+h.Id+" and "+h2.Id);
            }
        }
        public void Tap(string name){
            var hit=hits.Find(delegate(Hit it){return it.Id==name;});
            QuietCheck.Need(hit!=null,"missing button "+name);
            var b=hit.Box;
            var e=new MouseEventArgs(MouseButtons.Left,1,(int)((b.X+b.Width/2)*scale),(int)((b.Y+b.Height/2)*scale),0);
            OnMouseDown(e);OnMouseUp(e);
        }
        public void Escape(){Message m=new Message();ProcessCmdKey(ref m,Keys.Escape);}
    }
    void TestOpen(float zoom){
        panel=new PanelWindow(this);
        panel.FormClosed+=delegate{panel=null;Actors.Trim(Mask);};
        panel.SetupTest(zoom);
    }
    public void PanelTests(){
        pulse.Stop();
        var click=typeof(NotifyIcon).GetMethod("OnMouseUp",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
        click.Invoke(tray,new object[]{new MouseEventArgs(MouseButtons.Left,1,0,0,0)});
        QuietCheck.Need(panel!=null&&panel.Visible,"tray click");
        var first=panel;
        request.Set();Tick(null,null);
        QuietCheck.Need(panel==first,"second instance duplicated the panel");
        panel.Close();request.Set();Tick(null,null);
        QuietCheck.Need(panel!=null&&panel.Visible&&panel!=first,"second launch should open settings");
        Console.WriteLine("Tray left click and repeat-launch signal open one settings panel");
        panel.Refresh();
        panel.Snap("panel-default");
        LivingTests();ResizeTests();
        var live=pets[0];int id=pref.Bird;
        for(int j=0;j<12;j++){panel.Tap("bird"+j);QuietCheck.Need(panel.AlbumId==j&&pref.Bird==id&&pets[0]==live,"album changed desktop");}
        panel.Tap("bird9");panel.SlidePercent(166);
        QuietCheck.Need(pref.Percent==166&&panel.AlbumId==9,"size");
        panel.Snap("panel");
        panel.Tap("previous");QuietCheck.Need(panel.AlbumId==8,"previous");panel.Tap("next");
        panel.Tap("settings");panel.Tap("auto");QuietCheck.Need(!auto&&!Pass,"quiet setting");
        panel.Tap("auto");QuietCheck.Need(auto&&!field.Auto&&!Pass,"quiet allowed automatic jumps");
        panel.Tap("pass");QuietCheck.Need(pref.DeskPass&&Pass&&pets[0].ClickThrough,"quiet pass switch");
        panel.Tap("pass");QuietCheck.Need(!Locked&&!pets[0].ClickThrough,"quiet interaction switch");
        panel.Tap("collection");panel.Tap("photo");QuietCheck.Need(Playing,"photo tap");panel.Tap("quiet");
        panel.Tap("play");QuietCheck.Need(Playing&&!Pass,"play mode");panel.Snap("panel-play");
        panel.Tap("roam");QuietCheck.Need(roam&&pets.Count==3,"roam");panel.Snap("panel-roam");panel.Tap("photo");QuietCheck.Need(paused,"group pause");panel.Tap("photo");QuietCheck.Need(!paused,"group resume");
        panel.Tap("all");QuietCheck.Need(pets.Count==3,"roam preview changed desktop");panel.Tap("apply");QuietCheck.Need(pets.Count==12,"all");
        panel.Tap("all");panel.Tap("apply");QuietCheck.Need(pets.Count==1,"single");
        panel.Tap("bird9");QuietCheck.Need(pets.Count==1,"zero allowed");
        panel.Tap("bird5");panel.Tap("apply");QuietCheck.Need(pets.Count==2,"add one");
        panel.Tap("trio");panel.Tap("apply");QuietCheck.Need(pets.Count==3,"default party");
        panel.Tap("settings");panel.Snap("settings-roam");
        panel.Tap("full");panel.Tap("pass");panel.Tap("auto");panel.Tap("pause");
        QuietCheck.Need(!pref.Full&&Pass&&!field.Auto&&paused&&pets[1].ClickThrough,"toggles");
        panel.Tap("quiet");QuietCheck.Need(Quiet&&!Pass&&!paused&&pets.Count==1,"restore");
        panel.Tap("roam");QuietCheck.Need(Pass&&!field.Auto&&!paused,"remember roaming switches");panel.Tap("quiet");
        panel.Snap("settings");panel.Tap("snooze");QuietCheck.Need(Hidden,"snooze");panel.Snap("panel-hidden");
        panel.Tap("show");QuietCheck.Need(!Hidden,"restore from nap");
        panel.Tap("visibility");panel.Tap("show");panel.Tap("collection");QuietCheck.Need(!Hidden,"hide");
        panel.Tap("close");QuietCheck.Need(panel==null,"close");
        TestOpen(1);panel.Snap("panel-100");panel.Escape();QuietCheck.Need(panel==null,"escape");
        using(var process=Process.GetCurrentProcess()){
            uint gdi=0,user=0;
            for(int n=0;n<=(Environment.GetEnvironmentVariable("FAST_TEST")=="yes"?0:20);n++){
                TestOpen(1.5f);panel.Escape();
                if(n%10==0){
                    process.Refresh();
                    uint objs=GetGuiResources(process.Handle,0),handles=GetGuiResources(process.Handle,1);
                    Console.WriteLine("Panel closed {0}: private={1:F1} MiB, GDI={2} USER={3}",n,process.PrivateMemorySize64/1048576d,objs,handles);
                    if(n==0){gdi=objs;user=handles;}
                    QuietCheck.Need(objs<=gdi+3&&handles<=user+3,"resource leak");
                }
            }
        }
        Console.WriteLine("Panel taps, hit areas, all 12 birds, auto, pass, pause, snooze, close/reopen OK");
        TestOpen(1.5f);NestCheck();
        FlockTests();
        if(Environment.GetEnvironmentVariable("FLOAT_DEMO")=="yes")FloatFilm();
        panel.Close();QuickTests();
        if(Environment.GetEnvironmentVariable("QUICK_DEMO")=="yes")QuickFilm();
        ExitThread();
    }
}
