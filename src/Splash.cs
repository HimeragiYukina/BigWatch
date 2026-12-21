using System;
using System.Runtime.InteropServices;

namespace BigWatch;

// One gate per world. The deadline begins when the dial first lights up.
internal sealed class FirstRaise
{
    double? start;
    internal bool Done { get; private set; }
    internal float Brightness { get; private set; }

    internal bool Show(bool raised,double now,bool ready)
    {
        if(Done) return false;
        if(!raised)
        {
            if(start.HasValue) Done=true;
            return false;
        }
        start ??= now;
        double elapsed=now-start.Value;
        Brightness=(float)Math.Clamp(.18+elapsed*5,0,1);
        Done=elapsed>=1.0 || (ready && elapsed>=.78);
        return !Done;
    }
}

// Read the running application's icon from Windows. No icon file is written or bundled.
internal sealed class AppIcon : BitmapSurface
{
    internal const int Side=384;
    AppIcon() : base(Side,Side,1) {}

    internal static int[] Load(string executable)
    {
        if(PrivateExtractIconsW(executable,0,Side,Side,out var icon,out _,1,0)!=1 || icon==IntPtr.Zero)
            return null;
        try
        {
            using var canvas=new AppIcon();
            Marshal.Copy(canvas.data,0,canvas.Pixels,canvas.data.Length);
            if(!DrawIconEx(canvas.dc,0,0,icon,Side,Side,0,IntPtr.Zero,3)) return null;
            GdiFlush();
            Marshal.Copy(canvas.Pixels,canvas.data,0,canvas.data.Length);
            int lit=0;
            for(int i=0;i<canvas.data.Length;i++)
            {
                // DrawIconEx produces premultiplied BGRA. Knock out neutral whites, keep the pupil.
                int c=canvas.data[i], a=(int)((uint)c>>24);
                int min=Math.Min(c&255,Math.Min((c>>8)&255,(c>>16)&255));
                int coverage=Math.Clamp(2*Math.Min(a,2*(a-min))-128,0,255);
                canvas.data[i]=coverage*0x010101;
                if(coverage>127) lit++;
            }
            return lit>0 ? canvas.data : null;
        }
        finally { DestroyIcon(icon); }
    }

    [DllImport("user32",CharSet=CharSet.Unicode,ExactSpelling=true)]
    static extern uint PrivateExtractIconsW(string file,int index,int cx,int cy,
        out IntPtr icon,out uint id,uint count,uint flags);
    [DllImport("user32")] static extern bool DrawIconEx(IntPtr dc,int x,int y,IntPtr icon,
        int cx,int cy,uint frame,IntPtr brush,uint flags);
    [DllImport("user32")] static extern bool DestroyIcon(IntPtr icon);
}
