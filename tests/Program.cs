using System;
using System.IO;
using System.Runtime.InteropServices;
using BigWatch;
static void Check(bool ok,string reason) { if(!ok) throw new Exception(reason); }
{
    static long Ticks(int ms) => System.Diagnostics.Stopwatch.Frequency*ms/1000;
    var lines=new System.Collections.Generic.List<string>();
    var trace=new MenuTiming(lines.Add,()=>42);
    trace.Prepared(MenuTiming.Now,true);
    trace.Begin(Ticks(1000));
    trace.End(Ticks(1001));
    Check(lines.Count==1 && lines[0].Contains("thread=worker") && lines[0].Contains("ok=True"),"separate worker time");
    trace.Begin(Ticks(1016));
    trace.Current.Event="settings.open";
    trace.Current.Via="shortcut";
    trace.Current.Guide="prepared";
    trace.Current.Show=Ticks(2);
    trace.Current.Open=Ticks(11);
    trace.Current.Paint=Ticks(5);
    trace.Current.Upload=Ticks(3);
    trace.Current.Preview=Ticks(2);
    trace.Current.Save=Ticks(1);
    trace.Current.Shortcut=Ticks(1);
    trace.Current.Panel="worker";
    trace.Current.Worker=Ticks(25);
    trace.Current.Ready=Ticks(39);
    trace.End(Ticks(1030));
    Check(lines.Count==1,"delay log until the next update");
    trace.Begin(Ticks(1222));
    trace.End(Ticks(1223));
    Check(lines.Count==2 && lines[1].Contains("event=settings.open via=shortcut frame=42") &&
        lines[1].Contains("mainMs=14.00 beforeMs=16.00 afterMs=206.00") &&
        lines[1].Contains("guide=prepared showMs=2.00 openMs=11.00 paintMs=5.00 uploadMs=3.00") &&
        lines[1].Contains("previewMs=2.00 saveMs=1.00 shortcutMs=1.00") &&
        lines[1].Contains("panel=worker workerMs=25.00 readyMs=39.00"),"distinguish work from update gaps");
    for(int ms=1240;ms<1400;ms+=16)
    {
        trace.Begin(Ticks(ms));
        trace.End(Ticks(ms+1));
    }
    Check(lines.Count==2,"idle ticks are silent");
    trace.Begin(Ticks(1600));
    trace.End(Ticks(1601));
    trace.Begin(Ticks(1800));
    trace.End(Ticks(1801));
    trace.Flush();
    Check(lines.Count==3 && lines[2].Contains("event=update.gap"),"coalesce incidental gaps");
    trace.Begin(Ticks(3000));
    trace.End(Ticks(3055));
    trace.Flush();
    trace.Flush();
    Check(lines.Count==4 && lines[3].Contains("event=slow.tick") && lines[3].Contains("afterMs=-1.00"),
        "flush a slow final update exactly once");
    Console.WriteLine("PASS menu timing, frame gaps and throttled logging");
}
foreach(int fps in new[]{30,60,144})
{
    var a = new Activity();
    for(int i=0;i<50*fps;i++)
    {
        double t=(double)i/fps;
        a.Sample(1d/fps,1.5,.02*Math.Sin(t*10),.1*Math.Sin(t*Math.Tau),false);
    }
    Check(a.Steps==100 && !a.Estimated && a.Climb==0 && Math.Abs(a.Meters-75)<.01,"flat walk");
    a.Stop();
    for(int i=0;i<10*fps;i++) a.Sample(1d/fps,2,100+i*.5/fps,0,false);
    Check(a.Climb>4.9 && a.Climb<=5 && a.Estimated,"uphill, teleport and fallback");
    double meters=a.Meters;
    for(int i=0;i<fps;i++) a.Sample(1d/fps,0,200,0,false);
    Check(a.Meters==meters && a.Climb<=5 && a.Speed==0,"idle");
    var shortWalk=new Activity();
    for(int n=0;n<10;n++)
    {
        for(int i=0;i<fps/3;i++) shortWalk.Sample(1d/fps,1.5,0,0,false);
        shortWalk.Stop();
    }
    Check(shortWalk.Steps==6 && shortWalk.Estimated,"short walks");
    var transfer=new Activity();
    for(int i=0;i<fps*3;i++) transfer.Sample(1d/fps,2,i<fps ? 0 : 5,0,true,i<fps ? 0 : 1);
    Check(transfer.Climb==0 && Math.Abs(transfer.Energy-.39)<.001,"platform and running");
    Console.WriteLine($"PASS {fps} fps");
}
var nav=new Navigation();
Check(!nav.Scroll(.5f) && nav.Scroll(.5f) && nav.Page==WatchPage.Awards,"fraction and wrap");
Check(nav.Scroll(-1) && nav.Page==WatchPage.Overview && nav.Degrees==0,"reverse");
nav.Scroll(-.5f);
nav.Release();
Check(!nav.Scroll(-.5f),"release cancels residual input");
nav.Home();
Check(nav.Scroll(-1) && nav.Page==WatchPage.Walk,"next page");
Check(nav.Scroll(-2) && nav.Page==WatchPage.History,"multiple notches");
Check(nav.Scroll(-1) && nav.Page==WatchPage.Awards && nav.Scroll(-1) && nav.Page==WatchPage.Overview,"five pages");
Console.WriteLine("PASS crown navigation");
var gate=new FirstRaise();
Check(!gate.Show(false,10,true) && gate.Show(true,20,true) && gate.Show(true,20.77,true),"first screen");
Check(!gate.Show(true,20.79,true) && !gate.Show(true,25,true),"skip replay");
gate=new();
Check(gate.Show(true,10,false) && gate.Show(true,10.99,false) && !gate.Show(true,11,false),"1s cap");
gate=new();
Check(gate.Show(true,0,false) && !gate.Show(false,.15,false) && !gate.Show(true,.2,true),"early release");
gate=new();
Check(gate.Show(true,0,false) && gate.Show(true,.8,false) && !gate.Show(true,.9,true),"late ready");
var original=new Options();
var draft=original.Copy();
draft.Colors[0]=0xffffff;
draft.Clock12=draft.Reverse=draft.Toggle=true;
draft.Cycle(0);
Check(original.Colors[0]!=draft.Colors[0] && original.Slots[0]==Metric.Steps && draft.Slots[0]==Metric.Distance,"preview isolation");
Check(draft.Time(new DateTime(2000,1,1,13,9,0))=="1:09 PM","12h clock");
draft.Depth=float.NaN;
draft.StepGoal=0;
draft.Normalize();
Check(draft.Depth==.38f && draft.StepGoal==100,"normalization");
Console.WriteLine("PASS first raise, deadline, release, settings isolation");
Check(DialText.Simplified.WatchSize(1)=="116 mm（100%）" &&
      DialText.Traditional.WatchSize(.6f)=="69.6 mm（60%）" &&
      DialText.English.WatchSize(1.6f)=="185.6 mm (160%)","case size in millimetres");
Check(DialText.Simplified.WatchSize(1.25f)=="145 mm（125%）" &&
      DialText.Traditional.WatchSize(1.5f)=="174 mm（150%）","photo sizes");
Check(MathF.Abs(WatchPanel.FitZoom(1,.38f)-.82f)<.0001f,"default preview");
for(int cm=28;cm<=65;cm++)
for(int pct=60;pct<=160;pct+=5)
{
    float z=WatchPanel.FitZoom(pct/100f,cm/100f);
    Check(z>=.42f && z<=1.15f,"fit preview stays in bounds");
    if(pct>60) Check(z>WatchPanel.FitZoom((pct-5)/100f,cm/100f),"larger watch is visible in preview");
    if(cm>28) Check(z<WatchPanel.FitZoom(pct/100f,(cm-1)/100f),"greater distance shrinks preview");
}
Console.WriteLine("PASS 798 size and distance combinations in the fit preview");
var rings=original.Copy();
Check(rings.Slots[Options.InnerSlot]==Metric.Seconds,"default seconds");
foreach(var expected in new[]{Metric.Distance,Metric.Speed,Metric.Cadence,Metric.Off,Metric.Seconds})
{
    rings.Cycle(Options.InnerSlot);
    Check(rings.Slots[Options.InnerSlot]==expected,"inner ring skips occupied metrics");
}
rings.Cycle(Options.InnerSlot,-1);
Check(rings.Slots[Options.InnerSlot]==Metric.Off && original.Slots[Options.InnerSlot]==Metric.Seconds,"hide and cancel");
rings.Slots[Options.InnerSlot]=(Metric)555;
rings.Slots[0]=Metric.Seconds;
rings.Normalize();
Check(rings.Slots[0]==Metric.Off && rings.Slots[Options.InnerSlot]==Metric.Seconds,"invalid slot fallback");
Console.WriteLine("PASS watch sizing and inner ring cycle");

string historyPath=Path.Combine(Path.GetTempPath(),"bigwatch-"+Guid.NewGuid().ToString("N")+".json");
var day=new DateTime(2026,12,21);
var history=new Daily(historyPath,day,Console.WriteLine);
try
{
    history.BindSlot("world alpha");
    history.Add(day,new Totals(100,70,82,5,3.1,false));
    history.BindSlot("world beta");
    history.Add(day,new Totals(55,40,41,7,1.5,true));
    Check(history.View(true).On(day).Steps==55 && history.View(false).On(day).Steps==155,"scoped counters");
    history.BindSlot(null);
    history.Add(day,new Totals(13,11,9,0,.3,false));
    Check(!history.HasSlot && history.View(true).On(day).Steps==168,"guest fallback");
    history.BindSlot("world alpha");
    history.Add(day.AddDays(1),new Totals(0,0,0,0,0,false));
    Check(history.View(true).On(history.Day).Steps==0 && history.View(true).Lifetime.Steps==100,"midnight and scopes");
    history.Save();
    Check(!File.ReadAllText(historyPath).Contains("world alpha"),"no raw slot id");
    history=new Daily(historyPath,day.AddDays(1),Console.WriteLine);
    history.BindSlot("world beta");
    Check(history.View(true).On(day).Meters==41 && history.View(true).On(day).Estimated,"reload");
    Check(history.View(false).Awards["first100"]==20261221 && history.View(true).Awards.Count==0,"permanent date and scope");
    Check(history.View(false).On(day).Climb==12 && Math.Abs(history.View(false).On(day).Kcal-4.9)<.001,"history details");
    for(int i=1;i<=7;i++)
        history.Add(day.AddDays(i),new Totals(12000,3650,7214,50,260,false));
    history.Save();
    history=new Daily(historyPath,day.AddDays(7),Console.WriteLine);
    history.BindSlot("world beta");
    Check(history.View(true).Awards.Count==6 && history.View(false).Awards["first100"]==20261221,"all milestones");
    Check(!nav.ToggleDate(history,false) && nav.Scroll(-3) && nav.Page==WatchPage.History,"history entry");
    Check(nav.ToggleDate(history,false) && !nav.Scroll(1) && nav.Scroll(-2) && nav.DaysAgo==2,"change days");
    nav.Scroll(-3);
    nav.Scroll(-3);
    Check(nav.DaysAgo==7 && !nav.Scroll(-1) && nav.Page==WatchPage.History,"earliest day and week boundary");
    Check(nav.ToggleDate(history,false) && nav.Scroll(-1) && nav.Page==WatchPage.Awards,"exit date selection");
    nav.Scroll(1);
    nav.ToggleDate(history,true);
    nav.Scroll(-1);
    nav.Release();
    Check(!nav.SelectingDate && nav.DaysAgo==0 && nav.Page==WatchPage.History,"release date selection");
    var journalActivity=new Activity {Today=history, Steps=9};
    Check(journalActivity.Read(Metric.Steps,DialText.English).Value=="9" &&
          journalActivity.Read(Metric.Steps,DialText.English,original).Value=="12000","session and day");
    history.Add(history.Day,new Totals(8,2,5,0,.3,false));
    history.Save();
    File.WriteAllText(historyPath,"{bad");
    var backup=new Daily(historyPath,day,warning=>{});
    Check(backup.View(false).Awards.Count==6 && !backup.StorageError,"restore backup");
    File.WriteAllText(historyPath+".bak","{bad");
    backup=new Daily(historyPath,day,warning=>{});
    backup.Add(day,new Totals(4,3,2,0,.2,false));
    backup.Save();
    Check(backup.StorageError && File.ReadAllText(historyPath)=="{bad","do not overwrite unreadable data");
    Console.WriteLine("PASS daily rollover, profiles, guest, unlocks, restart and recovery");
}
finally
{
    foreach(string ext in new[]{"",".tmp",".bak",".corrupt"}) File.Delete(historyPath+ext);
}
foreach(var (w,h) in new[]{(1280,720),(1920,1080),(1920,1200),(3440,1440),(3840,2160),(1024,768)})
{
    float ratio=Math.Min(w/1920f,h/1080f);
    var (x,y,s)=WatchPanel.EntryPlacement(w,h,w*.5f-481*ratio,h*.5f+115.6f*ratio,660*ratio);
    Check(y>h*.5f+66*ratio && x+WatchPanel.EntryW*s<w*.5f+110*ratio,
        "guide clears final pause row and native controls");
    Check(x>=0 && s>0 && y+WatchPanel.EntryH*s<=h,"guide fits the screen");
    var fallback=WatchPanel.EntryPlacement(w,h);
    Check(Math.Abs(x-fallback.X)<ratio && Math.Abs(y-fallback.Y)<ratio,"pause layout fallback");
}
Check(WatchPanel.OnSettingsTab(216,30) && WatchPanel.OnSettingsTab(90,30),"title and mouse icon open settings");
Check(!WatchPanel.OnSettingsTab(30,30) && !WatchPanel.OnSettingsTab(216,61) &&
    !WatchPanel.OnSettingsTab(84,94) && !WatchPanel.OnSettingsTab(216,220),"margins, gap and help are passive");
if(!OperatingSystem.IsWindows()) return;
static byte AlphaAt(WatchPanel sheet,int x,int y) =>
    Marshal.ReadByte(sheet.Pixels,((sheet.PixelHeight-y-1)*sheet.PixelWidth+x)*4+3);
using(var slip=new WatchPanel(true,3))
{
    byte[] RenderCard(DialText lang,Options bindings,string suffix)
    {
        slip.Entry(lang,bindings);
        var pixels=new byte[slip.ByteCount];
        Marshal.Copy(slip.Pixels,pixels,0,pixels.Length);
        if(args.Length>0) File.WriteAllBytes(args[0]+"Entry"+suffix,pixels);
        return pixels;
    }
    foreach(var lang in new[]{DialText.Simplified,DialText.Traditional,DialText.English})
    {
        string suffix=lang==DialText.Simplified ? "" : lang==DialText.Traditional ? "TW" : "EN";
        var background=System.Threading.Tasks.Task.Run(()=>WatchPanel.RenderEntry(lang,new Options()));
        var normal=RenderCard(lang,new Options(),suffix);
        Check(MemoryMarshal.AsBytes(background.GetAwaiter().GetResult().AsSpan()).SequenceEqual(normal),
            "background layout matches the original pixels after GDI cleanup");
        Check(AlphaAt(slip,0,0)==0 && AlphaAt(slip,216*3,30*3)==255 &&
            AlphaAt(slip,216*3,62*3)<20 && AlphaAt(slip,216*3,100*3)==255,"separate tab and guide");
        var custom=RenderCard(lang,new Options { Settings="Mouse4",Raise="Mouse3",Toggle=true,Reverse=true },suffix+"Custom");
        bool Changed(int x,int y,int w,int h)
        {
            for(int row=y*3;row<(y+h)*3;row++)
            {
                int start=((slip.PixelHeight-row-1)*slip.PixelWidth+x*3)*4;
                if(!normal.AsSpan(start,w*12).SequenceEqual(custom.AsSpan(start,w*12))) return true;
            }
            return false;
        }
        Check(!Changed(20,4,390,58),"title occupies a separate tab");
        Check(Changed(18,78,80,32) && !Changed(108,78,112,32),"settings key precedes a fixed open action");
        Check(Changed(216,78,80,32) && Changed(308,78,110,32),"raise key and hold vs toggle prompt");
        Check(Changed(108,110,112,32) && Changed(308,110,110,32),"both page directions reverse");
        Check(!Changed(20,144,390,98),"middle and number key hints stay fixed");
        int CapWidth(byte[] rgba,int end,int y)
        {
            // Scan above the glyphs, through the solid upper edge of the key.
            int row=slip.PixelHeight-(y-7)*3-1;
            int start=end*3;
            while(start>0 && rgba[(row*slip.PixelWidth+start-1)*4]<100) start--;
            return end-start/3;
        }
        int f8=CapWidth(normal,96,94),g=CapWidth(normal,294,94);
        Check(g==16 && g<f8 && f8<=24 && f8<CapWidth(custom,96,94) && f8<CapWidth(normal,96,126),
            "key backgrounds fit the actual glyph widths");
    }
    Console.WriteLine("PASS background pause rendering, compact keys and remapping in three languages");
}
using var panel=new WatchPanel { History=history, Draft=original.Copy() };
Check(panel.PixelWidth==2160 && panel.PixelHeight==1388,"high resolution panel");
using(var large=new WatchPanel(density:3) { History=history, Draft=original.Copy() })
{
    large.Draw(DialText.Simplified);
    Check(large.PixelWidth==3240 && large.Pointer(990,64,true,true) && large.Tab==5,"4k input coordinates");
    large.Draw(DialText.Simplified);
    Check(large.Pointer(245,129,true,true) && large.Draft.PerSave,"4k scope selection");
}
foreach(var lang in new[]{DialText.Simplified,DialText.Traditional,DialText.English})
{
    for(int tab=0;tab<6;tab++)
    {
        panel.Draw(lang);
        Check(panel.Hover(528+92*tab,64).Width>0,"hover tab");
        Check(panel.Pointer(528+92*tab,64,true,true) && panel.Tab==tab,"fixed tab positions");
        Check(!panel.Pointer(0,0,false,false),"mouse motion does not repaint paper");
    }
    panel.Draw(lang);
    Check(AlphaAt(panel,0,0)==0 && AlphaAt(panel,90,900)==255 &&
        AlphaAt(panel,2000,1000)==255,"paper alpha");
    Check(panel.Hover(526,64).Width>0,"history to appearance");
    Check(panel.Pointer(245,129,true,true) && panel.Draft.PerSave,"slot control");
    panel.Draw(lang);
    Check(panel.Pointer(65,128,true,true) && !panel.Draft.PerSave,"local control");
    Check(panel.Pointer(70,193,true,true),"previous week");
    panel.Draw(lang);
    Check(panel.Pointer(395,193,true,true),"next week");
    panel.Tab=1;
    panel.Draw(lang);
    Check(panel.Pointer(1005,309,true,true) && panel.Draft.Slots[Options.InnerSlot]==Metric.Distance,"inner selection");
    Check(panel.Pointer(750,309,true,true) && panel.Draft.Slots[Options.InnerSlot]==Metric.Seconds,"restore seconds");
    panel.Tab=2;
    panel.Draw(lang);
    Check(panel.Pointer(1005,215,true,true) && Math.Abs(panel.Draft.Scale-1.05f)<.0001,"resize");
    for(int n=0;n<4;n++) panel.Pointer(1005,215,true,true);
    Check(panel.Draft.Scale==1.25f,"125% size after five clicks");
    for(int n=0;n<5;n++) panel.Pointer(1005,215,true,true);
    Check(panel.Draft.Scale==1.5f,"150% size after ten clicks");
    Check(panel.Pointer(760,525,true,true) && panel.Draft.Scale==1,"reset fit");
}
panel.Tab=0;
panel.Draw(DialText.Simplified);
Check(panel.Pointer(877,457,true,true) && (panel.Draft.Colors[0]>>16)==255,"red");
Check(panel.Pointer(587,457,false,true) && (panel.Draft.Colors[0]>>16)==0,"drag red");
panel.Pointer(235,226,true,true);
panel.Draw(DialText.Simplified);
panel.Pointer(301,226,false,true);
Check(panel.Yaw!=24,"rotate");
Console.WriteLine("PASS editor, three languages, tabs, RGB and timeline");
foreach(int density in new[]{2,3})
{
    using var worker=new PanelRenderer(density);
    using var editor=new WatchPanel(density:density,layoutOnly:true) { History=history,Draft=original.Copy() };
    using var reference=new WatchPanel(density:density);
    Check(editor.Pixels==IntPtr.Zero,"editor allocated a bitmap on the game thread");
    var pixels=new byte[editor.ByteCount];
    var buffers=new System.Collections.Generic.HashSet<int[]>();
    void Await(WatchPanel.PagePlan requested,bool hit=false)
    {
        var deadline=MenuTiming.Now+System.Diagnostics.Stopwatch.Frequency*5;
        PanelRenderer.Frame result;
        bool cached;
        while((result=worker.Poll(out cached))==null)
        {
            Check(!hit,"a cached page should be ready immediately");
            if(MenuTiming.Now>deadline) throw new TimeoutException("settings renderer");
            System.Threading.Thread.Sleep(1);
        }
        Check(result.Plan.Matches(requested) && cached==hit,"unexpected or stale page");
        buffers.Add(result.Pixels);
        reference.Render(requested,null);
        Marshal.Copy(reference.Pixels,pixels,0,pixels.Length);
        Check(MemoryMarshal.AsBytes(result.Pixels.AsSpan()).SequenceEqual(pixels),"background pixels differ");
    }

    foreach(var language in new[]{DialText.Simplified,DialText.Traditional,DialText.English})
    {
        for(int tab=0;tab<6;tab++)
        {
            editor.Tab=tab;
            var plan=editor.Plan(language);
            worker.Request(plan);
            Await(plan);
            worker.Request(editor.Plan(language));
            Await(plan,true);
        }
        editor.Tab=4;
        var keys=editor.Plan(language);
        worker.Request(keys);
        Await(keys,true);
        editor.Capture=1;
        var capturing=editor.Plan(language);
        worker.Request(capturing);
        Await(capturing);
        editor.Capture=0;
    }
    editor.Tab=0;
    var first=editor.Plan(DialText.Simplified);
    worker.Request(first);
    worker.Poll(out _);
    editor.Draft.Colors[0]^=0x808080;
    Await(first);
    for(int i=0;i<80;i++)
    {
        editor.Draft.Colors[0]=i<<16;
        worker.Request(editor.Plan(DialText.Simplified));
        worker.Poll(out _);
    }
    editor.Tab=1;
    var latest=editor.Plan(DialText.Traditional);
    worker.Request(latest);
    Await(latest);
    editor.Tab=3;
    worker.Request(editor.Plan(DialText.English));
    worker.Poll(out _);
    worker.Cancel();
    Check(worker.Poll(out _)==null,"closed editor published a frame");
    worker.Request(latest);
    Await(latest,true);
    Check(buffers.Count<=(density==2 ? 4 : 2),"unbounded page buffers");
    Console.WriteLine($"PASS {density}x settings worker, matching pixels, cache, snapshot isolation, rapid edits and cancellation");
}
using var dial=new Dial();
var sample=new Activity{Steps=2346,Seconds=954,Meters=1689,Climb=24.3,Speed=1.7,RunningMeters=423};
var slots=new Options().Slots;
var date=new DateTime(2026,12,21,1,57,43);
using(var painter=new DialRenderer())
{
    var frozen=new Activity { Today=history,Steps=100,Seconds=32,Meters=84 };
    var style=original.Copy();
    var pixels=new byte[Dial.Width*Dial.Height*4];
    foreach(var page in Enum.GetValues<WatchPage>())
    {
        dial.Draw(date,frozen,style.Slots,page,DialText.Simplified,style,7,true);
        Marshal.Copy(dial.Pixels,pixels,0,pixels.Length);
        var job=new DialFrame(date,frozen,style.Slots,page,DialText.Simplified,style,7,true);
        Check(job.Stats.Today==null && job.Style!=style && job.Slots!=style.Slots,"live state reached dial worker");
        painter.Request(job);
        var limit=MenuTiming.Now+5*System.Diagnostics.Stopwatch.Frequency;
        DialFrame done;
        while((done=painter.Poll())==null)
        {
            if(MenuTiming.Now>=limit) throw new TimeoutException("dial renderer");
            System.Threading.Thread.Sleep(1);
        }
        Check(done==job && MemoryMarshal.AsBytes(done.Pixels.AsSpan()).SequenceEqual(pixels),"worker dial pixels");
    }
    DialFrame latest=null;
    for(int i=0;i<90;i++)
    {
        latest=new DialFrame(date.AddSeconds(i),frozen,style.Slots,(WatchPage)(i%5),DialText.English,style);
        painter.Request(latest);
    }
    var deadline=MenuTiming.Now+5*System.Diagnostics.Stopwatch.Frequency;
    DialFrame final;
    while((final=painter.Poll())==null)
    {
        if(MenuTiming.Now>=deadline) throw new TimeoutException("rapid scrolling");
        System.Threading.Thread.Sleep(1);
    }
    Check(final==latest,"outdated wrist page");
    painter.Request(new DialFrame(date,frozen,style.Slots,WatchPage.Walk,DialText.Traditional,style));
    painter.Cancel();
    Check(painter.Poll()==null,"dial uploaded after lowering");
    Console.WriteLine("PASS all five async dial pages, rapid scroll and wrist release");
}
byte BlueAt(int x,int y) => Marshal.ReadByte(dial.Pixels,((Dial.Height-1-y*3)*Dial.Width+x*3)*4+2);
var innerTest=original.Copy();
innerTest.Slots[Options.InnerSlot]=Metric.Distance;
dial.Draw(date,sample,innerTest.Slots,WatchPage.Overview,DialText.Simplified,innerTest);
Check(BlueAt(76,178)==255,"distance fills more than half");
innerTest.Slots[Options.InnerSlot]=Metric.Speed;
dial.Draw(date,sample,innerTest.Slots,WatchPage.Overview,DialText.Simplified,innerTest);
Check(BlueAt(76,178)<100 && BlueAt(113,141)==255,"speed fills between 1/4 and 1/2");
innerTest.Slots[Options.InnerSlot]=Metric.Off;
dial.Draw(date,sample,innerTest.Slots,WatchPage.Overview,DialText.Simplified,innerTest);
Check(BlueAt(76,178)==12 && BlueAt(113,141)==12,"hide track");
for(int y=121;y<=161;y++)
for(int x=56;x<=96;x++)
    Check(BlueAt(x,y)==12,"hide centre");
foreach(var (id,language,weekday,steps) in new[]{
    ("CN",DialText.Simplified,"周一","估算步数"),
    ("TW",DialText.Traditional,"週一","估算步數"),
    ("EN",DialText.English,"Mon","Est. steps")})
{
    Check(language.Weekday(date)==weekday && new Activity{Estimated=true}.Read(Metric.Steps,language).Label==steps,id);
    var clock=sample.Read(Metric.Seconds,language,original,date);
    Check(clock.Value=="43" && clock.Fraction==43/60d,"fixed seconds");
    var centre=new Options();
    Array.Fill(centre.Slots,Metric.Off);
    sample.Today=null;
    foreach(var m in Enum.GetValues<Metric>())
    {
        centre.Slots[Options.InnerSlot]=m;
        dial.Draw(date,sample,centre.Slots,WatchPage.Overview,language,centre);
        if(args.Length==0 || id!="CN") continue;
        var buffer=new byte[Dial.Width*Dial.Height*4];
        Marshal.Copy(dial.Pixels,buffer,0,buffer.Length);
        File.WriteAllBytes(args[0]+"centre"+m,buffer);
    }
    foreach(var metric in Enum.GetValues<Metric>())
        Check((sample.Read(metric,language).Label=="")==(metric==Metric.Off),id+metric);
    foreach(var page in Enum.GetValues<WatchPage>())
    {
        foreach(var colors in Options.Presets)
            dial.Draw(date,sample,slots,page,language,new Options { Colors=colors, Clock12=true });
        sample.Today=page==WatchPage.History || page==WatchPage.Awards ? history : null;
        if(page==WatchPage.History)
            dial.Draw(date,sample,slots,page,language,original,7,true);
        dial.Draw(date,sample,slots,page,language);
        if(args.Length==0) continue;
        var pixels=new byte[Dial.Width*Dial.Height*4];
        Marshal.Copy(dial.Pixels,pixels,0,pixels.Length);
        File.WriteAllBytes(args[0]+id+page,pixels);
    }
    Console.WriteLine($"PASS {id} labels and pages");
}
