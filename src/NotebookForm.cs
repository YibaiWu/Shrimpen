using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Runtime.InteropServices;

internal sealed partial class PerchHost {
    abstract partial class NotebookForm : Form {
        protected Graphics g;
        protected string hot="";
        readonly Dictionary<int,Font> fonts=new Dictionary<int,Font>();
        protected override void Dispose(bool disposing){
            if(disposing){foreach(var f in fonts.Values)f.Dispose();fonts.Clear();}
            base.Dispose(disposing);
        }
        protected readonly Color ink=Hex(0x3C3026),muted=Hex(0x76614B),rust=Hex(0xB43C23),
            paper=Hex(0xF9EFDC),gold=Hex(0xF4C252),blue=Hex(0x284862);
        protected static Color Hex(int value){return Color.FromArgb(255,Color.FromArgb(value));}
        [DllImport("shcore.dll")]static extern int GetDpiForMonitor(IntPtr m,int type,out uint x,out uint y);
        [DllImport("user32.dll")]static extern IntPtr MonitorFromPoint(Point p,uint flags);
        protected static float MonitorScale(Point p){
            try{uint x,y;if(GetDpiForMonitor(MonitorFromPoint(p,2),0,out x,out y)==0)return x/96f;}
            catch(DllNotFoundException){}catch(EntryPointNotFoundException){}
            using(var d=Graphics.FromHwnd(IntPtr.Zero))return d.DpiX/96f;
        }
        protected static Bitmap ImageResource(string name,int w,int h){
            var result=new Bitmap(w,h,PixelFormat.Format32bppPArgb);
            using(var s=typeof(PanelWindow).Assembly.GetManifestResourceStream(name))
            using(var src=new Bitmap(s))
            using(var dc=Graphics.FromImage(result)){
                dc.InterpolationMode=InterpolationMode.HighQualityBicubic;
                dc.PixelOffsetMode=PixelOffsetMode.Half;
                using(var ia=new ImageAttributes()){
                    ia.SetWrapMode(WrapMode.TileFlipXY);
                    dc.DrawImage(src,new Rectangle(0,0,w,h),0,0,src.Width,src.Height,GraphicsUnit.Pixel,ia);
                }
            }
            return result;
        }
        protected static GraphicsPath Round(float x,float y,float w,float h,float r){
            var p=new GraphicsPath();float d=Math.Min(2*r,Math.Min(w,h));
            p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);
            p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();
            return p;
        }
        protected void Box(float x,float y,float w,float h,float radius,Color c,Color border=default(Color),float size=1){
            using(var path=Round(x,y,w,h,radius)){
                if(!c.IsEmpty)using(var b=new SolidBrush(c))g.FillPath(b,path);
                if(!border.IsEmpty)using(var pen=new Pen(border,size))g.DrawPath(pen,path);
            }
        }
        protected void Oval(float cx,float cy,float rx,float ry,Color c){
            using(var b=new SolidBrush(c))g.FillEllipse(b,cx-rx,cy-ry,2*rx,2*ry);
        }
        protected void Line(Color color,float w,params float[] coords){
            using(var p=new Pen(color,w){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round})
                for(int i=0;i+3<coords.Length;i+=2)g.DrawLine(p,coords[i],coords[i+1],coords[i+2],coords[i+3]);
        }

        // Type, pencil and stamp marks share the paper's physical coordinate system.
        protected enum Face { Pen, Title, UI, Number }
        protected void TextAt(string s,float x,float y,float w,float h,int px,Color c,Face face=Face.Pen,int align=1,bool bold=false){
            if(face==Face.Title){px-=3;bold=true;}
            else if(face==Face.Pen&&px>=15)px-=px>20?3:1;
            int token=((int)face*100+px)*(bold?-1:1);
            Font f;if(!fonts.TryGetValue(token,out f)){
                string family=face==Face.Number?"Segoe UI":"Microsoft YaHei UI";
                f=new Font(family,px,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
                fonts[token]=f;
            }
            using(var fmt=new StringFormat{Alignment=align==0?StringAlignment.Near:align==1?StringAlignment.Center:StringAlignment.Far,
                LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap,Trimming=StringTrimming.EllipsisCharacter})
            using(var b=new SolidBrush(c)){
                g.DrawString(s,f,b,new RectangleF(x,y,w,h),fmt);
            }
        }
        protected void Dash(float x,float y,float length){
            using(var p=new Pen(Color.FromArgb(121,141,102,66),1f){DashPattern=new[]{2f,4f}})g.DrawLine(p,x,y,x+length,y);
        }
        protected void RingMark(float x,float y,float width,float height,Color c){
            var s=g.Save();g.TranslateTransform(x,y);g.RotateTransform(-6);
            using(var p=new Pen(c,1.75f){StartCap=LineCap.Round,EndCap=LineCap.Round}){
                g.DrawArc(p,-width/2,-height/2,width,height,-88,349);
                p.Width=.9f;g.DrawArc(p,1-width/2,-1-height/2,width+1,height+2,142,175);
            }
            g.Restore(s);
        }
        protected void Pencil(float x,float y,float w,Color c,float thickness=2){
            using(var p=new Pen(c,thickness){StartCap=LineCap.Round,EndCap=LineCap.Round}){
                g.DrawBezier(p,x,y,x+w*.29f,y-2.4f,x+w*.81f,y-1.6f,x+w,y-.3f);
                p.Width*=.45f;g.DrawBezier(p,x+1,y+1,x+w*.2f,y+2,x+w*.45f,y-3,x+w*.91f,y-2);
            }
        }
        protected void Highlight(float x,float y,float w){
            using(var b=new SolidBrush(Color.FromArgb(124,gold))){
                g.FillPolygon(b,new PointF[]{new PointF(x+1,y-5),new PointF(x+w+3,y-7),new PointF(x+w,y+4),new PointF(x+w+1,y+6),new PointF(x-2,y+7)});
            }
        }
        protected void Tracks(float x,float y,float angle,float factor,Color color){
            var s=g.Save();g.TranslateTransform(x,y);g.RotateTransform(angle);g.ScaleTransform(factor,factor);
            Oval(0,1,2.5f,2.5f,color);
            Line(color,3,-.6f,0,-1,-11);
            Line(color,2.5f,-1,0,-8,-6);Line(color,2.5f,0,0,7,-7);
            Line(color,2,0,1,1,5);g.Restore(s);
        }
    }
}
