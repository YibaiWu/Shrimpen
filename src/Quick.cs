using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

internal sealed partial class PerchHost {
    QuickWindow quick;
    void CloseQuick(){
        if(quick!=null)quick.Close();
    }
    void OpenQuick(Chick bird){
        if(disposed||bird==null||Inside(bird)||field.Held!=null)return;
        StopCaps();CloseQuick();ClearVoice();
        quick=new QuickWindow(this,bird);
        quick.FormClosed+=delegate{quick=null;last=Now;};
        quick.Show();
#if !PANEL_TEST
        if(quick!=null)quick.Activate();
#endif
    }
    sealed partial class PanelWindow {
        public void LookAt(int id,bool showCollection){
            if(showCollection)page=0;
            if(!app.roam)browsing=id;
            lastPicture=-1;Invalidate();
        }
    }
    sealed partial class QuickWindow : NotebookForm {
        const int W=288,H=318,LeftEnd=92,RightEnd=213;
        readonly PerchHost app;
        readonly Preferences p;
        readonly Chick bird;
        readonly Bitmap portrait;
        readonly float zoom;
        readonly Color green=Hex(0x368273),cream=Hex(0xFFFAEE);
        readonly string[] levels={"偶尔","适中","活泼"};
        int Current {get{return app.ModeIndex;}}
        string pressed="";
        bool Sliding {get{return pressed=="volume"||pressed=="size";}}
        double resized=-90;
        public QuickWindow(PerchHost host,Chick pick){
            app=host;p=app.pref;bird=pick;
            FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;
            DoubleBuffered=true;AutoScaleMode=AutoScaleMode.None;
            ShowInTaskbar=false;TopMost=true;BackColor=cream;Text=World.Names[pick.Id]+" · 快捷设置";
            var area=app.field.Area;
            float dpi=MonitorScale(new Point((int)bird.X,(int)bird.Y));
#if PANEL_TEST
            dpi=1.5f;
#endif
            zoom=Math.Min(dpi,Math.Min((area.Width-20f)/W,(area.Height-20f)/H));
            ClientSize=new Size((int)Math.Round(W*zoom),(int)Math.Round(H*zoom));
            using(var path=Round(0,0,Width,Height,15*zoom))Region=new Region(path);
            portrait=ImageResource("p"+bird.Id+".png",132,132);
            var zone=Shelter.Zone(bird.X,bird.Y-bird.Foot,app.field.H);
            int gap=(int)(9*zoom),x=zone.Left+(zone.Width-Width)/2,y=zone.Top+(zone.Height-Height)/2;
            var choices=new[]{new Point(zone.Left-Width-gap,y),new Point(zone.Right+gap,y),
                new Point(x,zone.Top-Height-gap),new Point(x,zone.Bottom+gap)};
            long best=long.MaxValue;
            foreach(var pt in choices){
                var at=new Point((int)World.Clip(pt.X,area.Left+6,area.Right-Width-6),
                                 (int)World.Clip(pt.Y,area.Top+6,area.Bottom-Height-6));
                var r=new Rectangle(at,Size);
                long score=Math.Abs(pt.X-at.X)+Math.Abs(pt.Y-at.Y);
                var overlap=Rectangle.Intersect(r,zone);
                score+=100L*overlap.Width*overlap.Height;
                if(app.panel!=null&&app.panel.Visible){
                    var cover=Rectangle.Intersect(r,app.panel.Bounds);
                    score+=cover.Width*cover.Height;
                }
                if(score<best){best=score;Location=at;}
            }
        }
        void Slider(int y,bool size){
            string id=size?"size":"volume";
            int amount=size?p.Percent:p.Sound?p.Volume:0;
            Badge(size?"ruler":"sound",28,y,22,-6);
            TextAt(size?"大小":"音量",43,y-15,40,30,14,ink,Face.UI,0);
            float portion=size?(float)Math.Log10(amount/(double)Preferences.MinScale):amount/100f;
            float k=LeftEnd+portion*(RightEnd-LeftEnd);
            Line(Hex(0xE2D6C4),5,LeftEnd,y,RightEnd,y);
            if(k>LeftEnd)Line(size?Hex(0xED9449):green,5,LeftEnd,y,k,y);
            if(hot==id||pressed==id)Oval(k,y,11,11,Color.FromArgb(99,gold));
            Blob(k,y,6.5f,6.5f,size?lemon:p.Sound?aqua:butter,1.45f);
            if(!size&&!p.Sound)Line(rust,2,21,y+8,35,y-8);
            TextAt(amount==0?"静音":amount+"%",218,y-15,54,30,14,amount==0?muted:rust,amount==0?Face.UI:Face.Number,2,true);
        }
        void Switch(int x,string label,string id,bool on){
            if(hot==id)Highlight(x,251,58);
            TextAt(label,x,232,70,32,14,ink,Face.UI,0);
            Box(x+76,240,32,17,9,on?green:Hex(0xCEBEAC));
            Oval(x+(on?99:85),248.5f,6,6,cream);
        }
        protected override void OnPaint(PaintEventArgs e){
            g=e.Graphics;g.Clear(cream);
            g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.ScaleTransform(zoom,zoom);
            Box(.65f,.65f,W-1.3f,H-1.3f,14,cream,Hex(0xBF9169),1.3f);
            Oval(40,34,24,24,Hex(0xFFE6A3));
            g.DrawImage(portrait,new Rectangle(13,6,54,54));
            bool group=app.field.Birds.Count>1;
            TextAt(World.Names[bird.Id],74,8,group?102:155,28,21,ink,Face.Title,0);
            string sub=app.Locked?"按住 Alt 可以拖动和右击":app.paused?"正在休息":"第 "+(bird.Id+1).ToString("00")+" 号  ·  "+new[]{"安静陪伴","陪你玩呢","放养中 · "+app.field.Birds.Count+" 只","自由漫游","悬在空中"}[Current];
            TextAt(sub,74,33,166,21,12,muted,Face.UI,0);
            if(group){
                bool lead=p.Lead==bird.Id;
                Box(176,10,71,24,12,lead?green:hot=="lead"?gold:Hex(0xFFE8A5));
                TextAt(lead?"领唱中":"让它领唱",176,9,71,26,13,lead?cream:ink,Face.UI,1,true);
            }else{
                Tracks(207,23,29,.72f,Hex(0xE4BF86));Tracks(222,15,41,.51f,Hex(0xE4BF86));
            }
            if(hot=="x")Oval(263,24,12,12,paper);
            Line(hot=="x"?rust:muted,1.9f,258,19,268,29);Line(hot=="x"?rust:muted,1.9f,258,29,268,19);
            Dash(17,64,254);
            for(int i=0;i<ModeTags.Length;i++){
                int mid=38+i*53;bool selected=Current==i;
                Badge(ModeTags[i],mid,85,27,i==1?-9:i==3?5:0);
                int n=i==4?46:33;
                if(selected)Highlight(mid-n/2,113,n);
                if(hot==ModeTags[i])Pencil(mid-n/2,121,n,rust,1);
                TextAt(ModeNames[i],mid-26,96,52,26,14,selected?rust:ink,Face.UI,1,selected);
            }
            Dash(17,128,254);
            Slider(146,true);Slider(179,false);
            Badge("watch",28,213,21,-6);
            TextAt("鸡叫",43,198,44,30,14,ink,Face.UI,0);
            for(int j=0;j<3;j++){
                int x=86+63*j;bool chosen=p.Frequency==j;
                if(chosen||hot=="f"+j)Box(x,201,57,25,12,chosen?Hex(0xFFE5A0):paper);
                TextAt(levels[j],x,200,57,26,14,chosen?rust:muted,Face.UI,1,chosen);
            }
            Switch(18,"字母气泡","talk",p.Chatter);Switch(160,"键盘跟随","beat",p.Rhythm);
            Dash(17,270,254);
            string[] actions={"collection","lock","collect"};
            string[] captions={"观察簿",app.Locked?"解锁":"穿透","收回"};
            for(int j=0;j<3;j++){
                int x=23+89*j;
                if(hot==actions[j])Highlight(x+18,298,j==0?44:32);
                Badge(actions[j],x+9,293,22,j==0?-6:0);
                TextAt(captions[j],x+23,277,56,32,14,hot==actions[j]?rust:ink,Face.UI,0);
            }
        }
        string Hit(Point pt){
            float x=pt.X/zoom,y=pt.Y/zoom;
            if(x<0||y<0||x>=W||y>=H)return "";
            if(app.field.Birds.Count>1&&x>=174&&x<249&&y>=6&&y<37)return "lead";
            if(y<61)return x>240?"x":"collection";
            if(y>=65&&y<128)return ModeTags[(int)World.Clip((x-12)/53,0,4)];
            if(y>=130&&y<163)return x<80||x>=225?"normal":"size";
            if(y>=163&&y<196)return x<80||x>=225?"mute":"volume";
            if(y>=196&&y<231&&x>=83)return "f"+(int)World.Clip((x-83)/63,0,2);
            if(y>=231&&y<268)return x<145?"talk":"beat";
            if(y>272)return x<106?"collection":x<193?"lock":"collect";
            return "";
        }
        void Slide(int px,bool final){
            double t=World.Clip((px/zoom-LeftEnd)/(RightEnd-LeftEnd),0,1);
            if(pressed=="size"){
                p.Percent=(int)Math.Round(Preferences.MinScale*Math.Pow(10,t));
                if(final||app.Now-resized>=.03){PreviewSize();resized=app.Now;}
            }else{
                int v=(int)Math.Round(100*t);p.Sound=v>0;
                if(p.Sound)p.Volume=v;
                if(final)PreviewSound();
            }
            Invalidate();
        }
        void PreviewSize(){
            app.ApplyScale();
            foreach(var pet in app.pets)if(pet.Visible&&pet.NeedsScaleFrame)pet.Present();
        }
        void PreviewSound(){
            if(!p.Sound)app.ResetSound();
        }
        void Commit(){app.Save();app.Status();Invalidate();}
        void Fire(string id){
            if(id=="x"){Close();return;}
            if(id=="lead"){app.ChooseSinger(bird);Invalidate();return;}
            if(id=="collection"){Close();app.OpenPanel();app.panel.LookAt(bird.Id,true);return;}
            if(id=="collect"){Close();app.Nest(bird);return;}
            int n=Array.IndexOf(ModeTags,id);
            if(n>=0){
                Close();
                if(n==Current){
                    app.paused=false;app.Status();return;
                }
                p.Bird=bird.Id;
                if(n==4){
                    app.RecordPin(bird);app.StartFloating(bird.Id);
                }else if(n==2)app.StartFlock();
                else if(n==3){
                    p.Party|=1<<bird.Id;app.Mode(true);
                }else{
                    app.Mode(false);if(n==1)app.Play(true);
                }
                if(app.panel!=null)app.panel.LookAt(bird.Id,false);
                app.Save();return;
            }
            if(id=="normal"){p.Percent=100;PreviewSize();}
            else if(id=="mute"){p.Sound=!p.Sound;PreviewSound();}
            else if(id=="lock"){app.ToggleLock();Invalidate();return;}
            else if(id=="talk"){p.Chatter=!p.Chatter;app.ClearVoice();}
            else if(id=="beat"){app.ToggleRhythm();Invalidate();return;}
            else if(id.StartsWith("f"))p.Frequency=id[1]-'0';
            else return;
            Commit();
        }
        protected override void OnMouseMove(MouseEventArgs e){
            base.OnMouseMove(e);
            if(Sliding){Slide(e.X,false);return;}
            string tag=Hit(e.Location);
            if(hot==tag)return;
            hot=tag;Cursor=hot=="size"||hot=="volume"?Cursors.SizeWE:hot.Length>0?Cursors.Hand:Cursors.Default;
            Invalidate();
        }
        protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hot="";Invalidate();}
        protected override void OnMouseDown(MouseEventArgs e){
            base.OnMouseDown(e);
            if(e.Button!=MouseButtons.Left)return;
            pressed=Hit(e.Location);
            if(Sliding){Capture=true;Slide(e.X,false);}
        }
        protected override void OnMouseUp(MouseEventArgs e){
            base.OnMouseUp(e);
            if(e.Button!=MouseButtons.Left)return;
            string tag=pressed;
            if(Sliding){
                Slide(e.X,true);pressed="";Capture=false;Commit();
            }else{
                pressed="";
                if(tag.Length>0&&tag==Hit(e.Location))Fire(tag);
            }
        }
        protected override bool ProcessCmdKey(ref Message m,Keys keys){
            if(keys==Keys.Escape){Close();return true;}
            return base.ProcessCmdKey(ref m,keys);
        }
        protected override void OnFormClosing(FormClosingEventArgs e){
            if(Sliding&&!app.disposed){if(pressed=="size")PreviewSize();Commit();}
            base.OnFormClosing(e);
        }
#if PANEL_TEST
        protected override bool ShowWithoutActivation {get{return true;}}
#else
        protected override void OnDeactivate(EventArgs e){
            base.OnDeactivate(e);
            if(!IsDisposed&&IsHandleCreated)BeginInvoke((Action)delegate{if(!IsDisposed&&!ContainsFocus)Close();});
        }
#endif
        protected override void Dispose(bool disposing){
            if(disposing&&portrait!=null)portrait.Dispose();
            base.Dispose(disposing);
        }
    }
}
