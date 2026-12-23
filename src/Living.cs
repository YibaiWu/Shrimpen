using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

internal sealed partial class PerchHost{
    // A bit in home means that pet is only in the book. A bit in outNow means
    // its photo is empty. Multi-pet modes save membership after each drop.
    int home,outNow;
    bool Inside(Chick b){return (home&(1<<b.Id))!=0;}
    bool Outside(Chick b){return (outNow&(1<<b.Id))!=0;}
    PerchSprite WindowFor(int id){foreach(var sprite in pets)if(sprite.Bird.Id==id)return sprite;return null;}
    void Awake(Chick b){
        if(!Inside(b))return;
        home&=~(1<<b.Id);
        b.Y=field.Floor;b.On=b.Ignore=IntPtr.Zero;b.Vx=b.Vy=b.Foot=b.Tilt=0;
        b.Home=b.Goal=b.X;b.Set(Pose.Peer,1.2);
        if(!field.Birds.Contains(b))field.Birds.Add(b);
    }
    void WakeAll(){
        if(Multi||home==0)return;
        foreach(var w in pets)Awake(w.Bird);
        Actors.Trim(Mask);Status();
    }
    void Nest(Chick b){
        var w=WindowFor(b.Id);if(w==null)return;
        if(field.Held==b)field.Release();
        w.Unhook();w.Hide();
        if(Floating){pref.Pinned&=~(1<<b.Id);Save();}
        field.Birds.Remove(b);home|=1<<b.Id;outNow&=~(1<<b.Id);
        if(Flock)RememberFlock();
        if(lastActive==b.Id)lastActive=field.Birds.Count==0?-1:field.Birds[0].Id;
        w.ReleaseSurface();
        ClearVoice();
        if(!roam&&Playing)Play(false);
        Actors.Trim(Mask&~home);
        if(panel!=null)panel.Arrive(b.Id);
        Status();
    }
    void MouseReturned(Chick b,Point point){
        if(panel!=null&&panel.CanReceive(point)){Nest(b);return;}
        if(Flock)lastActive=b.Id;
        if(Floating){DropPin(b);return;}
    }
    void Fetch(int id,Point pointer){
        if(Hidden)HideFor(0);
        // A second deliberate drag extends the first session in place. A
        // single click in the catalogue is still only a preview.
        if(!Multi&&!roam&&id!=pref.Bird&&field.Birds.Count>0&&
           (outNow!=0||Playing||pets[0].Visible))StartFlock();
        if(!roam)SelectForDesk(id);
        if(Flock&&WindowFor(id)==null)Attach(new Chick(id){X=pointer.X,Y=pointer.Y});
        var w=WindowFor(id);if(w==null)return;
        var b=w.Bird;
        Awake(b);paused=false;
        if(!roam&&!Multi)Play(true);
        outNow|=1<<id;
        w.SetThrough(false);
        b.X=pointer.X;b.Y=pointer.Y+field.H*.49;b.Dir=1;
        field.Hold(b,pointer.X,pointer.Y);field.Move(pointer.X,pointer.Y,.02);
        ClearVoice();last=Now;pulse.Interval=16;
        w.Present();if(!w.Visible)w.Show();
        Platform.SetWindowPos(w.Handle,new IntPtr(-1),0,0,0,0,0x13);
        Status();
    }
    void PlaceBird(Point pointer,bool cancel){
        var b=field.Held;if(b==null)return;
        if(cancel||panel==null||panel.CanReceive(pointer)){Nest(b);return;}
        field.Move(pointer.X,pointer.Y,.02);
        if(Floating){field.Release();DropPin(b);return;}
        field.Bars=Rails.Read(field.Area,(int)(field.H*1.14),pid);
        field.Release();
        if(Flock){
            lastActive=pref.Bird=b.Id;WindowFor(b.Id).SetThrough(Pass);
            RememberFlock();
        }
        Status();
    }
    void CleanCache(){
        ClearVoice();ResetSound();
        foreach(var w in pets)if(!w.Visible)w.ReleaseSurface();
        air.ClearNotes();
        Actors.Trim(0);Actors.Trim(Mask&~home);
        if(panel!=null)panel.TrimArtwork();
        Status();
    }
    void TouchPhoto(){
        if(Hidden){HideFor(0);return;}
        if(!roam&&outNow!=0){Nest(pets[0].Bird);return;}
        if(home!=0)WakeAll();
        if(roam){paused=!paused;last=Now;}
        else Play(true);
    }
    sealed partial class PanelWindow {
        readonly Actors.Album movie=new Actors.Album();
        readonly Timer animate=new Timer{Interval=62};
        Point startDrag;
        int candidate=-1;
        bool carrying;
        int returning=-1;
        double cameBack=-99;
        long lastPicture=-1;
        bool receiveHint;
#if PANEL_TEST
        double timeOverride=-1;
#else
        readonly double timeOverride=-1;
#endif
        double Clock{get{return timeOverride<0?app.Now:timeOverride;}}
        Rectangle FrameBox{get{return Rectangle.FromLTRB((int)(39*scale),(int)(85*scale),(int)Math.Ceiling(352*scale),(int)Math.Ceiling(294*scale));}}
        public bool CanReceive(Point at){return Visible&&!IsDisposed&&Bounds.Contains(at);}
        public void TrimArtwork(){
            movie.Shrink(0);ClearImages();lastPicture=-1;
            Tell("已清理暂时用不到的动画缓存");
        }
        public void Arrive(int id){
            cameBack=Clock;returning=id;lastPicture=-1;Invalidate();
        }
        void StartMovie(){
            animate.Tick+=delegate{
                if(!Visible||IsDisposed||WindowState==FormWindowState.Minimized)return;
                double t=Clock;
                bool over=app.field.Held!=null&&CanReceive(Platform.Pointer);
                if(over!=receiveHint){receiveHint=over;Invalidate();}
                if(keyGlowing&&t-app.typedAt>=.24){keyGlowing=false;if(page==2)Invalidate();}
                if(sizing){Invalidate();return;}
                bool speaking=app.Speaking;
                bool active=ContainsFocus||speaking||over||carrying;
                int interval=speaking?26:active?55:160;
                if(animate.Interval!=interval)animate.Interval=interval;
                long stamp=0;
                for(int k=0;k<Math.Min(3,PhotoCount);k++){
                    int id=PhotoId(k);
                    stamp=stamp*600+(Away(id)?599:Shot(id,t));
                }
                if(speaking||t-app.saidAt<1.4||t-cameBack<.45)stamp=-2;
                if(lastPicture!=stamp||stamp<0){lastPicture=stamp;Invalidate(FrameBox);}
                if(!speaking&&!app.Reading&&app.voiceId>=0)app.ClearVoice();
            };
            animate.Start();
        }
        int Shot(int id,double time){
            double t=(time*(.96+.013*(id%6))+.65*(id%7))%9.8;
            int action=0;double part=time*.48+id*.11;
            double talk=time-app.nodAt;
            if(id==app.voiceId&&app.streak>=5&&talk>=0&&talk<.38){action=3;part=talk/.38;}
            else if(id==app.voiceId&&talk>=0&&talk<.47){action=1;part=talk/.47;}
            else if(t>=2.3&&t<3.88){action=1;part=(t-2.3)/1.58;}
            else if(t>=5.4&&t<6.43){action=2;part=(t-5.4)/1.03;}
            else if(t>=8.4&&t<9.18){action=3;part=(t-8.4)/.78;}
            return id*48+action*12+Math.Min(11,(int)((part-Math.Floor(part))*12));
        }
        void LiveBird(int slot,int x,int floor,int size){
            int id=PhotoId(slot);
            if(Away(id))return;
            double t=Clock;
            float hop=0;
            if(id==returning&&t>=cameBack&&t<cameBack+.4)
                hop=(float)(14*Math.Sin((t-cameBack)*Math.PI/.4));
            var img=movie.FrameAt(slot,Shot(id,t));
            for(int i=0;i<10;i++)Oval(x-3,floor,size*(.43f-i*.024f),size*(.073f-i*.005f),Color.FromArgb(15,40,17,0));
            float z=size/216f;
            g.InterpolationMode=InterpolationMode.HighQualityBilinear;
            g.PixelOffsetMode=PixelOffsetMode.Half;
            g.DrawImage(img,new RectangleF(x-144*z,floor-265*z-hop,288*z,288*z),new RectangleF(0,0,288,288),GraphicsUnit.Pixel);
        }
        int currentScene=-1;
        PhotoMatte matte;
        void SetScene(){
            if(book==null||app.pets.Count==0)return;
            int id=AlbumId;
            if(id==currentScene)return;
            if(matte==null)matte=new PhotoMatte(book,scale);
            using(var s=typeof(PanelWindow).Assembly.GetManifestResourceStream("scene"+(id/4)+".png"))
            using(var sheet=new Bitmap(s)){
                int w=sheet.Width/2,h=sheet.Height/2;
                matte.Paste(book,sheet,new RectangleF(id%2*w+5,(id/2)%2*h+5,w-10,h-10));
            }
            currentScene=id;
        }
        bool HasCaption{get{return prefs.Chatter&&app.Speaking&&!carrying&&app.voiceId>=0&&(app.roam||app.voiceId==AlbumId)&&(app.outNow&(1<<app.voiceId))==0;}}
        bool RoomForSpeech{get{return page==2||HasCaption;}}
        void MovingPhoto(){
            var saved=g.Save();int n=PhotoCount;
            movie.Shrink(Math.Min(n,3));
            using(var clip=new GraphicsPath()){
                clip.AddPolygon(new[]{new PointF(42,103),new PointF(341,87),new PointF(349,298),new PointF(49,309)});
                g.SetClip(clip,CombineMode.Intersect);
            }
            bool lower=RoomForSpeech;
            if(n==1)LiveBird(0,202,lower?281:270,lower?129:145);
            else{
                if(n>=3)LiveBird(2,274,lower?239:232,lower?83:87);
                LiveBird(1,n==2?137:118,lower?253:248,98);
                LiveBird(0,n==2?237:200,280,116);
            }
            if(receiveHint){
                Box(100,263,187,30,14,Color.FromArgb(228,paper));
                TextAt("松手，回到照片里",101,263,185,29,16,rust,Face.Pen,1,true);
            }else if(HasCaption){
                app.air.PaintNotes(g,Clock,202,148,.87f);
            }
            g.Restore(saved);
        }
        int PickUpAt(string target,Point point){
            if(target.StartsWith("bird")){int item=Int32.Parse(target.Substring(4));return Away(item)?-1:item;}
            if(target!="photo"||app.Hidden)return -1;
            int n=PhotoCount;
            float x=point.X/scale,y=point.Y/scale;
            for(int i=0;i<Math.Min(n,3);i++){
                int id=PhotoId(i);
                if(Away(id))continue;
                float cx=i==0?(n==1?202:n==2?237:200):i==1?(n==2?137:118):274;
                bool lower=RoomForSpeech;
                float floor=i==0?(n==1?(lower?281:270):280):i==1?(lower?253:248):(lower?239:232);
                float h=i==0?(n==1?(lower?129:145):116):i==1?98:lower?83:87;
                if(Math.Abs(x-cx)<h*.5f&&y<=floor+5&&y>=floor-1.06f*h)return id;
            }
            return -1;
        }
        bool Pull(Point local,Point absolute){
            if(!Capture||candidate<0)return false;
            if(!carrying){
                if(Math.Abs(local.X-startDrag.X)+Math.Abs(local.Y-startDrag.Y)<Math.Max(7,scale*5))return false;
                int id=candidate;
                if(app.roam&&(app.Mask&(1<<id))==0){StageGroup(prefs.Party|(1<<id));SendGroup();}
                if(!app.roam)browsing=id;
                carrying=true;notice="";down=hot=key="";Cursor=Cursors.SizeAll;
                app.Fetch(id,absolute);Invalidate();
            }else if(app.field.Held!=null)app.field.Move(absolute.X,absolute.Y,.016);
            return true;
        }
        void EndPull(Point p,bool cancel){
            bool drop=carrying;
            carrying=false;candidate=-1;receiveHint=false;down="";
            if(drop){
                app.PlaceBird(p,cancel);Cursor=Cursors.Default;
                if(!IsDisposed)Invalidate();
            }
        }
    }
}
