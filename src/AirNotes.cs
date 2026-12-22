using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// The host owns all timing. This window only draws the current reaction.
internal sealed class AirNotes : Form {
    [StructLayout(LayoutKind.Sequential)]
    struct Dib {
        public uint header;
        public int width,height;
        public ushort planes,bpp;
        public uint compression,bytes;
        public int xppm,yppm;
        public uint used,important;
    }
    [StructLayout(LayoutKind.Sequential,Pack=1)] struct Blend {public byte op,flags,alpha,format;}
    [DllImport("gdi32.dll",SetLastError=true)] static extern IntPtr CreateCompatibleDC(IntPtr h);
    [DllImport("gdi32.dll",SetLastError=true)] static extern IntPtr CreateDIBSection(IntPtr h,ref Dib info,uint use,out IntPtr pixels,IntPtr section,uint off);
    [DllImport("gdi32.dll",SetLastError=true)] static extern IntPtr SelectObject(IntPtr h,IntPtr obj);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr h);
    [DllImport("user32.dll",SetLastError=true)] static extern bool UpdateLayeredWindow(IntPtr win,IntPtr screen,ref Point at,ref Size size,IntPtr dc,ref Point from,uint key,ref Blend blend,uint flags);

    IntPtr dc,dib,old;
    Bitmap surface;
    Graphics canvas;
    const double Life=1.2,ReplyTime=.26,CallLife=.78;
    const int Limit=6;
    internal const int TrailWidth=262,TrailHeight=160;
    // Reuse a column only after its previous occupant has left the FIFO.
    static readonly int[] columns={-105,-63,-21,21,63,105};
    struct Note {
        public string Label,Reply;
        public double Born,End;
        public int Seed;
        public float X,Rise;
    }
    readonly Note[] notes=new Note[Limit];
    readonly Font latin=new Font("Segoe UI",20,FontStyle.Bold,GraphicsUnit.Pixel);
    readonly Font chicken=new Font("Microsoft YaHei UI",16,FontStyle.Bold,GraphicsUnit.Pixel);
    readonly Font duo=new Font("Microsoft YaHei UI",14,FontStyle.Bold,GraphicsUnit.Pixel);
    readonly StringFormat align=new StringFormat {
        Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap
    };
    public int Count{get;private set;}
    int serial;
    double calledAt=double.NegativeInfinity,callOrigin;
    bool shout;
    public AirNotes(){
        AutoScaleMode=AutoScaleMode.None;
        FormBorderStyle=FormBorderStyle.None;
        ShowInTaskbar=false;
        StartPosition=FormStartPosition.Manual;
        TopMost=true;
    }
    protected override bool ShowWithoutActivation { get{return true;} }
    protected override CreateParams CreateParams {
        get{
            var cp=base.CreateParams;
            cp.ExStyle|=0x080800A0; // NOACTIVATE, LAYERED, TOOLWINDOW, TRANSPARENT
            return cp;
        }
    }
    protected override void WndProc(ref Message m){
        if(m.Msg==0x21){m.Result=(IntPtr)3;return;}
        if(m.Msg==0x84){m.Result=(IntPtr)(-1);return;}
        base.WndProc(ref m);
    }
    protected override void OnPaintBackground(PaintEventArgs e){}
    protected override void OnPaint(PaintEventArgs e){}
    protected override void OnVisibleChanged(EventArgs e){
        if(!Visible&&canvas!=null)canvas.Clear(Color.Transparent);
        base.OnVisibleChanged(e);
    }
    void Allocate(){
        if(canvas!=null)return;
        // A single reusable surface fits six keycaps and their accents at 2x DPI.
        var info=new Dib{header=40,width=2*TrailWidth,height=-2*TrailHeight,planes=1,bpp=32};
        try{
            dc=CreateCompatibleDC(IntPtr.Zero);
            if(dc==IntPtr.Zero)throw new Win32Exception();
            IntPtr ptr;
            dib=CreateDIBSection(dc,ref info,0,out ptr,IntPtr.Zero,0);
            if(dib==IntPtr.Zero||ptr==IntPtr.Zero)throw new Win32Exception();
            old=SelectObject(dc,dib);
            if(old==IntPtr.Zero||old==(IntPtr)(-1))throw new Win32Exception();
            surface=new Bitmap(info.width,-info.height,info.width*4,PixelFormat.Format32bppPArgb,ptr);
            canvas=Graphics.FromImage(surface);
        }catch{ReleaseSurface();throw;}
    }
    void ReleaseSurface(){
        if(canvas!=null){canvas.Dispose();canvas=null;}
        if(surface!=null){surface.Dispose();surface=null;}
        if(old!=IntPtr.Zero&&old!=(IntPtr)(-1))SelectObject(dc,old);
        if(dib!=IntPtr.Zero)DeleteObject(dib);
        if(dc!=IntPtr.Zero)DeleteDC(dc);
        dc=dib=old=IntPtr.Zero;
    }
    protected override void Dispose(bool disposing){
        if(disposing){ReleaseSurface();latin.Dispose();chicken.Dispose();duo.Dispose();align.Dispose();}
        base.Dispose(disposing);
    }


    void Discard(int n){
        if(n==0)return;
        Count-=n;
        Array.Copy(notes,n,notes,0,Count);
        Array.Clear(notes,Count,n);
    }
    public void ClearNotes(){
        Discard(Count);serial=0;calledAt=double.NegativeInfinity;
        if(Visible)Hide();
    }
    // One independent reaction above the letters. Retriggering never consumes a lane.
    public void Call(double at,bool enter){
        if(CallAt(at)==null)callOrigin=at;
        for(int i=0;i<Count;i++){
            if(notes[i].End<=at)continue;
            callOrigin=Math.Min(callOrigin,notes[i].Born);
            break;
        }
        calledAt=at;shout=enter;
    }
    internal string CallAt(double now){
        if(now<calledAt||now>=calledAt+CallLife)return null;
        return shout?"啾啾":"咕叽";
    }
    public bool Alive(double now){
        int n=0;
        while(n<Count&&now>=notes[n].End)n++;
        Discard(n);
        bool active=Count>0||CallAt(now)!=null;
        if(!active&&Visible)Hide();
        return active;
    }
    public void Add(string label,double at){
        Add(label,at,null);
    }
    public void Add(string label,double at,string reply){
        if(String.IsNullOrEmpty(label))return;
        Alive(at);
        if(Count==Limit)Discard(1);
        int k=serial;
        serial=(serial+1)%120;
        notes[Count++]=new Note{Label=label,Reply=String.IsNullOrEmpty(reply)?null:reply,
            Born=at,End=at+Life,Seed=k&7,X=columns[k%Limit],Rise=68+(k*7+6)%17};
        // Admit every arrival immediately. Only the outgoing lane starts fading early.
        if(Count==Limit){
            double age=at-notes[0].Born;
            if(age>.29)notes[0].End=Math.Min(notes[0].End,at+Math.Max(.12,age*.22));
        }
    }
    public string LabelAt(int index,double now){
        if(index<0||index>=Count)throw new ArgumentOutOfRangeException("index");
        Note n=notes[index];
        return n.Reply!=null&&now>=n.Born+ReplyTime?n.Reply:n.Label;
    }
    static float Progress(double age){
        double t=Math.Max(0,Math.Min(1,age/Life));
        return (float)(t*(1.8-.8*t));
    }
    // Logical coordinates relative to the same origin used by both painters.
    public PointF CenterAt(int index,double now,bool photo){
        if(index<0||index>=Count)throw new ArgumentOutOfRangeException("index");
        Note n=notes[index];
        float lift=n.Rise*Progress(now-n.Born);
        // Always leave a pocket above the two middle photo lanes for the call.
        if(photo)return new PointF(n.X,-13-(Math.Abs(n.X)<30?.105f:.25f)*lift);
        return new PointF(n.X,-19-lift);
    }

    static GraphicsPath Key(float half){
        var p=new GraphicsPath();
        p.AddArc(-half,-13,15,15,180,90);p.AddArc(half-15,-13,15,15,270,90);
        p.AddArc(half-15,-3,15,15,0,90);p.AddArc(-half,-3,15,15,90,90);
        p.CloseFigure();return p;
    }
    void DrawNote(Graphics g,int index,double now,bool photo){
        Note note=notes[index];
        double t=(now-note.Born)/Life;
        if(t<0||now>=note.End)return;
        PointF center=CenterAt(index,now,photo);
        string label=LabelAt(index,now);
        // A rapid series must be readable even on the very first rendered frame.
        float z=t<.085?.91f+.12f*(float)Math.Sin(t/.085*Math.PI*.73):t<.76?1:1-.1f*(float)((t-.76)/.24);
        if(photo)z*=.74f;
        double fade=Math.Min((1-t)/.28,(note.End-now)/.15);
        int a=(int)(255*Math.Min(1,fade));
        char c=label[0];
        bool plain=(c>='A'&&c<='Z')||(c>='a'&&c<='z')||(c>='0'&&c<='9');
        bool warm=note.Reply!=null||!plain||(note.Seed&1)==0;
        float half=note.Label.Length>1||(note.Reply!=null&&note.Reply.Length>1)?17.8f:16;
        var saved=g.Save();
        try{
            g.TranslateTransform(center.X,center.Y);
            g.RotateTransform(((note.Seed*5)%8-3.5f)*.83f);
            g.ScaleTransform(z,z);
            Color ink=Color.FromArgb(a,96,59,41);
            Color cap=warm?Color.FromArgb(a,255,205,81):Color.FromArgb(a,112,202,201);
            using(var line=new Pen(ink,1.45f){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round})
            using(var shade=new SolidBrush(Color.FromArgb(a*38/255,63,37,24)))
            using(var side=new SolidBrush(cap))
            using(var face=new SolidBrush(warm?Color.FromArgb(a,255,246,211):Color.FromArgb(a,237,255,251)))
            using(var letters=new SolidBrush(plain?Color.FromArgb(a,34,65,89):Color.FromArgb(a,178,52,28)))
            using(var p=Key(half)){
                g.TranslateTransform(0,4.8f);g.FillPath(shade,p);
                g.TranslateTransform(0,-1.9f);g.FillPath(side,p);g.DrawPath(line,p);
                g.TranslateTransform(0,-2.9f);g.FillPath(face,p);g.DrawPath(line,p);
                // Only the glyph flips. Its shell keeps the original footprint and tilt.
                var faceState=g.Save();
                if(note.Reply!=null){
                    double f=Math.Min(1,Math.Abs(now-note.Born-ReplyTime)/.073);
                    g.ScaleTransform(1,.14f+.86f*(float)Math.Sin(f*Math.PI*.5));
                }
                g.DrawString(label,label.Length>1?duo:plain?latin:chicken,letters,new RectangleF(-half,-14,2*half,26),align);
                g.Restore(faceState);
                if(warm){
                    using(var crown=new GraphicsPath())
                    using(var red=new SolidBrush(Color.FromArgb(a,244,106,51))){
                        crown.AddBezier(-7,-13,-11,-19,-6,-20,-4,-17);
                        crown.AddBezier(-4,-17,-4,-22,2,-21,1,-17);
                        crown.AddBezier(1,-17,5,-20,7,-15,3,-13);
                        crown.CloseFigure();
                        g.FillPath(red,crown);g.DrawPath(line,crown);
                    }
                }else{
                    line.Color=Color.FromArgb(a,32,122,144);line.Width=1.9f;
                    g.DrawLine(line,6,-16,6,-19);
                    g.DrawLine(line,10,-15,12,-18);
                    g.DrawLine(line,13,-13,16,-14);
                }
            }
        }finally{g.Restore(saved);}
    }
    void DrawCall(Graphics g,double now,bool photo){
        string label=CallAt(now);
        if(label==null)return;
        double t=(now-calledAt)/CallLife;
        // Follow the upper envelope at birth. Removing a cap cannot pull the call down.
        float lift=Progress(now-callOrigin);
        float z=photo?.62f:1;
        int a=(int)(255*Math.Min(1,(1-t)/.28));
        var saved=g.Save();
        try{
            g.TranslateTransform(0,photo?-45-lift:-59-84*lift);
            g.ScaleTransform(z,z);
            using(var bubble=new GraphicsPath())
            using(var pen=new Pen(Color.FromArgb(a,96,59,41),1.6f){LineJoin=LineJoin.Round})
            using(var fill=new SolidBrush(shout?Color.FromArgb(a,255,225,137):Color.FromArgb(a,255,248,222)))
            using(var ink=new SolidBrush(Color.FromArgb(a,164,50,24))){
                bubble.AddArc(-25,-11,22,22,90,180);
                bubble.AddArc(3,-11,22,22,270,180);
                bubble.AddLine(5,11,-2,15);bubble.AddLine(-2,15,-2,11);
                bubble.CloseFigure();
                g.FillPath(fill,bubble);g.DrawPath(pen,bubble);
                g.DrawString(label,chicken,ink,new RectangleF(-23,-13,46,25),align);
                pen.StartCap=pen.EndCap=LineCap.Round;
                pen.Color=Color.FromArgb(a,shout?225:40,shout?102:134,shout?42:152);
                pen.Width=2.2f;
                for(int side=-1;side<=1;side+=2){
                    g.DrawLine(pen,29*side,-4,33*side,-7);
                    g.DrawLine(pen,30*side,1,35*side,1);
                    if(shout)g.DrawLine(pen,29*side,5,33*side,8);
                }
            }
        }finally{g.Restore(saved);}
    }
    public void PaintNotes(Graphics g,double now,float centerX,float baselineY,float scale){
        PaintStack(g,now,centerX,baselineY,scale,true);
    }
    public void PaintTrail(Graphics g,double now,float centerX,float baselineY,float scale){
        PaintStack(g,now,centerX,baselineY,scale,false);
    }
    void PaintStack(Graphics g,double now,float centerX,float baselineY,float scale,bool photo){
        if(!Alive(now)||scale<=0)return;
        var saved=g.Save();
        try{
            g.TranslateTransform(centerX,baselineY);g.ScaleTransform(scale,scale);
            int h=photo?56:TrailHeight;
            g.SetClip(new RectangleF(-TrailWidth/2,2-h,TrailWidth,h),CombineMode.Intersect);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            for(int i=0;i<Count;i++)DrawNote(g,i,now,photo);
            DrawCall(g,now,photo);
        }finally{g.Restore(saved);}
    }

    // Place the entire trail once, never individual caps against an edge.
    static bool Spot(Rectangle body,Rectangle area,Rectangle avoid,int w,int h,int gap,out Point at){
        at=Point.Empty;
        if(area.Width<w||area.Height<h)return false;
        int x=body.Left+(body.Width-w)/2,y=body.Top+(body.Height-h)/2;
        long best=long.MaxValue;
        for(int d=0;d<4;d++){
            int px=d==2?body.Right+gap:d==3?body.Left-gap-w:x;
            int py=d==0?body.Top-gap-h:d==1?body.Bottom+gap:y;
            int choices=avoid.Width>0&&avoid.Height>0?3:1;
            for(int q=0;q<choices;q++){
                int left=px,top=py;
                if(q!=0){
                    if(d<2)left=q==1?avoid.Left-w-gap:avoid.Right+gap;
                    else top=q==1?avoid.Top-h-gap:avoid.Bottom+gap;
                }
                left=Math.Max(area.Left,Math.Min(left,area.Right-w));
                top=Math.Max(area.Top,Math.Min(top,area.Bottom-h));
                var r=new Rectangle(left,top,w,h);
                if(r.IntersectsWith(body)||(choices>1&&r.IntersectsWith(avoid)))continue;
                long cost=Math.Abs(left-px)+Math.Abs(top-py)+(d==0?0:d==1?16:36);
                if(cost<best){at=r.Location;best=cost;}
                if(cost==0)return true;
            }
        }
        return best!=long.MaxValue;
    }
    public void Pop(double now,Rectangle body,Rectangle workArea,Rectangle avoid,float scale){
        if(!Alive(now))return;
        if(body.Width<=0||body.Height<=0){if(Visible)Hide();return;}
        if(workArea.Width<=0||workArea.Height<=0)workArea=Screen.FromRectangle(body).WorkingArea;
        scale=Math.Min(2,Math.Max(.5f,scale));
        Point at;
        Size size;
        for(;;){
            size=new Size((int)Math.Ceiling(TrailWidth*scale),(int)Math.Ceiling(TrailHeight*scale));
            if(Spot(body,workArea,avoid,size.Width,size.Height,(int)Math.Ceiling(4*scale),out at))break;
            if(scale<=.55f){if(Visible)Hide();return;}
            scale=Math.Max(.55f,scale*.8f);
        }
        Allocate();
        canvas.Clear(Color.Transparent);
        PaintTrail(canvas,now,size.Width*.5f,(TrailHeight-2)*scale,scale);
        canvas.Flush(FlushIntention.Sync);
        var from=Point.Empty;var blend=new Blend{alpha=255,format=1};
        if(!UpdateLayeredWindow(Handle,IntPtr.Zero,ref at,ref size,dc,ref from,0,ref blend,2))
            throw new Win32Exception();
        if(!Visible)Show();
    }
}
