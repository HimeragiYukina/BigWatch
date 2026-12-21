using System;
using System.Threading;

namespace BigWatch;

// Capture only the visible week or the six badge values. The worker never
// enumerates mutable journals or retains a reference to the active player.
internal sealed class DialFrame
{
    internal readonly DateTime Time,First;
    internal readonly Activity Stats;
    internal readonly Metric[] Slots;
    internal readonly WatchPage Page;
    internal readonly DialText Language;
    internal readonly Options Style;
    internal readonly int DaysAgo;
    internal readonly bool Selecting;
    internal readonly Totals[] Week;
    internal readonly (int Date,double Progress)[] Badges;
    internal int[] Pixels;
    internal long Duration;
    internal Exception Error;
    internal volatile bool Done;

    internal DialFrame(DateTime time,Activity stats,Metric[] slots,WatchPage page,DialText language,
        Options style,int daysAgo=0,bool selecting=false)
    {
        Time=time;
        Page=page;
        Language=language;
        Style=style?.Copy();
        Slots=style!=null && style.Slots==slots ? Style.Slots : (Metric[])slots.Clone();
        Stats=stats.Snapshot(style);
        DaysAgo=daysAgo;
        Selecting=selecting;
        var journal=stats.Today?.View(style?.PerSave==true);
        if(page==WatchPage.History)
        {
            First=(stats.Today?.Day??time.Date).AddDays(-6-daysAgo/7*7);
            Week=new Totals[7];
            for(int i=0;i<7;i++) Week[i]=journal?.On(First.AddDays(i))??default;
        }
        else if(page==WatchPage.Awards)
        {
            Badges=new (int,double)[Journal.Badges.Length];
            for(int i=0;i<Badges.Length;i++)
            {
                int date=0;
                bool done=journal!=null && journal.Awards.TryGetValue(Journal.Badges[i],out date);
                Badges[i]=(date,done ? 1 : Math.Clamp((journal?.Progress(i)??0)/Journal.Targets[i],0,1));
            }
        }
    }
}

// There is only one reusable upload buffer. Only the main thread can start
// the next job, so a completed buffer is stable through the synchronous upload.
internal sealed class DialRenderer : IDisposable
{
    readonly object gate=new();
    DialFrame queued,running,wanted;
    bool stopping;

    internal DialRenderer() => new Thread(Paint) { Name="BigWatch dial",IsBackground=true }.Start();

    internal void Request(DialFrame frame)
    {
        if(stopping) throw new ObjectDisposedException(nameof(DialRenderer));
        wanted=frame;
        if(running==null || running.Done) Start();
    }

    void Start()
    {
        running=wanted;
        lock(gate)
        {
            queued=running;
            Monitor.Pulse(gate);
        }
    }

    internal void Cancel() => wanted=null;
    internal DialFrame Poll()
    {
        if(wanted==null || !running.Done) return null;
        if(running.Error!=null) throw new InvalidOperationException("Rendering dial failed",running.Error);
        if(running!=wanted)
        {
            Start();
            return null;
        }
        var ready=running;
        running=wanted=null;
        return ready;
    }

    void Paint()
    {
        Dial dial=null;
        int[] buffer=null;
        try
        {
            while(true)
            {
                DialFrame frame;
                lock(gate)
                {
                    while(!stopping && queued==null) Monitor.Wait(gate);
                    if(stopping) return;
                    frame=queued;
                    queued=null;
                }
                long start=MenuTiming.Now;
                try
                {
                    dial??=new Dial();
                    buffer??=new int[Dial.Width*Dial.Height];
                    dial.Draw(frame,buffer);
                    frame.Pixels=buffer;
                }
                catch(Exception e) { frame.Error=e; }
                frame.Duration=MenuTiming.Now-start;
                frame.Done=true;
            }
        }
        finally { dial?.Dispose(); }
    }

    public void Dispose()
    {
        Cancel();
        lock(gate)
        {
            stopping=true;
            Monitor.Pulse(gate);
        }
    }
}
