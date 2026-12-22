using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

// One output device, four independent calls. All driver work, including
// opening, resetting and closing the device, stays off the UI thread.
internal sealed class CallMixer : IDisposable {
    const int Rate=22050, Block=240;
    readonly object gate=new object();
    readonly Queue<byte[]> pending=new Queue<byte[]>();
    AutoResetEvent wake;
    int generation;
    bool disposed;

    public bool Play(byte[] wave){
        if(wave==null||wave.Length<46||wave.Length>88244||(wave.Length&1)!=0||
            BitConverter.ToInt32(wave,0)!=0x46464952||BitConverter.ToInt32(wave,4)!=wave.Length-8||
            BitConverter.ToInt32(wave,8)!=0x45564157||BitConverter.ToInt32(wave,12)!=0x20746d66||
            BitConverter.ToInt32(wave,16)!=16||BitConverter.ToInt32(wave,20)!=0x00010001||
            BitConverter.ToInt32(wave,32)!=0x00100002||BitConverter.ToInt32(wave,36)!=0x61746164||
            BitConverter.ToInt32(wave,40)!=wave.Length-44)return false;
        int rate=BitConverter.ToInt32(wave,24);
        if(rate<21690||rate>22410||BitConverter.ToInt32(wave,28)!=rate*2)return false;
        lock(gate){
            if(disposed||pending.Count>=16)return false;
            if(wake==null){
                wake=new AutoResetEvent(false);
                if(!ThreadPool.QueueUserWorkItem(Run,wake)){wake.Dispose();wake=null;return false;}
            }
            pending.Enqueue(wave);
            wake.Set();
            return true;
        }
    }
    public void Stop(){
        lock(gate){generation++;pending.Clear();if(wake!=null)wake.Set();}
    }
    public void Dispose(){lock(gate){disposed=true;Stop();}}
    bool Current(int id){lock(gate)return id==generation;}
    byte[] Take(int id){lock(gate)return id==generation&&pending.Count>0?pending.Dequeue():null;}

    void Run(object state){
        using(var signal=(AutoResetEvent)state){
            for(;;){
                int id;
                lock(gate){
                    if(pending.Count==0){wake=null;return;}
                    id=generation;
                }
                try{
                    using(var output=new Output()){
                        if(output.Open(signal)&&Stream(output,signal,id))continue;
                    }
                    Fallback(signal,id);
                }catch(Exception){
                    // A removed or unavailable device must not bring down the pet.
                    lock(gate)if(id==generation)pending.Clear();
                }
            }
        }
    }
    sealed class Voice {
        public byte[] Wave;
        double pos, step;
        public void Start(byte[] wave){Wave=wave;pos=0;step=BitConverter.ToInt32(wave,24)/(double)Rate;}
        public void Mix(int[] sum){
            int end=(Wave.Length-44)/2;
            for(int i=0;i<sum.Length&&pos<end;i++,pos+=step){
                int at=(int)pos, offset=44+at*2;
                int a=BitConverter.ToInt16(Wave,offset);
                int b=at+1<end?BitConverter.ToInt16(Wave,offset+2):a;
                sum[i]+=(int)(a+(b-a)*(pos-at));
            }
            if(pos>=end)Wave=null;
        }
    }
    bool Stream(Output output,AutoResetEvent signal,int id){
        var voices=new Voice[]{new Voice(),new Voice(),new Voice(),new Voice()};
        var sum=new int[Block];
        var pcm=new short[Block];
        int gap=0;
        while(Current(id)){
            if(!output.Free){signal.WaitOne(40);continue;}
            bool active=false;
            Array.Clear(sum,0,Block);
            foreach(var v in voices){
                if(v.Wave==null&&gap==0){
                    byte[] call=Take(id);
                    // Separate attacks even if Space and Enter arrived in one UI tick.
                    if(call!=null){v.Start(call);gap=4;}
                }
                if(v.Wave!=null){v.Mix(sum);active=true;}
            }
            if(!active){
                gap=0;
                if(!signal.WaitOne(1600))return true;
                continue;
            }
            if(gap>0)gap--;
            for(int i=0;i<Block;i++)pcm[i]=(short)Math.Max(-32768,Math.Min(32767,sum[i]));
            if(!Current(id))return true;
            if(!output.Write(pcm)){
                lock(gate)if(id==generation){
                    var rest=pending.ToArray();pending.Clear();
                    foreach(var v in voices)if(v.Wave!=null)pending.Enqueue(v.Wave);
                    foreach(var wave in rest)pending.Enqueue(wave);
                }
                return false;
            }
        }
        return true;
    }

    // Older drivers can reject the output format. Play calls sequentially in
    // that case, keeping the asynchronous sound pinned until stopped.
    [DllImport("winmm.dll",EntryPoint="PlaySoundW")]
    static extern bool PlaySound(IntPtr sound,IntPtr module,uint flags);
    void Fallback(AutoResetEvent signal,int id){
        byte[] wave;
        while((wave=Take(id))!=null){
            var pin=GCHandle.Alloc(wave,GCHandleType.Pinned);
            try{
                if(!PlaySound(pin.AddrOfPinnedObject(),IntPtr.Zero,7))continue;
                int start=Environment.TickCount;
                int duration=20+(wave.Length-44)*500/BitConverter.ToInt32(wave,24);
                int left;
                while(Current(id)&&(left=duration-unchecked(Environment.TickCount-start))>0)
                    signal.WaitOne(left);
                PlaySound(IntPtr.Zero,IntPtr.Zero,0);
            }finally{pin.Free();}
        }
    }

    sealed class Output : IDisposable {
        [StructLayout(LayoutKind.Sequential,Pack=2)]
        struct Format {
            public ushort Tag,Channels;
            public uint SampleRate,BytesPerSec;
            public ushort Align,Bits,Extra;
        }
        [StructLayout(LayoutKind.Sequential)]
        struct Header {
            public IntPtr Data;
            public uint Length,Recorded;
            public IntPtr User;
            public uint Flags,Loops;
            public IntPtr Next,Reserved;
        }
        [DllImport("winmm.dll")] static extern uint waveOutOpen(out IntPtr dev,uint index,ref Format fmt,IntPtr callback,IntPtr instance,uint flags);
        [DllImport("winmm.dll")] static extern uint waveOutPrepareHeader(IntPtr dev,IntPtr header,int size);
        [DllImport("winmm.dll")] static extern uint waveOutWrite(IntPtr dev,IntPtr header,int size);
        [DllImport("winmm.dll")] static extern uint waveOutReset(IntPtr dev);
        [DllImport("winmm.dll")] static extern uint waveOutUnprepareHeader(IntPtr dev,IntPtr header,int size);
        [DllImport("winmm.dll")] static extern uint waveOutClose(IntPtr dev);
        static readonly int Size=Marshal.SizeOf(typeof(Header));
        static readonly int Flags=Marshal.OffsetOf(typeof(Header),"Flags").ToInt32();
        readonly IntPtr[] buffers=new IntPtr[3];
        int count,next;
        IntPtr device;
        public bool Open(AutoResetEvent signal){
            var fmt=new Format{Tag=1,Channels=1,SampleRate=Rate,BytesPerSec=Rate*2,Align=2,Bits=16};
            IntPtr handle;
            if(waveOutOpen(out handle,uint.MaxValue,ref fmt,signal.SafeWaitHandle.DangerousGetHandle(),IntPtr.Zero,0x50000)!=0)return false;
            device=handle;
            for(;count<buffers.Length;count++){
                IntPtr ptr=buffers[count]=Marshal.AllocHGlobal(Size+Block*2);
                var h=new Header{Data=IntPtr.Add(ptr,Size),Length=Block*2};
                Marshal.StructureToPtr(h,ptr,false);
                if(waveOutPrepareHeader(device,ptr,Size)!=0)return false;
            }
            return true;
        }
        // WHDR_INQUEUE is owned by the driver. Only touch returned blocks.
        public bool Free{get{return (Marshal.ReadInt32(buffers[next],Flags)&16)==0;}}
        public bool Write(short[] pcm){
            IntPtr ptr=buffers[next];
            Marshal.Copy(pcm,0,IntPtr.Add(ptr,Size),Block);
            if(waveOutWrite(device,ptr,Size)!=0)return false;
            next=(next+1)%buffers.Length;
            return true;
        }
        public void Dispose(){
            if(device==IntPtr.Zero)return;
            waveOutReset(device);
            for(int i=0;i<count;i++)
                while(waveOutUnprepareHeader(device,buffers[i],Size)==33)Thread.Sleep(2);
            waveOutClose(device);device=IntPtr.Zero;
            foreach(IntPtr p in buffers)if(p!=IntPtr.Zero)Marshal.FreeHGlobal(p);
        }
    }
}
