using System;
using System.Drawing;
using System.Windows.Forms;
internal sealed partial class PerchHost {
    bool Floating{get{return pref.Floating;}}
    bool unlock;
    int lastActive=-1;
    void RecordPin(Chick b){
        Rectangle r=field.Area;
        pref.Pins[b.Id]=new Point((int)Math.Round(100000*(b.X-r.Left)/r.Width),(int)Math.Round(100000*(b.Y-r.Top)/r.Height));
        pref.Pinned|=1<<b.Id;
    }
    void RestorePins(){
        field.Floating=true;
        var r=field.Area;
        foreach(var b in field.Birds){
            var at=pref.Pins[b.Id];
            field.Pin(b,r.Left+at.X*(double)r.Width/100000d,r.Top+at.Y*(double)r.Height/100000d);
        }
    }
    void DropPin(Chick b){
        lastActive=b.Id;
        field.Pin(b,b.X,b.Y);
        home&=~(1<<b.Id);outNow|=1<<b.Id;
        pref.Bird=b.Id;RecordPin(b);
        WindowFor(b.Id).SetThrough(Pass);
        Save();Status();
    }
    void StartFloating(int id){
        if(Floating)return;
        var w=WindowFor(id);
        if(pref.Pinned==0&&w!=null&&!Inside(w.Bird)){
            RecordPin(w.Bird);
        }
        pref.Bird=id;lastActive=id;
        pref.Floating=true;roam=paused=unlock=playing=false;hideUntil=0;
        Reset();Save();
    }
    void CollectAll(){
        if(!Floating)return;
        ClearVoice();if(field.Held!=null)field.Release();
        foreach(var w in pets){
            w.Unhook();w.Hide();w.ReleaseSurface();
        }
        field.Birds.Clear();outNow=pref.Pinned=0;home=4095;
        Actors.Trim(0);Save();Status();
    }
    void ToggleLock(){
        if(Floating)pref.FloatPass=!pref.FloatPass;
        else if(roam)pref.Through=!pref.Through;
        else pref.DeskPass=!pref.DeskPass;
        CheckUnlock();
        Save();Status();
    }
    void CheckUnlock(){
#if PANEL_TEST
        SyncPass(false);
#else
        SyncPass(Locked&&!Hidden&&field.Birds.Count>0&&(Control.ModifierKeys&Keys.Alt)!=0);
#endif
    }
    void SyncPass(bool alt){
        // Keep a captured mouse gesture alive even if Alt comes up first.
        bool active=alt||field.Held!=null;
        if(unlock&&!active){
            foreach(var w in pets)if(w.IsHandleCreated&&w.Capture){active=true;break;}
        }
        unlock=Locked&&active;
        // Fetch may have temporarily unlocked a single bird and returned it
        // between ticks. Reconcile the window flags even if unlock did not flip.
        bool through=Pass;
        foreach(var w in pets)if(w.ClickThrough!=through)w.SetThrough(through);
    }
    void SelectForDesk(int id){
        if(Floating||roam||id==pref.Bird)return;
        pref.Bird=id;home=outNow=0;playing=false;
        Reset();Save();
    }
    sealed partial class PanelWindow {
        int browsing=-1,pendingParty=-1;
        public int AlbumId{get{return app.roam?app.pets[0].Bird.Id:browsing>=0?browsing:prefs.Bird;}}
        int PhotoCount{get{return app.roam?app.pets.Count:1;}}
        int PhotoId(int slot){return app.roam?app.pets[slot].Bird.Id:AlbumId;}
        bool Away(int id){return (app.outNow&(1<<id))!=0;}
        int PartyChoice{get{return pendingParty<0?prefs.Party:pendingParty;}}
        int ChosenCount{get{int n=0;for(int i=PartyChoice;i!=0;i&=i-1)n++;return n;}}
        void StageGroup(int mask){
            if(mask==0){Tell("至少留一只虾鸡陪你吧");return;}
            pendingParty=mask==prefs.Party?-1:mask;Invalidate();
        }
        void SendGroup(){
            if(pendingParty<0)return;
            prefs.Party=pendingParty;pendingParty=-1;Store(true);
        }
        void Pick(int id){
            if(app.roam){StageGroup(PartyChoice^(1<<id));return;}
            // Browsing must never wake a nested bird, replace a live window
            // or change a desktop position. Only an explicit action can do so.
            if(id!=AlbumId)app.ClearVoice();
            browsing=id;lastPicture=-1;Invalidate();
        }
        void TriggerPhoto(){
            int id=AlbumId;
            if(app.Floating){
                if(app.Hidden){app.HideFor(0);return;}
                if(Away(id))app.Nest(app.WindowFor(id).Bird);
                else Tell("把我拖出去，松手就停好。");
                return;
            }
            app.SelectForDesk(id);app.TouchPhoto();
        }
        void SetMode(int n){
            int id=app.roam?prefs.Bird:AlbumId;
            if(app.Hidden)app.HideFor(0);
            if(n==3){app.StartFloating(id);pendingParty=-1;return;}
            if(n==2){
                if(app.roam){SendGroup();return;}
                pendingParty=-1;app.Mode(true);return;
            }
            if(app.roam||app.Floating){prefs.Bird=id;app.Mode(false);app.Save();}
            pendingParty=-1;app.SelectForDesk(id);
            if(n==1)app.Play(true);
            else if(app.Playing)app.Play(false);
            else app.WakeAll();
        }
        void ModeStrip(){
            Dash(46,392,297);
            string[] labels={"安静",app.Playing?"玩着呢":"陪玩","漫游","无重力"};
            string[] ids={"quiet","play","roam","float"};
            for(int j=0;j<4;j++){
                int x=36+76*j,k=j;
                bool on=(app.Floating?3:app.roam?2:app.Playing?1:0)==j;
                string tag=ids[j];
                int width=labels[j].Length==3?46:34;
                if(on)Highlight(x+24,423,width);
                if(hot==tag)Pencil(x+25,431,width,rust,1);
                Badge(tag,x+13,418,23,j==0?-7:j==1?-9:1);
                TextAt(labels[j],x+23,400,width+5,36,15,on||hot==tag?rust:ink,Face.Pen,1,on);
                Target(tag,x,399,j==3?84:75,38,delegate{SetMode(k);});
            }
            if(app.Hidden){
                Link("show","恢复显示",105,441,176,36,delegate{app.HideFor(0);},true);
            }else if(app.Floating){
                Link("lock",prefs.FloatPass?"取消穿透":"鼠标穿透",49,441,139,36,app.ToggleLock,prefs.FloatPass);
                Link("collect","全部收回",196,441,141,36,app.CollectAll,false);
                Line(muted,1,190,454,190,464);
            }else{
                Link("jump","跳上窗口",56,441,125,36,Ring,false);
                Link("back","回到任务栏",195,441,139,36,delegate{app.SelectForDesk(AlbumId);app.Back();Close();},false);
                Line(muted,1,188,454,188,464);
            }
        }
    }
}
