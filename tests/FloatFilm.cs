#if PANEL_TEST
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.Windows.Forms;
using System.IO;

internal sealed partial class PerchHost {
    sealed partial class PanelWindow {
        public Point FilmButton(string id){
            Hit h=hits.Find(delegate(Hit item){return item.Id==id;});
            QuietCheck.Need(h!=null,"no film target "+id);
            var r=h.Box;
            return new Point(28+(int)Math.Round((r.X+r.Width*.5)*scale),21+(int)Math.Round((r.Y+r.Height*.5)*scale));
        }
        public void FilmCursor(Point pt,bool active){
            hot=active&&!carrying&&app.field.Held==null?At(new Point(pt.X-28,pt.Y-21)):"";
            receiveHint=active&&app.field.Held!=null&&!carrying&&ClientRectangle.Contains(pt.X-28,pt.Y-21);
        }
    }
    static Point HandPath(Point from,Point to,int frame,int first,int last,double lift){
        double t=World.Clip((frame-first)/(double)(last-first),0,1);
        t=t*t*(3-2*t);
        return new Point((int)Math.Round(from.X+(to.X-from.X)*t),
            (int)Math.Round(from.Y+(to.Y-from.Y)*t-lift*Math.Sin(t*Math.PI)));
    }
    static void WriteFloatTrack(int[] mix){
        using(var bw=new BinaryWriter(File.Create("float.wav"))){
            bw.Write(0x46464952);bw.Write(mix.Length*2+36);bw.Write(0x45564157);
            bw.Write(0x20746d66);bw.Write(16);bw.Write((short)1);bw.Write((short)1);
            bw.Write(22050);bw.Write(44100);bw.Write((short)2);bw.Write((short)16);
            bw.Write(0x61746164);bw.Write(mix.Length*2);
            foreach(int s in mix)bw.Write((short)Math.Max(-32768,Math.Min(32767,s)));
        }
    }
    void FloatFilm(){
        const int fps=24,seconds=13,width=1440,height=810;
        const string command="-hide_banner -loglevel error -y -f rawvideo -pix_fmt bgra -s 1440x810 -r 24 -i pipe:0 -an -c:v libx264 -threads 4 -pix_fmt yuv420p -crf 15 -movflags +faststart float-preview.mp4";
        var options=new ProcessStartInfo(Environment.GetEnvironmentVariable("RENDER_FFMPEG"),command){
            UseShellExecute=false,RedirectStandardInput=true,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden
        };
        var origin=field.Area.Location;
        field.Area=new Rectangle(origin.X,origin.Y,width,778);
        panel.Location=new Point(origin.X+28,origin.Y+21);
        pref.Pinned=0;pref.FloatPass=false;pref.Chatter=pref.Sound=true;
        ClearVoice();
        var diamond=WindowFor(6).Bird;
        field.Pin(diamond,origin.X+1309,field.Floor);diamond.Dir=-1;
        panel.Tap("bird6");panel.Refresh();
        Point mode=panel.FilmButton("float"),choice=panel.FilmButton("bird10");
        Point photo=new Point(331,321),release=new Point(1309,247);
        Point park=new Point(1391,439),from=new Point(444,744);
        PointF dropped=PointF.Empty;
        lastCall=-100;int[] mix=new int[22050*seconds];
        int sample=0,sounds=0;
        demoClip=delegate(int id,int rate){
            byte[] clip=reader.Wave(id,rate);
            int count=(clip.Length-44)/2;
            ++sounds;
            for(int j=0;sample+j<mix.Length;j++){
                double at=j*(rate/22050d);
                int n=(int)at;
                if(n>=count)break;
                int a=BitConverter.ToInt16(clip,44+2*n);
                int b=n+1<count?BitConverter.ToInt16(clip,46+2*n):0;
                mix[sample+j]+=(int)Math.Round(a+(b-a)*(at-n));
            }
        };
        byte[] raw=new byte[width*height*4];
        try{
            using(var encoder=Process.Start(options))
            using(var img=new Bitmap(panel.Width,panel.Height,PixelFormat.Format32bppArgb))
            using(var frame=new Bitmap(width,height,PixelFormat.Format32bppArgb))
            using(var backdrop=new LinearGradientBrush(new Point(1040,0),new Point(1440,height),
                Color.FromArgb(43,66,80),Color.FromArgb(72,101,107)))
            using(var taskbar=new SolidBrush(Color.FromArgb(35,53,63)))
            using(var edge=new Pen(Color.FromArgb(58,213,231,237))){
                for(int k=0;k<seconds*fps;k++){
                    double t=k/(double)fps;
                    panel.TimeAt(t);
                    sample=k*22050/fps;
                    bool mouse=k<139||k>=221&&k<298;
                    Point hand=k<27?HandPath(from,mode,k,2,14,5)
                        :k<62?HandPath(mode,choice,k,27,45,49)
                        :k<83?HandPath(choice,photo,k,62,80,33)
                        :k<121?HandPath(photo,release,k,83,118,63)
                        :k<221?HandPath(release,park,k,121,137,0)
                        :k<241?HandPath(park,release,k,221,237,5)
                        :k<280?HandPath(release,photo,k,241,277,91)
                        :HandPath(photo,new Point(443,482),k,280,296,0);
                    Point screenPoint=new Point(origin.X+hand.X,origin.Y+hand.Y);
                    Platform.TestPosition=screenPoint;
                    if(k==16){
                        panel.Tap("float");
                        QuietCheck.Need(field.Floating&&field.Birds.Count==1,"floating mode not entered");
                        diamond=WindowFor(6).Bird;
                    }
                    if(k==47)panel.Tap("bird10");
                    if(k==82){
                        QuietCheck.Need(panel.AlbumId==10&&field.Birds.Count==1&&field.Birds[0]==diamond,"browsing replaced the desktop bird");
                        panel.Grab(202,200,new Point(screenPoint.X+11,screenPoint.Y),false);
                    }
                    if(k==239)WindowFor(10).GetIt(screenPoint);
                    if(field.Held!=null)field.Move(screenPoint.X,screenPoint.Y,1d/fps);
                    if(k==119){
                        panel.FinishDrop(screenPoint);
                        var b=WindowFor(10).Bird;
                        QuietCheck.Need(field.Birds.Contains(b)&&field.Held==null,"floating drop");
                        dropped=new PointF((float)b.X,(float)b.Y);
                    }
                    if(k==278){
                        WindowFor(10).PutIt(screenPoint);
                        QuietCheck.Need(field.Birds.Count==1&&field.Birds[0]==diamond&&Inside(WindowFor(10).Bird),"return to journal");
                    }
                    if(k>=147&&k<=167&&(k-147)%5==0)Enqueue("HELLO"[(k-147)/5],t);
                    if(k==193)Enqueue(' ',t);
                    if(k==216)Enqueue('\r',t);
                    Pump(t);
                    field.Step(1d/fps,noWindows);
                    if(k>119&&k<239){
                        var b=WindowFor(10).Bird;
                        QuietCheck.Need(Math.Abs(b.X-dropped.X)<.01&&Math.Abs(b.Y-dropped.Y)<.01,"float drift while speaking");
                    }
                    panel.FilmCursor(hand,mouse);
                    panel.DrawToBitmap(img,panel.ClientRectangle);
                    using(var dc=Graphics.FromImage(frame)){
                        dc.SmoothingMode=SmoothingMode.AntiAlias;
                        dc.FillRectangle(backdrop,0,0,width,height);
                        dc.FillRectangle(taskbar,0,778,width,32);dc.DrawLine(edge,0,778,width,778);
                        dc.DrawImageUnscaled(img,28,21);
                        Chick speaker=null;
                        foreach(var b in field.Birds){
                            var pose=Actors.PoseAt(b,field.H);
                            if(field.Floating&&b.Y<field.Floor)pose.Grounded=false;
                            Actors.Paint(dc,pose,(float)(b.X-origin.X),(float)(b.Y-origin.Y),field.H);
                            if(b.Id==voiceId)speaker=b;
                        }
                        if(speaker!=null&&air!=null&&air.Alive(t)){
                            air.PaintTrail(dc,t,(float)(speaker.X-origin.X),(float)(speaker.Y-origin.Y-field.H*1.14-3),.90f);
                        }
                        if(mouse)Cursors.Hand.Draw(dc,new Rectangle(hand.X-10,hand.Y-8,35,35));
                    }
                    var bits=frame.LockBits(new Rectangle(0,0,width,height),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
                    try{System.Runtime.InteropServices.Marshal.Copy(bits.Scan0,raw,0,raw.Length);}
                    finally{frame.UnlockBits(bits);}
                    encoder.StandardInput.BaseStream.Write(raw,0,raw.Length);
                }
                encoder.StandardInput.Close();encoder.WaitForExit();
                QuietCheck.Need(encoder.ExitCode==0,"floating demo encode");
            }
            QuietCheck.Need(sounds>0,"silent floating demo");
            WriteFloatTrack(mix);
            Console.WriteLine("Floating film: 13 seconds, 312 frames, {0} local calls, stable anchors, return verified",sounds);
        }finally{
            demoClip=null;panel.TimeAt(-1);Platform.TestPosition=null;ClearVoice();
        }
    }
}
#endif
