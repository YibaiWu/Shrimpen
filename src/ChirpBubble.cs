using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// The host owns all timing. This window only draws the current reaction.
internal sealed class ChirpBubble : Form {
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
    string current;
    int direction;
    float lastScale,lastZoom;
    Point lastAt;
    byte lastAlpha;
    public ChirpBubble(){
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
        if(!Visible){current=null;if(canvas!=null)canvas.Clear(Color.Transparent);}
        base.OnVisibleChanged(e);
    }
    void Allocate(){
        if(canvas!=null)return;
        // A single reusable surface fits the longest phrase and side tail at 2x DPI.
        var info=new Dib{header=40,width=420,height=-116,planes=1,bpp=32};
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
        current=null;
        if(canvas!=null){canvas.Dispose();canvas=null;}
        if(surface!=null){surface.Dispose();surface=null;}
        if(old!=IntPtr.Zero&&old!=(IntPtr)(-1))SelectObject(dc,old);
        if(dib!=IntPtr.Zero)DeleteObject(dib);
        if(dc!=IntPtr.Zero)DeleteDC(dc);
        dc=dib=old=IntPtr.Zero;
    }
    protected override void Dispose(bool disposing){
        if(disposing)ReleaseSurface();
        base.Dispose(disposing);
    }

    static int CardWidth(string s){return Math.Min(174,Math.Max(42,23+16*s.Length));}
    static float Zoom(double age){
        if(age<.09){double u=1-age/.09;return (float)(1.055-.365*u*u);}
        if(age<.165){double u=1-(age-.09)/.075;return (float)(1+.055*u*u);}
        return 1;
    }
    static byte Fade(double age){
        if(age<0||age>=1.15)return 0;
        double a=Math.Min(1,(1.15-age)*4);
        return (byte)Math.Round(255*a*a*(3-2*a));
    }
    static float TailX(int width,int side){return side==0?width*.5f-6:side>0?-8:width+8;}
    static float TailY(int side){return side==0?42:22;}

    // The slanted tail is part of the outline, so it has no internal seam.
    static GraphicsPath Paper(int w,bool side){
        var p=new GraphicsPath();
        p.AddArc(0,0,24,24,180,90);
        p.AddArc(w-24,0,24,24,270,90);
        p.AddArc(w-24,10,24,24,0,90);
        if(!side){
            float x=TailX(w,0);
            p.AddBezier(x+10,34,x+7,38,x+3,41,x,42);
            p.AddBezier(x,42,x+1,39,x+2,36,x+1,34);
        }
        p.AddArc(0,10,24,24,90,90);
        if(side){
            p.AddBezier(0,21,-3,22,-6,22,-8,22);
            p.AddBezier(-8,22,-4,19,-2,16,0,13);
        }
        p.CloseFigure();
        return p;
    }
    static void PaintCard(Graphics g,string s,float x,float y,float scale,byte opacity,int side){
        int w=CardWidth(s);
        var saved=g.Save();
        try{
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            g.TranslateTransform(x,y);
            g.ScaleTransform(scale,scale);
            g.TranslateTransform(-TailX(w,side),-TailY(side));
            using(var p=Paper(w,side!=0)){
                if(side<0)using(var flip=new Matrix(-1,0,0,1,w,0))p.Transform(flip);
                var shade=g.Save();
                g.TranslateTransform(.7f,2);
                using(var shadow=new SolidBrush(Color.FromArgb(opacity*43/255,60,34,9)))g.FillPath(shadow,p);
                using(var blur=new Pen(Color.FromArgb(opacity*19/255,56,31,5),3.5f){LineJoin=LineJoin.Round})g.DrawPath(blur,p);
                g.Restore(shade);
                using(var paper=new SolidBrush(Color.FromArgb(opacity,255,250,231)))g.FillPath(paper,p);
                using(var pen=new Pen(Color.FromArgb(opacity,133,85,53),1.4f){LineJoin=LineJoin.Round})g.DrawPath(pen,p);
            }
            bool letter=(s[0]>='A'&&s[0]<='Z')||(s[0]>='0'&&s[0]<='9');
            Color c=letter?Color.FromArgb(opacity,36,68,96):Color.FromArgb(opacity,176,56,30);
            using(var b=new SolidBrush(c))
            using(var f=new Font(letter?"Segoe UI":"Microsoft YaHei UI",letter?(s.Length<3?21:s.Length<6?17:s.Length<10?15:12):16,FontStyle.Bold,GraphicsUnit.Pixel))
            using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap}){
                g.DrawString(s,f,b,new RectangleF(1,-1,w-2,35),fmt);
            }
        }finally{g.Restore(saved);}
    }
    // The supplied point is the tail tip in the caller's coordinate system.
    public static void Draw(Graphics g,string text,float cx,float bottom,float scale,double age){
        byte alpha=Fade(age);
        if(alpha==0||scale<=0||String.IsNullOrWhiteSpace(text))return;
        PaintCard(g,text,cx,bottom,scale*Zoom(age),alpha,0);
    }
    public void Pop(string text,Point head,Rectangle workArea,float scale,double age){
        byte alpha=Fade(age);
        if(alpha==0||workArea.Width<1||workArea.Height<1||String.IsNullOrWhiteSpace(text)){
            if(Visible)Hide();
            return;
        }
        int w=CardWidth(text);
        scale=Math.Min(Math.Min(workArea.Width/(w+32f),workArea.Height/58f),Math.Min(2,Math.Max(.25f,scale)));
        int side=0;
        if(head.Y-workArea.Top<56*scale)
            side=workArea.Right-head.X>=head.X-workArea.Left?1:-1;
        float tipX=(side>0?14:side<0?18:16)+TailX(w,side),tipY=7+TailY(side);
        var size=new Size((int)Math.Ceiling((w+32)*scale),(int)Math.Ceiling(58*scale));
        int x=head.X+(int)Math.Round((side*21-tipX)*scale);
        int y=head.Y+(int)Math.Round(((side==0?-5:21)-tipY)*scale);
        var at=new Point(Math.Max(workArea.Left,Math.Min(workArea.Right-size.Width,x)),
                         Math.Max(workArea.Top,Math.Min(workArea.Bottom-size.Height,y)));
        float zoom=Zoom(age);
        bool dirty=current!=text||direction!=side||lastZoom!=zoom||lastScale!=scale;
        if(!dirty&&Visible&&lastAt==at&&lastAlpha==alpha)return;
        if(dirty){
            Allocate();
            canvas.Clear(Color.Transparent);
            PaintCard(canvas,text,tipX*scale,tipY*scale,scale*zoom,255,side);
            canvas.Flush(FlushIntention.Sync);
        }
        var from=Point.Empty;var blend=new Blend{alpha=alpha,format=1};
        if(!UpdateLayeredWindow(Handle,IntPtr.Zero,ref at,ref size,dc,ref from,0,ref blend,2))
            throw new Win32Exception();
        current=text;lastAt=at;lastAlpha=alpha;lastScale=scale;lastZoom=zoom;direction=side;
        if(!Visible)Show();
    }
}
