using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
internal sealed partial class PerchHost {
    sealed partial class QuickWindow{
        public void Snap(string name="quick"){
            using(var b=new Bitmap(Width,Height,PixelFormat.Format32bppArgb)){
                using(var dc=Graphics.FromImage(b)){
                    dc.SetClip(Region,System.Drawing.Drawing2D.CombineMode.Replace);
                    OnPaint(new PaintEventArgs(dc,ClientRectangle));
                    dc.ResetClip();
                }
                b.Save(name+".png",ImageFormat.Png);
            }
        }
        public void Tap(int x,int y){
            var e=new MouseEventArgs(MouseButtons.Left,1,(int)Math.Round(x*zoom),(int)Math.Round(y*zoom),0);
            OnMouseDown(e);OnMouseUp(e);
        }
        public void Escape(){var msg=new Message();ProcessCmdKey(ref msg,Keys.Escape);}
    }
    void QuickTests(){
        Action<bool,string> need=QuietCheck.Need;
        pref.Pinned=0;pref.Bird=2;pref.Percent=400;pref.Sound=pref.Chatter=pref.Rhythm=true;
        pref.DeskPass=pref.FloatPass=pref.Through=pref.Full=false;
        pref.Volume=60;pref.Frequency=1;
        Mode(false);Play(true);monitorCheck=Now+600;Tick(null,null);
        var pet=pets[0];
        pet.TestRightRelease();
        need(quick!=null&&quick.Visible&&field.Area.Contains(quick.Bounds)&&panel==null,"right mouse popup");
        quick.Refresh();quick.Snap();
        quick.Tap(91,146);need(pref.Percent==40&&Math.Abs(field.H-pref.HeightAt(monitor.Bounds.Height))<.01,"quick min");
        quick.Tap(252,145);need(pref.Percent==100,"quick reset");
        quick.Tap(215,146);need(pref.Percent==400,"quick max");
        quick.Tap(90,179);need(!pref.Sound,"quick mute");
        quick.Tap(213,179);need(pref.Sound&&pref.Volume==100,"quick volume");
        quick.Tap(166,179);need(pref.Volume>55&&pref.Volume<65,"quick mid");
        quick.Tap(108,213);need(pref.Frequency==0&&CallGap==2.2,"rare");
        quick.Tap(240,213);need(pref.Frequency==2&&CallGap==.8,"fast");
        string saved=System.IO.Path.GetFullPath("test-quiet-prefs.txt");
        need(pref.Write(saved)&&Preferences.Read(saved).Frequency==2,"save call frequency");
        quick.Tap(167,213);need(pref.Frequency==1&&CallGap==1.25,"medium");
        quick.Tap(55,248);need(!pref.Chatter,"quick bubbles");quick.Tap(55,248);
        quick.Tap(220,248);need(!pref.Rhythm,"quick tempo");quick.Tap(220,248);
        quick.Tap(151,293);need(Pass&&pet.ClickThrough,"quick lock");
        quick.Escape();need(quick==null,"escape");
        pet.TestRightRelease();need(quick==null,"pass blocked");
        SyncPass(true);pet.TestRightRelease();need(quick!=null,"Alt to open");
        quick.Tap(151,293);need(!Pass,"quick unlock");
        quick.Tap(244,85);need(Floating&&field.Birds.Count==1&&quick==null,"quick pin");
        WindowFor(2).TestRightRelease();quick.Tap(43,85);need(Quiet&&quick==null,"quick quiet");
        pets[0].TestRightRelease();quick.Tap(173,85);need(roam&&WindowFor(2)!=null,"quick roam");
        WindowFor(2).TestRightRelease();quick.Tap(111,85);need(Playing&&pets[0].Bird.Id==2,"quick play");
        pets[0].TestRightRelease();quick.Tap(43,293);need(panel!=null&&panel.AlbumId==2&&quick==null,"open journal");
        panel.Close();pets[0].TestRightRelease();quick.Tap(228,293);need(Inside(pets[0].Bird)&&field.Birds.Count==0,"quick return");
        Mode(false);Play(true);pref.Volume=60;
        foreach(var pt in new[]{new Point(field.Area.Left,field.Area.Top),new Point(field.Area.Right,field.Area.Top),new Point(field.Area.Right,field.Area.Bottom),new Point(field.Area.Left,field.Area.Bottom)}){
            field.Pin(pets[0].Bird,pt.X,pt.Y);pets[0].TestRightRelease();
            need(field.Area.Contains(quick.Bounds),"popup edge");quick.Tap(260,25);need(quick==null,"close");
        }
        using(var proc=System.Diagnostics.Process.GetCurrentProcess()){
            uint gdi=GetGuiResources(proc.Handle,0),user=GetGuiResources(proc.Handle,1);
            for(int i=0;i<24;i++){pets[0].TestRightRelease();quick.Refresh();quick.Escape();}
            uint g2=GetGuiResources(proc.Handle,0),u2=GetGuiResources(proc.Handle,1);
            Console.WriteLine("24 popups: GDI {0} -> {1}, USER {2} -> {3}",gdi,g2,user,u2);
            need(g2<=gdi+2&&u2<=user+2,"popup resources");
        }
        Console.WriteLine("Right-click popup OK: 4 corners, 5 modes, 3 sound gaps, both sliders, Alt, recall, journal and Esc");
    }
}
