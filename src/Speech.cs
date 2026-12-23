using System;
using System.Drawing;
using System.Windows.Forms;

internal sealed partial class PerchHost {
    readonly Random voice=new Random();
    int voiceId=-1;
    double saidAt=-99,nodAt=-99;
    bool Speaking{get{return voiceId>=0&&(panel==null?Now:panel.SpeechTime)-saidAt<1.25;}}
    Pad pad;
    void ClearVoice(){
        StopPhrase();
        if(voiceId>=0&&panel!=null&&!panel.IsDisposed)panel.Invalidate();
        if(pad!=null&&!pad.IsDisposed)pad.Invalidate();
        voiceId=-1;nodAt=-99;saidAt=-99;
    }
    void DisposeVoice(){
        ResetSound();
        if(pad!=null)pad.Close();
        air.Dispose();
    }
    void ToggleRhythm(){
        pref.Rhythm=!pref.Rhythm;
        if(pref.Rhythm)pref.Chatter=true;else StopCaps();
        ClearVoice();Save();Status();
    }
    void ToggleChirps(){
        pref.Sound=!pref.Sound;
        ClearVoice();ResetSound();
        
        Save();Status();
    }
    void SpeakTick(double now,Point mouse){
        if(!pref.Chatter||paused||field.Held!=null||!air.Alive(now)){
            if(air.Visible)air.Hide();return;
        }
        var w=WindowFor(voiceId);
        if(w==null||!w.Visible||Inside(w.Bird)){
            if(air.Visible)air.Hide();return;
        }
        var b=w.Bird;
        var avoid=panel!=null&&panel.Visible?panel.Bounds:Rectangle.Empty;
        air.Pop(now,Shelter.Zone(b.X,b.Y-b.Foot,field.H),field.Area,avoid,(float)World.Clip(monitor.Bounds.Height/1000d,1,1.85));
    }
    void Mini(){
        if(!pref.Chatter){pref.Chatter=true;Save();}
        if(Hidden)HideFor(0);
        if(Multi){if(field.Birds.Count==0&&panel!=null){panel.Tell("先拖出一只虾鸡，再打开小窗。");return;}}
        else if(!roam)Play(true);else {WakeAll();paused=false;}
        if(pad==null||pad.IsDisposed){
            pad=new Pad(this);pad.FormClosed+=delegate{pad=null;ClearVoice();};
            pad.Show();
        }
        pad.Activate();
        if(panel!=null)panel.Close();
    }
    // Focused local key game. Clicking another window immediately ends the game.
    sealed class Pad:Form{
        readonly PerchHost owner;
        readonly float zoom;
        public Pad(PerchHost host){
            owner=host;Text="虾鸡学舌";
            AutoScaleMode=AutoScaleMode.None;FormBorderStyle=FormBorderStyle.None;
            StartPosition=FormStartPosition.Manual;ShowInTaskbar=false;
            DoubleBuffered=true;BackColor=Color.FromArgb(255,247,224);
            zoom=(float)World.Clip(host.monitor.Bounds.Height/1000d,1,1.85);
            int w=(int)(300*zoom),h=(int)(66*zoom);
            var rect=host.monitor.WorkingArea;
            Bounds=new Rectangle(rect.Left+(rect.Width-w)/2,rect.Bottom-h-(int)(14*zoom),w,h);
            Cursor=Cursors.Hand;
        }
        protected override void OnDeactivate(EventArgs e){
            base.OnDeactivate(e);
            if(!IsDisposed&&IsHandleCreated)BeginInvoke((Action)delegate{if(!IsDisposed&&!ContainsFocus)Close();});
        }
        protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);Close();}
        protected override bool ProcessCmdKey(ref Message m,Keys data){
            if((data&Keys.KeyCode)==Keys.Escape){Close();return true;}
            return owner.Letter(data,m.LParam)||base.ProcessCmdKey(ref m,data);
        }
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;g.ScaleTransform(zoom,zoom);
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            using(var f=new Font("Microsoft YaHei UI",14,FontStyle.Bold,GraphicsUnit.Pixel))
            using(var f2=new Font("Microsoft YaHei UI",12,GraphicsUnit.Pixel))
            using(var c=new SolidBrush(Color.FromArgb(58,43,26))){
                g.DrawRectangle(Pens.Sienna,1,1,298,64);
                g.DrawString("A–Z  ·  空格 / 回车 / 退格",f,c,9,11);
                g.DrawString("点别处或按 Esc 结束",f2,c,12,36);
                if(owner.pref.Chatter&&owner.Speaking)owner.air.PaintTrail(g,owner.Now,219,61,.37f);
                else g.DrawString("叽？",f,Brushes.Sienna,200,20);
            }
        }
    }
    sealed partial class PanelWindow{
        public double SpeechTime{get{return Clock;}}
        public void Spoke(){Invalidate(page==2?ClientRectangle:FrameBox);}
        bool keyGlowing;
        public void KeyFlash(){keyGlowing=true;if(page==2)Invalidate();}
        protected override void OnDeactivate(EventArgs e){
            if(leveling)EndLevel(false);
            if(sizing)FinishSize(false);
            if(!carrying){app.ClearVoice();}
            base.OnDeactivate(e);
        }
        void SoundChoice(string id,int x,string label,bool on,Action act){
            if(hot==id)Highlight(x,404,137);
            Badge("sound",x+13,399,19,-6);
            TextAt(label,x+23,381,95,34,15,on?rust:ink,Face.Pen,0,on);
            float p=x+123;
            Box(p-11,392,24,14,7,on?Hex(0x458B78):Hex(0xC4B4A1));
            Oval(p+(on?6:-4),399,5.1f,5.1f,butter);
            Target(id,x-2,377,147,43,act);
        }
        void DrawKey(char code,string label,float x,int y,int width){
            bool lit=app.litKey==code&&Clock-app.typedAt<.24;
            Box(x-width*.5f,y-12,width,25,5,lit?gold:Color.FromArgb(185,255,253,244),muted,1);
            TextAt(label,x-width*.5f,y-13,width,26,label.Length>1?13:16,lit?rust:ink,label.Length>1?Face.UI:Face.Number,1,true);
        }
        void VoicePage(){
            TextAt("跟我敲两下",417,81,262,35,22,ink,Face.Title,0);
            if(prefs.Lead>=0){
                Badge("sound",586,98,20,-5);
                TextAt(World.Names[prefs.Lead].Replace("虾鸡","")+"领唱",600,84,122,29,15,blue,Face.Pen,0,true);
            }
            TextAt("开启鸡鸣后，空格、回车、退格都能叫一声。",417,111,316,25,15,muted,Face.Pen,0);
            string[] rows={"QWERTYUIOP","ASDFGHJKL","ZXCVBNM"};
            for(int i=0;i<rows.Length;i++)for(int j=0;j<rows[i].Length;j++){
                char ch=rows[i][j];float x=568-(rows[i].Length-1)*15+j*30;
                DrawKey(ch,ch.ToString(),x,151+30*i,26);
            }
            DrawKey(' ',"空格",478,242,98);DrawKey('\r',"回车",569,242,75);
            DrawKey('\b',"退格",661,242,99);
            Dash(424,269,286);
            Check("chatter","字母和鸡语气泡",291,prefs.Chatter,delegate{
                prefs.Chatter=!prefs.Chatter;
                app.ClearVoice();Store(false);
            });
            Check("rhythm","桌面键盘跟随",335,prefs.Rhythm,app.ToggleRhythm);
            TextAt("仅显示按下的 A–Z，识别到密码框时暂停。",422,351,309,22,13,muted,Face.Pen,0);
            SoundChoice("voice",422,"轻声鸡鸣",prefs.Sound,app.ToggleChirps);
            LevelBar();
            Dash(424,427,286);
            Highlight(487,461,163);
            Link("mini","打开学舌小窗",464,435,206,42,app.Mini,true);
        }
    }
}
