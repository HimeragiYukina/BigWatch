using System;
using System.Runtime.InteropServices;

namespace BigWatch;

internal enum WatchPage { Overview, Walk, Energy, History, Awards }

internal sealed class Navigation
{
    public WatchPage Page { get; private set; }
    internal const int Count=(int)WatchPage.Awards+1;
    internal bool SelectingDate { get; private set; }
    internal int DaysAgo { get; private set; }
    int maxDays;
    public float Degrees { get; private set; }
    float remainder;

    public bool Scroll(float delta)
    {
        if (delta == 0) return false;
        if (delta * remainder < 0) remainder = 0;
        remainder += Math.Clamp(delta,-3f,3f);
        int clicks=(int)remainder;
        remainder-=clicks;
        if (clicks==0) return false;
        if(SelectingDate)
        {
            int next=Math.Clamp(DaysAgo-clicks,0,maxDays);
            if(next==DaysAgo) return false;
            DaysAgo=next;
        }
        else
        {
            Page=(WatchPage)(((int)Page-clicks+Count)%Count);
            DaysAgo=0;
        }
        Degrees+=clicks*60f;
        return true;
    }

    internal bool ToggleDate(Daily history,bool perSave)
    {
        if(Page!=WatchPage.History || history==null) return false;
        SelectingDate=!SelectingDate;
        remainder=0;
        if(SelectingDate)
        {
            maxDays=6;
            foreach(int key in history.View(perSave).Days.Keys)
                maxDays=Math.Max(maxDays,(history.Day-Journal.Date(key)).Days);
        }
        return true;
    }

    public void Release() { remainder=0; SelectingDate=false; DaysAgo=0; }
    public void Home() { Release(); Page=WatchPage.Overview; }
}

internal sealed partial class Dial : BitmapSurface
{
    internal const int Width = 768, Height = 864;
    const int Scale=3;
    uint White,Red,Green,Blue,Gray,Line,background;
    Options options;
    static readonly Options defaults=new();
    public Dial() : base(Width,Height,Scale) {}

    void Arc(int radius,double progress,uint color)
    {
        const int cx=76*Scale, cy=141*Scale;
        int r=radius*Scale, half=5*Scale;
        double end=Math.Clamp(progress,0,1)*Math.Tau;
        int track=(int)Mix(background,color,.26);
        double ex=r*Math.Sin(end), ey=-r*Math.Cos(end);
        for(int y=-r-half;y<=r+half;y++)
        for(int x=-r-half;x<=r+half;x++)
        {
            int d=x*x+y*y;
            if(d>(r+half)*(r+half) || d<(r-half)*(r-half)) continue;
            double angle=Math.Atan2(x,-y);
            if(angle<0) angle+=Math.Tau;
            bool lit=end>0 && (angle<=end || x*x+(y+r)*(y+r)<=half*half ||
                (x-ex)*(x-ex)+(y-ey)*(y-ey)<=half*half);
            data[(Height-1-cy-y)*Width+cx+x]=lit ? (int)color : track;
        }
    }

    void Bar(int x,int y,int width,int height,uint color)
    {
        for(int i=0;i<height*Scale;i++)
            Array.Fill(data,(int)color,(Height-1-y*Scale-i)*Width+x*Scale,width*Scale);
    }

    internal void Boot(int[] icon,int[] output=null)
    {
        Array.Clear(data);
        if(icon!=null)
            for(int row=0;row<AppIcon.Side;row++)
                Array.Copy(icon,row*AppIcon.Side,data,(row+315)*Width+(Width-AppIcon.Side)/2,AppIcon.Side);
        Marshal.Copy(data,0,Pixels,data.Length);
        Text("Big Watch",128,icon==null ? 144 : 235,24,197,0xffffff,true);
        Flush(output:output);
    }

    static uint Mix(uint a,uint b,double t)
    {
        uint Channel(int n) => (uint)(((a>>n)&255)*(1-t)+((b>>n)&255)*t);
        return Channel(16)<<16 | Channel(8)<<8 | Channel(0);
    }

    // Leave user-picked hues intact where possible. Keep type legible on light faces too.
    static double Light(uint c) => ((c>>16)*.299+((c>>8)&255)*.587+(c&255)*.114);
    uint Accent(uint color)
    {
        for(int i=0;i<5 && Math.Abs(Light(color)-Light(background))<82;i++)
            color=Mix(color,White,.26);
        return color;
    }

    internal void Draw(DateTime now, Activity activity, Metric[] slots, WatchPage page, DialText language,
        Options style=null,int daysAgo=0,bool selectingDate=false)
        => Draw(new DialFrame(now,activity,slots,page,language,style,daysAgo,selectingDate));

    internal void Draw(DialFrame frame,int[] output=null)
    {
        text=frame.Language;
        options=frame.Style ?? defaults;
        var page=frame.Page;
        var colors=options.Colors;
        background=(uint)colors[(int)Paint.Face];
        White=Light(background)>129 ? 0x0c1620u : 0xf4f6fcu;
        Gray=Mix(background,White,.71);
        Line=Mix(background,White,.19);
        Red=Accent((uint)colors[(int)Paint.Outer]);
        Green=Accent((uint)colors[(int)Paint.Middle]);
        Blue=Accent((uint)colors[(int)Paint.Seconds]);
        Array.Fill(data,(int)background);
        for(int i=0;i<Navigation.Count;i++) Bar(97+13*i,276,10,3,i==(int)page ? White : Line);
        if(page==WatchPage.Overview) Overview(frame.Time,frame.Stats,frame.Slots);
        else if(page==WatchPage.History) History(frame);
        else if(page==WatchPage.Awards) Awards(frame);
        else Details(frame.Time,frame.Stats,page);
        Flush(output:output);
    }

    void Details(DateTime now,Activity a,WatchPage page)
    {
        bool walk=page==WatchPage.Walk;
        uint orange=Accent(0xff983e);
        uint accent=walk ? Green : orange;
        var hero=a.Read(walk ? Metric.Distance : Metric.Energy,text);
        Bar(21,47,214,1,Line);
        Bar(21,140,214,1,Line);
        if(!walk)
        {
            double total=a.Energy;
            int climb=total>0 ? (int)Math.Round(212*a.Climb*.009*a.Weight/total) : 0;
            int run=total>0 ? (int)Math.Round(212*a.RunningMeters*.001*a.Weight/total) : 0;
            Bar(22,162,212,8,total>0 ? Green : Line);
            Bar(22,162,climb,8,Blue);
            Bar(22+climb,162,run,8,Red);
        }
        Marshal.Copy(data,0,Pixels,data.Length);
        Text(walk ? text.WalkTitle : text.EnergyTitle,64,26,17,92,accent);
        Text(options.Time(now),199,25,21,78,White,true);
        Text(hero.Label,128,67,15,200,Gray);
        Text(hero.Value,128,105,48,214,accent,true);
        void Pair(Metric m,int x,int y,uint color)
        {
            var item=a.Read(m,text);
            Text(item.Label,x,y,14,105,Gray);
            Text(item.Value,x,y+24,26,104,color,true);
        }
        if(walk)
        {
            Pair(Metric.Steps,68,157,Red);
            Pair(Metric.Active,188,157,Green);
            Pair(Metric.Speed,68,222,Blue);
            Pair(Metric.Cadence,188,222,White);
        }
        else
        {
            Text(text.Climb,51,191,14,65,Blue);
            Text(text.Run,128,191,14,65,Red);
            Text(text.Walk,205,191,14,65,Green);
            Text(text.ElevationGain,66,235,16,90,Gray);
            Text($"{a.Climb:F1} m",177,234,27,114,Blue,true);
        }
    }

    void Overview(DateTime now,Activity activity,Metric[] slots)
    {
        var outer=activity.Read(slots[0],text,options);
        var middle=activity.Read(slots[1],text,options);
        var centre=slots[Options.InnerSlot];
        var inner=activity.Read(centre,text,options,now);
        if(slots[0]!=Metric.Off) Arc(63,outer.Fraction,Red);
        if(slots[1]!=Metric.Off) Arc(50,middle.Fraction,Green);
        if(centre!=Metric.Off) Arc(37,inner.Fraction,Blue);
        Bar(24,215,208,1,Line);
        Marshal.Copy(data,0,Pixels,data.Length);
        Text(text.Weekday(now),50,27,14,65,Red);
        Text(text.Date(now),50,47,17,68,White,true);
        Text(options.Time(now),162,35,47,145,White,true);
        if(centre!=Metric.Off)
        {
            Text(inner.Value,76,133,26,54,Blue,true);
            Text(text.InnerLabel(centre,inner.Label),76,155,12,46,White);
        }
        void Slot(int index,int x,int y,int width,uint color)
        {
            var info=activity.Read(slots[index],text,options);
            Text(info.Label,x,y,14,width,Gray);
            Text(info.Value,x,y+24, index<2 ? 28 : 23,width,color,true);
        }
        Slot(0,196,90,89,Red);
        Slot(1,196,152,89,Green);
        Slot(2,69,232,100,White);
        Slot(3,187,232,100,White);
    }

}
