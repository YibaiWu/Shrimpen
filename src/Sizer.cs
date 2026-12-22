using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

internal sealed partial class PerchHost {
    sealed partial class PanelWindow {
        const int TrackStart=497,TrackEnd=641,RailY=452;
        bool sizing;
        int startPercent,scrollDelta;
        double lastScaleAt=-50;
        // Equal distances on the ruler produce equal ratios, keeping the
        // everyday sizes easy to adjust even with a tenfold total range.
        static float KnobAt(int value){
            return TrackStart+(float)((TrackEnd-TrackStart)*Math.Log10(value/(double)Preferences.MinScale));
        }
        int ScaleAt(int x){
            double f=World.Clip((x/scale-TrackStart)/(TrackEnd-TrackStart),0,1);
            return (int)Math.Round(Preferences.MinScale*Math.Pow(10,f));
        }
        void ShowSize(int value,bool commit){
            value=Math.Max(Preferences.MinScale,Math.Min(Preferences.MaxScale,value));
            bool changed=value!=prefs.Percent;
            prefs.Percent=value;
            if(changed){
                app.resizePending=true;
                // Only one resize for the current group per display tick.
                if(app.Now-lastScaleAt>=.028){app.ApplyScale();lastScaleAt=app.Now;}
                app.pulse.Interval=16;
            }
            if(commit){
                if(app.resizePending)app.ApplyScale();
                if(changed||sizing&&startPercent!=value)Store(false);
            }
            Invalidate();
        }
        void StartSize(MouseEventArgs e){
            sizing=true;startPercent=prefs.Percent;
            startDrag=e.Location;candidate=-1;notice="";down=key="";hot="scale";
            Capture=true;Cursor=Cursors.SizeWE;
            if(Math.Abs(e.X/scale-KnobAt(prefs.Percent))>8)ShowSize(ScaleAt(e.X),false);
            Invalidate();
        }
        void FinishSize(bool cancel){
            if(!sizing)return;
            if(cancel){
                ShowSize(startPercent,false);
                if(app.resizePending)app.ApplyScale();
            }else ShowSize(prefs.Percent,true);
            sizing=false;key="scale";down="";
            Capture=false;Cursor=Cursors.Hand;Invalidate();
        }
        bool ScaleKey(Keys data){
            Keys c=data&Keys.KeyCode;
            if(sizing){if(c==Keys.Escape)FinishSize(true);return true;}
            if(page!=0||key!="scale")return false;
            int step=(data&Keys.Shift)!=0?10:1;
            switch(c){
            case Keys.Left:case Keys.Down:ShowSize(prefs.Percent-step,true);break;
            case Keys.Right:case Keys.Up:ShowSize(prefs.Percent+step,true);break;
            case Keys.Home:ShowSize(Preferences.MinScale,true);break;
            case Keys.End:ShowSize(Preferences.MaxScale,true);break;
            default:return false;
            }
            return true;
        }
        protected override void OnMouseWheel(MouseEventArgs e){
            string id=At(e.Location);
            if(page==2&&id=="volume"&&!leveling){if(e.Delta!=0)AdjustVolume((prefs.Sound?prefs.Volume:0)+5*Math.Sign(e.Delta));return;}
            if(page!=0||sizing||carrying||app.field.Held!=null||(id!="scale"&&id!="resetSize")){
                base.OnMouseWheel(e);return;
            }
            scrollDelta+=e.Delta;
            int ticks=scrollDelta/120;scrollDelta%=120;
            if(ticks!=0){
                key="scale";
                ShowSize(prefs.Percent+ticks*((ModifierKeys&Keys.Control)!=0?1:5),true);
            }
        }
        void DrawScale(){
            Dash(421,429,296);
            Badge("ruler",432,456,23,-22);
            TextAt("大小",446,436,44,39,16,ink,Face.Pen,0,true);
            float knob=KnobAt(prefs.Percent);
            bool focus=hot=="scale"||sizing||key=="scale";
            Line(Hex(0xCFB399),6,TrackStart,RailY,TrackEnd,RailY);
            Line(Hex(0xECD9BB),3,TrackStart,RailY,TrackEnd,RailY);
            if(knob>TrackStart)Line(focus?rust:coral,5,TrackStart,RailY,knob,RailY);
            foreach(int n in new[]{40,50,60,70,80,90,100,120,140,160,180,200,250,300,350,400}){
                float x=KnobAt(n);
                bool major=n==40||n==100||n==200||n==400;
                Line(major?cocoa:Hex(0xCCB091),major?1.25f:.95f,x,458,x,major?462:460);
            }
            TextAt("40%",478,461,38,18,11,muted,Face.Number);
            TextAt("100%",KnobAt(100)-20,461,40,18,11,muted,Face.Number);
            TextAt("400%",621,461,40,18,11,muted,Face.Number);
            var save=g.Save();g.TranslateTransform(knob,RailY-1);
            g.RotateTransform(sizing?-8:3);
            if(focus)Oval(0,0,13,13,Color.FromArgb(70,gold));
            Blob(0,1,9.35f,8.5f,lemon,1.55f);
            Scribble(cherry,2.5f,-3,-7,-6,-12,0,-9,0,-7);
            Scribble(cherry,2.4f,0,-7,0,-13,5,-11,3,-7);
            Oval(-4,-.4f,1.12f,1.32f,cocoa);Oval(4,-.4f,1.12f,1.32f,cocoa);
            Shape(coral,-2,2,2,2,0,4.2f);
            Oval(-6,2,1.6f,.9f,coral);Oval(6,2,1.6f,.9f,coral);
            g.Restore(save);
            Target("scale",485,432,168,48,delegate{key="scale";});
            bool reset=hot=="resetSize";
            if(reset)Highlight(656,461,62);
            TextAt(prefs.Percent+"%",648,436,60,34,15,rust,Face.Number,1,true);
            using(var pen=new Pen(reset?rust:muted,1.65f){StartCap=LineCap.Round,EndCap=LineCap.Round})
                g.DrawArc(pen,704,446,13,13,210,284);
            Line(reset?rust:muted,1.65f,705,445,704,451,710,451);
            if(reset)TextAt("恢复默认",654,463,70,16,11,muted);
            Target("resetSize",655,432,71,48,delegate{ShowSize(100,true);key="scale";});
        }
        // The album on the left keeps its composition. This temporary space
        // shows the desktop pet in monitor pixels, even behind a full window.
        void ScalePreview(){
            int id=AlbumId;
            double desired=prefs.HeightAt(app.monitor.Bounds.Height);
            float h=(float)Math.Min(261,desired/scale);
            bool fit=h*scale<desired-.5;
            TextAt("试试这个大小",421,84,210,36,22,ink,Face.Title,0);
            TextAt("约 "+Math.Round(desired)+" 像素",602,87,116,33,15,muted,Face.Pen,2);
            const float cx=569,floor=388;
            float top=floor-h,side=cx-h*.50f-22;
            var tint=Color.FromArgb(168,muted);
            Line(tint,1.2f,side,top,side,floor);
            Line(tint,1.35f,side-4,top,side+4,top);
            Line(tint,1.35f,side-4,floor,side+4,floor);
            int count=(int)(h/10f);
            for(int i=1;i<count;i++)Line(tint,.9f,side,floor-i*10,side+(i%5==0?6:3),floor-i*10);
            for(int i=0;i<8;i++)Oval(cx-1,floor,h*(.4f-i*.032f),h*(.06f-i*.005f),Color.FromArgb(14,73,39,18));
            var save=g.Save();
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode=PixelOffsetMode.Half;
            float z=h/216f;
            g.DrawImage(movie.FrameAt(0,Shot(id,Clock)),new RectangleF(cx-144*z,floor-265*z,288*z,288*z),new RectangleF(0,0,288,288),GraphicsUnit.Pixel);
            g.Restore(save);
            TextAt(fit?"预览已缩小，松手后按所选比例显示。":"松手保存，按 Esc 取消。",410,395,319,29,14,muted);
            DrawScale();
        }
    }
}
