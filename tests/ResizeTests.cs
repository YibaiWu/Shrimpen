#if PANEL_TEST
using System;
using System.Drawing;
using System.Windows.Forms;

internal sealed partial class PerchHost {
    sealed partial class PanelWindow {
        Point RulerPoint(int percent){
            double x=497+144*Math.Log10(percent/40d);
            return new Point((int)Math.Round(x*scale),(int)Math.Round(452*scale));
        }
        MouseEventArgs RulerEvent(Point p,int clicks,int delta){
            Platform.TestPosition=PointToScreen(p);
            return new MouseEventArgs(delta==0?MouseButtons.Left:MouseButtons.None,clicks,p.X,p.Y,delta);
        }
        public void DragRuler(int percent,bool snapshot){
            Point? saved=Platform.TestPosition;
            try{
                Refresh();
                Point start=RulerPoint(Math.Max(50,Math.Min(320,prefs.Percent)));
                QuietCheck.Need(At(start)=="scale","ruler hit area missing");
                OnMouseDown(RulerEvent(start,1,0));
                Point end=RulerPoint(percent);
                // Include a little over-travel at both stops to test clamping and capture.
                if(percent==40)end.X-=10;
                if(percent==400)end.X+=10;
                Point between=new Point((start.X+end.X)/2,end.Y);
                OnMouseMove(RulerEvent(between,0,0));
                QuietCheck.Need(Capture&&!carrying&&app.field.Held==null,"ruler started a bird drag");
                if(snapshot){
                    int p=prefs.Percent;
                    QuietCheck.Need(p>100&&p<percent,"no intermediate scale during drag");
                    app.ApplyScale();
                    QuietCheck.Need(Math.Abs(app.field.H-prefs.HeightAt(app.monitor.Bounds.Height))<.001,"preview height");
                }
                OnMouseMove(RulerEvent(end,0,0));
                QuietCheck.Need(Capture&&Math.Abs(prefs.Percent-percent)<=4,"drag position is not logarithmic");
                if(snapshot){Refresh();Snap("size-preview");}
                OnMouseUp(RulerEvent(end,1,0));
                QuietCheck.Need(!Capture&&key=="scale","ruler did not release or keep focus");
                QuietCheck.Need(Math.Abs(app.field.H-prefs.HeightAt(app.monitor.Bounds.Height))<.001,"release did not apply final size");
            }finally{
                if(Capture)Capture=false;
                Platform.TestPosition=saved;
            }
        }
        public void SlidePercent(int percent){
            QuietCheck.Need(percent>=40&&percent<=400,"target outside ruler");
            DragRuler(percent,false);
            // Device pixels can represent several percentages on the large end.
            int correction=percent-prefs.Percent;
            for(int i=0;i<Math.Abs(correction);i++)TestKey(correction>0?Keys.Right:Keys.Left);
            QuietCheck.Need(prefs.Percent==percent,"ruler could not reach exact percent");
            if(correction!=0)app.ApplyScale();
        }
        public void CancelRuler(){
            int old=prefs.Percent;
            var saved=Platform.TestPosition;
            OnMouseDown(RulerEvent(RulerPoint(old),1,0));
            OnMouseMove(RulerEvent(RulerPoint(290),0,0));
            QuietCheck.Need(prefs.Percent>280,"expected changed preview");
            TestKey(Keys.Escape);
            QuietCheck.Need(!sizing&&!Capture&&prefs.Percent==old&&!IsDisposed,"escape did not revert");
            Platform.TestPosition=saved;
        }
        public void WheelRuler(int delta){
            Point? saved=Platform.TestPosition;
            try{
                Point p=RulerPoint(125);
                OnMouseMove(RulerEvent(p,0,0));
                OnMouseWheel(RulerEvent(p,0,delta));
            }finally{Platform.TestPosition=saved;}
        }
    }

    void ResizeTests(){
        Action<bool,string> require=QuietCheck.Need;
        panel.Tap("collection");
        var world=field;
        var sprite=pets[0];
        var bird=sprite.Bird;
        // Keep a non-default foot position with ample clearance even at 400%.
        bird.X=bird.Home=bird.Goal=field.Area.Left+field.Area.Width*.57;
        double x=bird.X,y=bird.Y;
        int beforeHome=home,beforeOut=outNow;
        Action unchanged=delegate{
            require(field==world&&pets[0]==sprite&&field.Birds.Contains(bird)&&sprite.Bird==bird,
                    "resize replaced the world, window or bird");
            require(Math.Abs(bird.X-x)<.001&&Math.Abs(bird.Y-y)<.001&&home==beforeHome&&outNow==beforeOut,
                    "resize moved the feet or changed the book");
        };
        panel.Tap("resetSize");
        require(pref.Percent==100,"reset should restore 100 percent");
        unchanged();
        panel.CancelRuler();unchanged();
        panel.DragRuler(218,true);
        unchanged();
        int after=pref.Percent;
        panel.TestKey(Keys.Right);require(pref.Percent==after+1,"right arrow must add one");
        panel.TestKey(Keys.Left);require(pref.Percent==after,"left arrow must subtract one");
        panel.WheelRuler(120);require(pref.Percent==after+5,"wheel up must add five");
        panel.WheelRuler(-120);require(pref.Percent==after,"wheel down must subtract five");
        unchanged();
        panel.SlidePercent(40);
        panel.TestKey(Keys.Left);require(pref.Percent==40,"lower stop");
        panel.SlidePercent(400);
        panel.TestKey(Keys.Right);require(pref.Percent==400,"upper stop");
        unchanged();
        panel.Tap("resetSize");
        require(pref.Percent==100,"reset after maximum");
        panel.SlidePercent(166);
        ApplyScale();
        require(Math.Abs(field.H-pref.HeightAt(monitor.Bounds.Height))<.001,"166 percent height");
        unchanged();
        panel.Refresh();
        Console.WriteLine("Scale: drag preview and release, wheel, arrow keys, 40..400 stops, reset, stable bird and feet OK");
    }
}
#endif
