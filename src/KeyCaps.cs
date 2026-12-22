using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Automation;
using System.Windows.Forms;

internal sealed partial class PerchHost {
    // Input goes to the actual visible, opted-in pet. No hook, background
    // helper window, text conversion, clipboard, keystroke log or replay.
    PerchSprite capPet;
    readonly KeyEdges presses=new KeyEdges();
    int capGeneration;
    [StructLayout(LayoutKind.Sequential)]
    struct Device {public ushort Page,Usage;public uint Flags;public IntPtr Target;}
    [StructLayout(LayoutKind.Sequential)]
    struct KeyPacket {
        public uint Type,Length;
        public IntPtr Device,Kind;
        public ushort Scan,Flags,Reserved,Key;
        public uint Message,Extra;
    }
    [DllImport("user32.dll",SetLastError=true)]
    static extern bool RegisterRawInputDevices(ref Device item,uint count,uint size);
    [DllImport("user32.dll")]
    static extern uint GetRawInputData(IntPtr handle,uint cmd,out KeyPacket data,ref uint bytes,uint header);
    [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr window,out uint process);
    [DllImport("user32.dll")]static extern short GetKeyState(int key);
    sealed class KeyEdges{
        uint held;
        public void Reset(){held=0;}
        // Only the 26 keycap icons and the two intentional calls are eligible.
        // Each held bit is cleared on key-up, including the separate numpad Enter.
        public bool Press(uint type,int key,ushort flags,bool shortcut){
            if(type!=1)return false;
            int bit=key>=65&&key<=90?key-65:key==32?26:key==13?27+((flags>>1)&1):-1;
            if(bit<0)return false;
            uint mask=1u<<bit;
            if((flags&1)!=0){held&=~mask;return false;}
            bool fresh=(held&mask)==0;held|=mask;
            return fresh&&(bit>=26||!shortcut);
        }
    }
    void StopCaps(){
        capGeneration++;
        presses.Reset();
        if(capPet==null)return;
        capPet.Caps=null;capPet=null;
#if !PANEL_TEST
        var off=new Device{Page=1,Usage=6,Flags=1};
        RegisterRawInputDevices(ref off,1,(uint)Marshal.SizeOf(typeof(Device)));
#endif
    }
    bool CapsRequested {get{return pref.Rhythm&&CanRespond&&!disposed&&quick==null&&!MenuOpen;}}
    void SyncCaps(){
        PerchSprite pick=null;
        if(CapsRequested){
            if(capPet!=null&&capPet.Visible&&!Inside(capPet.Bird))return;
            foreach(var pet in pets)if(pet.Visible&&!Inside(pet.Bird)){pick=pet;break;}
        }
        if(capPet==pick)return;
        StopCaps();
        if(pick==null)return;
#if !PANEL_TEST
        // Keyboard usage only. INPUTSINK leaves all ordinary app input intact.
        var d=new Device{Page=1,Usage=6,Flags=0x100,Target=pick.Handle};
        if(!RegisterRawInputDevices(ref d,1,(uint)Marshal.SizeOf(typeof(Device)))){
            pref.Rhythm=false;Status();
            if(panel!=null)panel.Tell("键盘跟随未开启，请再试一次。");
            return;
        }
#endif
        capPet=pick;pick.Caps=ShowKeycap;
    }
    bool OutsidePet(IntPtr window){
        uint owner;
        return window!=IntPtr.Zero&&GetWindowThreadProcessId(window,out owner)!=0&&owner!=pid;
    }
    // Ask accessibility only for the focused control's password flag. Do
    // this off the UI thread so a busy foreground app cannot freeze the pet.
    static bool AllowDisplay(){
        try{
            var focused=AutomationElement.FocusedElement;
            return focused!=null&&!focused.Current.IsPassword;
        }catch(Exception){return false;}
    }
    readonly ConcurrentExclusiveSchedulerPair validation=new ConcurrentExclusiveSchedulerPair(TaskScheduler.Default,1);
    int pendingCaps;
    void ShowKeycap(Message m){
        if(!CapsRequested||capPet==null||!capPet.Visible)return;
        uint n=(uint)Marshal.SizeOf(typeof(KeyPacket));
        KeyPacket data;
        if(m.Msg!=0xFF||GetRawInputData(m.LParam,0x10000003,out data,ref n,(uint)(8+2*IntPtr.Size))!=n)return;
        bool shortcut=(Control.ModifierKeys&(Keys.Alt|Keys.Control))!=0||GetKeyState(0x5B)<0||GetKeyState(0x5C)<0;
        if(!presses.Press(data.Type,data.Key,data.Flags,shortcut))return;
        // Focused practice is handled once by the book/pad's own key messages.
        if(m.WParam.ToInt64()!=1)return;
        var window=GetForegroundWindow();
        if(!OutsidePet(window)||Interlocked.CompareExchange(ref pendingCaps,0,0)>=5)return;
        int generation=capGeneration;
        var target=capPet;
        double born=Now;
        char glyph=(char)data.Key;
        Interlocked.Increment(ref pendingCaps);
        Task.Factory.StartNew(delegate{
            try{
                if(watch.Elapsed.TotalSeconds-born>.32||GetForegroundWindow()!=window)return;
                bool allowed=AllowDisplay();
                target.BeginInvoke((Action)delegate{
                    if(disposed||capGeneration!=generation||capPet!=target||!CapsRequested||!target.Visible)return;
                    if(!allowed||GetForegroundWindow()!=window){ClearVoice();return;}
                    if(Now-born<=.32)Enqueue(glyph,Now,true);
                });
            }catch(InvalidOperationException){} // Pet closed or replaced during the check.
            finally{Interlocked.Decrement(ref pendingCaps);}
        },CancellationToken.None,TaskCreationOptions.None,validation.ExclusiveScheduler);
    }
}
