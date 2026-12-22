using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Drawing;
internal static class Platform{
#if PANEL_TEST
    public static Point? TestPosition;
#endif
    public static Point Pointer{
        get{
#if PANEL_TEST
            if(TestPosition.HasValue)return TestPosition.Value;
#endif
            return Cursor.Position;
        }
    }
    [DllImport("user32.dll")]static extern bool SetProcessDpiAwarenessContext(IntPtr context);
    [DllImport("user32.dll")]static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")]internal static extern bool SetWindowPos(IntPtr w,IntPtr z,int x,int y,int width,int height,uint flags);
    public static void Setup(){
        try{if(!SetProcessDpiAwarenessContext(new IntPtr(-4)))SetProcessDPIAware();}catch{SetProcessDPIAware();}
        Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
    }
}
