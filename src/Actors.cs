using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

internal static class Actors {
    const int Side=160, FrameBytes=Side*Side*4, Count=1440;
    sealed class Slot {
        public int Key=-1,Age;
        public readonly Bitmap Image=new Bitmap(Side,Side,PixelFormat.Format32bppPArgb);
    }
    static readonly List<Slot> cache=new List<Slot>(24);
    static readonly int[] index=new int[Count+1];
    static readonly byte[] packet=new byte[FrameBytes];
    static readonly BitmapData bits=new BitmapData();
    // COMPRESS_ALGORITHM_XPRESS_HUFF. One decoder and scratch buffer for all
    // birds on the UI thread. No stream or managed frame allocations per miss.
    sealed class Decoder:Microsoft.Win32.SafeHandles.SafeHandleZeroOrMinusOneIsInvalid {
        [DllImport("cabinet.dll",SetLastError=true),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern bool CreateDecompressor(uint algorithm, IntPtr alloc, out IntPtr h);
        [DllImport("cabinet.dll"),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern bool CloseDecompressor(IntPtr h);
        [DllImport("cabinet.dll"),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern bool Decompress(Decoder h, byte[] input, IntPtr count, IntPtr output, IntPtr capacity, out IntPtr written);
        public Decoder():base(true){
            IntPtr h;
            if(!CreateDecompressor(4,IntPtr.Zero,out h))throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            SetHandle(h);
        }
        protected override bool ReleaseHandle(){return CloseDecompressor(handle);}
        public unsafe void Unpack(int length,int width){
            int size=width*width*4;
            IntPtr written;
            if(bits.Stride!=width*4||!Decompress(this,packet,(IntPtr)length,bits.Scan0,(IntPtr)size,out written)||
               written.ToInt64()!=size)throw new InvalidDataException();
            // Undo the packed 32-bit predictor, then recover blue and red.
            uint* p=(uint*)bits.Scan0;
            uint prev=0;
            unchecked {
                for(int i=0;i<width*width;i++){
                    uint v=(prev+=p[i]);
                    p[i]=(v&0xff00ff00u)|(((v&0x00ff00ffu)+(((v>>8)&255)*65537u))&0x00ff00ffu);
                }
            }
        }
    }
    static readonly Decoder decoder=new Decoder();
    static readonly Stream file;
    static readonly long origin;
    static int limit=12, clock;
    static Actors(){
        var asm=Assembly.GetExecutingAssembly();
        file=asm.GetManifestResourceStream("birds.pack");
        var reader=new BinaryReader(file);
        if(new string(reader.ReadChars(16))!="SHRIMPENFRAMES02")throw new InvalidDataException();
        for(int k=0;k<=Count;k++)index[k]=reader.ReadInt32();
        if(index[Count]!=file.Length)throw new InvalidDataException();
        // The manifest is normally memory-mapped. Stream the same resource from disk
        // so visiting every pose doesn't fault the whole atlas into our working set.
        if(!String.IsNullOrEmpty(asm.Location)){
            try{
                var disk=new FileStream(asm.Location,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete,4096,FileOptions.RandomAccess);
                var magic=System.Text.Encoding.ASCII.GetBytes("SHRIMPENFRAMES02");
                int read=disk.Read(packet,0,packet.Length);
                for(int offset=0;offset<=read-20;offset++){
                    if(packet[offset]!=magic[0]||BitConverter.ToInt32(packet,offset+16)!=index[0])continue;
                    int j=1;while(j<16&&packet[offset+j]==magic[j])j++;
                    if(j!=16||offset+index[Count]>disk.Length)continue;
                    origin=offset;file.Dispose();file=disk;return;
                }
                disk.Dispose();
            }catch(IOException){}catch(UnauthorizedAccessException){}
        }
    }
    // Only the UI thread renders. Recycle bitmap storage on eviction.
    static unsafe Bitmap Frame(int key){
        Slot oldest=null;
        foreach(var s in cache){
            if(s.Key==key){s.Age=++clock;return s.Image;}
            if(oldest==null||s.Age<oldest.Age)oldest=s;
        }
        if(cache.Count<limit){oldest=new Slot();cache.Add(oldest);}
        Bitmap b=oldest.Image;
        Decode(file,origin,index,key,b,Side);
        oldest.Key=key;oldest.Age=++clock;
        return b;
    }
    static void Decode(Stream source,long start,int[] offsets,int key,Bitmap target,int width){
        int length=offsets[key+1]-offsets[key];
        if(length<=0||length>packet.Length)throw new InvalidDataException();
        source.Position=start+offsets[key];
        for(int i=0;i<length;){
            int n=source.Read(packet,i,length-i);
            if(n<=0)throw new EndOfStreamException();
            i+=n;
        }
        target.LockBits(new Rectangle(0,0,width,width),ImageLockMode.WriteOnly,PixelFormat.Format32bppPArgb,bits);
        try{decoder.Unpack(length,width);}finally{target.UnlockBits(bits);}
    }
    public static void Prime(int id){Frame(id*120);}
    // Only the open book owns these three reusable surfaces, one per visible subject.
    public sealed class Album : IDisposable {
        const int N=576, W=288;
        readonly Bitmap[] layers=new Bitmap[3];
        readonly int[] keys={-1,-1,-1};
        readonly int[] offsets=new int[N+1];
        readonly Stream source;
        readonly long start;
        public Album(){
            source=Assembly.GetExecutingAssembly().GetManifestResourceStream("photo.pack");
            var reader=new BinaryReader(source);
            if(new string(reader.ReadChars(16))!="SHRIMPENPHOTOS01")throw new InvalidDataException();
            for(int i=0;i<=N;i++)offsets[i]=reader.ReadInt32();
            if(offsets[N]!=source.Length)throw new InvalidDataException();
            if(origin==0)return;
            // Resources are adjacent in the release. Fall back to the manifest if reordered.
            long begin=origin+index[Count];
            file.Position=begin;
            int n=file.Read(packet,0,Math.Min(packet.Length,65536));
            for(int k=0;k<=n-20;k++){
                if(packet[k]!=83||BitConverter.ToInt32(packet,k+16)!=offsets[0])continue;
                if(System.Text.Encoding.ASCII.GetString(packet,k,16)!="SHRIMPENPHOTOS01")continue;
                start=begin+k;source.Dispose();source=file;break;
            }
        }
        public Bitmap FrameAt(int slot,int key){
            if(layers[slot]==null)layers[slot]=new Bitmap(W,W,PixelFormat.Format32bppPArgb);
            if(keys[slot]!=key){Decode(source,start,offsets,key,layers[slot],W);keys[slot]=key;}
            return layers[slot];
        }
        public void Shrink(int n){
            for(int i=n;i<3;i++)if(layers[i]!=null){layers[i].Dispose();layers[i]=null;keys[i]=-1;}
        }
        public void Dispose(){Shrink(0);if(source!=file)source.Dispose();}
    }
    static Album detail;
    public static void Trim(int mask){
        if(mask==0&&detail!=null){detail.Dispose();detail=null;}
        limit=(mask&(mask-1))==0?6:15;
        for(int i=cache.Count-1;i>=0;i--){
            if((mask&(1<<(cache[i].Key/120)))==0||i>=limit){cache[i].Image.Dispose();cache.RemoveAt(i);}
        }
    }
    public struct Sample {
        public int Key,Direction;
        public float Tilt,Stretch,Foot;
        public bool Grounded;
        public bool Same(Sample b){
            return Key==b.Key&&Direction==b.Direction&&Grounded==b.Grounded&&
                Math.Abs(Tilt-b.Tilt)<.04f&&Math.Abs(Foot-b.Foot)<.04f&&Math.Abs(Stretch-b.Stretch)<.0003f;
        }
    }
    static void Shadow(Graphics g,float x,float y,float radius,float depth){
        if(depth<=0)return;
        for(int n=0;n<6;n++){
            using(var b=new SolidBrush(Color.FromArgb((int)(21*depth),4,12,30))){
                float w=radius*(1-.106f*n);
                g.FillEllipse(b,x-w,y-w*.115f,w*2,w*.218f);
            }
        }
    }
    public static Sample PoseAt(Chick b,double size){
        double f=b.Span>0?Math.Min(1,b.Age/b.Span):0,t=b.Age;
        int row=0;double phase=0,rot=b.Tilt,stretch=1;
        switch(b.P){
            case Pose.Idle:phase=(t*.51+.13*b.Id)%1;break;
            case Pose.Pace:row=Math.Abs(b.Vx)>1.48*size?2:1;phase=b.Phase;break;
            case Pose.Up:row=3;phase=(t*3.15+.1)%1;break;
            case Pose.Drop:row=3;phase=(t*4+.18)%1;rot+=11*Math.Sin(t*18)*Math.Exp(-1.4*t);break;
            case Pose.Gripped:row=3;phase=(t*3.83+.079*Math.Sin(t*8.2)+.15)%1;rot+=8*Math.Sin(t*16);break;
            case Pose.Touch:row=6;phase=f;stretch=1-.11*Math.Exp(-f*10);break;
            case Pose.Shake:row=7;phase=f;break;
            case Pose.Peer:row=4;phase=f;break;
            case Pose.Peck:row=5;phase=f;break;
        }
        int j=Math.Min(11,(int)(phase*12));
        if(size<=120&&(row==4||row==5)){int n=Math.Min(23,(int)(phase*24));j=n/2;if((n&1)!=0)row=row==5?8:9;}
        return new Sample{Key=b.Id*120+row*12+j,Direction=b.Dir,Tilt=(float)rot,
            Stretch=(float)stretch,Foot=(float)b.Foot,Grounded=b.Grounded};
    }
    public static void Paint(Graphics g,Chick b,float x,float y,double size){
        Paint(g,PoseAt(b,size),x,y,size);
    }
    public static void Paint(Graphics g,Sample frame,float x,float y,double size){
        var save=g.Save();
        if(frame.Grounded)Shadow(g,x,y+.1f,(float)(size*.418),1f);
        float height=(float)size;
        g.InterpolationMode=InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode=PixelOffsetMode.Half;
        g.TranslateTransform(x,y-frame.Foot-height*.51f);
        g.RotateTransform(frame.Tilt);
        g.ScaleTransform(frame.Direction,frame.Stretch);
        int row=(frame.Key%120)/12;
        int albumRow=row==0?0:row==4||row==9?1:row==5||row==8?2:row==7?3:-1;
        bool hd=size>120&&albumRow>=0;
        Bitmap image;
        if(hd){
            if(detail==null)detail=new Album();
            image=detail.FrameAt(0,frame.Key/120*48+albumRow*12+frame.Key%12);
        }else image=Frame(frame.Key);
        float span=height*4/3,baseOffset=hd?height*265/216:height*147/120;
        var box=new RectangleF(-span/2,height*.51f-baseOffset,span,span);
        g.DrawImage(image,box,new RectangleF(0,0,image.Width,image.Height),GraphicsUnit.Pixel);
        g.Restore(save);
    }
}
