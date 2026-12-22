using System;
using System.Drawing;
using System.Collections.Generic;
using System.IO;
using System.Diagnostics;
using System.Windows.Forms;

internal static class QuietCheck{
    public static void Need(bool ok,string text){if(!ok)throw new Exception(text);}
    public static void Run(){
        var a=new Rectangle(-18500,-12400,1920,1030);
        var bars=new List<Rail>{new Rail{Id=(IntPtr)8,Left=a.Left+250,Top=a.Top+420,Right=a.Left+1430,Bottom=a.Top+902,Spans=new List<Rectangle>{new Rectangle(a.Left+250,a.Top+420,1180,1)}}};
        var covers=new List<Rectangle>();
        for(int k=0;k<12;k++){
            var w=new World(a,74,k){Auto=true,Quiet=true};
            w.Spawn(1<<k,bars);var b=w.Birds[0];double start=b.X;
            Need(w.Birds.Count==1&&b.Id==k,"wrong selection");
            for(int i=0;i<20*60*10;i++){
                w.Step(.05,bars);Need(b.Y==w.Floor&&b.On==IntPtr.Zero&&w.Leaps==0&&Math.Abs(start-b.X)<w.H*.83,"wandered outside corner");
            }
            var duck=new Shelter();
            duck.Opacity(b,w.H,0,covers);
            Need(duck.Opacity(b,w.H,1,covers)>230,"did not appear");
            covers.Add(a);
            Need(duck.Opacity(b,w.H,4,covers)==0,"obscured app content");
            covers.Clear();Need(duck.Opacity(b,w.H,4.47,covers)==0,"peeked early");
            Need(duck.Opacity(b,w.H,4.7,covers)==0&&duck.Opacity(b,w.H,5.1,covers)>230,"uncover fade");
            Need(w.Climb(),"manual jump unavailable");
            for(int i=0;i<100;i++)w.Step(.02,bars);Need(b.On==bars[0].Id,"failed manual jump");
            covers.Add(Rectangle.FromLTRB(a.Left+250,a.Top+420,a.Left+1430,a.Top+902));
            duck.Opacity(b,w.H,6,covers);Need(duck.Opacity(b,w.H,7,covers)>230,"perch hidden by own support");
            covers.Clear();
        }
        var temp=Path.GetFullPath("test-quiet-prefs.txt");
        var p1=new Preferences{Bird=11,Party=11,Percent=187,Display="DISPLAY9",Full=false,Through=true,DeskPass=true,Climbing=false};
        Need(p1.Write(temp),"settings not saved");var p2=Preferences.Read(temp);
        Need(p2.Bird==11&&p2.Party==11&&p2.Percent==187&&!p2.Full&&p2.Through&&p2.DeskPass&&!p2.FloatPass&&!p2.Climbing&&p2.Display=="DISPLAY9","settings not restored");
        File.WriteAllText(temp,"through=1\nfloatthrough=1");
        p2=Preferences.Read(temp);Need(!p2.DeskPass&&p2.Through&&p2.FloatPass,"legacy switches changed quiet mode");
        File.WriteAllText(temp,"bird=3000\nsize=-1\nparty=0\nfull=x");
        p2=Preferences.Read(temp);Need(p2.Bird==0&&p2.Full&&p2.Percent==100&&p2.Party==1033,"bad config defaults");
        foreach(int legacy in new[]{0,1,2}){
            File.WriteAllText(temp,"size="+legacy);
            Need(Preferences.Read(temp).Percent==new[]{100,132,166}[legacy],"legacy size");
        }
        File.WriteAllText(temp,"scale=281\nsize=0");Need(Preferences.Read(temp).Percent==281,"scale priority");
        File.WriteAllText(temp,"size=1\nscale=401");Need(Preferences.Read(temp).Percent==132,"bad scale");
        Console.WriteLine("OK: 12 birds x 10 min, no auto jumps, window occlusion and fade, manual jump, preferences");
        using(var host=new PerchHost(null))host.CheckModes();
    }
}
internal sealed partial class PerchSprite{
    public void TestRightRelease(){
        OnMouseUp(new MouseEventArgs(MouseButtons.Right,1,Width/2,Height/2,0));
    }
}
internal sealed partial class PerchHost{
    public void CheckModes(){
        pref.Full=false;monitorCheck=Now+200;
        foreach(var screen in Screen.AllScreens)QuietCheck.Need(!screen.Bounds.IntersectsWith(field.Area),"test visible");
        Tick(null,null);
        QuietCheck.Need(Quiet&&!Locked&&!Pass&&!field.Auto&&field.Birds.Count==1&&!pets[0].ClickThrough,"quiet startup");
        var sprite=pets[0];var b=sprite.Bird;
        Platform.TestPosition=new Point((int)b.X,(int)(b.Y-.5*field.H));
        controlledTime=Now+1;Tick(null,null);
        QuietCheck.Need(sprite.Visible,"quiet bird disappeared under the cursor");
        int options=0;
        var open=sprite.OpenOptions;
        sprite.OpenOptions=delegate(Chick target){if(target==b)options++;};
        sprite.TestRightRelease();
        QuietCheck.Need(options==1,"quiet right click");
        ToggleLock();sprite.TestRightRelease();
        QuietCheck.Need(Locked&&Pass&&sprite.ClickThrough&&options==1,"locked right click");
        SyncPass(true);sprite.TestRightRelease();
        QuietCheck.Need(Locked&&!Pass&&!sprite.ClickThrough&&options==2,"Alt right click");
        sprite.OpenOptions=open;
        field.Hold(b,b.X,b.Y-15);SyncPass(false);
        QuietCheck.Need(!Pass&&!sprite.ClickThrough,"Alt release interrupted grip");
        field.Release();CheckUnlock();
        QuietCheck.Need(Pass&&sprite.ClickThrough,"drag release failed to restore pass");
        sprite.SetThrough(false);CheckUnlock();
        QuietCheck.Need(sprite.ClickThrough,"brief photo drag left one window unlocked");
        Play(true);QuietCheck.Need(Pass&&sprite.ClickThrough,"play forgot the desk lock");
        ToggleLock();Play(false);Platform.TestPosition=null;
        Play(true);Tick(null,null);
        QuietCheck.Need(Playing&&!Pass&&!pets[0].ClickThrough&&pets[0].Visible,"play");
        field.Hold(b,b.X,b.Y-15);
        controlledTime=Now+95;Tick(null,null);QuietCheck.Need(Playing&&field.Held==b,"play interrupted during drag");
        field.Release();Tick(null,null);
        QuietCheck.Need(Playing&&!Pass&&!pets[0].ClickThrough,"play expired after 95 seconds");
        controlledTime=-1;Play(false);Tick(null,null);
        QuietCheck.Need(!Playing&&!Pass&&!pets[0].ClickThrough,"quiet lock changed on return");
        Play(true);HideFor(1800);QuietCheck.Need(!pets[0].Visible&&Hidden&&Quiet,"snooze");
        hideUntil=.000001;Tick(null,null);QuietCheck.Need(!Hidden,"timed restore");
        Mode(true);Tick(null,null);
        QuietCheck.Need(field.Auto&&pets.Count==3&&!Pass,"roam not preserved");
        ToggleLock();SyncPass(true);
        QuietCheck.Need(pref.Through&&!Pass&&pets.TrueForAll(w=>!w.ClickThrough),"Alt unlock in roam");
        SyncPass(false);
        QuietCheck.Need(Pass&&pets.TrueForAll(w=>w.ClickThrough),"pass not restored in roam");
        Mode(false);Tick(null,null);
        QuietCheck.Need(Quiet&&!Pass&&pets.Count==1,"did not restore one");
        StartFloating(pref.Bird);ToggleLock();SyncPass(true);
        QuietCheck.Need(pref.FloatPass&&!Pass&&pets.TrueForAll(w=>!w.ClickThrough),"Alt unlock in float");
        CheckUnlock();
        QuietCheck.Need(Pass&&pets.TrueForAll(w=>w.ClickThrough),"pass not restored in float");
        Mode(false);QuietCheck.Need(!Pass&&!unlock,"temporary unlock crossed modes");
        Console.WriteLine("OK: quiet cursor, right click, per-mode pass, temporary Alt and release");
        Console.WriteLine("OK: hide, persistent play after grip, timed snooze, manual roam, quiet return");
        ExitThread();
    }
}
