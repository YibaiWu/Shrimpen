using System;
using System.Drawing;
using System.Windows.Forms;
internal sealed partial class PerchHost {
    bool Floating{get{return pref.Floating;}}
    bool Flock{get{return pref.Flock;}}
    bool Multi{get{return Flock||Floating;}}
    static readonly string[] ModeTags={"quiet","play","flock","roam","float"};
    static readonly string[] ModeNames={"安静","陪玩","放养","漫游","无重力"};
    int ModeIndex{get{return Floating?4:roam?3:Flock?2:Playing?1:0;}}
    bool unlock;
    int lastActive=-1;
    void ConfigureFlock(){
        // Keep existing native windows (and their current ledges). An empty
        // journal still needs a lightweight target for a future photo drag.
        field.Auto=false;field.Quiet=false;field.SpreadLandings=true;
        if(pets.Count==0)Attach(new Chick(pref.Bird));
        foreach(var w in pets)w.SetThrough(Pass);
    }
    void StartFlock(){
        if(Hidden)HideFor(0);
        if(Flock)return;
        ClearVoice();CloseQuick();
        pref.Floating=false;pref.Flock=true;roam=paused=playing=unlock=false;
        field.Floating=false;
        outNow=0;
        foreach(var b in field.Birds)outNow|=1<<b.Id;
        home=4095&~outNow;
        pref.FlockBirds=outNow;
        ConfigureFlock();last=Now;Save();Status();
    }
    void RememberFlock(){
        pref.FlockBirds=outNow;
        Save();
    }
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
        if(Flock){
            pref.Pinned=0;pref.Flock=false;
            foreach(var b in field.Birds)RecordPin(b);
        }else if(pref.Pinned==0&&w!=null&&!Inside(w.Bird)){
            RecordPin(w.Bird);
        }
        pref.Bird=id;lastActive=id;
        pref.Floating=true;roam=paused=unlock=playing=false;hideUntil=0;
        Reset();Save();
    }
    void CollectAll(){
        if(!Multi)return;
        ClearVoice();if(field.Held!=null)field.Release();
        foreach(var w in pets){
            w.Unhook();w.Hide();w.ReleaseSurface();
        }
        field.Birds.Clear();outNow=0;home=4095;lastActive=-1;
        if(Floating)pref.Pinned=0;else pref.FlockBirds=0;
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
        if(Multi||roam||id==pref.Bird)return;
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
            if(app.Multi){
                if(app.Hidden){app.HideFor(0);return;}
                if(Away(id))app.Nest(app.WindowFor(id).Bird);
                else Tell(app.Flock?"拖到桌面，和伙伴一起玩。":"把我拖出去，松手就停好。");
                return;
            }
            if(!app.roam&&app.outNow!=0&&id!=prefs.Bird){
                Tell("拖出这只，就能一起放养。");return;
            }
            app.SelectForDesk(id);app.TouchPhoto();
        }
        void SetMode(int n){
            int id=app.roam?prefs.Bird:AlbumId;
            if(app.Hidden)app.HideFor(0);
            if(n==2){app.StartFlock();pendingParty=-1;return;}
            if(n==4){app.StartFloating(id);pendingParty=-1;return;}
            if(n==3){
                if(app.roam){SendGroup();return;}
                pendingParty=-1;app.Mode(true);return;
            }
            if(app.roam||app.Multi){prefs.Bird=id;app.Mode(false);app.Save();}
            pendingParty=-1;app.SelectForDesk(id);
            if(n==1)app.Play(true);
            else if(app.Playing)app.Play(false);
            else app.WakeAll();
        }
        void ModeStrip(){
            Dash(46,392,297);
            for(int j=0;j<ModeTags.Length;j++){
                int x=35+61*j,k=j;
                bool on=app.ModeIndex==j;
                string tag=ModeTags[j];
                int width=ModeNames[j].Length==3?47:33;
                if(on)Highlight(x+21,423,width);
                if(hot==tag)Pencil(x+21,431,width,rust,1);
                Badge(tag,x+11,418,21,j==0?-7:j==1?-9:1);
                TextAt(ModeNames[j],x+17,400,width+10,36,14,on||hot==tag?rust:ink,Face.Pen,1,on);
                Target(tag,x,399,j==4?73:60,38,delegate{SetMode(k);});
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
