#if PANEL_TEST
using System;
using System.Drawing;
using System.Windows.Forms;

internal sealed partial class PerchHost {
    sealed partial class PanelWindow {
        // The preview drives the off-screen window directly. No system input.
        public Point ClipScaleMouse(double x,double y,bool press,bool held,bool release){
            Point local=new Point((int)Math.Round(x*scale),(int)Math.Round(y*scale));
            Platform.TestPosition=PointToScreen(local);
            OnMouseMove(new MouseEventArgs(held?MouseButtons.Left:MouseButtons.None,0,local.X,local.Y,0));
            if(press)OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,local.X,local.Y,0));
            if(release)OnMouseUp(new MouseEventArgs(MouseButtons.Left,1,local.X,local.Y,0));
            return local;
        }
    }
    static double ClipEase(int frame,int first,int last){
        double q=World.Clip((frame-first)/(double)(last-first),0,1);
        return q*q*(3-2*q);
    }
    void DrawScaleDemo(int frame,double t,out bool showMouse,out Point pointer){
        const double lo=497,travel=144;
        double initial=lo+travel*Math.Log10(166/40d);
        double small=lo+travel*Math.Log10(65/40d);
        double large=lo+travel*Math.Log10(300/40d);
        double approach=1-ClipEase(frame,0,8);
        double toReset=ClipEase(frame,83,94);
        double leave=ClipEase(frame,100,112);
        double x=initial-13*approach+(small-initial)*ClipEase(frame,10,28)
            +(large-small)*ClipEase(frame,40,68)+(685-large)*toReset+25*leave;
        double y=452+34*approach+9*Math.Sin(Math.PI*toReset)+36*leave;
        bool press=frame==8||frame==95;
        bool held=(frame>8&&frame<=81)||(frame>95&&frame<=99);
        bool release=frame==81||frame==99;
        Point local=panel.ClipScaleMouse(x,y,press,held,release);
        showMouse=frame<112;
        pointer=new Point(28+local.X,21+local.Y);
        // Preview() paints on a fixed timeline with the regular timer stopped.
        if(resizePending&&field.Held==null)ApplyScale();
        if(frame==34)QuietCheck.Need(Math.Abs(pref.Percent-65)<=3,"demo scale down");
        if(frame==82)QuietCheck.Need(Math.Abs(pref.Percent-300)<=6,"demo scale up");
        if(frame==102)QuietCheck.Need(pref.Percent==100,"demo reset scale");
    }
}
#endif
