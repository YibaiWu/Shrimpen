using System;
using System.Drawing;
using System.Windows.Forms;

internal sealed partial class PerchHost {
    sealed partial class PanelWindow {
        bool leveling,oldSound;
        int oldVolume;
        void LevelBar(){
            const int left=578,right=668,y=399;
            int v=prefs.Sound?prefs.Volume:0;
            float x=left+(right-left)*v/100f;
            Line(Hex(0xCAB9A1),5,left,y,right,y);
            if(v>0)Line(Hex(0x478B80),5,left,y,x,y);
            if(levellingHot)Oval(x,y,11,11,Color.FromArgb(90,gold));
            Blob(x,y,6.1f,6.1f,v==0?butter:lemon,1.5f);
            TextAt(v+"%",672,381,51,34,14,v>0?rust:muted,Face.Number,1,true);
            Target("volume",571,377,151,43,delegate{AdjustVolume(60);});
        }
        bool levellingHot{get{return hot=="volume"||leveling;}}
        void StartLevel(int x){
            oldVolume=prefs.Volume;oldSound=prefs.Sound;
            leveling=true;candidate=-1;down=key="";
            Capture=true;Cursor=Cursors.SizeWE;
            LevelAt(x);
        }
        void LevelAt(int x){
            int level=(int)World.Clip(Math.Round((x/scale-578)*100/90),0,100);
            if(level>0)prefs.Volume=level;
            prefs.Sound=level>0;Invalidate();
        }
        void EndLevel(bool cancel){
            leveling=false;
            Capture=false;Cursor=Cursors.Hand;key="volume";
            if(cancel){prefs.Volume=oldVolume;prefs.Sound=oldSound;Invalidate();return;}
            AdjustVolume(prefs.Sound?prefs.Volume:0);
        }
        void AdjustVolume(int level){
            prefs.Sound=level>0;
            if(prefs.Sound)prefs.Volume=Math.Min(100,level);
            app.ClearVoice();Store(false);
            Invalidate();
        }
        bool LevelKey(Keys data){
            var c=data&Keys.KeyCode;
            if(leveling){if(c==Keys.Escape)EndLevel(true);return true;}
            if(key!="volume"||page!=2)return false;
            int v=prefs.Sound?prefs.Volume:0;
            if(c==Keys.Left||c==Keys.Down)AdjustVolume(v-5);
            else if(c==Keys.Right||c==Keys.Up)AdjustVolume(v+5);
            else if(c==Keys.Home)AdjustVolume(0);
            else if(c==Keys.End)AdjustVolume(100);
            else return false;
            return true;
        }
    }
}
