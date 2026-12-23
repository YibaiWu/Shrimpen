using System;
using System.IO;
using System.Drawing;
internal sealed partial class PerchHost {
    void NestCheck(){
        Action<bool,string> check=QuietCheck.Need;
        pref.Full=false;monitorCheck=Now+600;
        panel.Tap("bird6");panel.Tap("quiet");
        var bird=pets[0].Bird;
        check(bird.Id==6&&Quiet,"prepare active bird");
        Nest(bird);
        for(int i=0;i<12;i++){
            panel.Tap("bird"+i);Tick(null,null);
            check(field.Birds.Count==0&&Inside(bird)&&!pets[0].Visible&&pref.Bird==6&&panel.AlbumId==i,"nested bird flashed");
        }
        panel.Tap("bird6");panel.Tap("quiet");
        field.Pin(bird,field.Area.Right-190,field.Floor);
        panel.Tap("float");monitorCheck=Now+600;
        check(Floating&&field.Floating&&field.Birds.Count==1&&Outside(WindowFor(6).Bird),"start floating");
        var original=WindowFor(6);
        var active=original.Bird;
        double oldX=active.X,oldY=active.Y;
        panel.Tap("bird10");Tick(null,null);
        check(!WindowFor(10).Visible&&field.Birds.Count==1&&WindowFor(6)==original&&active.X==oldX&&active.Y==oldY,"floating preview leaked to desktop");
        Point target=new Point(field.Area.Right-174,field.Area.Top+341);
        panel.Grab(202,200,target,true);
        var mint=WindowFor(10).Bird;
        check(field.Birds.Count==2&&Outside(mint)&&pref.Pinned==1088&&!Playing,"float release");
        double x=mint.X,y=mint.Y;
        for(int i=0;i<5400;i++)field.Step(1d/60,noWindows);
        check(mint.X==x&&mint.Y==y&&active.X==oldX&&active.Y==oldY,"anchor drift");
        panel.Snap("float-on");
        panel.Tap("lock");check(Pass&&WindowFor(10).ClickThrough,"pass in float");
        panel.Tap("lock");check(!Pass&&!WindowFor(10).ClickThrough,"unlock float");
        var file=Path.GetFullPath("test-quiet-prefs.txt");pref.Write(file);
        var p=Preferences.Read(file);
        check(p.Floating&&p.Pinned==1088&&p.Pins[10]==pref.Pins[10],"float position persistence");
        Reset();monitorCheck=Now+600;
        mint=WindowFor(10).Bird;
        check(Math.Abs(mint.X-x)<.05&&Math.Abs(mint.Y-y)<.05&&field.Birds.Count==2,"restore anchors");
        Tick(null,null);
        controlledTime=Now;ClearVoice();pref.Sound=false;Enqueue('Q',Now);controlledTime+=.075;check(air.Count>0,"missing desk chirp");
        Tick(null,null);
        check(air.Visible&&voiceId==10,"desktop bubbles hidden");
        ClearVoice();check(!air.Visible&&air.Count==0,"stale notes");
        ChooseSinger(mint);
        panel.Tap("bird2");Enqueue('Y',Now,true);controlledTime+=.08;Tick(null,null);
        check(panel.AlbumId==2&&air.Visible&&voiceId==10&&Inside(WindowFor(2).Bird),"background book stole chirp");
        controlledTime=-1;ClearVoice();panel.Tap("bird10");
        panel.Tap("photo");check(Inside(mint)&&field.Birds.Count==1,"photo recall");
        panel.Tap("collect");check(home==4095&&pref.Pinned==0&&field.Birds.Count==0,"collect all");
        panel.Tap("bird6");panel.Tap("quiet");monitorCheck=Now+600;
        check(Quiet&&field.Birds.Count==1&&pets[0].Bird.Id==6,"back to one bird");
        panel.Tap("float");monitorCheck=Now+600;
        panel.Tap("bird10");panel.OnMouseAwayForTest();panel.TimeAt(.2);panel.Snap("float-home");panel.TimeAt(-1);
        panel.Tap("collect");panel.Tap("bird6");panel.Tap("quiet");monitorCheck=Now+600;
        Console.WriteLine("No release on 12 previews, two suspended pets, anchors survive 90s and reload, mouse pass, recall and real bubble visibility OK");
    }
}
