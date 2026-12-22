using System;

internal sealed partial class PerchHost {
    bool resizePending;

    // Use the same rail snapshot as the last physics tick. A resize must not
    // consume a window movement that World.Ground still needs to observe.
    bool ResizeSpan(IntPtr support,double x,out double left,out double right){
        left=field.Area.Left+field.Pad;
        right=field.Area.Right-field.Pad;
        if(support==IntPtr.Zero)return true;
        var rail=World.Find(field.Bars,support);
        if(rail==null||rail.Top-field.Area.Top<Math.Ceiling(field.H*1.14))return false;
        foreach(var span in rail.Spans){
            // Never teleport across an occluding window to a different segment.
            if(x<span.Left||x>=span.Right)continue;
            left=Math.Max(left,span.Left+field.Pad);
            right=Math.Min(right,span.Right-field.Pad);
            return right-left>=5;
        }
        return false;
    }

    void ApplyScale(){
        resizePending=field.Held!=null;
        if(resizePending)return;
        double height=pref.HeightAt(monitor.Bounds.Height);
        if(Math.Abs(field.H-height)<.0001)return;
        field.H=height;
        double lo=field.Area.Left+field.Pad,hi=field.Area.Right-field.Pad;
        foreach(var w in pets){
            w.SyncScale();
            var b=w.Bird;
            if(Inside(b))continue;
            if(Floating){field.Pin(b,b.X,b.Y);RecordPin(b);continue;}
            double left,right;
            if(b.Grounded){
                if(ResizeSpan(b.On,b.X,out left,out right)){
                    b.X=World.Clip(b.X,left,right);
                    if(b.P==Pose.Pace)b.Goal=World.Clip(b.Goal,left,right);
                    continue;
                }
                field.Drop(b,b.Vx,0,false);
            }
            b.X=World.Clip(b.X,lo,hi);
            b.Y=World.Clip(b.Y,field.Area.Top+height,field.Floor);
            if(b.P==Pose.Up){
                // Keep the jump's phase, arc and target. Constrain its endpoints
                // too, or the next interpolation can put it back off screen.
                b.BeginX=World.Clip(b.BeginX,lo,hi);
                if(ResizeSpan(b.Dest,b.EndX,out left,out right))
                    b.EndX=World.Clip(b.EndX,left,right);
                else field.Drop(b,b.Vx*.5,0,false);
            }
        }
    }
}
