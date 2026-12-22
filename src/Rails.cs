using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;

// Physical screen coordinates throughout. Right and Bottom are exclusive.
internal sealed class Rail {
    public IntPtr Id;
    public int Left,Right,Top,Bottom;
    public List<Rectangle> Spans;
}

internal static class Rails {
    const int GWL_STYLE=-16, GWL_EXSTYLE=-20;
    const uint WS_CHILD=0x40000000, WS_MINIMIZE=0x20000000, WS_MAXIMIZE=0x01000000,
        WS_POPUP=0x80000000, WS_CAPTION=0x00C00000, WS_THICKFRAME=0x00040000;
    const uint EX_TOOL=0x80, EX_NOACTIVATE=0x08000000, EX_LAYERED=0x80000,
        EX_TRANSPARENT=0x20, EX_APP=0x40000;
    const int FRAME=9, CLOAKED=14;
    [StructLayout(LayoutKind.Sequential)]
    struct Bounds {public int left,top,right,bottom;}
    delegate bool EnumProc(IntPtr hwnd,IntPtr data);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc proc,IntPtr data);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr w);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr w,out uint process);
    [DllImport("user32.dll")] static extern uint GetWindowLongW(IntPtr w,int index);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassNameW(IntPtr w,StringBuilder name,int count);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr w,out Bounds rect);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool GetLayeredWindowAttributes(IntPtr w,out uint key,out byte alpha,out uint flags);
    [DllImport("dwmapi.dll",EntryPoint="DwmGetWindowAttribute")] static extern int FrameBounds(IntPtr w,int which,out Bounds rect,int bytes);
    [DllImport("dwmapi.dll",EntryPoint="DwmGetWindowAttribute")] static extern int CloakState(IntPtr w,int which,out uint value,int bytes);
    static bool haveDwm=true;
    static bool Good(Bounds b){return b.right>b.left&&b.bottom>b.top;}
    static bool VisibleFrame(IntPtr w,out Bounds b){
        if(haveDwm){
            try {
                uint c;
                if(CloakState(w,CLOAKED,out c,4)==0&&c!=0){b=new Bounds();return false;}
                if(FrameBounds(w,FRAME,out b,16)==0&&Good(b))return true;
            }catch(DllNotFoundException){haveDwm=false;}
             catch(EntryPointNotFoundException){haveDwm=false;}
        }
        return GetWindowRect(w,out b)&&Good(b);
    }
    // Window classes only. No title, app content, process handle or message to
    // the target window is needed. A tool popup may hide a rail but isn't one.
    enum Kind{Ignore,Cover,Surface}
    static Kind Classify(IntPtr w,StringBuilder s){
        if(GetClassNameW(w,s,s.Capacity)==0)return Kind.Ignore;
        switch(s.ToString()){
            case "Progman":case "WorkerW":case "SHELLDLL_DefView":
            case "Shell_TrayWnd":case "Shell_SecondaryTrayWnd":
            case "DesktopBackgroundClass":case "DV2ControlHost":
            case "SysShadow":case "Dwm":case "MSCTFIME UI":case "IME":
            case "ApplicationFrameInputSinkWindow":return Kind.Ignore;
            case "#32768":case "tooltips_class32":case "NotifyIconOverflowWindow":
            case "TopLevelWindowForOverflowXamlIsland":case "TaskListThumbnailWnd":
            case "Windows.UI.Input.InputSite.WindowClass":
            case "XamlExplorerHostIslandWindow":return Kind.Cover;
            default:return Kind.Surface;
        }
    }
    static bool PassThrough(IntPtr w,uint ex){
        if((ex&EX_LAYERED)==0)return false;
        if((ex&EX_TRANSPARENT)!=0)return true;
        uint key,flags;byte alpha;
        return GetLayeredWindowAttributes(w,out key,out alpha,out flags)&&(flags&2)!=0&&alpha==0;
    }
    sealed class Scan {
        readonly StringBuilder names=new StringBuilder(256);
        readonly List<Rectangle> above=new List<Rectangle>(24);
        readonly EnumProc collect;
        Rectangle area;
        int clearance,skip;
        List<Rail> output;
        List<Rectangle> coverage;
        public Scan(){collect=Collect;}
        public List<Rail> Run(Rectangle work,int height,int skipPid){
            area=work;clearance=Math.Max(0,height);skip=skipPid;
            above.Clear();output=new List<Rail>(8);
            if(area.Width>0&&area.Height>clearance)EnumWindows(collect,IntPtr.Zero);
            var result=output;output=null;return result;
        }
        public List<Rectangle> RunCover(Rectangle work,int skipPid){
            area=work;skip=skipPid;
            var ret=new List<Rectangle>(8);
            if(work.Width>0&&work.Height>0){
                coverage=ret;
                try{EnumWindows(collect,IntPtr.Zero);}
                finally{coverage=null;}
            }
            return ret;
        }
        bool RecordCover(int left,int top,int right,int bottom){
            var rect=Rectangle.FromLTRB(left,Math.Max(area.Top,top),right,Math.Min(area.Bottom,bottom));
            // Keep each real foreground window's own bounds. A full-area
            // cover must itself be recorded before enumeration stops.
            foreach(var higher in coverage)if(higher.Contains(rect))return true;
            coverage.Add(rect);
            return rect!=area;
        }
        bool Collect(IntPtr w,IntPtr unused){
            if(!IsWindowVisible(w))return true;
            uint pid;
            if(GetWindowThreadProcessId(w,out pid)==0||(skip>0&&pid==(uint)skip))return true;
            uint style=GetWindowLongW(w,GWL_STYLE);
            if((style&(WS_CHILD|WS_MINIMIZE))!=0)return true;
            Bounds b;
            if(!VisibleFrame(w,out b)||b.bottom<=area.Top||b.top>=area.Bottom||
                b.right<=area.Left||b.left>=area.Right)return true;
            uint ex=GetWindowLongW(w,GWL_EXSTYLE);
            if(PassThrough(w,ex))return true;
            Kind k=Classify(w,names);
            if(k==Kind.Ignore)return true;
            int left=Math.Max(area.Left,b.left),right=Math.Min(area.Right,b.right);
            if(coverage!=null)return RecordCover(left,b.top,right,b.bottom);
            bool borderlessTool=(style&WS_POPUP)!=0&&(style&(WS_CAPTION|WS_THICKFRAME))==0
                &&(ex&EX_APP)==0&&(b.right-b.left<120||b.bottom-b.top<70);
            bool fills=b.left<=area.Left+1&&b.right>=area.Right-1&&b.top<=area.Top+1&&b.bottom>=area.Bottom-1;
            if(!fills&&k==Kind.Surface&&!borderlessTool&&(style&WS_MAXIMIZE)==0&&
                (ex&(EX_TOOL|EX_NOACTIVATE))==0&&b.top-area.Top>=clearance&&
                b.bottom-b.top>=24&&b.right-b.left>=32){
                MakeRail(w,b,left,right);
            }
            // Z order runs from front to back. A maximized window can conceal
            // every surface behind it even though it has no accessible top.
            if(left==area.Left&&right==area.Right&&b.top<=area.Top&&b.bottom>=area.Bottom)return false;
            above.Add(Rectangle.FromLTRB(left,b.top,right,b.bottom));
            return true;
        }
        void MakeRail(IntPtr w,Bounds b,int left,int right){
            var runs=new List<Rectangle>(2){new Rectangle(left,b.top,right-left,1)};
            int head=b.top-clearance;
            foreach(var box in above){
                if(box.Top>b.top||box.Bottom<=head||box.Right<=left||box.Left>=right)continue;
                for(int i=runs.Count-1;i>=0;i--){
                    Rectangle r=runs[i];
                    if(box.Left>=r.Right||box.Right<=r.Left)continue;
                    if(box.Left<=r.Left){
                        if(box.Right>=r.Right)runs.RemoveAt(i);
                        else runs[i]=new Rectangle(box.Right,b.top,r.Right-box.Right,1);
                    }else{
                        runs[i]=new Rectangle(r.Left,b.top,box.Left-r.Left,1);
                        if(box.Right<r.Right)runs.Insert(i+1,new Rectangle(box.Right,b.top,r.Right-box.Right,1));
                    }
                }
                if(runs.Count==0)return;
            }
            output.Add(new Rail{Id=w,Left=b.left,Top=b.top,Right=b.right,Bottom=b.bottom,Spans=runs});
        }
    }
    [ThreadStatic] static Scan scanner;
    [ThreadStatic] static StringBuilder foregroundClass;
    public static List<Rail> Read(Rectangle work,int clearance,int skipPid){
        if(scanner==null)scanner=new Scan();
        return scanner.Run(work,clearance,skipPid);
    }
    internal static List<Rectangle> Cover(Rectangle area,int skipPid){
        if(scanner==null)scanner=new Scan();
        return scanner.RunCover(area,skipPid);
    }
    static bool FullFrame(Rectangle screen,uint style,Bounds b){
        // A borderless surface may retain WS_MAXIMIZE even after it has
        // removed the caption and sizing border for fullscreen playback.
        if((style&WS_MAXIMIZE)!=0&&((style&WS_CAPTION)==WS_CAPTION||
            ((style&WS_POPUP)==0&&(style&WS_THICKFRAME)!=0)))return false;
        return b.left<=screen.Left+1&&b.top<=screen.Top+1&&
               b.right>=screen.Right-1&&b.bottom>=screen.Bottom-1;
    }
    public static bool IsFullscreen(Rectangle screen){
        if(screen.Width<=0||screen.Height<=0)return false;
        IntPtr w=GetForegroundWindow();
        if(w==IntPtr.Zero||!IsWindowVisible(w))return false;
        uint style=GetWindowLongW(w,GWL_STYLE),ex=GetWindowLongW(w,GWL_EXSTYLE);
        if((style&(WS_CHILD|WS_MINIMIZE))!=0||(ex&(EX_TOOL|EX_NOACTIVATE))!=0||PassThrough(w,ex))return false;
        Bounds b;
        if(!VisibleFrame(w,out b)||!FullFrame(screen,style,b))return false;
        if(foregroundClass==null)foregroundClass=new StringBuilder(256);
        return Classify(w,foregroundClass)==Kind.Surface;
    }
}
