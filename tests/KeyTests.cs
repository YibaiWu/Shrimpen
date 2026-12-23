using System;
using System.Drawing;
using System.Windows.Forms;

internal sealed partial class PerchHost {
    sealed partial class PanelWindow{
        public void TestMouse(){
            Point center=new Point((int)(570*scale),(int)(152*scale));
            var mouse=new MouseEventArgs(MouseButtons.Left,1,center.X,center.Y,0);
            OnMouseDown(mouse);OnMouseUp(mouse);
            OnMouseWheel(new MouseEventArgs(MouseButtons.None,0,center.X,center.Y,120));
        }
        public void HeldKey(Keys keyCode){
            Message msg=Message.Create(Handle,0x100,(IntPtr)(int)keyCode,new IntPtr(0x40000000));
            ProcessCmdKey(ref msg,keyCode);
        }
    }
    void KeyTests(){
        Action<bool,string> need=QuietCheck.Need;
        var key=new KeyEdges();
        need(System.Runtime.InteropServices.Marshal.SizeOf(typeof(KeyPacket))==40,"x64 keyboard packet size");
        need(System.Runtime.InteropServices.Marshal.SizeOf(typeof(Device))==16,"x64 input device size");
        for(int k=0;k<=255;k++){
            need(!key.Press(0,k,0,false)&&!key.Press(2,k,0,false),"mouse or HID routed");
            bool allowed=k>=65&&k<=90||k==32||k==13||k==8;
            need(key.Press(1,k,0,false)==allowed,"wrong key accepted");
            need(!key.Press(1,k,0,false)&&!key.Press(1,k,1,false),"repeat or break made sound");
        }
        need(!key.Press(1,'Q',0,true)&&!key.Press(1,'Q',0,false),"shortcut repeat leaked");
        need(key.Press(1,13,0,false)&&key.Press(1,13,2,false),"numpad enter");
        key.Reset();int sounds=0;lastCall=-99;
        demoClip=delegate(int id,int rate){sounds++;};
        panel.TestMouse();
        need(sounds==0&&air.Count==0&&voiceId<0,"mouse triggered chirp");
        controlledTime=50;panel.TestKey(Keys.A);controlledTime+=.02;panel.TestKey(Keys.Space);
        need(sounds==2&&air.Count==1&&air.CallAt(Now)=="咕叽","space during cooldown");
        controlledTime+=.02;panel.HeldKey(Keys.Space);panel.HeldKey(Keys.Enter);
        need(sounds==2,"repeat made sound");
        controlledTime+=.02;panel.TestKey(Keys.Enter);
        need(sounds==3&&air.Count==1&&air.CallAt(Now)=="啾啾","enter during cooldown");
        controlledTime+=.02;panel.TestKey(Keys.B);
        need(sounds==3&&air.Count==2,"letter bypassed call cooldown");
        controlledTime+=.02;panel.TestKey(Keys.Back);
        need(sounds==4&&litKey=='\b'&&air.Count==2&&air.CallAt(Now)=="咕叽","Backspace must call without emitting a control character");
        panel.Refresh();panel.Snap("talk-backspace");
        panel.HeldKey(Keys.Back);need(sounds==4,"held Backspace repeated");
        controlledTime+=.02;panel.TestKey(Keys.Back);
        need(sounds==5,"second press was throttled");
        pref.Sound=false;panel.TestKey(Keys.Enter);panel.TestKey(Keys.Back);need(sounds==5,"mute bypass");
        ClearVoice();pref.Sound=true;pref.Chatter=false;
        panel.TestKey(Keys.Space);panel.TestKey(Keys.Enter);panel.TestKey(Keys.Back);
        need(sounds==8&&!air.Alive(Now),"sound-only explicit calls");
        pref.Chatter=true;ClearVoice();demoClip=null;controlledTime=-1;
        Console.WriteLine("Keycaps: A-Z, mouse/wheel/HID excluded, modifiers, repeat, both Enter keys, Space, Backspace, mute and deliberate calls OK");
    }
    public void RenderChapters(){
        pulse.Stop();
        if(Environment.GetEnvironmentVariable("INTRO")=="yes")IntroFilm();
        if(Environment.GetEnvironmentVariable("MOTION")=="yes"){
            WindowFilm();
            QuickTests();OptionsFilm();
        }
        if(Environment.GetEnvironmentVariable("BOOK")=="yes"){
            pref.Percent=166;pref.Bird=6;pref.Full=false;pref.Floating=false;
            Mode(false);TestOpen(1.5f);FloatFilm();panel.Close();
        }
        ExitThread();
    }
}
