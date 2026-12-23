using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Runtime.InteropServices;

internal sealed partial class PerchHost {
    sealed partial class PanelWindow : NotebookForm {
        readonly PerchHost app;
        readonly Preferences prefs;
        const int WidthUnits=768, heightUnits=512;
        int page;
        Bitmap book;
        float scale;
        readonly BufferedGraphicsContext buffers=new BufferedGraphicsContext();
        readonly Dictionary<int,Bitmap> pictures=new Dictionary<int,Bitmap>();
        readonly List<Hit> hits=new List<Hit>();
        string down="",key="",notice="";
        bool moving;
        Point anchor;
        double noticeEnd,refreshAt;
        bool obscured;
        Screen[] screens;
        Rectangle area;
        public PanelWindow(PerchHost host){
            app=host;prefs=app.pref;Text="虾鸡桌宠设置";
            FormBorderStyle=FormBorderStyle.None;AutoScaleMode=AutoScaleMode.None;
            ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;
            BackColor=paper;KeyPreview=true;
            SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.Opaque|ControlStyles.ResizeRedraw,true);
            Place(Cursor.Position);StartMovie();
        }
        void Place(Point p){
            area=Screen.FromPoint(p).WorkingArea;
            scale=Math.Min(MonitorScale(p),Math.Min((area.Width-24f)/WidthUnits,(area.Height-24f)/heightUnits));
            screens=Screen.AllScreens;
            UpdateLayout();
        }
        void UpdateLayout(){
            int w=(int)Math.Round(WidthUnits*scale),h=(int)Math.Round(heightUnits*scale);
            int x=area.Right-w-(int)(18*scale),y=area.Bottom-h-(int)(18*scale);
            if(area.Width>w+app.field.H*3)x-=(int)(app.field.H*2.3);
            Bounds=new Rectangle(Math.Max(area.Left,x),Math.Max(area.Top,y),w,h);
            if(book!=null)book.Dispose();
            book=ImageResource("notebook.png",w,h);currentScene=-1;matte=null;
            // Fit the actual silhouette of the cover, including the irregular paper corners.
            var shape=new Region();shape.MakeEmpty();
            int from=0,lastLeft=-1,lastRight=-1;
            for(int row=0;row<h;row++){
                int left=0,right=w;
                while(left<right&&book.GetPixel(left,row).A<150)left++;
                while(left<right&&book.GetPixel(right-1,row).A<150)right--;
                if(left==lastLeft&&right==lastRight)continue;
                if(lastRight>lastLeft)shape.Union(new Rectangle(lastLeft,from,lastRight-lastLeft,row-from));
                from=row;lastLeft=left;lastRight=right;
            }
            if(lastRight>lastLeft)shape.Union(new Rectangle(lastLeft,from,lastRight-lastLeft,h-from));
            Region=shape;
            buffers.MaximumBuffer=new Size(w+1,h+1);
        }
        public void EnsureVisible(){
            if(Screen.FromControl(this).WorkingArea!=area){
                ClearImages();Place(Cursor.Position);
            }
        }
        public void RefreshState(){
            if(IsDisposed)return;
            Invalidate();
        }
        public void OnClock(double now){
            if(now<refreshAt)return;
            refreshAt=now+1;
            if(notice!=""&&now>=noticeEnd){notice="";Invalidate();}
            bool covered=app.Quiet&&!app.Hidden&&app.pets.Count>0&&!app.pets[0].Visible;
            if(covered!=obscured||app.Hidden&&!double.IsInfinity(app.hideUntil))Invalidate();
            obscured=covered;
        }
        public void Tell(string text){
            notice=text;noticeEnd=app.Now+3.5;Invalidate();
        }
        void Store(bool restart){
            app.Save();
            if(restart)app.Reset();
            if(app.skipSave)Tell("未能保存，本次仍然生效");
        }
        void Ring(){
            app.SelectForDesk(AlbumId);
            if(app.Flock&&!Away(AlbumId)){Tell("先把这只虾鸡拖到桌面上。");return;}
            if(!app.Climb(app.Flock?app.WindowFor(AlbumId).Bird:null)){Tell("把窗口向下挪一点，给它留出落脚的位置");return;}
            Close();
        }
        void ScreenNext(){
            int i=0;while(i<screens.Length&&screens[i].DeviceName!=app.monitor.DeviceName)i++;
            prefs.Display=screens[(i+1)%screens.Length].DeviceName;
            Store(true);
        }
        sealed class Hit{
            public string Id;
            public RectangleF Box;
            public Action Act;
        }
        void Target(string id,float x,float y,float w,float h,Action act){
            hits.Add(new Hit{Id=id,Box=new RectangleF(x,y,w,h),Act=act});
        }
        void Fire(string id){
            Hit target=hits.Find(delegate(Hit item){return item.Id==id;});
            if(target==null)return;
            notice="";
            target.Act();
            if(IsDisposed)return;
            app.Status();RefreshState();Update();
        }
        string At(Point p){
            foreach(var item in hits)if(item.Box.Contains(p.X/scale,p.Y/scale))return item.Id;
            return "";
        }
        protected override void OnMouseDown(MouseEventArgs e){
            base.OnMouseDown(e);
            if(e.Button!=MouseButtons.Left)return;
            key="";down=At(e.Location);startDrag=e.Location;candidate=PickUpAt(down,e.Location);
            if(down=="volume"){StartLevel(e.X);return;}
            if(down=="scale"){StartSize(e);return;}
            if(down==""&&e.Y<52*scale){moving=true;anchor=e.Location;}
            Capture=true;Invalidate();
        }
        protected override void OnMouseMove(MouseEventArgs e){
            base.OnMouseMove(e);
            if(leveling){LevelAt(e.X);return;}
            if(sizing){
                if(Capture&&(e.X!=startDrag.X||prefs.Percent!=startPercent))ShowSize(ScaleAt(e.X),false);
                return;
            }
            if(Pull(e.Location,Platform.Pointer))return;
            if(moving&&Capture){
                var p=Cursor.Position;var bounds=Screen.FromPoint(p).WorkingArea;
                Location=new Point((int)World.Clip(p.X-anchor.X,bounds.Left-Width+90,bounds.Right-90),
                                   (int)World.Clip(p.Y-anchor.Y,bounds.Top,bounds.Bottom-56));
                return;
            }
            string hit=At(e.Location);
            if(hot!=hit){hot=hit;Cursor=hit=="scale"?Cursors.SizeWE:hit==""?Cursors.Default:Cursors.Hand;Invalidate();}
        }
        protected override void OnMouseUp(MouseEventArgs e){
            base.OnMouseUp(e);if(e.Button!=MouseButtons.Left)return;
            if(leveling){EndLevel(false);return;}
            if(sizing){FinishSize(false);return;}
            candidate=-1;
            if(carrying){EndPull(Platform.Pointer,false);Capture=false;return;}
            bool drag=moving;string id=down;
            moving=false;down="";Capture=false;
            if(drag){
                var monitor=Screen.FromControl(this);
                if(monitor.WorkingArea!=area){
                    Point keep=Location;
                    Place(new Point(monitor.WorkingArea.Left+1,monitor.WorkingArea.Top+1));
                    Location=keep;ClearImages();
                }
                Location=new Point(Math.Max(area.Left,Math.Min(Left,area.Right-Width)),Math.Max(area.Top,Math.Min(Top,area.Bottom-Height)));
            }
            if(id!=""&&id==At(e.Location))Fire(id);
            if(!IsDisposed)Invalidate();
        }
        protected override void OnMouseCaptureChanged(EventArgs e){
            base.OnMouseCaptureChanged(e);if(!Capture){if(leveling)EndLevel(false);if(sizing)FinishSize(false);moving=false;EndPull(Platform.Pointer,true);}
        }
        protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hot="";Invalidate();}
        protected override bool ProcessCmdKey(ref Message msg,Keys data){
            if(LevelKey(data)||ScaleKey(data))return true;
            Keys code=data&Keys.KeyCode;
            if(code==Keys.Escape){if(carrying){EndPull(Platform.Pointer,true);Capture=false;}else Close();return true;}
            if(key!=""&&key!="scale"&&key!="volume"&&(code==Keys.Space||code==Keys.Enter)){
                if((msg.LParam.ToInt64()&0x40000000L)==0)Fire(key);
                return true;
            }
            if(app.Letter(data,msg.LParam))return true;
            if(hits.Count>0&&(code==Keys.Tab||code==Keys.Left||code==Keys.Right||code==Keys.Up||code==Keys.Down)){
                int i=hits.FindIndex(delegate(Hit h){return h.Id==key;});
                int offset=((data&Keys.Shift)!=0||code==Keys.Left||code==Keys.Up)?-1:1;
                if(key.StartsWith("bird")&&(code==Keys.Down||code==Keys.Up))offset*=4;
                key=hits[(i+offset+hits.Count)%hits.Count].Id;
                Invalidate();return true;
            }
            if((code==Keys.PageUp||code==Keys.PageDown)){page=(page+(code==Keys.PageDown?1:2))%3;key="";Invalidate();return true;}
            return base.ProcessCmdKey(ref msg,data);
        }
        protected override void Dispose(bool disposing){
            if(disposing){animate.Stop();animate.Dispose();movie.Dispose();matte=null;if(book!=null){book.Dispose();book=null;}ClearImages();buffers.Dispose();}
            base.Dispose(disposing);
        }
        void ClearImages(){foreach(var b in pictures.Values)b.Dispose();pictures.Clear();}
        void PhotoNote(string caption){
            // The lower edge rises from x=84,y=309 to x=350,y=299.
            // Keep ink between the pressed flower and the right paper edge.
            var save=g.Save();
            g.TranslateTransform(213,317.6f);g.RotateTransform(-2.25f);
            TextAt(caption,-124,-10,248,20,14,blue);
            g.Restore(save);
        }
        void Portrait(int id,int center,int floor,int h,bool sticker){
            int token=id*512+h;
            Bitmap img;
            if(!pictures.TryGetValue(token,out img)){
                int edge=(int)Math.Ceiling(h*scale*4/3);
                img=ImageResource("p"+id+".png",edge,edge);
                if(sticker){
                    // Offset translucent ink and an ivory die-cut border beneath each portrait.
                    var result=new Bitmap(edge,edge,PixelFormat.Format32bppPArgb);
                    using(var dc=Graphics.FromImage(result)){
                        using(var tint=new ImageAttributes()){
                            foreach(bool shadow in new[]{true,false}){
                                var cm=new ColorMatrix();cm.Matrix00=cm.Matrix11=cm.Matrix22=0;
                                cm.Matrix40=shadow?.22f:1;cm.Matrix41=shadow?.12f:.998f;cm.Matrix42=shadow?.04f:.96f;
                                cm.Matrix33=shadow?.085f:.98f;tint.SetColorMatrix(cm);
                                for(int i=0;i<12;i++){
                                    double a=i*Math.PI/6;
                                    int dx=(int)Math.Round((shadow?3.0:2.3)*scale*Math.Cos(a));
                                    int dy=(int)Math.Round((shadow?3.0:2.3)*scale*Math.Sin(a)+(shadow?1.7*scale:0));
                                    dc.DrawImage(img,new Rectangle(dx,dy,edge,edge),0,0,edge,edge,GraphicsUnit.Pixel,tint);
                                }
                            }
                        }
                        dc.DrawImageUnscaled(img,0,0);
                    }
                    img.Dispose();img=result;
                }
                pictures[token]=img;
            }
            if(!sticker){
                for(int i=0;i<12;i++)Oval(center-3,floor-.5f,h*(.45f-i*.022f),h*(.080f-i*.005f),Color.FromArgb(13,36,19,2));
            }
            var save=g.Save();g.ResetTransform();
            g.DrawImageUnscaled(img,(int)Math.Round(center*scale-img.Width*.5f),(int)Math.Round(floor*scale-img.Height*330/360f));
            g.Restore(save);
        }
        static readonly string[] notes={
            "晒着晒着，就红了。","下过雪的早晨，差点没找到它。","趁它打盹，闻到了黄油味。","面包师傅也卷不出这样的尾巴。",
            "尾巴上的薯条又少了一根。","它追着极光，在冰面上打滑。","一束光，照出满洞的星星。","远远看去，像一颗会跑的石榴籽。",
            "往左一步，尾巴就换了个颜色。","它好像还在等第一场雪。","最热的午后，它只踩树荫。","电影一开场，它就蹦了起来。"
        };
        void PhotoPage(){
            Badge("logo",61,47,37,-5);
            TextAt("虾鸡观察簿",84,26,153,42,26,ink,Face.Title,0);
            Tracks(226,51,22,.6f,Color.FromArgb(194,rust));
            Tracks(239,44,38,.52f,Color.FromArgb(154,rust));
            int n=PhotoCount,id=AlbumId;
            TextAt(n==1?"No. "+(id+1).ToString("000"):n.ToString("00")+" / 12",239,34,105,28,16,muted,Face.Number,2);
            MovingPhoto();
            bool away=n==1&&Away(id);
            string caption=n==1?notes[id]:"合影时，总有一只看向别处。";
            if(app.paused)caption="正在歇脚，点照片继续漫游。";
            if(app.Playing&&id==prefs.Bird)caption="按住我，就能带我到处走。";
            if(hot=="photo")caption=app.roam?(app.paused?"点照片，继续漫游。":"可以拖出一只，或点照片暂停。"):"按住我，拖到桌面上吧。";
            if(!app.Multi&&(app.home&(1<<id))!=0&&n==1)caption="我回来啦。再拖一次就出门。";
            if(app.Flock&&!away)caption="把我拖出去，和伙伴一起玩。";
            if(away)caption="我在桌面上。点照片叫我回来。";
            if(app.Floating&&!away)caption="拖到哪里，就在哪里等你。";
            if(hot=="play")caption="我陪你玩，想歇了就点安静。";
            if(hot=="flock")caption="想放几只，就从书里拖几只。";
            if(hot=="float")caption="松手就停住，也能放好几只。";
            if(carrying)caption="拖到书外松手，带我去玩吧。";
            if(app.Hidden)caption=double.IsInfinity(app.hideUntil)?"躲起来了，点照片叫它出来。":Math.Ceiling((app.hideUntil-app.Now)/60)+" 分钟后再出来。";
            if(notice!=""||app.skipSave)caption=notice!=""?notice:"设置仅在本次生效";
            PhotoNote(caption);
            Target("photo",48,103,290,197,TriggerPhoto);
            string name=n==1?World.Names[id]:n+" 只虾鸡";
            TextAt(name,81,342,225,46,31,ink,Face.Title);
            if(!app.roam){
                for(int j=0;j<2;j++){
                    int step=j==0?-1:1,x=193+step*111;
                    string title=j==0?"previous":"next";
                    Color c=hot==title?rust:muted;
                    Line(c,2,x-step*3,357,x+step*4,364,x-step*3,371);
                    Target(title,x-21,344,42,40,delegate{Pick((id+step+12)%12);});
                }
            }
            ModeStrip();
        }

        void Link(string id,string text,int x,int y,int w,int h,Action act,bool red){
            Color c=red||hot==id?rust:blue;
            int margin=0;
            if(id=="jump"||id=="back"||id=="lock"||id=="collect"){
                Badge(id,x+22,y+h*.5f,23,id=="jump"?-5:4);margin=22;
            }
            if(hot==id)Pencil(x+12,y+h/2+12,w-24,c,1.1f);
            TextAt(text,x+margin,y,w-margin,h,15,c,Face.Pen,1,red);
            Target(id,x,y,w,h,act);
        }
        void Heading(){
            for(int j=0;j<3;j++){
                int k=j,x=416+j*88;
                string id=k==0?"collection":k==1?"settings":"talk";
                bool selected=page==k;
                Badge(id,x+19,50,26,k==0?-7:k==1?8:5);
                TextAt(k==0?"图鉴":k==1?"设置":"学舌",x+32,30,48,41,20,selected||hot==id?rust:muted,Face.Pen,1,selected);
                if(selected)Pencil(x+9,70,65,rust,2.25f);
                Target(id,x,30,84,45,delegate{page=k;key="";});
            }
            Color c=hot=="close"?rust:muted;
            if(hot=="close")RingMark(708,50,29,29,rust);
            Line(c,2,702,44,714,56);Line(c,2,701,56,714,44);
            Target("close",687,29,42,42,Close);
        }
        void Choose(){
            if(sizing){ScalePreview();return;}
            for(int i=0;i<12;i++){
                int k=i,x=453+(i%4)*78,y=121+(i/4)*103;
                string id="bird"+i;
                bool selected=app.roam?(PartyChoice&(1<<i))!=0:i==AlbumId;
                if(selected){
                    RingMark(x,y+2,71,73,Color.FromArgb(208,rust));
                }else if(hot==id){
                    Oval(x,y+1,35,36,Color.FromArgb(100,gold));
                }
                Portrait(i,x,y+31,hot==id?63:57,true);
                if(!app.roam&&Away(i)){Oval(x-27,y-24,5.6f,5.6f,butter);Oval(x-27,y-24,4.3f,4.3f,Hex(0x378B83));}
                if(selected){
                    int a=x+28,b=y-24;
                    Oval(a,b,8.5f,8.5f,rust);Line(paper,1.9f,a-4,b,a-1,b+3,a+4,b-4);
                }
                TextAt(World.Names[i].Replace("虾鸡",""),x-38,y+38,76,25,16,selected?rust:ink,Face.Pen,1,selected);
                Target(id,x-38,y-38,76,102,delegate{Pick(k);});
            }
            if(app.roam){
                TextAt("已选 "+ChosenCount+" 只",412,392,78,35,14,muted,Face.Pen,0);
                Link("trio","默认三只",491,392,87,34,delegate{StageGroup(1|8|1024);},false);
                Link("all",PartyChoice==4095?"留一只":"全选",579,392,59,34,delegate{StageGroup(PartyChoice==4095?1<<prefs.Bird:4095);},false);
                Link("apply",pendingParty<0?"已上桌":"放上桌",642,392,81,34,SendGroup,pendingParty>=0);
            }else if(app.Flock){
                int count=app.field.Birds.Count;
                Oval(423,409,4.5f,4.5f,Hex(0x378B83));
                TextAt("桌面 "+count+" / 12",433,392,94,34,14,blue,Face.UI,0,true);
                TextAt(app.Locked?"Alt 拖动":count==12?"都到齐啦":"逐只拖出",526,392,86,34,14,muted);
                if(count>0)Link("collect","全部收回",613,392,107,34,app.CollectAll,false);
            }else{
                string hint=Away(AlbumId)?"抓住桌上的虾鸡，拖回书里就能收好。":"按住照片里的虾鸡，拖到桌面上玩。";
                if(!app.Floating&&app.outNow!=0)hint="再拖一只就能一起放养，绿点表示已上桌。";
                if(app.Floating)hint=prefs.FloatPass?"按住 Alt 可以拖动，松开继续穿透。":"绿点表示已上桌。把虾鸡拖回书里就能收好。";
                if(app.Hidden)hint="虾鸡已隐藏，点照片恢复显示。";
                if(hot=="scale"||hot=="resetSize")hint="滚轮微调大小，点百分比恢复 100%。";
                TextAt(hint,410,391,319,34,14,muted);
            }
            DrawScale();
        }
        void Check(string id,string text,int y,bool value,Action act){
            bool enabled=act!=null;
            Color c=!enabled?muted:hot==id?rust:ink;
            int x=692;
            TextAt(text,424,y-19,230,39,18,c,Face.Pen,0);
            if(enabled){
                Box(x-10,y-10,20,20,3,Color.Transparent,c,1.3f);
                if(value)Line(rust,2.9f,x-7,y-1,x-2,y+6,x+12,y-12);
                Target(id,420,y-22,299,44,act);
            }else TextAt(value?"已开启":"已关闭",598,y-19,111,39,15,muted,Face.Pen,2);
        }
        void PrefPage(){
            Check("full","全屏时隐藏",110,prefs.Full,delegate{prefs.Full=!prefs.Full;Store(false);});
            Dash(425,137,284);
            Check("pass",app.Floating?"无重力时鼠标穿透":app.roam?"漫游穿透（按 Alt 互动）":"安静、陪玩和放养时穿透",163,app.Locked,app.ToggleLock);
            Dash(425,190,284);
            Check("auto",app.roam?"自动跳上窗口":"漫游时自动跳窗",216,app.auto,delegate{
                app.auto=!app.auto;app.field.Auto=app.roam&&app.auto;Store(false);
            });
            Dash(425,243,284);
            if(app.roam)Check("pause","暂停活动",269,app.paused,delegate{app.paused=!app.paused;app.last=app.Now;});
            else TextAt(app.Locked?"按住 Alt，就能右击或拖动虾鸡。":"右击虾鸡打开小面板，按住左键拖动。",419,254,308,34,15,blue,Face.Pen,0);
            if(screens.Length>1){
                int i=0;while(i<screens.Length&&screens[i].DeviceName!=app.monitor.DeviceName)i++;
                TextAt("屏幕 "+(i+1)+"  "+app.monitor.Bounds.Width+" × "+app.monitor.Bounds.Height,424,305,185,40,15,ink,Face.Pen,0);
                Link("display","切换屏幕",614,305,100,40,ScreenNext,false);
            }
            Dash(424,354,286);
            if(app.Hidden)Link("visibility","恢复显示",491,367,150,46,delegate{app.HideFor(0);},false);
            else{
                Link("snooze","隐藏 30 分钟",412,367,145,46,delegate{app.HideFor(1800);},false);
                Link("visibility","隐藏到手动恢复",562,367,165,46,delegate{app.HideFor(double.PositiveInfinity);},false);
            }
            Dash(424,425,286);
            Link("quit","退出桌宠",495,433,145,43,delegate{app.ExitThread();},true);
        }
        protected override void OnPaint(PaintEventArgs e){
            if(IsDisposed||book==null||ClientSize.Width==0||ClientSize.Height==0)return;
            SetScene();
            var small=FrameBox;
            if(FrameBox.Contains(e.ClipRectangle)&&hits.Count>0&&down==""&&key==""){
                using(var regionBuffer=buffers.Allocate(e.Graphics,small)){
                    g=regionBuffer.Graphics;
                    g.SmoothingMode=SmoothingMode.AntiAlias;
                    g.DrawImage(book,small,small,GraphicsUnit.Pixel);
                    g.ScaleTransform(scale,scale);MovingPhoto();
                    regionBuffer.Render(e.Graphics);g=null;
                }
                return;
            }
            using(var buffer=buffers.Allocate(e.Graphics,ClientRectangle)){
                g=buffer.Graphics;g.Clear(paper);g.SmoothingMode=SmoothingMode.AntiAlias;
                g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
                g.DrawImageUnscaled(book,0,0);g.ScaleTransform(scale,scale);hits.Clear();
                PhotoPage();Heading();if(page==0)Choose();else if(page==1)PrefPage();else VoicePage();
                foreach(Hit h in hits){
                    RectangleF b=h.Box;
                    if(down==h.Id&&hot==h.Id)Box(b.X,b.Y,b.Width,b.Height,7,Color.FromArgb(23,71,38,12));
                    if(key==h.Id&&key!="scale"&&key!="volume")Box(b.X+1,b.Y+1,b.Width-2,b.Height-2,8,Color.Empty,blue,1.3f);
                }
                buffer.Render(e.Graphics);g=null;
            }
        }

    }
}
