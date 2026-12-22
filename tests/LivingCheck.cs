using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.Windows.Forms;
using System.IO;

internal sealed partial class PerchSprite {
    public void GetIt(Point from){
        Platform.TestPosition=from;
        OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,Width/2,Height/2,0));
    }
    public void PutIt(Point p){
        Platform.TestPosition=p;
        world.Move(p.X,p.Y,.04);
        OnMouseUp(new MouseEventArgs(MouseButtons.Left,1,p.X-Left,p.Y-Top,0));
    }
}
internal sealed partial class PerchHost {
    sealed partial class PanelWindow{
        public void TimeAt(double t){timeOverride=t;}
        public void OnMouseAwayForTest(){hot=key="";}
        public void FinishDrop(Point p){
            Platform.TestPosition=p;OnMouseUp(new MouseEventArgs(MouseButtons.Left,1,p.X-Left,p.Y-Top,0));
        }
        public void TestKey(Keys keyCode){
            Message msg=Message.Create(Handle,0x100,(IntPtr)(int)keyCode,IntPtr.Zero);
            ProcessCmdKey(ref msg,keyCode);
        }
        public Point Centre {get{return PointToScreen(new Point((int)(200*scale),(int)(202*scale)));}}
        public void Grab(int x,int y,Point at,bool complete){
            var m=new Point((int)(scale*x),(int)(scale*y));
            Platform.TestPosition=PointToScreen(m);
            OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,m.X,m.Y,0));
            var d=PointToClient(at);Platform.TestPosition=at;
            OnMouseMove(new MouseEventArgs(MouseButtons.Left,0,d.X,d.Y,0));
            QuietCheck.Need(carrying&&app.field.Held!=null,"didn't pick up photo");
            if(complete)OnMouseUp(new MouseEventArgs(MouseButtons.Left,1,d.X,d.Y,0));
        }
        public void CheckFrames(){
            for(int id=0;id<12;id++)for(int act=0;act<4;act++){
                int different=0,last=-1;
                for(int f=0;f<12;f++){
                    var img=movie.FrameAt(0,id*48+act*12+f);
                    int sum=11;
                    for(int x=4;x<288;x+=13)for(int y=4;y<288;y+=17)sum=unchecked(sum*31+img.GetPixel(x,y).ToArgb());
                    if(sum!=last)different++;
                    last=sum;
                }
                QuietCheck.Need(different>=8,"static pose");
            }
            timeOverride=0;
            using(var frame=new Bitmap(Width,Height))
            using(var expected=new Bitmap(Width,Height)){
                using(var dc=Graphics.FromImage(frame)){
                    OnPaint(new PaintEventArgs(dc,ClientRectangle));
                    timeOverride=5.86;OnPaint(new PaintEventArgs(dc,FrameBox));
                }
                using(var dc=Graphics.FromImage(expected))OnPaint(new PaintEventArgs(dc,ClientRectangle));
                int bad=0,total=0;
                for(int y=FrameBox.Top+1;y<FrameBox.Bottom-1;y+=3)
                    for(int x=FrameBox.Left+1;x<FrameBox.Right-1;x+=3){
                        var a=frame.GetPixel(x,y);var b=expected.GetPixel(x,y);
                        if(Math.Abs(a.R-b.R)+Math.Abs(a.G-b.G)+Math.Abs(a.B-b.B)>35)bad++;total++;
                    }
                Console.WriteLine("Photo-only paint diff {0}/{1}",bad,total);
                if(bad>total/80){frame.Save("partial.png");expected.Save("expected.png");throw new Exception("partial update mismatch");}
            }
            timeOverride=-1;
        }
    }
    static void CheckPrint(){
        foreach(float scale in new[]{1f,1.25f,1.5f,1.75f,2f}){
            using(var test=new Bitmap((int)(380*scale),(int)(330*scale),PixelFormat.Format32bppPArgb))
            using(var src=new Bitmap(96,96,PixelFormat.Format32bppPArgb)){
                using(var g=Graphics.FromImage(test))g.Clear(Color.White);
                using(var g=Graphics.FromImage(src))g.Clear(Color.Black);
                var cutout=new PhotoMatte(test,scale);
                var rect=new RectangleF(4,4,88,88);
                cutout.Paste(test,src,rect);
                int smooth=0,cols=0,rows=0,side=0,hash=7;
                for(int x=(int)(95*scale);x<(int)(340*scale);x++){
                    bool aa=false;
                    for(int y=(int)(297*scale);y<(int)(311*scale);y++){
                        int v=test.GetPixel(x,y).R;hash=unchecked(hash*37+v);
                        if(v>0&&v<255)aa=true;
                    }
                    cols++;if(aa)smooth++;
                }
                for(int y=(int)(95*scale);y<(int)(290*scale);y++){
                    bool aa=false;
                    for(int x=(int)(340*scale);x<(int)(352*scale);x++){
                        int v=test.GetPixel(x,y).R;
                        if(v>0&&v<255)aa=true;
                    }
                    rows++;if(aa)side++;
                }
                using(var g=Graphics.FromImage(src))g.Clear(Color.Red);
                cutout.Paste(test,src,rect);
                using(var g=Graphics.FromImage(src))g.Clear(Color.Black);
                cutout.Paste(test,src,rect);
                int check=7;
                for(int x=(int)(95*scale);x<(int)(340*scale);x++)for(int y=(int)(297*scale);y<(int)(311*scale);y++)
                    check=unchecked(check*37+test.GetPixel(x,y).R);
                Console.WriteLine("Print {0}% lower edge {1}/{2}, right edge {3}/{4} blended, exact scene return {5}",100*scale,smooth,cols,side,rows,check==hash);
                QuietCheck.Need(smooth>cols*.92&&side>rows*.92&&check==hash,"photo matte fidelity");
            }
        }
    }
    void LivingTests(){
        CheckPrint();
        Action<bool,string> require=QuietCheck.Need;
        panel.CheckFrames();
        Console.WriteLine("576 frames, all 12 kinds x 4 actions animate");
        CleanCache();panel.Tap("bird6");panel.SlidePercent(166);
        pref.Full=false;monitorCheck=Now+500;
        // The 150% test book is 1152 px wide. On a narrow runner desktop
        // the old drop point fell inside the book, triggering a valid recall.
        var target=new Point(field.Area.Right-205,field.Area.Top+Math.Min(380,field.Area.Height/2));
        panel.Location=new Point(Math.Min(field.Area.Left+86,target.X-panel.Width-90),field.Area.Top+40);
        Console.WriteLine("Drag fixture: desktop {0}, book {1}, drop {2}",field.Area.Size,panel.Bounds,target);
        require(field.Area.Contains(target)&&!panel.CanReceive(target),"drop point must be on the desktop outside the journal");
        panel.TimeAt(0);panel.OnMouseAwayForTest();panel.Snap("diamond");panel.TimeAt(-1);
        panel.Grab(202,200,target,true);
        var b=pets[0].Bird;
        require(Outside(b)&&!Inside(b)&&b.P==Pose.Drop&&!pets[0].ClickThrough&&field.Held==null,"drag-out handoff");
        for(int j=0;j<120;j++)field.Step(.016,noWindows);
        require(b.Grounded&&b.Y==field.Floor,"desktop landing");
        panel.Refresh();panel.Snap("empty-photo");
        pets[0].GetIt(new Point((int)b.X,(int)(b.Y-field.H*.5)));
        require(field.Held==b,"cannot re-grab");
        pets[0].PutIt(panel.Centre);
        require(!Outside(b)&&Inside(b)&&!pets[0].Visible&&field.Birds.Count==0&&Quiet,"return to book");
        panel.Grab(202,200,target,false);
        panel.Escape();
        require(Inside(b)&&field.Held==null&&!pets[0].Visible,"escape lost bird");
        panel.Grab(202,200,target,true);controlledTime=Now+95;monitorCheck=Now+500;Tick(null,null);
        require(Outside(b)&&!Inside(b)&&Playing&&field.Birds.Contains(b)&&field.Held==null,"bird returned without recall after 95 seconds");
        controlledTime=-1;panel.Tap("photo");
        require(Inside(b)&&Quiet&&field.Held==null,"explicit photo recall");
        panel.Tap("quiet");require(!Inside(b)&&field.Birds.Count==1,"restore to quiet");
        panel.Tap("roam");monitorCheck=Now+500;panel.Grab(275,178,target,true);
        require(outNow==(1<<10)&&pets.Count==3,"wrong member on group pick");
        pets[2].GetIt(target);pets[2].PutIt(panel.Centre);
        require(home==1024&&field.Birds.Count==2&&pets.Count==3,"group return");
        panel.Tap("quiet");panel.Tap("bird6");monitorCheck=Now+500;
        panel.Tap("talk");panel.TestKey(Keys.A);require(Speaking,"focused key ignored");
        char previous=litKey;panel.TestKey(Keys.Control|Keys.B);require(litKey==previous,"shortcut");
        ClearVoice();panel.TestKey(Keys.D9);require(litKey=='9',"number ignored");
        ClearVoice();panel.TestMouse();require(voiceId<0,"mouse and wheel fired");
        ClearVoice();panel.TestKey(Keys.NumPad2);require(litKey=='2',"numpad");
        ClearVoice();panel.TestKey(Keys.F1);require(!Speaking,"function key");
        panel.Tap("chatter");panel.TestKey(Keys.J);require(!Speaking,"chatter switch");
        panel.Tap("chatter");panel.Tap("rhythm");require(pref.Rhythm,"rhythm");panel.Tap("rhythm");
        panel.TestKey(Keys.K);require(Speaking,"physical key");saidAt=Now-.31;
        panel.Tap("voice");require(pref.Sound,"enable voice");panel.Tap("voice");require(!pref.Sound,"disable voice");
        BurstTests();
        panel.TimeAt(20.1);
        for(int i=0;i<5;i++)Enqueue("HELLO"[i],19.08+i*.20);
        require(air.Count==5&&air.LabelAt(2,20.1)!="L"&&litKey=='O',"immediate keycaps and chicken notes");
        panel.Refresh();panel.Snap("talk");
        panel.TimeAt(-1);panel.Tap("collection");ClearVoice();Enqueue('H',Now-.34);Enqueue('I',Now-.18);
        panel.Refresh();panel.Snap("chirp");
        ClearVoice();pref.Sound=false;pref.Full=true;Platform.TestPosition=null;
        Console.WriteLine("Drag, release, landing, recapture, cancel, manual recall after 95s, group transfer, focused A-Z, switches, chatter OK");
    }

    void BurstTests(){
        ClearVoice();pref.Sound=true;lastCall=-100;
        int sounds=0;
        demoClip=delegate(int id,int rate){
            QuietCheck.Need(id>=0&&id<6&&rate>=21690&&rate<=22410,"non-chicken audio");
            sounds++;
        };
        string sent="HELLOOO2026XABCDEFGHIJKL";
        for(int i=0;i<sent.Length;i++){
            Enqueue(sent[i],i*.002);
            QuietCheck.Need(litKey==sent[i]&&air.Count>0&&air.Count<=6,"dropped visual on burst");
        }
        QuietCheck.Need(sounds==1,"too many sounds");
        Pump(.61);QuietCheck.Need(sounds==1,"unwanted tail chirp");
        for(int mode=0;mode<3;mode++){
            ClearVoice();pref.Frequency=mode;sounds=0;lastCall=-100;
            double beforeCall=-100;
            int caps=0,turned=0;
            for(int i=0;i<500;i++){
                double t=20+i*.02;int n=sounds,old=shown;
                Enqueue('G',t);
                if(sounds!=n){
                    QuietCheck.Need(t-beforeCall>=CallGap,"audio cap");beforeCall=t;
                }
                if(shown!=old){
                    int idx=air.Count-1;
                    QuietCheck.Need(air.LabelAt(idx,t)=="G"&&air.Count<=6,"first show the letter");
                    if(air.LabelAt(idx,t+.35)!="G")turned++;
                    caps++;
                }
            }
            QuietCheck.Need(caps==500&&turned==83&&sounds<=1+10/CallGap,"rapid cadence");
            Console.WriteLine("500 keys in 10s, {0}s sound gap: {1} calls, {2} letters, {3} transformations",CallGap,sounds,caps,turned);
        }
        pref.Frequency=1;lastCall=-100;
        ClearVoice();Enqueue('Q',0,true);Enqueue('W',.2,true);Enqueue('A',.4,true);
        QuietCheck.Need(air.Count==3&&air.LabelAt(2,.55)=="A"&&air.LabelAt(2,.68)!="A","actual keycap");
        ClearVoice();Enqueue('X',10);Enqueue('Y',10.13);Pump(10.4);
        QuietCheck.Need(air.Count==2&&streak==2,"joined too late");
        Enqueue('Z',11);QuietCheck.Need(streak==1,"gap ignored");
        ClearVoice();pref.Sound=false;int before=sounds;
        for(int i=0;i<12;i++)Enqueue(sent[i],i*.009);
        QuietCheck.Need(air.Count==6&&litKey==sent[11]&&sounds==before,"mute or captions");
        ClearVoice();Enqueue('A',10);Enqueue('A',10.001);ClearVoice();Pump(11);
        QuietCheck.Need(!Reading&&voiceId<0&&litKey==0&&air.Count==0,"clear voice leaks a phrase");
        panel.Tap("volume");QuietCheck.Need(pref.Sound&&pref.Volume>0,"volume");
        panel.TestKey(Keys.Home);QuietCheck.Need(!pref.Sound,"mute dial");
        panel.TestKey(Keys.End);QuietCheck.Need(pref.Volume==100&&pref.Sound,"max dial");
        ClearVoice();demoClip=null;pref.Volume=60;pref.Sound=true;
        KeyTests();
        Console.WriteLine("Rapid 24-key burst, immediate notes, distinct repeats, mute, volume, six calls only OK");
    }
}
