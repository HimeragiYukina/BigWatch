using System;
using System.Collections.Generic;
using System.Threading;
using static BigWatch.WatchPanel;

namespace BigWatch;

// The game thread owns the LRU and all requests. One sleeping worker owns the
// bitmap and GDI handles. It never touches Unity, the live editor or saved data.
internal sealed class PanelRenderer : IDisposable
{
    internal sealed class Frame
    {
        internal PagePlan Plan;
        internal int[] Pixels;
        internal long Duration;
        internal Exception Error;
        internal volatile bool Done;
    }

    readonly object gate=new();
    readonly List<Frame> cache=new();
    readonly int limit;
    internal readonly int Density;
    Frame running,queued;
    PagePlan wanted;
    bool discarded,stopping;

    internal PanelRenderer(int density)
    {
        Density=density;
        // Includes the buffer being painted. Never retain a buffer per edit.
        limit=density==2 ? 4 : 2;
        new Thread(Paint) { IsBackground=true,Name="BigWatch settings" }.Start();
    }

    internal void Cancel()
    {
        wanted=null;
        discarded=true;
    }

    internal void Request(PagePlan page)
    {
        if(stopping) throw new ObjectDisposedException(nameof(PanelRenderer));
        if(running!=null && (running.Plan.Tab!=page.Tab || running.Plan.Language!=page.Language))
            discarded=true;
        wanted=page; // A new slider position replaces any work that hasn't started.
        if(running==null && cache.Count==0) Start(new Frame());
    }

    // The returned pixels belong to the caller until its next poll. Upload them
    // immediately, before the buffer can be recycled. Never wait for the worker.
    internal Frame Poll(out bool cached)
    {
        cached=false;
        if(wanted==null) return null;
        for(int i=0;i<cache.Count;i++)
        {
            var hit=cache[i];
            if(!hit.Plan.Matches(wanted)) continue;
            cache.RemoveAt(i);
            cache.Add(hit);
            Cancel();
            cached=true;
            return hit;
        }
        Frame buffer=null;
        if(running!=null)
        {
            if(!running.Done) return null;
            buffer=running;
            running=null;
            if(buffer.Error!=null) throw new InvalidOperationException("Rendering settings failed",buffer.Error);
            if(!discarded)
            {
                bool current=buffer.Plan.Matches(wanted);
                // Allow an intermediate RGB value through during a continuous drag.
                // Tab/locale changes, cache hits and closes invalidate it immediately.
                if(current || wanted.Tab==0)
                {
                    cache.Add(buffer);
                    if(current) wanted=null;
                    return buffer;
                }
            }
        }
        if(buffer==null)
        {
            // Keep one recent image per tab, reusing its storage during edits.
            int slot=cache.FindIndex(f=>f.Plan.Tab==wanted.Tab);
            if(slot<0 && cache.Count>=limit) slot=0;
            if(slot>=0)
            {
                buffer=cache[slot];
                cache.RemoveAt(slot);
            }
            else buffer=new Frame();
        }
        Start(buffer);
        return null;
    }

    void Start(Frame buffer)
    {
        buffer.Plan=wanted;
        buffer.Done=false;
        discarded=false;
        running=buffer;
        lock(gate)
        {
            queued=buffer;
            Monitor.Pulse(gate);
        }
    }

    void Paint()
    {
        WatchPanel surface=null;
        try
        {
            while(true)
            {
                Frame work;
                lock(gate)
                {
                    while(!stopping && queued==null) Monitor.Wait(gate);
                    if(stopping) return;
                    work=queued;
                    queued=null;
                }
                long start=MenuTiming.Now;
                try
                {
                    surface??=new WatchPanel(density:Density);
                    work.Pixels??=new int[W*H*Density*Density];
                    surface.Render(work.Plan,work.Pixels);
                }
                catch(Exception e) { work.Error=e; }
                work.Duration=MenuTiming.Now-start;
                work.Done=true;
            }
        }
        finally { surface?.Dispose(); }
    }

    public void Dispose()
    {
        Cancel();
        cache.Clear();
        lock(gate)
        {
            stopping=true;
            Monitor.Pulse(gate);
        }
    }
}
