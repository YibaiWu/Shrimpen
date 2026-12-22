#if PANEL_TEST
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal sealed partial class PerchHost {
    sealed partial class QuickWindow {
        public Point FilmPoint(Point origin,double x,double y){
            return new Point(Left-origin.X+(int)Math.Round(x*zoom),Top-origin.Y+(int)Math.Round(y*zoom));
        }
        public Point FilmKnob(Point origin,bool size,int value){
            double portion=size?Math.Log10(value/(double)Preferences.MinScale):value/100d;
            return FilmPoint(origin,LeftEnd+(RightEnd-LeftEnd)*portion,size?146:179);
        }
        public void FilmClick(Point screen,bool press,bool release){
            var local=new Point(screen.X-Left,screen.Y-Top);
            var ev=new MouseEventArgs(MouseButtons.Left,1,local.X,local.Y,0);
            // Set the real hover state directly, leaving the system cursor alone.
            if(Sliding)OnMouseMove(ev);else hot=Hit(local);
            if(press)OnMouseDown(ev);
            if(release)OnMouseUp(ev);
        }
        public void FilmPaint(Bitmap target){
            using(var dc=Graphics.FromImage(target)){
                OnPaint(new PaintEventArgs(dc,ClientRectangle));
                dc.ResetTransform();
                dc.ExcludeClip(Region);
                dc.CompositingMode=CompositingMode.SourceCopy;
                dc.FillRectangle(Brushes.Transparent,ClientRectangle);
            }
        }
    }
    static Point OptionPath(Point start,Point end,int k,int a,int b,double arc=0){
        double f=QEase((k-a)/(double)(b-a));
        return new Point((int)Math.Round(start.X+(end.X-start.X)*f),
            (int)Math.Round(start.Y+(end.Y-start.Y)*f-arc*Math.Sin(Math.PI*f)));
    }
    static void DrawOptions(Graphics dc,Bitmap shot,Point at,int frame){
        double f=QEase((frame-17)/5d);
        int x=at.X,y=at.Y+(int)Math.Round((1-f)*10);
        for(int j=1;j<=14;j++){
            using(var path=QuickShape(new RectangleF(x-j,y-j+5,shot.Width+2*j,shot.Height+2*j),38+2*j))
            using(var b=new SolidBrush(Color.FromArgb((int)(f*(16-j)),34,9,42)))dc.FillPath(b,path);
        }
        if(f>=1)dc.DrawImageUnscaled(shot,x,y);
        else using(var opacity=new ImageAttributes()){
            opacity.SetColorMatrix(new ColorMatrix{Matrix33=(float)f});
            dc.DrawImage(shot,new Rectangle(x,y,shot.Width,shot.Height),0,0,shot.Width,shot.Height,GraphicsUnit.Pixel,opacity);
        }
    }
    void OptionsFilm(){
        const int width=1440,height=810,fps=24,foot=778;
        const string args="-hide_banner -loglevel error -y -f rawvideo -pix_fmt bgra -s 1440x810 -r 24 -i pipe:0 -an -c:v libx264 -threads 4 -pix_fmt yuv420p -crf 15 -movflags +faststart options-preview.mp4";
        var start=new ProcessStartInfo(Environment.GetEnvironmentVariable("RENDER_FFMPEG"),args){
            UseShellExecute=false,RedirectStandardInput=true,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden
        };
        int oldSize=pref.Percent,oldVolume=pref.Volume,oldPins=pref.Pinned;
        bool sound=pref.Sound;
        Point oldPin=pref.Pins[2],origin=field.Area.Location;
        var bird=WindowFor(2).Bird;
        pref.Pinned=0;pref.Volume=60;pref.Sound=true;
        ClearVoice();field.Area=new Rectangle(origin.X,origin.Y,width,foot);
        field.Auto=false;field.Quiet=true;field.H=pref.HeightAt(monitor.Bounds.Height);
        field.Pin(bird,origin.X+1070,field.Floor);bird.Set(Pose.Idle,30);bird.Dir=-1;
        Point first=new Point(1070,foot-(int)(field.H*.45));
        Point menu=Point.Empty,startSize=Point.Empty,small=Point.Empty,medium=Point.Empty;
        Point startVolume=Point.Empty,low=Point.Empty,loud=Point.Empty,pin=Point.Empty;
        Point grip=Point.Empty,lift=Point.Empty;
        Bitmap sheet=null;
        var raw=new byte[width*height*4];
        double finalX=0,finalY=0;
        try{
            using(var bg=QuickBackdrop())
            using(var encoder=Process.Start(start))
            using(var frame=new Bitmap(width,height,PixelFormat.Format32bppArgb)){
                for(int k=0;k<fps*9;k++){
                    controlledTime=k/(double)fps;
                    if(k==17){
                        Platform.TestPosition=new Point(origin.X+first.X,origin.Y+first.Y);
                        WindowFor(2).TestRightRelease();
                        QuietCheck.Need(quick!=null,"options popup");
                        sheet=new Bitmap(quick.Width,quick.Height,PixelFormat.Format32bppArgb);
                        menu=quick.FilmPoint(origin,0,0);
                        startSize=quick.FilmKnob(origin,true,pref.Percent);
                        small=quick.FilmKnob(origin,true,121);medium=quick.FilmKnob(origin,true,273);
                        startVolume=quick.FilmKnob(origin,false,pref.Volume);
                        low=quick.FilmKnob(origin,false,22);loud=quick.FilmKnob(origin,false,82);
                        pin=quick.FilmPoint(origin,243,88);
                    }
                    Point hand=k<26?OptionPath(new Point(1458,710),first,k,0,14,33)
                        :k<43?OptionPath(first,startSize,k,26,41,31)
                        :k<65?OptionPath(startSize,small,k,44,63)
                        :k<84?OptionPath(small,medium,k,65,81)
                        :k<94?OptionPath(medium,startVolume,k,84,92)
                        :k<105?OptionPath(startVolume,low,k,94,104)
                        :k<119?OptionPath(low,loud,k,105,116)
                        :k<135?OptionPath(loud,pin,k,119,131,5)
                        :k<154?OptionPath(pin,grip,k,136,151,34)
                        :k<183?OptionPath(grip,lift,k,154,179,20)
                        :OptionPath(lift,new Point(1144,619),k,184,201,0);
                    Point at=new Point(origin.X+hand.X,origin.Y+hand.Y);
                    Platform.TestPosition=at;
                    if(quick!=null){
                        quick.FilmClick(at,k==43||k==94||k==132,k==83||k==117||k==134);
                        if(k==64)QuietCheck.Need(pref.Percent>=118&&pref.Percent<=124,"shrink live");
                        if(k==83)QuietCheck.Need(pref.Percent>=269&&pref.Percent<=277,"grow live");
                        if(k==117)QuietCheck.Need(pref.Sound&&Math.Abs(pref.Volume-82)<=1,"volume live");
                    }
                    if(k==134){
                        QuietCheck.Need(quick==null&&Floating&&field.Birds.Count==1,"pin by menu");
                        bird=WindowFor(2).Bird;bird.Dir=-1;
                        grip=new Point((int)Math.Round(bird.X-origin.X),(int)Math.Round(bird.Y-origin.Y-field.H*.46));
                        lift=new Point(890,492-(int)Math.Round(field.H*.46));
                    }
                    if(k==153){
                        WindowFor(2).GetIt(at);
                        QuietCheck.Need(field.Held==bird,"lift from taskbar");
                    }
                    if(field.Held!=null)field.Move(at.X,at.Y,1d/fps);
                    if(k==180){
                        WindowFor(2).PutIt(at);finalX=bird.X;finalY=bird.Y;
                        QuietCheck.Need(field.Held==null&&Math.Abs(finalY-origin.Y-492)<2,"release above taskbar");
                    }
                    if(quick==null)field.Step(1d/fps,noWindows);
                    if(k>180)QuietCheck.Need(bird.X==finalX&&bird.Y==finalY,"floating feet moved");
                    using(var dc=Graphics.FromImage(frame)){
                        dc.SmoothingMode=SmoothingMode.AntiAlias;
                        dc.DrawImageUnscaled(bg,0,0);
                        var pose=Actors.PoseAt(bird,field.H);
                        if(field.Floating&&bird.Y<field.Floor)pose.Grounded=false;
                        Actors.Paint(dc,pose,(float)(bird.X-origin.X),(float)(bird.Y-origin.Y),field.H);
                        if(quick!=null){quick.FilmPaint(sheet);DrawOptions(dc,sheet,menu,k);}
                        int click=k<43?15:k<94?43:k<132?94:k<153?132:k<180?153:180;
                        QuickHand(dc,155+k-click,hand.X,hand.Y);
                    }
                    var data=frame.LockBits(new Rectangle(0,0,width,height),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
                    try{Marshal.Copy(data.Scan0,raw,0,raw.Length);}finally{frame.UnlockBits(data);}
                    encoder.StandardInput.BaseStream.Write(raw,0,raw.Length);
                }
                encoder.StandardInput.Close();encoder.WaitForExit();
                QuietCheck.Need(encoder.ExitCode==0,"options encode");
                Console.WriteLine("Options preview 216 frames, size {0}%, volume {1}%, hovered at {2:0},{3:0}",pref.Percent,pref.Volume,finalX-origin.X,finalY-origin.Y);
            }
        }finally{
            if(sheet!=null)sheet.Dispose();
            CloseQuick();Platform.TestPosition=null;controlledTime=-1;
            pref.Percent=oldSize;pref.Volume=oldVolume;pref.Sound=sound;pref.Pinned=oldPins;pref.Pins[2]=oldPin;
            Mode(false);Play(true);ClearVoice();
        }
    }
}
#endif
