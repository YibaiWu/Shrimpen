#if PANEL_TEST
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

internal sealed partial class PerchHost {
    const int DiaryWidth=578,DiaryHeight=280,DiaryMargin=30;

    // The illustration and the support rail share the same pixel coordinates.
    // New snapshots let World.Ground compare each position with the previous one.
    static Rail DiaryRail(double frame){
        double slow=QEase((frame-70)/44.0),fast=QEase((frame-124)/10.0);
        int x=(int)Math.Round(423+303*slow-652*fast);
        int y=(int)Math.Round(364-54*slow-12*Math.Sin(Math.PI*slow)
                               +29*fast-17*Math.Sin(Math.PI*fast));
        return new Rail{
            Id=new IntPtr(17),Left=x,Top=y,Right=x+DiaryWidth,Bottom=y+DiaryHeight,
            Spans=new List<Rectangle>{new Rectangle(x+10,y,DiaryWidth-20,1)}
        };
    }

    static Bitmap DiaryIllustration(){
        const int w=DiaryWidth,h=DiaryHeight,m=DiaryMargin;
        var page=new Bitmap(w+2*m,h+2*m,PixelFormat.Format32bppPArgb);
        using(var g=Graphics.FromImage(page))
        using(var chrome=new SolidBrush(Color.FromArgb(235,234,244)))
        using(var tab=new SolidBrush(Color.FromArgb(249,249,252)))
        using(var ink=new SolidBrush(Color.FromArgb(36,34,45)))
        using(var smallInk=new SolidBrush(Color.FromArgb(73,72,85)))
        using(var blue=new SolidBrush(Color.FromArgb(40,136,205)))
        using(var line=new Pen(Color.FromArgb(221,221,228)))
        using(var pen=new Pen(ink,1.15f))
        using(var small=new Font("Microsoft YaHei UI",13,GraphicsUnit.Pixel))
        using(var face=new Font("Microsoft YaHei UI",15,GraphicsUnit.Pixel))
        using(var text=new Font("Microsoft YaHei UI",21,GraphicsUnit.Pixel))
        using(var outline=QuickShape(new RectangleF(.5f,.5f,w-1,h-1),19)){
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            g.TranslateTransform(m,m);
            for(int i=20;i>=1;i--){
                using(var shape=QuickShape(new RectangleF(-i,8-i,w+2*i,h+2*i),20+2*i))
                using(var shadow=new SolidBrush(Color.FromArgb(2+(20-i)/3,25,7,40)))
                    g.FillPath(shadow,shape);
            }
            g.FillPath(chrome,outline);
            var state=g.Save();
            g.SetClip(outline);
            using(var shape=QuickShape(new RectangleF(12,7,237,45),14))g.FillPath(tab,shape);
            g.FillRectangle(tab,0,40,w,h-40);
            g.FillRectangle(Brushes.White,0,76,w,h-107);
            g.DrawLine(line,0,75,w,75);g.DrawLine(line,0,h-31,w,h-31);
            g.FillRectangle(blue,25,16,14,17);
            g.FillRectangle(Brushes.LightCyan,27,19,10,12);
            for(int i=0;i<3;i++)g.DrawLine(Pens.SteelBlue,28,21+i*3,36,21+i*3);
            g.DrawString("虾鸡观察日记.txt",face,ink,47,13);
            g.DrawLine(pen,224,20,232,28);g.DrawLine(pen,224,28,232,20);
            g.DrawLine(pen,264,24,276,24);g.DrawLine(pen,270,18,270,30);
            g.DrawLine(pen,w-115,21,w-105,21);
            g.DrawRectangle(pen,w-71,16,10,10);
            g.DrawLine(pen,w-27,16,w-17,26);g.DrawLine(pen,w-27,26,w-17,16);
            g.DrawString("文件",face,ink,13,47);
            g.DrawString("编辑",face,ink,72,47);
            g.DrawString("查看",face,ink,131,47);
            g.DrawEllipse(pen,w-32,51,13,13);
            g.DrawEllipse(pen,w-28,55,5,5);
            for(int i=0;i<8;i++){
                float x=(float)Math.Cos(i*Math.PI/4),y=(float)Math.Sin(i*Math.PI/4);
                g.DrawLine(pen,w-25.5f+x*6.5f,57.5f+y*6.5f,w-25.5f+x*9,57.5f+y*9);
            }
            g.DrawString("今天的日记才写了两行，",text,ink,21,97);
            g.DrawString("窗沿上就多了一双小爪子。",text,ink,21,134);
            g.DrawString("第 2 行，第 13 列",small,smallInk,17,h-25);
            g.DrawString("100%",small,smallInk,300,h-25);
            g.DrawString("Windows (CRLF)",small,smallInk,374,h-25);
            g.DrawString("UTF-8",small,smallInk,513,h-25);
            g.DrawLine(line,356,h-23,356,h-8);g.DrawLine(line,494,h-23,494,h-8);
            g.Restore(state);
            using(var edge=new Pen(Color.FromArgb(84,43,31,55)))g.DrawPath(edge,outline);
        }
        return page;
    }

    static void DiaryPointer(Graphics g,int frame,Rail rail){
        if(frame<49||frame>159)return;
        double approach=QEase((frame-49)/18.0),leave=QEase((frame-137)/22.0);
        float x=(float)(rail.Left+377+674*(1-approach)-511*leave);
        float y=(float)(rail.Top+22+221*(1-approach)-62*Math.Sin(approach*Math.PI)
                        +232*leave-41*Math.Sin(leave*Math.PI));
        // QuickHand's press pulse falls on its local frame 155.
        QuickHand(g,frame-70+155,x,y);
    }

    void WindowFilm(){
        const int width=1440,height=810,fps=24,frames=fps*8,substeps=5,foot=778;
        const string args="-hide_banner -loglevel error -y -f rawvideo -pix_fmt bgra -s 1440x810 -r 24 -i pipe:0 -an -c:v libx264 -threads 4 -pix_fmt yuv420p -crf 15 -movflags +faststart window-preview.mp4";
        var options=new ProcessStartInfo(Environment.GetEnvironmentVariable("RENDER_FFMPEG"),args){
            UseShellExecute=false,RedirectStandardInput=true,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden
        };
        // All positions are local to the video. No screen, cursor or HWND is read.
        var world=new World(new Rectangle(0,0,width,foot),176,187){Auto=false,Quiet=true};
        var bird=world.Add(0,197);
        world.Stride(bird,345,238);
        var rail=DiaryRail(0);
        double relative=0,afterLanding=0;
        int perchedAt=-1,slippedAt=-1,landedAt=-1;
        byte[] raw=new byte[width*height*4];
        using(var bg=QuickBackdrop())
        using(var note=DiaryIllustration())
        using(var frame=new Bitmap(width,height,PixelFormat.Format32bppArgb))
        using(var encoder=Process.Start(options)){
            for(int k=0;k<frames;k++){
                if(k==20)QuietCheck.Need(world.Jump(bird,rail,rail.Left+329),"diary launch");
                if(k==49){
                    QuietCheck.Need(bird.On==rail.Id,"diary perch");
                    relative=bird.X-rail.Left;
                    bird.Set(Pose.Peer,1.26);
                }
                if(k==150){
                    QuietCheck.Need(landedAt>0&&bird.Grounded&&bird.Y==foot,"diary fall missed taskbar");
                    bird.Set(Pose.Shake,.48);
                }
                if(k==163)world.Stride(bird,1230,237);
                if(k>0)for(int j=1;j<=substeps;j++){
                    rail=DiaryRail(k-1+j/(double)substeps);
                    world.Step(1d/(fps*substeps),new List<Rail>{rail});
                }
                if(perchedAt<0&&bird.On==rail.Id)perchedAt=k;
                if(k>=70&&k<=124)
                    QuietCheck.Need(bird.On==rail.Id&&bird.Y==rail.Top&&Math.Abs(bird.X-rail.Left-relative)<.01,"drift on gentle move");
                if(slippedAt<0&&world.Slips>0)slippedAt=k;
                if(slippedAt>0&&landedAt<0&&bird.Grounded&&bird.Y==foot){
                    landedAt=k;afterLanding=bird.X;
                }
                using(var g=Graphics.FromImage(frame)){
                    g.SmoothingMode=SmoothingMode.AntiAlias;
                    g.DrawImageUnscaled(bg,0,0);
                    g.DrawImageUnscaled(note,rail.Left-DiaryMargin,rail.Top-DiaryMargin);
                    Actors.Paint(g,bird,(float)bird.X,(float)bird.Y,world.H);
                    DiaryPointer(g,k,rail);
                }
                var pixels=frame.LockBits(new Rectangle(0,0,width,height),ImageLockMode.ReadOnly,frame.PixelFormat);
                try{Marshal.Copy(pixels.Scan0,raw,0,raw.Length);}finally{frame.UnlockBits(pixels);}
                encoder.StandardInput.BaseStream.Write(raw,0,raw.Length);
            }
            encoder.StandardInput.Close();encoder.WaitForExit();
            QuietCheck.Need(encoder.ExitCode==0&&world.Leaps==1&&world.Slips==1&&world.Landings==2
                &&bird.Y==foot&&bird.X>afterLanding+180,"window film sequence");
        }
        Console.WriteLine("Window preview 192 frames: perch {0}, slow 70-114, slip {1}, land {2}, walk 163",perchedAt,slippedAt,landedAt);
    }
}
#endif
