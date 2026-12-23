using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Globalization;

internal sealed class Shelter{
    public double BehindUntil;
    double freeSince=Double.NaN;
    public int LastFrame=-1;
    public static Rectangle Zone(double x,double y,double h){
        return Rectangle.FromLTRB((int)Math.Floor(x-.58*h),(int)Math.Floor(y-1.14*h),
            (int)Math.Ceiling(x+.58*h),(int)Math.Ceiling(y));
    }
    public static bool Covered(Rectangle space,List<Rectangle> coverage){
        foreach(var r in coverage)if(r.IntersectsWith(space))return true;
        return false;
    }
    public byte Opacity(Chick b,double size,double now,List<Rectangle> coverage){
        var body=Zone(b.X,b.Y-b.Foot,size);
        if(Covered(body,coverage))BehindUntil=now+.65;
        if(now<BehindUntil){freeSince=Double.NaN;return 0;}
        if(Double.IsNaN(freeSince))freeSince=now;
        double a=World.Clip((now-freeSince)/.35,0,1);
        return (byte)(236*a*a*(3-2*a));
    }
    public bool NeedsPaint(Chick b,byte alpha,double time){
        int key=(int)(time*6);
        if(b.P==Pose.Idle&&alpha==236&&b.On==IntPtr.Zero){
            if(LastFrame==key)return false;
            LastFrame=key;
        }else LastFrame=-1;
        return true;
    }
}
internal sealed class Preferences{
    public const int MinScale=40,MaxScale=400;
    public int Bird=0,Percent=100,Party=1|8|1024;
    public double HeightAt(int screenHeight){return World.Clip(screenHeight*.052,49,90)*Percent/100d;}
    public int LegacySize{get{return Percent<116?0:Percent<149?1:2;}}
    public bool Full=true,Through=false,Climbing=true,Chatter=true,Rhythm=false,Sound=false;
    public bool Floating,FloatPass,DeskPass,Flock;
    public int Lead=-1;
    public int FlockBirds;
    public int Volume=60,Frequency=1;
    public int Pinned;
    public readonly Point[] Pins=new Point[12];
    public string Display="";
    public static string FilePath{get{
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ShrimpenYard","quiet-v1.txt");
    }}
    public static Preferences Read(string path){
        var p=new Preferences();bool foundScale=false;
        try{
            if(!File.Exists(path))return p;
            foreach(string line in File.ReadAllLines(path)){
                int pos=line.IndexOf('=');
                if(pos<0)continue;
                string key=line.Substring(0,pos),s=line.Substring(pos+1);
                if(key=="display"&&s.Length<75){p.Display=s;continue;}
                if(key.StartsWith("pin",StringComparison.Ordinal)){
                    int id,x,y;var xy=s.Split(',');
                    if(Int32.TryParse(key.Substring(3),out id)&&id>=0&&id<12&&xy.Length==2&&Int32.TryParse(xy[0],out x)&&Int32.TryParse(xy[1],out y)
                        &&x>=0&&x<=100000&&y>=0&&y<=100000){p.Pins[id]=new Point(x,y);p.Pinned|=1<<id;}
                    continue;
                }
                int n;if(!Int32.TryParse(s,NumberStyles.Integer,CultureInfo.InvariantCulture,out n))continue;
                if(key=="bird"&&n>=0&&n<12)p.Bird=n;
                if(key=="size"&&!foundScale&&n>=0&&n<3)p.Percent=n==0?100:n==1?132:166;
                if(key=="scale"&&n>=MinScale&&n<=MaxScale){p.Percent=n;foundScale=true;}
                if(key=="floating")p.Floating=n==1;
                if(key=="flock"&&n>=0&&n<=4095){p.Flock=true;p.FlockBirds=n;}
                if(key=="floatthrough")p.FloatPass=n==1;
                if(key=="deskthrough"&&(n==0||n==1))p.DeskPass=n==1;
                if(key=="frequency"&&n>=0&&n<=2)p.Frequency=n;
                if(key=="volume"&&n>=1&&n<=100)p.Volume=n;
                if(key=="full"&&(n==0||n==1))p.Full=n==1;
                if(key=="through"&&(n==0||n==1))p.Through=n==1;
                if(key=="climbing"&&(n==0||n==1))p.Climbing=n==1;
                if(key=="chatter"&&(n==0||n==1))p.Chatter=n==1;
                if(key=="sound"&&(n==0||n==1))p.Sound=n==1;
                if(key=="keycaps"&&(n==0||n==1))p.Rhythm=n==1;
                if(key=="lead"&&n>=0&&n<12)p.Lead=n;
                if(key=="party"&&n>0&&n<=4095)p.Party=n;
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
        if(p.Floating)p.Flock=false;
        return p;
    }
    public bool Write(string path){
        try{
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var data=new List<string>{"floating="+(Floating?1:0),"floatthrough="+(FloatPass?1:0),"volume="+Volume,"frequency="+Frequency,"bird="+Bird,"size="+LegacySize,"scale="+Percent,"full="+(Full?1:0),"display="+Display,"party="+Party,"through="+(Through?1:0),"climbing="+(Climbing?1:0),"chatter="+(Chatter?1:0),"keycaps="+(Rhythm?1:0),"sound="+(Sound?1:0)};
            data.Add("deskthrough="+(DeskPass?1:0));
            if(Lead>=0)data.Add("lead="+Lead);
            if(Flock)data.Add("flock="+FlockBirds);
            for(int i=0;i<12;i++)if((Pinned&(1<<i))!=0)data.Add("pin"+i+"="+Pins[i].X+","+Pins[i].Y);
            File.WriteAllLines(path,data);
            return true;
        }catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}
    }
}
