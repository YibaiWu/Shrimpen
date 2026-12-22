using System;
using System.IO;
using System.Windows.Forms;

// Six nonverbal calls only. Keystrokes never reach the audio player.
internal sealed class PeepAudio : IDisposable {
    readonly CallMixer mixer=new CallMixer();
    readonly byte[][] sample=new byte[6][];
    public int Volume=60;
    public PeepAudio(){
        using(var stream=typeof(PeepAudio).Assembly.GetManifestResourceStream("chicken.pack"))
        using(var input=new BinaryReader(stream)){
            for(int i=0;i<sample.Length;i++){
                int bytes=input.ReadInt32();
                if(bytes<2||bytes>88200||bytes%2!=0)throw new InvalidDataException("音色包长度不正确");
                sample[i]=input.ReadBytes(bytes);
                if(sample[i].Length!=bytes)throw new EndOfStreamException();
            }
        }
    }
    public byte[] Wave(int id,int rate){
        var pcm=sample[id];
        var data=new byte[pcm.Length+44];
        using(var bw=new BinaryWriter(new MemoryStream(data))){
            bw.Write(0x46464952);bw.Write(pcm.Length+36);bw.Write(0x45564157);
            bw.Write(0x20746d66);bw.Write(16);bw.Write((short)1);bw.Write((short)1);
            bw.Write(rate);bw.Write(rate*2);bw.Write((short)2);bw.Write((short)16);
            bw.Write(0x61746164);bw.Write(pcm.Length);bw.Write(pcm);
        }
        if(Volume!=60){
            for(int j=44;j<data.Length;j+=2){
                int scaled=(int)BitConverter.ToInt16(data,j)*Volume/60;
                short v=(short)Math.Max(-32768,Math.Min(32767,scaled));
                data[j]=(byte)v;data[j+1]=(byte)(v>>8);
            }
        }
        return data;
    }
    public double Play(int id,int rate){
        byte[] wave=Wave(id,rate);
#if !TESTQUIET
        if(!mixer.Play(wave))return 0;
#endif
        return (wave.Length-44)/(2d*rate)+.008;
    }
    public void Stop(){mixer.Stop();}
    public void Dispose(){mixer.Dispose();}
}

internal sealed partial class PerchHost {
#if PANEL_TEST
    Action<int,int> demoClip;
#endif
    const double BreakTime=.54;
    readonly AirNotes air=new AirNotes();
    readonly string[] peeps={"啾","咕","叽","啾啾","咕叽","啾"};
    int soundPick=-1;
    double lastCall=-90;
    double typedAt=-50,readyAt=-50;
    bool ending;
    int streak;
    char litKey;
    PeepAudio reader;
    bool Reading{get{return ending;}}
    int shown;
    double CallGap {get{return pref.Frequency==0?2.2:pref.Frequency==2?.8:1.25;}}
    bool CanRespond {get{return (pref.Chatter||pref.Sound)&&!Hidden&&!paused&&field.Held==null&&pets.Count>0;}}
    static bool IsCall(Keys code){return code==Keys.Enter||code==Keys.Space;}
    // The book and the small practice window receive ordinary focused
    // WinForms keydowns. Bit 30 distinguishes a held key from a new press.
    bool Letter(Keys data,IntPtr flags){
        if(!CanRespond)return false;
        Keys code=data&Keys.KeyCode;
        bool call=IsCall(code);
        if(!call&&(data&(Keys.Control|Keys.Alt))!=Keys.None)return false;
        int k=(int)code;
        if(k>=96&&k<=105)k-=48;
        if(!call&&!(k>='A'&&k<='Z'||k>='0'&&k<='9'))return false;
        if((flags.ToInt64()&0x40000000L)!=0)return true;
        Enqueue((char)k,Now);
        return true;
    }
    void Enqueue(char c,double at,bool desk=false){
        if(!CanRespond)return;
        bool call=c==' '||c=='\r';
        bool first=at-typedAt>=BreakTime||voiceId<0;
        if(first)streak=0;
        typedAt=at;ending=true;litKey=desk?'\0':c;
        streak++;
        SetReply(first,at,desk,call);
        if(pref.Chatter){
            if(call)air.Call(at,c=='\r');
            else{
                string reply=shown%6==2?peeps[(shown/6+Math.Max(0,voiceId))%peeps.Length]:null;
                air.Add(c.ToString(),at,reply);
                shown=(shown+1)%36;
            }
        }
        // Space and both Enter keys are deliberate calls. Only incidental
        // chirps during ordinary typing share the frequency limit.
        if(pref.Sound&&(call||at-lastCall>=CallGap&&at>=readyAt))PlayBird(at);
        if(!desk&&panel!=null)panel.KeyFlash();
        pulse.Interval=15;
    }
    void PlayBird(double at){
        int pick=(soundPick+1+voice.Next(5))%6;
        soundPick=pick;lastCall=at;readyAt=at+PlayClip(pick);
    }
    void Pump(double at){
        if(!CanRespond){
            if(voiceId>=0||Reading)ClearVoice();return;
        }
        air.Alive(at);
        if(pad!=null&&voiceId>=0)pad.Invalidate();
        if(ending&&at-typedAt>=BreakTime){ending=false;litKey='\0';}
        if(voiceId>=0&&at-saidAt>=1.25&&!Reading)ClearVoice();
    }
    double PlayClip(int id){
        if(!pref.Sound)return 0;
        if(reader==null)reader=new PeepAudio();
        reader.Volume=pref.Volume;
        int rate=22050+voice.Next(-360,361);
#if PANEL_TEST
        if(demoClip!=null)demoClip(id,rate);
#endif
        return reader.Play(id,rate);
    }
    void StopPhrase(){
        shown=0;ending=false;streak=0;typedAt=readyAt=-50;air.ClearNotes();litKey='\0';
        if(reader!=null)reader.Stop();
    }
    void ResetSound(){
        if(reader!=null){reader.Dispose();reader=null;}
    }
    void SetReply(bool first,double now,bool desk,bool call){
        PerchSprite target=first&&air.Count==0?null:WindowFor(voiceId);
        if(target==null){
            if(panel!=null&&!roam)target=WindowFor(panel.AlbumId);
            if(target==null&&Floating)target=WindowFor(lastActive);
            if(target==null)target=pets[0];
            if(roam)target=pets[voice.Next(Math.Min(3,pets.Count))];
            if(panel==null&&!target.Visible)foreach(var other in pets)if(other.Visible){target=other;break;}
        }
        if(desk){
            // When typing elsewhere the book may be open on an unrelated
            // photo. Always prefer a bird the user can actually see.
            var lastBird=WindowFor(lastActive);
            if(lastBird!=null&&lastBird.Visible)target=lastBird;
            else if(!target.Visible)foreach(var other in pets)if(other.Visible){target=other;break;}
        }
        int speaker=panel!=null&&!roam&&!(desk&&target.Visible)?panel.AlbumId:target.Bird.Id;
        if(voiceId!=speaker)air.ClearNotes();
        saidAt=now;voiceId=speaker;
        if(call||now-nodAt>=.56){
            nodAt=now;
            var b=target.Bird;
            if(b.Id==speaker&&!Inside(b)&&b.Grounded&&(b.P==Pose.Idle||b.P==Pose.Peer||b.P==Pose.Shake))
                b.Set(streak>=5?Pose.Shake:Pose.Peer,streak>=5?.38:.44);
        }
        if(panel!=null)panel.Spoke();
        if(pad!=null)pad.Invalidate();
        pulse.Interval=15;
    }
}
