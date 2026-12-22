#if PANEL_TEST
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal sealed partial class PerchHost {
    sealed partial class PanelWindow {
        public void TitleFrame(Graphics dc,int k){
            g=dc;
            g.Clear(Hex(0x203943));
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            Badge("logo",443,163,113,-9+(float)(5*Math.Sin(k*.19)));
            TextAt("虾鸡观察簿",518,85,563,146,95,Hex(0xFFF1D2),Face.Title,0);
            Tracks(1027,170,28,1.5f,gold);Tracks(1061,146,40,1.02f,gold);
            TextAt("从照片里抓一只虾鸡，放在桌面上养。",150,243,1140,64,34,Hex(0xC5E5DE),Face.UI);
            using(var pen=new Pen(Color.FromArgb(89,aqua),2)){g.DrawLine(pen,100,676,1340,676);}
            int[] ids={6,3,0,10,11};
            for(int i=0;i<5;i++){
                int height=i==2?290:Math.Abs(i-2)==1?234:187;
                double delay=Math.Abs(2-i)*.14;
                double sec=k/24d-delay,phase=sec*1.87;
                var b=new Chick(ids[i]){Dir=i<3?1:-1};
                int near=i==2?0:i<2?-1:1;
                float x=720+243*(i-2)+(float)(near*(72+Math.Abs(i-2)*15)*(1-QEase(sec/.94)));
                if(sec<.9&&i!=2){b.Set(Pose.Pace,1);b.Vx=b.Dir*height;b.Phase=phase-Math.Floor(phase);}
                else if(sec>1.8&&i==2){b.Set(Pose.Shake,.84);b.Age=sec-1.8;}
                else {b.Set(Pose.Peer,1.25);b.Age=Math.Max(0,i==2?sec:sec-.9);}
                Actors.Paint(g,b,x,675,height);
            }
            for(int i=0;i<12;i++){
                int x=505+i*39;
                Oval(x,741,3.4f,3.4f,Hex(0x5D8080));
                if(k>=i*4)Oval(x,741,4.7f,4.7f,gold);
            }
        }
        public void DemoBoard(Graphics dc,string typed){
            g=dc;var s=g.Save();g.TranslateTransform(40,252);g.ScaleTransform(2.05f,2.05f);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            Box(14,18,348,201,16,Color.FromArgb(60,24,17,32));
            Box(14,13,348,198,15,Hex(0xE8BE86),cocoa,1.5f);
            Box(14,8,348,196,15,Hex(0xFFF2DA),cocoa,1.4f);
            Badge("talk",42,35,25,-7);
            TextAt(typed,65,17,268,34,22,blue,Face.Number,0,true);
            Dash(36,57,301);
            g.TranslateTransform(-380,-70);
            string[] rows={"QWERTYUIOP","ASDFGHJKL","ZXCVBNM"};
            for(int i=0;i<3;i++)for(int j=0;j<rows[i].Length;j++){
                char ch=rows[i][j];
                DrawKey(ch,ch.ToString(),568-(rows[i].Length-1)*15+j*30,151+i*30,26);
            }
            DrawKey(' ',"空格",527,242,119);DrawKey('\r',"回车",630,242,75);
            g.Restore(s);
        }
    }
    void IntroFilm(){
        const int rate=24;
        string args="-hide_banner -loglevel error -y -f rawvideo -pix_fmt bgra -s 1440x810 -r 24 -i pipe:0 -an -c:v libx264 -threads 4 -pix_fmt yuv420p -crf 14 -movflags +faststart intro-preview.mp4";
        var start=new ProcessStartInfo(Environment.GetEnvironmentVariable("RENDER_FFMPEG"),args){
            UseShellExecute=false,RedirectStandardInput=true,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden
        };
        pref.Bird=2;pref.Percent=400;pref.Chatter=pref.Sound=true;pref.Volume=62;pref.Full=false;
        Mode(false);Play(true);TestOpen(1.5f);
        var bird=pets[0].Bird;
        field.H=327;field.Pin(bird,field.Area.Left+1095,field.Floor);bird.Dir=-1;bird.Set(Pose.Idle,13);
        int sample=0,sounds=0;var mix=new int[22050*9];
        lastCall=-99;ClearVoice();
        demoClip=delegate(int id,int freq){
            byte[] clip=reader.Wave(id,freq);
            int count=(clip.Length-44)/2;
            sounds++;
            for(int j=0;sample+j<mix.Length;j++){
                double at=j*(freq/22050d);int n=(int)at;
                if(n>=count)break;
                int a=BitConverter.ToInt16(clip,44+2*n),b=n+1<count?BitConverter.ToInt16(clip,46+2*n):0;
                mix[sample+j]+=(int)Math.Round(a+(b-a)*(at-n));
            }
        };
        var raw=new byte[1440*810*4];
        int[] marks={24,30,36,42,48,80,108,114,120,126,132,162,180};
        const string input="HELLO XIAJI\r ";
        string printed="";
        using(var bg=QuickBackdrop())
        using(var film=new Bitmap(1440,810,PixelFormat.Format32bppArgb))
        using(var pipe=Process.Start(start)){
            for(int k=-72;k<9*rate;k++){
                using(var g=Graphics.FromImage(film)){
                    if(k<0)panel.TitleFrame(g,k+72);
                    else{
                        controlledTime=k/(double)rate;panel.TimeAt(Now);sample=k*22050/rate;
                        int idx=Array.IndexOf(marks,k);
                        if(idx>=0){
                            char ch=input[idx];
                            if(ch>='A'&&ch<='Z')printed+=ch;else if(ch==' '&&idx==5)printed+=" ";
                            int before=sounds;
                            panel.TestKey((Keys)(int)ch);
                            if(ch==' '||ch=='\r')QuietCheck.Need(sounds==before+1&&air.CallAt(Now)!=null,"missed key call in film");
                            else QuietCheck.Need(air.LabelAt(air.Count-1,Now)==ch.ToString(),"wrong keycap in film");
                        }
                        Pump(Now);field.Step(1.0/rate,noWindows);
                        g.DrawImageUnscaled(bg,0,0);g.SmoothingMode=SmoothingMode.AntiAlias;
                        panel.DemoBoard(g,printed+(k%24<12?"|":""));
                        Actors.Paint(g,bird,1100,775,327);
                        air.PaintTrail(g,Now,1100,393,1.93f);
                    }
                }
                var b=film.LockBits(new Rectangle(0,0,1440,810),ImageLockMode.ReadOnly,film.PixelFormat);
                try{Marshal.Copy(b.Scan0,raw,0,raw.Length);}finally{film.UnlockBits(b);}
                pipe.StandardInput.BaseStream.Write(raw,0,raw.Length);
            }
            pipe.StandardInput.Close();pipe.WaitForExit();
            QuietCheck.Need(pipe.ExitCode==0&&sounds>=4,"intro encoding");
        }
        demoClip=null;controlledTime=-1;ClearVoice();panel.Close();
        QuickSoundFile(mix);
        System.IO.File.Copy("quick.wav","keys.wav",true);
        Console.WriteLine("Three-second title, 9-second key demo, {0} real app audio events",sounds);
    }
}
#endif
