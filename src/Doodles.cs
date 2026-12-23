using System;
using System.Drawing;
using System.Drawing.Drawing2D;
internal sealed partial class PerchHost {
    abstract partial class NotebookForm {
        // Miniature coloured-pencil vignettes. All marks use the same 32 unit canvas.
        protected readonly Color cocoa=Hex(0x603B29),lemon=Hex(0xFFCE48),coral=Hex(0xF47748),
          butter=Hex(0xFFF6D9),cherry=Hex(0xD6462A),aqua=Hex(0x79C5C0),sky=Hex(0x8DC9E1);
        protected void Sketch(GraphicsPath path,Color fill,float width=1.9f){
            using(path)using(var b=new SolidBrush(fill))
            using(var p=new Pen(cocoa,width){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round}){
                g.FillPath(b,path);g.DrawPath(p,path);
            }
        }
        protected void Blob(float x,float y,float w,float h,Color fill,float weight=1.9f){
            var p=new GraphicsPath();p.AddEllipse(x-w,y-h,w*2,h*2);Sketch(p,fill,weight);
        }
        protected void Shape(Color c,params float[] coords){
            var points=new PointF[coords.Length/2];
            for(int i=0;i<points.Length;i++)points[i]=new PointF(coords[i*2],coords[i*2+1]);
            var p=new GraphicsPath();p.AddPolygon(points);Sketch(p,c);
        }
        protected void Cheek(float x,float y){Oval(x,y,2.4f,1.3f,Hex(0xFF9066));}
        protected void Eye(float x,float y){
            Oval(x,y,1.55f,1.95f,cocoa);Oval(x-.46f,y-.72f,.55f,.6f,Color.White);
        }
        protected void Happy(float x,float y){
            Eye(x-5,y);Eye(x+5,y);
            using(var p=new Pen(cocoa,1.55f){StartCap=LineCap.Round,EndCap=LineCap.Round})g.DrawArc(p,x-2.5f,y-.35f,5,4,12,155);
        }
        protected void Scribble(Color c,float weight,params float[] pts){
            using(var p=new Pen(c,weight){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round})
                g.DrawBezier(p,pts[0],pts[1],pts[2],pts[3],pts[4],pts[5],pts[6],pts[7]);
        }
        protected void Badge(string id,float cx,float cy,float side,float tilt=0){
            var saved=g.Save();
            bool hover=hot==id;
            g.TranslateTransform(cx,cy-(hover?1:0));g.RotateTransform(tilt+(hover?-8:0));
            float scaleBy=side/32f*(hover?1.06f:1);
            g.ScaleTransform(scaleBy,scaleBy);g.TranslateTransform(-16,-16);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            GraphicsPath path;
            switch(id){
            case "logo": // the curled shrimp tail is the silhouette of the bird
                Line(cocoa,1.8f,12,23,11,29,14,29);Line(cocoa,1.75f,20,23,22,28,25,27);
                Shape(coral,5,11,3,4,8,6,13,3,11,10);
                path=new GraphicsPath();
                path.AddBezier(14,17,6,16,14,9,8,8);
                path.AddBezier(8,8,3,7,-1,19,7,24);
                path.AddBezier(7,24,17,31,29,24,26,15);
                path.AddBezier(26,15,25,10,20,8,14,17);
                Sketch(path,coral,1.65f);
                Scribble(cocoa,1.15f,3,15,5,13,7,13,9,13);
                Scribble(cocoa,1.15f,5,22,6,19,9,18,11,17);
                Scribble(cocoa,1.15f,12,26,11,23,13,20,15,19);
                path=new GraphicsPath();
                path.AddBezier(17,9,13,5,17,2,20,5);
                path.AddBezier(20,5,19,0,24,0,24,5);
                path.AddBezier(24,5,27,1,30,6,26,10);Sketch(path,cherry,1.55f);
                Shape(lemon,26,12,32,15,26,17);
                path=new GraphicsPath();
                path.AddBezier(13,17,15,16,13,7,21,7);
                path.AddBezier(21,7,26,7,29,12,26,18);
                path.AddBezier(26,18,24,24,19,25,16,23);
                path.AddBezier(16,23,13,22,13,19,13,17);Sketch(path,lemon,1.5f);
                Eye(22.8f,12.8f);Cheek(20,16);
                Scribble(cocoa,1.25f,13,19,14,22,18,22,18,19);
                Line(butter,1.25f,17,11,18.5f,9.5f);break;
            case "collection":
                Box(1.5f,6,29,23,3,aqua,cocoa,2);
                for(int j=0;j<2;j++){
                    var open=g.Save();if(j==1){g.TranslateTransform(32,0);g.ScaleTransform(-1,1);}
                    path=new GraphicsPath();path.AddBezier(16,7,12,4,8,3,4,4);
                    path.AddLine(4,4,4,24);path.AddBezier(4,24,9,23,12,24,16,26);
                    path.CloseFigure();Sketch(path,butter,1.7f);g.Restore(open);
                }
                Shape(coral,19,5,24,4,24,15,21.5f,13,19,15);
                Tracks(10,15,-10,.46f,cherry);
                Line(cocoa,1.2f,19,19,25,18);break;
            case "settings":
                var gear=new PointF[32];
                for(int j=0;j<gear.Length;j++){
                    double a=(j-.5)*Math.PI/16;float r=(j%4<2)?14.6f:11.2f;
                    gear[j]=new PointF(16+r*(float)Math.Cos(a),16+r*(float)Math.Sin(a));
                }
                path=new GraphicsPath();path.AddPolygon(gear);Sketch(path,lemon);
                Blob(16,16,7,7,butter,1.55f);Line(cocoa,1.9f,12.7f,19.3f,19.3f,12.7f);
                Oval(15,4,1.7f,.87f,Color.White);break;
            case "talk":
                path=new GraphicsPath();
                path.AddBezier(2,14,2,0,30,-1,30,14);
                path.AddBezier(30,14,30,21,24,25,16,25);
                path.AddLine(16,25,8,30);path.AddLine(8,30,9,24);
                path.AddBezier(9,24,5,23,2,19,2,14);Sketch(path,sky);
                Eye(10,13);Eye(22,13);
                Shape(lemon,13,16,16,14,19,16,16,19);
                Cheek(8,17);Cheek(24,17);break;
            case "float":
                path=new GraphicsPath();
                path.AddBezier(7,25,-1,25,-1,12,8,13);
                path.AddBezier(8,13,7,1,23,1,24,13);
                path.AddBezier(24,13,34,11,34,25,25,25);
                path.CloseFigure();Sketch(path,sky,1.8f);Happy(16,17);Cheek(8,20);Cheek(24,20);
                Line(cocoa,1.5f,10,29,21,29);break;
            case "lock":
                Shape(butter,5,3,27,17,17,19,23,27,18,30,12,21,5,27);
                Line(coral,2,19,5,21,2);Line(coral,2,25,9,29,7);break;
            case "collect":
                Shape(coral,4,10,16,2,28,10,28,28,4,28);
                Shape(butter,1,12,16,1,31,12,29,15,16,6,3,15);
                Blob(16,21,6,6,lemon,1.2f);Eye(13,20);Eye(19,20);break;
            case "quiet":
                path=new GraphicsPath();
                path.AddBezier(2,23,4,14,8,8,15,9);
                path.AddBezier(15,9,24,10,27,14,29,24);
                path.AddBezier(29,24,29,29,2,30,2,23);Sketch(path,lemon);
                Scribble(cocoa,1.7f,8,18,8,20,11,21,12,18);
                Scribble(cocoa,1.7f,20,18,20,21,23,20,24,18);
                Oval(16,21,1.8f,1.35f,coral);Cheek(7,22);Cheek(24,22);
                Line(blue,2.1f,22,3,28,2,23,9,29,8);break;
            case "play":
                Blob(15,17,12,12,coral);
                path=new GraphicsPath();path.AddBezier(3,16,10,15,17,12,21,7);
                path.AddBezier(21,7,24,8,25,10,26,12);
                path.AddBezier(26,12,19,19,11,22,4,22);path.CloseFigure();Sketch(path,butter,1.55f);
                Oval(10,10,1.9f,1.4f,Color.White);Line(cherry,2,25,4,27,1);
                Line(cherry,2,28,7,31,6);break;
            case "flock":
                Blob(21,13,9,9,butter,1.6f);Eye(24,11);
                Shape(coral,27,12,32,14,27,16);
                Blob(11,20,10,9,lemon,1.7f);Eye(14,18);
                Shape(coral,18,18,23,20,18,22);
                Oval(8,22,3,2,coral);Line(cherry,2,8,10,7,7,11,10,13,7);
                break;
            case "roam":
                Line(cocoa,1.5f,1,24,5,22);Line(cocoa,1.5f,6,29,10,26);
                Shape(aqua,2,11,30,3,22,26,14,20,10,25,10,16);
                Shape(butter,10,16,30,3,14,20,10,25);
                Line(cocoa,1.5f,14,20,12.5f,18.5f);break;
            case "jump":case "back":
                Box(2,5,27,22,3,sky,cocoa,1.9f);
                Box(4,10,23,15,1.3f,butter);Line(cocoa,1.4f,2.5f,10,28,10);
                Oval(6,7.5f,.85f,.85f,cocoa);Oval(9,7.5f,.85f,.85f,cocoa);
                if(id=="jump")Shape(coral,12,17,20,7,29,17,23,17,23,24,17,24,17,17);
                else {Line(cocoa,1.7f,6,23,25,23);Shape(lemon,10,15,14,15,14,5,20,5,20,15,24,15,17,21);}
                break;
            case "ruler":
                Box(2,10,28,13,2,lemon,cocoa,2);
                for(int i=0;i<5;i++)Line(cocoa,1.4f,7+i*4.5f,10,7+i*4.5f,i%2==0?16:13);
                break;
            case "watch":
                Box(12,1,8,5,2,coral,cocoa,1.7f);
                Blob(16,18,12,12,butter,2.25f);Line(cocoa,2.2f,16,10,16,18,22,20);Oval(16,18,2,2,cherry);break;
            case "sound":
                Shape(lemon,3,11,10,11,18,5,18,27,10,21,3,21);
                Scribble(cocoa,2.2f,22,12,25,13,25,19,22,20);
                Scribble(cocoa,2.3f,26,8,31,12,31,20,26,24);break;
            }
            g.Restore(saved);
        }
    }
}
