using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

internal sealed partial class PerchHost {
    // Render the live journal with its current members on a clean demo desktop.
    // No user files, desktop pixels or notifications enter the screenshot.
    void FlockPreview(){
        using(var image=QuickBackdrop())
        using(var g=Graphics.FromImage(image))
        using(var book=new Bitmap(panel.Width,panel.Height,PixelFormat.Format32bppArgb)){
            panel.DrawToBitmap(book,panel.ClientRectangle);
            g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            g.DrawImage(book,new Rectangle(240,12,960,640));
            foreach(var b in field.Birds)Actors.Paint(g,b,82+116*b.Id,777,109);
            image.Save("flock-preview.png",ImageFormat.Png);
        }
    }
    void FlockTests(){
        Action<bool,string> need=QuietCheck.Need;
        pref.Full=pref.DeskPass=false;
        monitorCheck=Now+900;
        var dest=new Point(field.Area.Right-160,field.Area.Top+Math.Min(320,field.Area.Height/2));
        panel.Location=new Point(dest.X-panel.Width-65,field.Area.Top+30);
        panel.Tap("bird6");panel.Tap("quiet");
        panel.Grab(202,200,dest,true);
        var first=WindowFor(6);
        pref.Chatter=pref.Sound=pref.Rhythm=true;
        int calls=0;demoClip=delegate(int id,int rate){calls++;};
        SyncCaps();lastCall=-99;
        Enqueue('A',Now,true);
        need(pref.Lead==6&&capPet==first&&voiceId==6&&calls==1,"automatic solo singer");
        ClearVoice();
        for(int i=0;i<80;i++)field.Step(.016,noWindows);
        first.Bird.Set(Pose.Idle,20);
        double x=first.Bird.X,y=first.Bird.Y;
        var hwnd=first.Handle;
        var world=field;
        panel.Tap("bird10");
        need(!Flock&&outNow==64&&field.Birds.Count==1,"a preview should not extend the session");
        panel.Tap("photo");
        need(outNow==64&&WindowFor(6)==first,"preview click replaced the first pet");
        panel.Grab(202,200,dest,true);
        need(Flock&&!Quiet&&!Playing&&field==world&&first==WindowFor(6)&&first.Handle==hwnd&&
            first.Bird.X==x&&first.Bird.Y==y&&field.Birds.Count==2&&outNow==(64|1024),"first desktop bird replaced");
        for(int i=0;i<80;i++)field.Step(.016,noWindows);
        need(Math.Abs(first.Bird.X-WindowFor(10).Bird.X)>field.H*.7,"two birds landed on top of each other");
        WindowFor(10).Bird.Set(Pose.Idle,20);
        SyncCaps();
        foreach(char key in new[]{' ','\r','\b'})Enqueue(key,Now,true);
        need(calls==4&&voiceId==6&&capPet==first&&pref.Lead==6&&air.Count==0,"second bird stole call or doubled sound");
        var second=WindowFor(10);
        second.TestRightRelease();quick.Snap("choose-singer");
        quick.Tap(210,22);quick.Snap("chosen-singer");quick.Escape();SyncCaps();
        Enqueue('\b',Now,true);
        need(calls==5&&capPet==second&&voiceId==10&&pref.Lead==10,"manual singer choice");
        ClearVoice();
        panel.Tap("bird5");panel.Grab(202,200,dest,false);panel.Escape();
        need(field.Held==null&&pref.FlockBirds==1088&&field.Birds.Count==2,"Esc changed an existing group");
        panel.Grab(202,200,panel.Centre+new Size(42,5),true);
        need(field.Birds.Count==2&&outNow==1088,"failed drag changed group");
        // Exercise both sources, with no Apply and no pre-selection of the flock.
        for(int id=0;id<12;id++){
            if(id==6||id==10)continue;
            int n=field.Birds.Count;
            if(id%2==0)panel.Grab(453+(id%4)*78,121+(id/4)*103,dest,true);
            else {panel.Tap("bird"+id);panel.Grab(202,200,dest,true);}
            need(field.Birds.Count==n+1&&Outside(WindowFor(id).Bird)&&pref.FlockBirds==outNow,"missing bird "+id);
        }
        for(int i=0;i<60&&field.Birds.Exists(bird=>!bird.Grounded);i++)field.Step(.016,noWindows);
        Tick(null,null);
        need(field.Birds.Count==12&&pets.Count==12&&outNow==4095&&home==0,"full flock");
        foreach(var w in pets)need(w.Visible&&!Inside(w.Bird)&&w.Bird.Grounded,"live window missing "+w.Bird.Id);
        Enqueue('\b',Now,true);
        need(calls==6&&voiceId==10&&capPet==second,"twelve pets should still give one response");
        ClearVoice();
        panel.Refresh();panel.Snap("flock-full");FlockPreview();
        for(int id=0;id<12;id++)panel.Tap("bird"+id);
        need(outNow==4095&&field.Birds.Count==12&&WindowFor(6)==first,"browsing the full flock");
        panel.Tap("bird1");panel.Tap("photo");
        need(field.Birds.Count==11&&Inside(WindowFor(1).Bird)&&!WindowFor(1).Visible,"photo recall");
        var mint=WindowFor(10);
        mint.GetIt(new Point((int)mint.Bird.X,(int)(mint.Bird.Y-field.H*.5)));
        mint.PutIt(panel.Centre);
        need(Inside(mint.Bird)&&field.Birds.Count==10&&!Inside(first.Bird),"drag back just one");
        SyncCaps();Enqueue('A',Now,true);
        need(pref.Lead==6&&voiceId==6&&capPet==first&&calls==7,"no handoff after recall");
        ClearVoice();
        first.TestRightRelease();need(quick!=null,"quick open");quick.Snap("flock-quick");quick.Tap(235,293);
        need(field.Birds.Count==9&&Inside(first.Bird)&&!first.Visible,"quick recall");
        panel.Tap("bird6");panel.Grab(202,200,dest,true);
        need(WindowFor(6)==first&&field.Birds.Count==10&&pets.Count==12,"re-drag did not reuse window");
        int group=4095^2^1024;
        need(pref.Lead==0,"returned singer took over without being asked");
        ChooseSinger(WindowFor(11).Bird);
        panel.Tap("bird1");panel.Refresh();panel.Snap("flock");
        Back();HideFor(15);HideFor(0);CleanCache();
        need(outNow==group&&field.Birds.Count==10,"toolbar brought back collected birds");
        string config=Path.GetFullPath("flock-test.txt");
        need(pref.Write(config),"write preferences");
        var p=Preferences.Read(config);
        need(p.Flock&&p.FlockBirds==group&&!p.Floating&&p.Lead==11,"reload membership and singer");
        Reset();monitorCheck=Now+900;
        need(field.Birds.Count==10&&outNow==group&&WindowFor(1)==null,"reset roster");
        panel.Tap("float");need(Floating&&pref.Pinned==group&&field.Birds.Count==10,"flock to float");
        panel.Tap("flock");need(Flock&&!field.Floating&&outNow==group&&field.Birds.Count==10,"float to flock");
        need(pref.Lead==11,"mode switch changed the singer");
        panel.Tap("collect");
        SyncCaps();need(pref.Lead==-1&&capPet==null&&!CapsRequested,"keyboard active after collect all");
        demoClip=null;pref.Rhythm=pref.Sound=false;
        need(Flock&&home==4095&&field.Birds.Count==0&&outNow==0,"collect all");
        need(pref.Write(config)&&Preferences.Read(config).Flock&&Preferences.Read(config).FlockBirds==0,"persist empty flock");
        Reset();monitorCheck=Now+900;Tick(null,null);
        need(field.Birds.Count==0&&outNow==0,"empty flock brought back default pet");
        panel.Tap("bird3");panel.Grab(202,200,dest,true);
        need(field.Birds.Count==1&&outNow==8&&pref.FlockBirds==8,"release after empty");
        panel.Tap("quiet");monitorCheck=Now+900;Tick(null,null);
        need(Quiet&&field.Birds.Count==1&&!Flock,"leave flock");
        pets[0].TestRightRelease();quick.Tap(144,88);
        need(Flock&&outNow==8&&field.Birds.Count==1,"quick flock");
        panel.Tap("quiet");monitorCheck=Now+900;
        first=pets[0];first.Present();first.Show();
        panel.Tap("bird9");panel.Grab(202,200,dest,true);
        need(Flock&&WindowFor(3)==first&&outNow==(8|512),"visible quiet pet was replaced");
        panel.Tap("bird6");panel.Tap("quiet");
        pref.Pinned=0;Platform.TestPosition=null;
        Console.WriteLine("Flock OK: automatic second pet, 12 live windows, 3 recalls, cancel, repeat, collect, restart, mode switches.");
    }
}
