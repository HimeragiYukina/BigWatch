using System;
using System.Diagnostics;
using System.Globalization;

namespace BigWatch;

// All durations are monotonic. Local time is used only to line up events with
// the outer timestamps in bigwalk-1.log, including Dissonance capture warnings.
internal sealed class MenuTiming
{
    internal struct Sample
    {
        internal string Event,Via,Guide,Panel;
        internal long Start,End,Show,Open,Paint,Upload,Preview,Save,Shortcut,Worker,Ready;
        internal double Before;
        internal DateTime LocalEnd;
        internal int Frame;
    }

    readonly Action<string> write;
    readonly Func<int> frame;
    internal Sample Current;
    Sample queued;
    long previousStart,lastSlow;
    volatile string background;

    internal MenuTiming(Action<string> write,Func<int> frame)
    {
        this.write=write;
        this.frame=frame;
    }

    internal static long Now => Stopwatch.GetTimestamp();
    static double Ms(long ticks) => 1000d*ticks/Stopwatch.Frequency;

    internal void Prepared(long start,bool ok)
    {
        double ms=Ms(Now-start);
        var end=DateTime.Now;
        // Keep BepInEx and Unity calls on the main thread.
        background=FormattableString.Invariant(
            $"MenuTiming event=guide.prepare thread=worker start={end.AddMilliseconds(-ms):HH:mm:ss.fff} end={end:HH:mm:ss.fff} workerMs={ms:F2} ok={ok}");
    }

    internal void Begin(long now)
    {
        Current=default;
        Current.Start=now;
        Current.Before=previousStart==0 ? -1 : Ms(now-previousStart);
        previousStart=now;
    }

    internal void End(long now)
    {
        // Report one update later so logging itself isn't included in the event
        // or the following start-to-start interval. Throttle incidental slow frames.
        var prior=queued;
        queued=default;
        if(Current.Event==null && (lastSlow==0 || now-lastSlow>=Stopwatch.Frequency))
        {
            if(Ms(now-Current.Start)>=40) Current.Event="slow.tick";
            else if(Current.Before>=80 && prior.Event==null) Current.Event="update.gap";
            if(Current.Event!=null) lastSlow=now;
        }
        if(Current.Event!=null)
        {
            Current.End=now;
            Current.LocalEnd=DateTime.Now;
            Current.Frame=frame();
            queued=Current;
        }
        if(prior.Event!=null) Emit(prior,Ms(Current.Start-prior.Start));
        if(background!=null)
        {
            var line=background;
            background=null;
            write(line);
        }
    }

    void Emit(Sample s,double after)
    {
        double ms=Ms(s.End-s.Start);
        var start=s.LocalEnd.AddMilliseconds(-ms);
        write(string.Create(CultureInfo.InvariantCulture,
            $"MenuTiming event={s.Event} via={s.Via ?? "-"} frame={s.Frame} start={start:HH:mm:ss.fff} end={s.LocalEnd:HH:mm:ss.fff} " +
            $"mainMs={ms:F2} beforeMs={s.Before:F2} afterMs={after:F2} guide={s.Guide ?? "-"} " +
            $"showMs={Ms(s.Show):F2} openMs={Ms(s.Open):F2} paintMs={Ms(s.Paint):F2} uploadMs={Ms(s.Upload):F2} " +
            $"previewMs={Ms(s.Preview):F2} saveMs={Ms(s.Save):F2} shortcutMs={Ms(s.Shortcut):F2} " +
            $"panel={s.Panel ?? "-"} workerMs={Ms(s.Worker):F2} readyMs={Ms(s.Ready):F2}"));
    }

    internal void Flush()
    {
        if(queued.Event!=null) Emit(queued,-1);
        queued=default;
    }
}
