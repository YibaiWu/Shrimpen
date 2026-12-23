using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Windows.Forms;

internal sealed partial class PerchSprite : Form{
    [StructLayout(LayoutKind.Sequential)]struct DIB{
        public uint header;public int width,height;public ushort planes,bpp;
        public uint compression,bytes;public int xppm,yppm;public uint used,important;
    }
    [StructLayout(LayoutKind.Sequential,Pack=1)]struct Blend{public byte op,flags,alpha,format;}
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr source);
    [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr h,ref DIB info,uint use,out IntPtr pixels,IntPtr handle,uint off);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr h,IntPtr item);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
    [DllImport("user32.dll",SetLastError=true)] static extern bool UpdateLayeredWindow(IntPtr win,IntPtr screen,ref Point at,ref Size sz,IntPtr dc,ref Point from,uint key,ref Blend blend,uint flags);
    [DllImport("user32.dll")]static extern int GetWindowLongW(IntPtr h,int what);
    [DllImport("user32.dll")]static extern int SetWindowLongW(IntPtr h,int index,int val);
    public readonly Chick Bird;
    readonly World world;
    IntPtr mem,dib,old;
    Bitmap bmp;Graphics draw;
    int edge,foot;
    public bool ClickThrough;
    public readonly Shelter Shelter=new Shelter();
    bool gripping;
    public Action<Message> Caps;
    public Action<Chick> OpenOptions;
    public Action<Chick,Point> Released;
    public PerchSprite(World w,Chick b){
        world=w;Bird=b;AutoScaleMode=AutoScaleMode.None;
        FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;
        ShowInTaskbar=false;TopMost=true;Text=World.Names[b.Id];Cursor=Cursors.Hand;
        edge=(int)Math.Ceiling(world.H*.98)*2;foot=(int)Math.Ceiling(edge*.782);
        Location=Origin();Size=new Size(edge,edge);
    }
    public void SyncScale(){
        int next=(int)Math.Ceiling(world.H*.98)*2;
        if(next!=edge){ReleaseSurface();edge=next;foot=(int)Math.Ceiling(edge*.782);}
        painted=false;Shelter.LastFrame=-1;
    }
    void AllocateSurface(){
        if(draw!=null)return;
        IntPtr ptr;
        var spec=new DIB{header=40,width=edge,height=-edge,planes=1,bpp=32};
        try{
        mem=CreateCompatibleDC(IntPtr.Zero);
        dib=CreateDIBSection(mem,ref spec,0,out ptr,IntPtr.Zero,0);
        if(mem==IntPtr.Zero||ptr==IntPtr.Zero||dib==IntPtr.Zero)throw new Exception("无法建立透明画布");
        old=SelectObject(mem,dib);
        if(old==IntPtr.Zero||old==(IntPtr)(-1))throw new Exception("无法绑定透明画布");
        bmp=new Bitmap(edge,edge,edge*4,PixelFormat.Format32bppPArgb,ptr);
        draw=Graphics.FromImage(bmp);
        painted=false;
        }catch{ReleaseSurface();throw;}
    }
    Point Origin(){return new Point((int)Math.Round(Bird.X)-edge/2,(int)Math.Round(Bird.Y)-foot);}
    protected override bool ShowWithoutActivation{get{return true;}}
    protected override CreateParams CreateParams{get{
        var p=base.CreateParams;p.ExStyle|=0x08080080|(ClickThrough?0x20:0);
        return p;
    }}
    public void SetThrough(bool pass){
        ClickThrough=pass;
        if(IsHandleCreated){
            int ex=GetWindowLongW(Handle,-20);SetWindowLongW(Handle,-20,pass?ex|0x20:ex&~0x20);
        }
    }
    protected override void WndProc(ref Message m){
        if(m.Msg==0xFF&&Caps!=null)Caps(m);
        if(m.Msg==0x21){m.Result=new IntPtr(3);return;}
        if(m.Msg==0x84&&ClickThrough){m.Result=new IntPtr(-1);return;}
        base.WndProc(ref m);
    }
    protected override void OnMouseDown(MouseEventArgs e){
        base.OnMouseDown(e);
        if(e.Button!=MouseButtons.Left||ClickThrough)return;
        var p=Platform.Pointer;world.Hold(Bird,p.X,p.Y);gripping=true;Capture=true;
    }
    protected override void OnMouseUp(MouseEventArgs e){
        if(e.Button==MouseButtons.Left&&gripping)DropHere();
        base.OnMouseUp(e);
        if(e.Button==MouseButtons.Right&&OpenOptions!=null&&!ClickThrough)OpenOptions(Bird);
    }
    void DropHere(){
        if(!gripping)return;
        var point=Platform.Pointer;
        Unhook();
        if(Released!=null)Released(Bird,point);
    }
    public void Unhook(){
        if(!gripping)return;
        gripping=false;Capture=false;
        if(world.Held==Bird)world.Release();
    }
    protected override void OnMouseCaptureChanged(EventArgs e){
        if(!Capture&&gripping)DropHere();base.OnMouseCaptureChanged(e);
    }
    protected override void OnPaintBackground(PaintEventArgs e){}
    protected override void OnPaint(PaintEventArgs e){}
    Actors.Sample previous;
    byte previousAlpha;
    Point previousOrigin;
    bool painted;
    public bool NeedsScaleFrame{get{return !painted;}}
    protected override void OnHandleCreated(EventArgs e){painted=false;base.OnHandleCreated(e);}
    public void Present(byte opacity=255){
        if(gripping&&(Control.MouseButtons&MouseButtons.Left)==0){DropHere();return;}
        AllocateSurface();
        var frame=Actors.PoseAt(Bird,world.H);
        if(world.Floating&&Bird.Y<world.Floor)frame.Grounded=false;
        var dst=Origin();var src=Point.Empty;var size=new Size(edge,edge);
        bool dirty=!painted||!previous.Same(frame);
        if(!dirty&&Visible&&previousAlpha==opacity){
            if(dst==previousOrigin)return;
            if(Platform.SetWindowPos(Handle,IntPtr.Zero,dst.X,dst.Y,0,0,0x15)){
                previousOrigin=dst;return;
            }
        }
        if(dirty){
            draw.Clear(Color.Transparent);
            Actors.Paint(draw,frame,edge/2,foot,world.H);
            draw.Flush(System.Drawing.Drawing2D.FlushIntention.Sync);
            previous=frame;
        }
        var blend=new Blend{alpha=opacity,format=1};
        if(!UpdateLayeredWindow(Handle,IntPtr.Zero,ref dst,ref size,mem,ref src,0,ref blend,2))
            throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
        // UpdateLayeredWindow can bypass WM_WINDOWPOSCHANGED. Synchronize
        // managed bounds from the native popup after a surface resize.
        if(!painted&&Width!=edge)UpdateBounds();
        painted=true;previousOrigin=dst;previousAlpha=opacity;
    }
    public void ReleaseSurface(){
        if(draw!=null){draw.Dispose();draw=null;}
        if(bmp!=null){bmp.Dispose();bmp=null;}
        if(mem!=IntPtr.Zero&&old!=IntPtr.Zero&&old!=(IntPtr)(-1))SelectObject(mem,old);
        if(dib!=IntPtr.Zero)DeleteObject(dib);
        if(mem!=IntPtr.Zero)DeleteDC(mem);
        mem=dib=old=IntPtr.Zero;
        painted=false;
    }
    protected override void Dispose(bool disposing){
        if(disposing)ReleaseSurface();
        base.Dispose(disposing);
    }
}

internal sealed partial class PerchHost : ApplicationContext{
    readonly List<PerchSprite> pets=new List<PerchSprite>();
    readonly Stopwatch watch=Stopwatch.StartNew();
    readonly Timer pulse=new Timer{Interval=45};
    readonly NotifyIcon tray;
    readonly Icon icon;
    readonly int pid=Process.GetCurrentProcess().Id;
    ContextMenuStrip menu;
    PanelWindow panel;
    bool MenuOpen{get{return menu!=null&&menu.Visible;}}
    int Mask{get{return Multi?4095:roam?pref.Party:1<<pref.Bird;}}
    readonly Preferences pref;
    readonly System.Threading.EventWaitHandle request;
    readonly List<Rail> noWindows=new List<Rail>();
    readonly List<Rectangle> noCovers=new List<Rectangle>();
    bool disposed,roam,paused,skipSave;
    bool Locked{get{return Floating?pref.FloatPass:roam?pref.Through:pref.DeskPass;}}
    bool auto { get{return pref.Climbing;} set{pref.Climbing=value;} }
    bool playing;
    double hideUntil,last,monitorCheck;
    Screen monitor;
    World field;
#if PANEL_TEST
    double controlledTime=-1;
    double Now { get{return controlledTime>=0?controlledTime:watch.Elapsed.TotalSeconds;} }
#else
    double Now { get{return watch.Elapsed.TotalSeconds;} }
#endif
    bool Hidden{get{return hideUntil>Now;}}
    bool Playing{get{return !roam&&playing;}}
    bool Quiet{get{return !Multi&&!roam&&!Playing;}}
    bool Pass{get{return Locked&&!unlock;}}
    public PerchHost(System.Threading.EventWaitHandle evt){
        request=evt;
        #if TESTQUIET
        pref=new Preferences();
#else
        pref=Preferences.Read(Preferences.FilePath);
#endif
        using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("pet.ico"))
        using(var raw=new Icon(s)) icon=(Icon)raw.Clone();
        tray=new NotifyIcon{Icon=icon,Text="虾鸡桌宠 · 左键打开设置"};
#if !TESTQUIET
        tray.Visible=true;
#endif
        tray.MouseUp+=delegate(object o,MouseEventArgs e){
            if(MenuOpen)return;
            if(e.Button==MouseButtons.Right)OpenMenu();
            if(e.Button==MouseButtons.Left)OpenPanel();
        };
        pulse.Tick+=Tick;
        Reset();
        pulse.Start();
    }
    Screen Target(){
        foreach(var s in Screen.AllScreens)if(s.DeviceName==pref.Display)return s;
        return Screen.PrimaryScreen;
    }
    void Save(){
        SyncSinger();
#if TESTQUIET
        skipSave=false;
#else
        skipSave=!pref.Write(Preferences.FilePath);
#endif
    }
    void Status(){
        SyncSinger();
        tray.Text=(Hidden?"虾鸡已隐藏":Floating?"虾鸡无重力":Flock?"放养中 · "+field.Birds.Count+" 只":Playing?"虾鸡陪玩中":roam?"虾鸡自由漫游":"虾鸡安静陪伴")+(pref.Rhythm?" · 键盘跟随已开":"")+" · 左键设置，右键快捷操作";
        if(panel!=null)panel.RefreshState();
    }
    void Vanish(){
        StopCaps();ClearVoice();
        foreach(var w in pets){if(w.Visible){w.Unhook();w.Hide();}w.ReleaseSurface();}
        Actors.Trim(0);Actors.Trim(Mask&~home);
    }
    void Attach(Chick chick){
        var w=new PerchSprite(field,chick);
        w.OpenOptions=OpenQuick;w.Released=MouseReturned;w.SetThrough(Pass);pets.Add(w);
    }
    void Reset(){
        StopCaps();CloseQuick();
        int mask=Mask;home&=mask;outNow&=mask;unlock=false;ClearVoice();
        foreach(var w in pets){w.Released=null;w.Unhook();w.Dispose();}pets.Clear();
        Actors.Trim(mask&~home);
        monitor=Target();
        var rect=monitor.WorkingArea;
#if TESTQUIET
        if(Multi&&field!=null)rect=field.Area;else rect.Location=new Point(-18760,-14560);
#endif
        double h=pref.HeightAt(monitor.Bounds.Height);
        field=new World(rect,h,Environment.TickCount){Auto=roam&&auto,Quiet=!roam};
        if(Multi){outNow=Floating?pref.Pinned:pref.FlockBirds;home=4095&~outNow;}
        field.Spawn(Flock?outNow:mask,roam?Rails.Read(rect,(int)Math.Ceiling(h*1.12),pid):noWindows);
        foreach(var chick in field.Birds)Attach(chick);
        if(Flock)ConfigureFlock();
        field.Birds.RemoveAll(Inside);
        if(Floating)RestorePins();
        last=Now;monitorCheck=last+1.25;
        Status();pulse.Interval=40;
    }
    void Mode(bool party){
        if(Multi){pref.Floating=pref.Flock=false;unlock=false;Save();}
        home=outNow=0;roam=party;playing=false;hideUntil=0;paused=false;Reset();
    }
    void HideFor(double seconds){
        hideUntil=seconds>0?Now+seconds:0;
        if(seconds>0){Vanish();if(Playing)Play(false);}
        pulse.Interval=40;last=Now;Status();
    }
    void Play(bool yes){
        if(roam||Multi)Mode(false);
        if(yes){WakeAll();paused=false;hideUntil=0;}else outNow=0;
        playing=yes;
        if(yes&&field.Birds.Count>0){
            var bird=field.Birds[0];
            if(bird.Grounded)bird.Set(Pose.Peer,1.22);
        }
        foreach(var w in pets){w.SetThrough(Pass);w.Shelter.LastFrame=-1;}
        pulse.Interval=18;Status();
    }
    void Tick(object sender,EventArgs args){
        if(disposed)return;
        double t=Now;
        if(request!=null&&request.WaitOne(0)){if(MenuOpen)menu.Close();OpenPanel();return;}
        if(MenuOpen||quick!=null){last=t;return;}
        if(panel!=null)panel.OnClock(t);
        if(resizePending&&field.Held==null)ApplyScale();
        if(hideUntil>0&&t>=hideUntil){hideUntil=0;Status();}
        Pump(t);
        if(Locked||unlock)CheckUnlock();
        if(Hidden){pulse.Interval=145;last=t;return;}
        if(t>monitorCheck){
            monitorCheck=t+1.25;
            var v=Target();
            if(v.DeviceName!=monitor.DeviceName||v.WorkingArea!=field.Area||v.Bounds!=monitor.Bounds){Reset();return;}
        }
        if(pref.Full&&Rails.IsFullscreen(monitor.Bounds)){Vanish();pulse.Interval=180;last=t;return;}
        
        if(field.Birds.Count==0){StopCaps();pulse.Interval=Reading?15:145;last=t;return;}
        double dt=World.Clip(t-last,.001,.12);last=t;
        Point cursor=Platform.Pointer;
        if(field.Held!=null)field.Move(cursor.X,cursor.Y,dt);
        bool track=roam||Playing||field.Held!=null,resting=true,perched=false;
        foreach(var b in field.Birds){
            if(b.P!=Pose.Idle)resting=false;
            if(b.On!=IntPtr.Zero||!b.Grounded)track=perched=true;
        }
        if(!paused||field.Held!=null){
            var bars=track&&!Floating?Rails.Read(field.Area,(int)Math.Ceiling(field.H*1.14),pid):noWindows;
            field.Step(dt,bars);
        }
        var covers=Quiet?Rails.Cover(field.Area,pid):noCovers;
        bool seen=false;
        foreach(var w in pets){
            var b=w.Bird;
            if(Inside(b))continue;
            byte alpha=Quiet&&field.Held!=b?w.Shelter.Opacity(b,field.H,t,covers):(byte)255;
            if(panel!=null&&panel.Visible&&field.Held!=b){
                var bounds=Shelter.Zone(b.X,b.Y-b.Foot,field.H);
                if(Floating){
                    if(panel.Bounds.Contains((int)b.X,(int)(b.Y-field.H*.5)))alpha=0;
                }else if(!Outside(b)&&panel.Bounds.IntersectsWith(bounds))alpha=0;
            }
            if(alpha==0){if(w.Visible)w.Hide();continue;}
            seen=true;
            if(!w.Visible){w.Present(alpha);w.Show();}
            else if(w.NeedsScaleFrame||w.Shelter.NeedsPaint(b,alpha,t)&&(!paused||Quiet||field.Held!=null))w.Present(alpha);
        }
        SyncCaps();
        SpeakTick(t,cursor);
        pulse.Interval=Reading?15:Speaking&&seen?24:(!seen&&!perched)?150:paused&&field.Held==null?95:
            field.Held!=null||perched?16:resting?54:Quiet?36:20;
    }
    ToolStripMenuItem Item(string label,Action act,bool check=false){
        var i=new ToolStripMenuItem(label){Checked=check};
        i.Click+=delegate{act();};return i;
    }
    void Back(){
        if(Hidden)HideFor(0);
        WakeAll();paused=false;
        foreach(var b in field.Birds)if(b.On!=IntPtr.Zero||b.P==Pose.Up)field.Drop(b,b.Dir*field.H*1.8,-field.H,false);
        field.Next=field.Clock+14;Status();
    }
    bool Climb(Chick pick){
        if(Hidden)HideFor(0);
        WakeAll();paused=false;
        field.Bars=Rails.Read(field.Area,(int)Math.Ceiling(field.H*1.14),pid);
        if(field.Climb(pick)){
            if(Quiet)Play(true);
            Status();return true;
        }
        tray.Text="把窗口向下挪一点，给虾鸡留出落脚的位置";
        if(field.Birds.Count>0&&field.Birds[0].Grounded)field.Birds[0].Set(Pose.Peer,1.3);
        return false;
    }
    void OpenPanel(){
        if(disposed)return;
        CloseQuick();
        if(panel==null||panel.IsDisposed){
            panel=new PanelWindow(this);
            panel.FormClosed+=delegate{
                panel=null;
                if(!disposed&&pad==null)ClearVoice();
                if(!disposed){Actors.Trim(0);Actors.Trim(Mask&~home);}
            };
#if PANEL_TEST
            panel.SetupTest(1.5f);
#else
            panel.Show();
#endif
        }
#if !PANEL_TEST
        panel.EnsureVisible();panel.BringToFront();panel.Activate();
#endif
        panel.RefreshState();
    }
    void OpenMenu(){
        if(disposed||MenuOpen)return;
        if(menu==null){
            menu=new ContextMenuStrip{ShowImageMargin=false,Font=SystemFonts.MessageBoxFont};
            menu.Closed+=delegate{last=Now;};
        }
        while(menu.Items.Count>0){var first=menu.Items[0];menu.Items.RemoveAt(0);first.Dispose();}
        menu.Items.Add(Item("打开虾鸡观察簿…",OpenPanel));
        if(!Hidden&&field.Birds.Count>0)menu.Items.Add(Item("快捷设置…",delegate{OpenQuick(field.Birds[0]);}));
        if(!Quiet)menu.Items.Add(Item("回到安静陪伴",delegate{Mode(false);}));
        if(!Playing)menu.Items.Add(Item("陪我玩",delegate{Play(true);}));
        menu.Items.Add(Item("放养 · 想带几只就拖几只",delegate{StartFlock();OpenPanel();},Flock));
        menu.Items.Add(Item("无重力 · 拖到哪就停在哪",delegate{if(Floating)Mode(false);else StartFloating(pref.Bird);},Floating));
        menu.Items.Add(Item("鼠标穿透 · 按住 Alt 可互动",ToggleLock,Locked));
        if(Multi)menu.Items.Add(Item("全部收回",CollectAll));
        menu.Items.Add(Item("键盘跟随 · 在桌面显示字母",ToggleRhythm,pref.Rhythm));
        menu.Items.Add(Item("轻声鸡鸣",ToggleChirps,pref.Sound));
        if(!Floating&&!Hidden&&field.Birds.Count>0){
            menu.Items.Add(Item("跳上窗口",delegate{Climb(null);}));
            menu.Items.Add(Item("回到任务栏",Back));
        }
        menu.Items.Add(new ToolStripSeparator());
        if(!Hidden)menu.Items.Add(Item("隐藏 30 分钟",delegate{HideFor(1800);}));
        menu.Items.Add(Item(Hidden?"恢复显示":"隐藏到手动恢复",delegate{HideFor(Hidden?0:double.PositiveInfinity);}));
        menu.Items.Add(Item("清理动画缓存",CleanCache));
        menu.Items.Add(Item("退出虾鸡桌宠",delegate{ExitThread();}));
        menu.Show(Platform.Pointer);
    }
    protected override void ExitThreadCore(){
        if(disposed)return;disposed=true;
        StopCaps();CloseQuick();pulse.Stop();pulse.Dispose();tray.Visible=false;tray.Dispose();icon.Dispose();
        foreach(var w in pets){w.Released=null;w.Unhook();w.Dispose();}pets.Clear();Actors.Trim(0);
        if(panel!=null)panel.Close();DisposeVoice();
        if(menu!=null)menu.Dispose();base.ExitThreadCore();
    }

[STAThread]public static int Main(string[] args){
        bool test=Array.IndexOf(args,"--self-test")>=0;
        try{
            Platform.Setup();
            if(test){
                var world=new World(new Rectangle(0,0,1600,840),100,73);
                var bars=Rails.Read(Screen.PrimaryScreen.WorkingArea,98,Process.GetCurrentProcess().Id);GC.KeepAlive(bars);
                using(var b=new Bitmap(200,200,PixelFormat.Format32bppPArgb))
                using(var g=Graphics.FromImage(b)){
                    for(int k=0;k<12;k++){
                        var h=world.Add(k,123);
                        g.Clear(Color.Transparent);Actors.Paint(g,h,100,158,100);
                        if(b.GetPixel(0,0).A!=0||b.GetPixel(100,115).A<1)return 2;
                    }
                }
                using(var sound=new PeepAudio()){
                    for(int i=0;i<6;i++)if(sound.Wave(i,22050).Length<2048)return 4;
                }
                Actors.Trim(0);return 0;
            }
            bool first;
            using(var guard=new System.Threading.Mutex(true,@"Local\ShrimpenQuiet_v2",out first))using(var signal=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,@"Local\ShrimpenQuiet_Show_v2")){
                if(first){
                    using(var host=new PerchHost(signal)){
                        if(Array.IndexOf(args,"--quiet")<0)host.OpenPanel();
                        Application.Run(host);
                    }
                }else signal.Set();
            }
            return 0;
        }catch(Exception ex){
            if(!test)MessageBox.Show(ex.Message,"虾鸡桌宠");
            return 1;
        }
    }
}

