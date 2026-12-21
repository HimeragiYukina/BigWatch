using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace BigWatch;

// Windows draws antialiased system fonts into a bottom-up DIB, matching Unity's UV origin.
internal abstract class BitmapSurface : IDisposable
{
    protected readonly int width,height,scale;
    readonly IntPtr bitmap, old;
    protected readonly IntPtr dc;
    internal readonly IntPtr Pixels;
    protected int[] data;
    readonly Dictionary<(string Face,int Height,int Weight),IntPtr> fonts=new();
    protected DialText text = DialText.English;

    protected BitmapSurface(int width,int height,int scale,bool allocate=true,bool scratch=true)
    {
        this.width=width;
        this.height=height;
        this.scale=scale;
        if(!allocate) return;
        if(scratch) data=new int[width*height];
        dc = CreateCompatibleDC(IntPtr.Zero);
        var header = new int[11] {40,width,height,0x200001,0,0,0,0,0,0,0};
        bitmap = CreateDIBSection(dc,header,0,out Pixels,IntPtr.Zero,0);
        if (bitmap == IntPtr.Zero) { DeleteDC(dc); throw new InvalidOperationException("Watch display allocation failed"); }
        old = SelectObject(dc,bitmap);
        SetBkMode(dc,1);
        SetTextAlign(dc,6);
    }

    static uint Swap(uint c) => (c>>16 & 255) | (c & 0xff00) | ((c & 255)<<16);

    protected void Text(string value,int x,int y,int size,int maximum,uint color,bool numeric=false,
        string family=null,int weight=0)
        => LayoutText(value,x,y,size,maximum,color,numeric,family,weight);

    protected int MeasureText(string value,int size,int maximum,string family,int weight)
        => LayoutText(value,0,0,size,maximum,null,false,family,weight);

    // GDI silently substitutes a different face if a Windows language pack is missing.
    protected string PreferFont(string name,string fallback)
    {
        var font=CreateFontW(-32,0,0,0,0,0,0,0,1,0,0,4,0,name);
        if(font==IntPtr.Zero) return fallback;
        var before=SelectObject(dc,font);
        try
        {
            var actual=new System.Text.StringBuilder(64);
            return GetTextFaceW(dc,actual.Capacity,actual)>0 &&
                name.Equals(actual.ToString(),StringComparison.OrdinalIgnoreCase) ? name : fallback;
        }
        finally { SelectObject(dc,before); DeleteObject(font); }
    }

    // Each bitmap owns its font handles on its own thread. No handle in this
    // cache is selected when a new label starts, including after a size retry.
    IntPtr Font(string face,int height,int weight)
    {
        var key=(face,height,weight);
        if(fonts.TryGetValue(key,out var handle)) return handle;
        if(fonts.Count>=64) ClearFonts();
        handle=CreateFontW(-height,0,0,0,weight,0,0,0,1,0,0,4,0,face);
        if(handle!=IntPtr.Zero) fonts.Add(key,handle);
        return handle;
    }

    void ClearFonts()
    {
        foreach(var font in fonts.Values) DeleteObject(font);
        fonts.Clear();
    }

    // Measure with the same selected font and size limits as the eventual draw.
    int LayoutText(string value,int x,int y,int size,int maximum,uint? color,bool numeric,string family,int weight)
    {
        if (value.Length == 0) return 0;
        for (int height=size*scale; height>=10; height-=2)
        {
            var font=Font(family ?? (numeric ? "Segoe UI" : text.Font),height,
                weight>0 ? weight : numeric ? 700 : 600);
            var before=SelectObject(dc,font);
            try
            {
                GetTextExtentPoint32W(dc,value,value.Length,out var extent);
                if (extent.x > maximum*scale) continue;
                if(color.HasValue)
                {
                    SetTextColor(dc,Swap(color.Value));
                    TextOutW(dc,x*scale,y*scale-extent.y/2,value,value.Length);
                }
                return (extent.x+scale-1)/scale;
            }
            finally { SelectObject(dc,before); }
        }
        return 0;
    }

    protected void Flush(byte[] alpha=null,int[] output=null)
    {
        GdiFlush();
        // Worker pages go straight into a reusable RGBA buffer. Only synchronous
        // callers (e.g. the wrist dial) need the converted image back in the DIB.
        var rgba=output??data;
        Marshal.Copy(Pixels,rgba,0,rgba.Length);
        if(alpha==null)
            for(int i=0;i<rgba.Length;i++) rgba[i]=unchecked((int)(0xff000000|Swap((uint)rgba[i])));
        else
            for(int i=0;i<rgba.Length;i++) rgba[i]=(alpha[i]<<24)|(int)Swap((uint)rgba[i]);
        if(output==null) Marshal.Copy(rgba,0,Pixels,rgba.Length);
    }

    public void Dispose()
    {
        if(dc==IntPtr.Zero) return;
        ClearFonts();
        SelectObject(dc,old);
        DeleteObject(bitmap);
        DeleteDC(dc);
    }

    [StructLayout(LayoutKind.Sequential)] struct Size { public int x,y; }
    const string Gdi="gdi32.dll";
    [DllImport(Gdi)] static extern IntPtr CreateCompatibleDC(IntPtr h);
    [DllImport(Gdi)] static extern IntPtr CreateDIBSection(IntPtr h,int[] info,int usage,out IntPtr bits,IntPtr section,int offset);
    [DllImport(Gdi)] static extern IntPtr SelectObject(IntPtr h,IntPtr obj);
    [DllImport(Gdi)] static extern bool DeleteObject(IntPtr obj);
    [DllImport(Gdi)] static extern bool DeleteDC(IntPtr h);
    [DllImport(Gdi)] static extern int SetBkMode(IntPtr h,int mode);
    [DllImport(Gdi)] static extern uint SetTextColor(IntPtr h,uint color);
    [DllImport(Gdi)] static extern int SetTextAlign(IntPtr h,int mode);
    [DllImport(Gdi)] protected static extern bool GdiFlush();
    [DllImport(Gdi,CharSet=CharSet.Unicode,ExactSpelling=true)] static extern IntPtr CreateFontW(int height,int width,int angle,int orientation,int weight,int italic,int underline,int strike,int charset,int output,int clip,int quality,int pitch,string name);
    [DllImport(Gdi,CharSet=CharSet.Unicode,ExactSpelling=true)] static extern bool TextOutW(IntPtr h,int x,int y,string text,int count);
    [DllImport(Gdi,CharSet=CharSet.Unicode,ExactSpelling=true)] static extern bool GetTextExtentPoint32W(IntPtr h,string text,int count,out Size extent);
    [DllImport(Gdi,CharSet=CharSet.Unicode,ExactSpelling=true)] static extern int GetTextFaceW(IntPtr h,int count,System.Text.StringBuilder name);
}
