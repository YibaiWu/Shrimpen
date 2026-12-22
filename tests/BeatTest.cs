using System;
using System.Drawing;
using System.Reflection;

internal static class BeatTest {
    static void Check(bool ok,string why){
        if(!ok)throw new InvalidOperationException("AirNotes: "+why);
    }
    static void CheckInk(AirNotes air,double now,bool photo){
        using(var image=new Bitmap(300,200))
        using(var g=Graphics.FromImage(image)){
            if(photo)air.PaintNotes(g,now,150,180,1);
            else air.PaintTrail(g,now,150,180,1);
            g.Flush();
            int ink=0;
            for(int y=0;y<image.Height;y++)for(int x=0;x<image.Width;x++){
                if(image.GetPixel(x,y).A==0)continue;
                Check(x>=19&&x<=281&&y>=182-(photo?56:AirNotes.TrailHeight)&&y<=182,"paint outside bounds");
                ink++;
            }
            Check(ink>100,"empty frame");
        }
    }
    delegate bool Place(Rectangle bird,Rectangle area,Rectangle journal,int w,int h,int gap,out Point at);
    static int Edges(){
        // Exercise the real placement logic without showing the layered window.
        var method=typeof(AirNotes).GetMethod("Spot",BindingFlags.Static|BindingFlags.NonPublic);
        Place place=(Place)Delegate.CreateDelegate(typeof(Place),method);
        int cases=0;
        for(int screen=-1;screen<=1;screen++){
            var area=new Rectangle(1680*screen,-128,1680,1020);
            var journal=new Rectangle(area.Left+675,110,560,700);
            for(int y=area.Top;y<area.Bottom-99;y+=49)
            for(int x=area.Left;x<area.Right-98;x+=37)
            for(int d=1;d<=2;d++){
                var bird=new Rectangle(x,y,95,96);
                if(journal.IntersectsWith(bird))continue;
                Point at;
                var size=new Size(AirNotes.TrailWidth*d,AirNotes.TrailHeight*d);
                if(!place(bird,area,journal,size.Width,size.Height,4*d,out at))continue;
                var rect=new Rectangle(at,size);
                Check(area.Contains(rect)&&!rect.IntersectsWith(bird)&&!rect.IntersectsWith(journal),"edge or journal overlap");
                cases++;
            }
        }
        Check(cases>=3000,"too few valid placements");
        return cases;
    }
    static void CallClearance(double now,bool photo){
        // Adding a call must leave every painted keycap pixel untouched.
        using(var air=new AirNotes())
        using(var caps=new Bitmap(300,200))
        using(var speech=new Bitmap(300,200))
        using(var g=Graphics.FromImage(caps))
        using(var h=Graphics.FromImage(speech)){
            for(int i=0;i<6;i++)air.Add("QWERTY"[i].ToString(),0,i==2?"咕叽":null);
            if(photo)air.PaintNotes(g,now,150,180,1);else air.PaintTrail(g,now,150,180,1);
            air.Call(now,true);
            if(photo)air.PaintNotes(h,now,150,180,1);else air.PaintTrail(h,now,150,180,1);
            g.Flush();h.Flush();
            int added=0;
            for(int y=15;y<182;y++)for(int x=108;x<=192;x++){
                Color before=caps.GetPixel(x,y),after=speech.GetPixel(x,y);
                if(before.A==0){if(after.A>0)added++;}
                else Check(before.ToArgb()==after.ToArgb(),"call covers a letter");
            }
            Check(added>100,"missing call above letters");
        }
    }
    static void Rapid(AirNotes air){
        air.ClearNotes();
        air.Call(0,false);
        Check(air.Count==0&&air.Alive(.04)&&air.CallAt(.04)=="咕叽","standalone space");
        CheckInk(air,.04,false);CheckInk(air,.04,true);
        air.Call(.15,true);
        Check(air.Count==0&&air.Alive(.8)&&air.CallAt(.8)=="啾啾"&&!air.Alive(1),"enter expiry");
        for(int i=0;i<6;i++)air.Add("QWERTY"[i].ToString(),2,i==2?"咕叽":null);
        CheckInk(air,2,false);
        foreach(double phase in new[]{.06,.35,.95}){
            CallClearance(phase,false);CallClearance(phase,true);
        }
        PointF p=air.CenterAt(2,2.95,false),q=air.CenterAt(2,2.95,true);
        air.Call(2.95,true);
        Check(air.Count==6&&air.LabelAt(2,2.95)=="咕叽"&&p==air.CenterAt(2,2.95,false)
            &&q==air.CenterAt(2,2.95,true),"call displaced the original letters");
        CheckInk(air,2.95,true);CheckInk(air,2.95,false);
        Check(air.Alive(3.21)&&air.Count==0,"call expired with letters");
        air.ClearNotes();
        Check(!air.Alive(3.22),"call left after clear");
        const string keys="ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        for(int k=0;k<200;k++){
            double now=4+k*.002;
            air.Add(keys[k%keys.Length].ToString(),now);
            if(k%5==0)air.Call(now,k%2==0);
            Check(air.Count==Math.Min(k+1,6),"burst capacity");
            for(int j=0;j<air.Count;j++)
                Check(air.LabelAt(j,now)==keys[(k-air.Count+1+j)%keys.Length].ToString(),"skipped or delayed letter");
        }
        CheckInk(air,4.4,true);CheckInk(air,4.4,false);
    }
    public static void Run(){
        using(var air=new AirNotes()){
            air.Add("G",0,"咕");
            Check(air.LabelAt(0,.259)=="G"&&air.LabelAt(0,.26)=="咕"&&air.Count==1,"reply time");
            PointF start=air.CenterAt(0,0,false),end=air.CenterAt(0,1.199,false);
            Check(start.Y-end.Y>=56&&start.Y-end.Y<=86,"rise");
            for(int i=1;i<120;i++){
                PointF p=air.CenterAt(0,i*.01,false);
                Check(p.X==start.X&&p.Y<start.Y,"sideways or descending cap");
                start=p;
            }
            CheckInk(air,.21,false);
            CheckInk(air,.32,false);
            Check(air.Alive(1.19)&&!air.Alive(1.2),"expiry");
            air.Add("X",2);air.Add("Y",2.15);
            float survivor=air.CenterAt(1,2.3,false).X;
            air.Alive(3.23);
            Check(air.Count==1&&air.LabelAt(0,3.23)=="Y"&&air.CenterAt(0,3.23,false).X==survivor,"shift on expiry");
            air.ClearNotes();
            var previous=new float[6];
            for(int k=0;k<200;k++){
                double now=4+k*.14;
                air.Add("HELLO"[k%5].ToString(),now,k%7==0?"啾":null);
                int count=Math.Min(k+1,6);
                Check(air.Count==count,"capacity");
                for(int i=0;i<count;i++){
                    float x=air.CenterAt(i,now,false).X;
                    if(i<count-1)Check(x==previous[i+(k>=6?1:0)],"shift on arrival");
                    Check(x==air.CenterAt(i,now+.07,true).X,"photo drift");
                    for(int j=0;j<i;j++)Check(Math.Abs(x-previous[j])>=40,"lane overlap");
                    previous[i]=x;
                }
                if(k==5){CheckInk(air,now+.05,true);CheckInk(air,now+.05,false);}
            }
            air.ClearNotes();
            Check(air.Count==0&&!air.Alive(40)&&!air.IsHandleCreated,"clear or unexpected window");
            Rapid(air);
        }
        Console.WriteLine("AirNotes OK: 200 steady + 200 burst, 260 ms reply, space and enter, rise, expiry, offscreen render, {0} placements",Edges());
    }
}
