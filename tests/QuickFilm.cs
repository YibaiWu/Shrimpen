#if PANEL_TEST
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

internal sealed partial class PerchHost {
    // A generated desktop backdrop and cursor; no desktop capture or input events.
    static double QEase(double p){p=Math.Min(1,Math.Max(0,p));return p*p*(3-2*p);}
    static byte QChannel(double v){return (byte)Math.Max(0,Math.Min(255,v));}
    static Bitmap QuickBackdrop(){
        var b=new Bitmap(1440,810,PixelFormat.Format32bppArgb);
        var bytes=new byte[b.Width*b.Height*4];
        var random=new Random(703);
        for(int x=0;x<b.Width;x++){
            double u=x/1440d;
            double fold=.48+.28*Math.Cos(3.79*u+.07)-.08*u;
            double ribbon=.29+.35*Math.Cos(3.13*u-.12)+.11*Math.Sin(5.3*u);
            double back=.77+.15*Math.Cos(5.32*u+.02);
            for(int y=0;y<778;y++){
                double v=y/778d;
                double d=v-fold,inner=v-ribbon,a=v-back;
                double paper=Math.Exp(-Math.Abs(d)*6);
                double lip=Math.Exp(-Math.Abs(d)*58);
                double blush=Math.Exp(-Math.Abs(inner)*4.1);
                double arch=Math.Exp(-Math.Abs(a)*8.7);
                double under=QEase(.5+27*d),dark=QEase(.5+12*inner);
                double finish=QEase(.5+22*a);
                double grain=(random.NextDouble()+random.NextDouble()-1)*2.1;
                double shade=grain+17*lip+15*arch-20*dark;
                int i=4*(y*b.Width+x);
                bytes[i]=QChannel(83+49*u+44*under+9*paper-34*v-35*finish+shade);
                bytes[i+1]=QChannel(29+16*u+8*under+41*paper+24*blush-23*v-11*finish+shade);
                bytes[i+2]=QChannel(212-105*u+63*paper+34*blush-35*under-48*v-33*finish+shade);
                bytes[i+3]=255;
            }
        }
        var data=b.LockBits(new Rectangle(0,0,b.Width,b.Height),ImageLockMode.WriteOnly,b.PixelFormat);
        try{Marshal.Copy(bytes,0,data.Scan0,bytes.Length);}finally{b.UnlockBits(data);}
        using(var g=Graphics.FromImage(b))
        using(var taskbar=new SolidBrush(Color.FromArgb(28,23,38)))
        using(var blue=new SolidBrush(Color.FromArgb(94,182,252)))
        using(var amber=new SolidBrush(Color.FromArgb(254,210,94)))
        using(var aqua=new SolidBrush(Color.FromArgb(81,204,194)))
        using(var white=new Pen(Color.FromArgb(223,222,237),1.55f){StartCap=LineCap.Round,EndCap=LineCap.Round})
        using(var clock=new Font("Segoe UI",12,GraphicsUnit.Pixel)){
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.FillRectangle(taskbar,0,778,1440,32);
            g.DrawLine(Pens.DimGray,0,778,1440,778);
            for(int i=0;i<4;i++)g.FillRectangle(blue,651+i%2*9,786+i/2*9,8,8);
            g.DrawEllipse(white,682,786,12,12);g.DrawLine(white,693,797,698,802);
            g.FillRectangle(Brushes.DarkOrange,715,787,8,4);
            g.FillRectangle(amber,715,789,18,12);g.DrawLine(Pens.BurlyWood,715,792,733,792);
            g.FillEllipse(aqua,748,785,18,18);g.FillEllipse(blue,751,790,15,13);
            g.FillEllipse(taskbar,753,790,8,8);
            g.DrawRectangle(white,783,787,17,14);
            g.DrawLines(white,new[]{new Point(787,791),new Point(790,794),new Point(787,797)});
            g.DrawLine(white,792,797,796,797);
            g.DrawLines(white,new[]{new Point(1302,796),new Point(1307,791),new Point(1312,796)});
            for(int i=0;i<3;i++)g.DrawArc(white,1329+3*i,788+3*i,18-6*i,18-6*i,225,90);
            g.FillEllipse(Brushes.WhiteSmoke,1337,798,2,2);
            g.FillPolygon(Brushes.WhiteSmoke,new[]{new Point(1356,792),new Point(1359,792),new Point(1363,788),
              new Point(1363,800),new Point(1359,796),new Point(1356,796)});
            g.DrawArc(white,1358,789,12,10,-50,100);
            g.DrawString("16:25",clock,Brushes.WhiteSmoke,1383,786);
        }
        return b;
    }
    static void QuickHand(Graphics g,int frame,float x,float y){
        var state=g.Save();
        g.TranslateTransform(x,y);
        double p=(frame-155)/14d;
        if(p>=0&&p<1){
            float r=(float)(6+34*QEase(p));
            using(var pen=new Pen(Color.FromArgb((int)(225*(1-p)),255,248,225),2.3f))
                g.DrawEllipse(pen,-r,-r,2*r,2*r);
        }
        if(frame==155||frame==156)g.ScaleTransform(.87f,.87f);
        var pointer=new[]{new Point(0,0),new Point(1,26),new Point(7,20),new Point(12,31),
            new Point(17,29),new Point(12,18),new Point(22,18)};
        using(var shade=new SolidBrush(Color.FromArgb(83,18,9,34)))
        using(var outline=new Pen(Color.FromArgb(35,23,36),1.7f){LineJoin=LineJoin.Round}){
            g.TranslateTransform(1.2f,2.2f);g.FillPolygon(shade,pointer);
            g.TranslateTransform(-1.2f,-2.2f);g.FillPolygon(Brushes.White,pointer);g.DrawPolygon(outline,pointer);
        }
        g.Restore(state);
    }
    static GraphicsPath QuickShape(RectangleF box,float r){
        var path=new GraphicsPath();
        path.AddArc(box.Left,box.Top,r,r,180,90);path.AddArc(box.Right-r,box.Top,r,r,270,90);
        path.AddArc(box.Right-r,box.Bottom-r,r,r,0,90);path.AddArc(box.Left,box.Bottom-r,r,r,90,90);
        path.CloseFigure();return path;
    }
    static void PaintQuickMenu(Graphics g,Bitmap shot,int frame){
        double q=QEase((frame-157)/5d);
        if(q<=0)return;
        int x=862-shot.Width,y=752-shot.Height+(int)Math.Round(9*(1-q));
        for(int i=1;i<16;i++){
            using(var path=QuickShape(new RectangleF(x-i,y-i+6,shot.Width+2*i,shot.Height+2*i),34+2*i))
            using(var shadow=new SolidBrush(Color.FromArgb((int)(q*(16-i)*.84),30,6,42)))
                g.FillPath(shadow,path);
        }
        if(q>=1)g.DrawImageUnscaled(shot,x,y);
        else using(var ia=new ImageAttributes()){
            ia.SetColorMatrix(new ColorMatrix{Matrix33=(float)q});
            g.DrawImage(shot,new Rectangle(x,y,shot.Width,shot.Height),0,0,shot.Width,shot.Height,GraphicsUnit.Pixel,ia);
        }
    }
    static void QuickSoundFile(int[] mix){
        using(var bw=new BinaryWriter(File.Create("quick.wav"))){
            bw.Write(0x46464952);bw.Write(mix.Length*2+36);bw.Write(0x45564157);bw.Write(0x20746d66);
            bw.Write(16);bw.Write((short)1);bw.Write((short)1);bw.Write(22050);bw.Write(44100);
            bw.Write((short)2);bw.Write((short)16);bw.Write(0x61746164);bw.Write(mix.Length*2);
            foreach(int v in mix)bw.Write((short)Math.Max(-32768,Math.Min(32767,v)));
        }
    }
    static void CallSheet(Graphics g,double time){
        g.Clear(Color.FromArgb(34,57,67));
        g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        using(var title=new Font("Microsoft YaHei UI",34,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var face=new Font("Microsoft YaHei UI",22,FontStyle.Bold,GraphicsUnit.Pixel))
        
        using(var cream=new SolidBrush(Color.FromArgb(255,246,218)))
        using(var amber=new SolidBrush(Color.FromArgb(255,198,103)))
        using(var rule=new Pen(Color.FromArgb(88,129,134),1))
        using(var mid=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center}){
            g.DrawString("十二只虾鸡的叫声动作",title,cream,44,34);
            g.DrawString("虾鸡观察簿",face,amber,1268,46);
            g.DrawLine(rule,46,102,1394,102);g.DrawLine(rule,46,440,1394,440);
            for(int i=0;i<12;i++){
                int x=157+225*(i%6),baseY=355+(i/6)*337;
                var b=new Chick(i);
                double delay=(i%6)*.13+(i/6)*.36,age=time-delay;
                if(age>=0&&age<.44){b.Set(Pose.Peer,.44);b.Age=age;}
                else if(age>=1.58&&age<1.96){b.Set(Pose.Shake,.38);b.Age=age-1.58;}
                else if(time>=3.26&&time<4.26){b.Set(Pose.Peer,1);b.Age=time-3.26;}
                else if(time>=4.52&&time<5.46){b.Set(Pose.Shake,.94);b.Age=time-4.52;}
                else{b.Set(Pose.Idle,10);b.Age=time;}
                Actors.Paint(g,b,x,baseY,188);
                g.DrawString(World.Names[i],face,cream,x,baseY+41,mid);
            }
        }
    }
    void QuickFilm(){
        const int fps=24,seconds=17,width=1440,height=810,foot=778,cx=1060;
        const string command="-hide_banner -loglevel error -y -f rawvideo -pix_fmt bgra -s 1440x810 -r 24 -i pipe:0 -an -c:v libx264 -threads 4 -pix_fmt yuv420p -crf 15 -movflags +faststart quick-preview.mp4";
        var options=new ProcessStartInfo(Environment.GetEnvironmentVariable("RENDER_FFMPEG"),command){
            UseShellExecute=false,RedirectStandardInput=true,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden
        };
        var origin=field.Area.Location;
        var bird=WindowFor(2).Bird;
        lastCall=-100;ClearVoice();field.Area=new Rectangle(origin.X,origin.Y,width,foot);
        field.Auto=false;field.Quiet=true;field.H=334;
        field.Pin(bird,origin.X+cx,field.Floor);bird.Set(Pose.Idle,30);bird.Dir=-1;
        var mix=new int[22050*seconds];int sample=0,sounds=0;
        demoClip=delegate(int id,int rate){
            byte[] clip=reader.Wave(id,rate);
            int count=(clip.Length-44)/2;
            ++sounds;
            for(int j=0;sample+j<mix.Length;j++){
                double at=j*(rate/22050d);int n=(int)at;
                if(n>=count)break;
                int a=BitConverter.ToInt16(clip,44+2*n),b=n+1<count?BitConverter.ToInt16(clip,46+2*n):0;
                mix[sample+j]+=(int)Math.Round(a+(b-a)*(at-n));
            }
        };
        var raw=new byte[width*height*4];
        try{
            using(var shot=new Bitmap("quick.png"))
            using(var bg=QuickBackdrop())
            using(var encoder=Process.Start(options))
            using(var frame=new Bitmap(width,height,PixelFormat.Format32bppArgb)){
                for(int k=0;k<seconds*fps;k++){
                    double t=k/(double)fps;controlledTime=t;sample=k*22050/fps;
                    field.Step(1d/fps,noWindows);
                    if(k>=28&&k<=52&&(k-28)%6==0)Enqueue("HELLO"[(k-28)/6],t);
                    if(k>=90&&k<=106&&(k-90)%4==0)Enqueue("XIAJI"[(k-90)/4],t);
                    Pump(t);
                    using(var g=Graphics.FromImage(frame)){
                        g.SmoothingMode=SmoothingMode.AntiAlias;
                        g.DrawImageUnscaled(bg,0,0);
                        Actors.Paint(g,bird,(float)(bird.X-origin.X),(float)(bird.Y-origin.Y),field.H);
                        air.PaintTrail(g,t,cx,(float)(foot-field.H*1.14-4),1.72f);
                        if(k>=158)PaintQuickMenu(g,shot,k);
                        if(k>=134){
                            double inP=QEase((k-134)/18d),outP=QEase((k-161)/16d);
                            float x=(float)(1445-395*inP-159*outP);
                            float y=(float)(704-88*inP-44*Math.Sin(Math.PI*inP)+85*outP);
                            QuickHand(g,k,x,y);
                        }
                    }
                    if(k>=11*fps)using(var g=Graphics.FromImage(frame)){
                        CallSheet(g,t-11);
                        if(k==272||k==309||k==345||k==377)PlayBird(t);
                    }
                    var bits=frame.LockBits(new Rectangle(0,0,width,height),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
                    try{Marshal.Copy(bits.Scan0,raw,0,raw.Length);}finally{frame.UnlockBits(bits);}
                    encoder.StandardInput.BaseStream.Write(raw,0,raw.Length);
                }
                encoder.StandardInput.Close();encoder.WaitForExit();
                QuietCheck.Need(encoder.ExitCode==0&&sounds>0,"quick preview encode and chirps");
            }
            QuickSoundFile(mix);
            Console.WriteLine("Quick preview: 408 frames, 400% egg tart and all 12 pets, {0} local calls, simulated desktop",sounds);
        }finally{demoClip=null;controlledTime=-1;ClearVoice();}
    }
}
#endif
