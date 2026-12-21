using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Il2CppInterop.Runtime;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;
using static BigWatch.MenuTiming;
using static BigWatch.WatchPanel;

namespace BigWatch;

internal sealed class WatchMenu : IDisposable
{
    readonly Preferences prefs;
    readonly MenuTiming timing=new(Plugin.TraceMenu,()=>Time.frameCount);
    static readonly KeyCode[] bindings=Enum.GetValues<KeyCode>().Where(Preferences.Allowed).ToArray();
    GameObject root;
    RawImage shade,entry,guide,panel,preview,underline;
    const int TabSliceW=TabW+20; // Keep the feathered paper shadow around the tab.
    (int X,int Y,int Width) lastHover;
    Texture2D buttonImage,panelImage;
    WatchPanel ui;
    PanelRenderer renderer;
    PagePlan uploaded;
    bool visible,reportReady,resident;
    long requested;
    WatchPreview watch;
    CanvasGroup native;
    (float alpha,bool interactable,bool hit) previous;
    bool ownGroup,cursorVisible,entryHot,waitingForGuide;
    (string Settings,string Raise,bool Toggle,bool Reverse) shownKeys;
    Task<int[]> preparingGuide;
    DialText guideLanguage;
    (string Settings,string Raise,bool Toggle,bool Reverse) guideKeys;
    ShortcutMenu shortcut;
    int pending;
    DialText language;
    int screenW,screenH;
    float scale,left,top,buttonX,buttonY,entryScale;
    internal bool Editing=>ui!=null;
    internal void LateInput()
    {
        if(Editing && shortcut!=null) ShortcutMenu.FreePointer();
    }
    internal WatchMenu(Preferences prefs)
    {
        this.prefs=prefs;
        // Windows can take a full frame or more to load CJK fonts. Prepare the
        // first sheet on a worker, using only managed snapshots and its own GDI DC.
        PrepareGuide(WatchModel.Language(WatchModel.CurrentLanguage));
    }

    static (string,string,bool,bool) Keys(Options o) => (o.Settings,o.Raise,o.Toggle,o.Reverse);

    void PrepareGuide(DialText locale)
    {
        var controls=prefs.Current.Copy();
        guideLanguage=locale;
        guideKeys=Keys(controls);
        var trace=timing;
        preparingGuide=Task.Run(() =>
        {
            long start=Now;
            int[] pixels=null;
            try { return pixels=WatchPanel.RenderEntry(locale,controls); }
            finally { trace.Prepared(start,pixels!=null); }
        });
    }

    static GameObject RectObject(string name) => new(name,Il2CppType.Of<RectTransform>());

    RawImage Image(string name,Texture tex,bool hit=true)
    {
        var go=RectObject(name);
        go.transform.SetParent(root.transform,false);
        var image=go.AddComponent<RawImage>();
        image.texture=tex;
        image.raycastTarget=hit;
        var rt=image.rectTransform;
        rt.anchorMin=rt.anchorMax=rt.pivot=new Vector2(0,1);
        return image;
    }

    static void Place(RawImage image,float x,float y,float w,float h)
    {
        image.rectTransform.anchoredPosition=new Vector2(x,-y);
        image.rectTransform.sizeDelta=new Vector2(w,h);
    }

    void Layout()
    {
        screenW=Screen.width;
        screenH=Screen.height;
        scale=Mathf.Min(2.5f,Mathf.Min(screenW/(W+100f),screenH/(H+116f)));
        top=(screenH-H*scale)*.5f;
        left=(screenW-W*scale)*.5f;
        AlignEntry(null);
        Place(shade,0,0,screenW,screenH);
        Place(panel,left,top,W*scale,H*scale);
        Place(preview,left+Left*scale,top+Top*scale,Side*scale,Side*scale);
        lastHover=default;
        underline.gameObject.SetActive(false);
    }

    void AlignEntry(RectTransform sheet)
    {
        // Pause and mod both use screen-space overlay canvases. Track the native
        // sheet even if its canvas scaler changes independently of Screen.width.
        float x=0,bottom=0,width=0;
        if(sheet)
        {
            var rect=sheet.rect;
            var origin=sheet.TransformPoint(new Vector3(rect.xMin,rect.yMin,0));
            x=origin.x;
            bottom=screenH-origin.y;
            width=rect.width*sheet.lossyScale.x;
        }
        var placement=EntryPlacement(screenW,screenH,x,bottom,width);
        if((buttonX,buttonY,entryScale)==placement) return;
        (buttonX,buttonY,entryScale)=placement;
        Place(guide,buttonX,buttonY+GuideSplit*entryScale,EntryW*entryScale,(EntryH-GuideSplit)*entryScale);
        PlaceTab(false);
    }

    void PlaceTab(bool hot)
    {
        entryHot=hot;
        // Lift just the clickable tab. Its hit target and the key guide stay still.
        float zoom=hot ? 1.05f : 1f;
        Place(entry,buttonX+(EntryW-TabSliceW*zoom)*.5f*entryScale,
            buttonY+(hot ? -4 : 0)*entryScale,TabSliceW*zoom*entryScale,GuideSplit*zoom*entryScale);
    }

    bool HoverTab(float x,float y)
    {
        bool hot=entryScale>0 && OnSettingsTab((x-buttonX)/entryScale,(y-buttonY)/entryScale);
        if(entryHot!=hot) PlaceTab(hot);
        return hot;
    }

    void Init()
    {
        root=RectObject("BigWatch Settings");
        var canvas=root.AddComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder=32000;
        root.AddComponent<GraphicRaycaster>();
        // At 1080p each output pixel spans more than two source texels. Filter
        // between mip levels to keep thin strokes intact when the tab scales.
        buttonImage=new Texture2D(EntryW*3,EntryH*3,TextureFormat.RGBA32,true);
        buttonImage.filterMode=FilterMode.Trilinear;
        buttonImage.mipMapBias=-.25f;
        shownKeys=default;
        entryScale=0;
        // Two independent UI elements share one texture. Only the tab accepts clicks.
        float split=1f-GuideSplit/(float)EntryH;
        guide=Image("Big Watch controls",buttonImage,false);
        guide.uvRect=new Rect(0,0,1,split);
        entry=Image("Big Watch settings",buttonImage);
        float fraction=TabSliceW/(float)EntryW;
        entry.uvRect=new Rect((1-fraction)*.5f,split,fraction,1-split);
        shade=Image("Dim",Texture2D.whiteTexture);
        shade.color=new Color(.018f,.042f,.034f,.51f);
        panel=Image("Panel",null);
        preview=Image("Watch",null,false);
        underline=Image("Hover",Texture2D.whiteTexture,false);
        underline.color=new Color(.01f,.32f,.26f,.8f);
        SetEditing(false);
        Layout();
        DrawEntry();
    }

    void ShowPause()
    {
        long start=Now;
        timing.Current.Event=!root ? "pause.first" : "pause.reopen";
        timing.Current.Via=shortcut!=null ? "shortcut" : "pause";
        if(!root) Init();
        else
        {
            root.SetActive(true);
            DrawEntry();
        }
        timing.Current.Show=Now-start;
    }

    void DrawEntry()
    {
        var keys=Keys(prefs.Current);
        var next=WatchModel.Language(WatchModel.CurrentLanguage);
        if(preparingGuide==null && language==next && shownKeys==keys)
        {
            timing.Current.Guide="cached";
            return;
        }
        language=next;
        if(preparingGuide==null || guideLanguage!=next || guideKeys!=keys) PrepareGuide(next);
        if(!preparingGuide.IsCompleted)
        {
            timing.Current.Guide="pending";
            entry.enabled=guide.enabled=false;
            return;
        }
        var pixels=preparingGuide.GetAwaiter().GetResult();
        preparingGuide=null;
        timing.Current.Guide="prepared";
        long painted=Now;
        // Supply level zero only. Unity generates the smaller levels in Apply.
        var pin=GCHandle.Alloc(pixels,GCHandleType.Pinned);
        try
        {
            if(!buttonImage.SetPixelDataImpl(pin.AddrOfPinnedObject(),0,sizeof(int),pixels.Length,0))
                throw new InvalidOperationException("Could not upload the pause menu texture.");
        }
        finally { pin.Free(); }
        buttonImage.Apply(true,false);
        timing.Current.Upload+=Now-painted;
        entry.enabled=guide.enabled=true;
        shownKeys=keys;
    }

    void SetEditing(bool show)
    {
        entry.gameObject.SetActive(!show);
        guide.gameObject.SetActive(!show);
        shade.gameObject.SetActive(show);
        panel.gameObject.SetActive(show);
        preview.gameObject.SetActive(show && ui.Tab!=5);
        lastHover=default;
        if(entryHot) PlaceTab(false);
        underline.gameObject.SetActive(false);
    }

    void Open(GameObject pause,Activity stats)
    {
        timing.Current.Event="settings.open";
        long opened=Now;
        stats.Today?.Save(false);
        timing.Current.Save+=Now-opened;
        int density=scale>1.65f ? 3 : 2;
        if(renderer!=null && (renderer.Density!=density || uploaded!=null && !panelImage ||
            watch!=null && !watch.Target))
            ReleaseResources();
        ui=new WatchPanel(density:density,layoutOnly:true) { Draft=prefs.Current.Copy(), History=stats.Today };
        cursorVisible=Cursor.visible;
        native=pause.GetComponent<CanvasGroup>();
        ownGroup=!native;
        if(ownGroup) native=pause.AddComponent<CanvasGroup>();
        previous=(native.alpha,native.interactable,native.blocksRaycasts);
        native.interactable=false;
        native.blocksRaycasts=false;
        // Start painting before the first 3D allocation. Leave the native pause
        // sheet visible (but inert) until a complete, current page can replace it.
        renderer??=new PanelRenderer(density);
        Redraw(stats,true);
        timing.Current.Open=Now-opened;
    }

    void Redraw(Activity stats,bool forcePreview=false)
    {
        long start=Now;
        var page=ui.Plan(language);
        timing.Current.Paint+=Now-start;
        if(!visible || uploaded.Tab!=ui.Tab || uploaded.Language!=language)
        {
            requested=start;
            reportReady=true;
        }
        resident=page.Matches(uploaded);
        if(resident)
        {
            renderer.Cancel();
            timing.Current.Panel="resident";
        }
        else
        {
            renderer.Request(page);
            timing.Current.Panel="pending";
        }
        if(watch==null) return;
        if(ui.Tab!=5)
        {
            start=Now;
            watch.Draw(ui.Draft,stats,ui.Yaw,true,ui.Tab==2,forcePreview);
            timing.Current.Preview+=Now-start;
        }
        if(!watch.Ready) return;
        if(resident) Present();
        else Pump();
    }

    // Unity allocation, first shader use and the first page upload can each be
    // expensive. Spread them over updates while the two images are painted.
    void Advance(Activity stats,bool rotating=false)
    {
        long start=Now;
        if(watch==null)
        {
            timing.Current.Event??="preview.create";
            watch=new WatchPreview(renderer.Density);
            preview.texture=watch.Target;
        }
        else if(!watch.Ready)
        {
            long before=watch.WorkerTicks;
            watch.Draw(ui.Draft,stats,ui.Yaw,false,ui.Tab==2);
            if(watch.Ready)
            {
                timing.Current.Event??="preview.first";
                timing.Current.Worker=watch.WorkerTicks-before;
            }
        }
        else
        {
            if(resident && !visible)
            {
                timing.Current.Panel="resident";
                Present();
            }
            else Pump();
            if(ui.Tab==5) return;
            start=Now;
            watch.Draw(ui.Draft,stats,ui.Yaw,rotating,ui.Tab==2);
        }
        timing.Current.Preview+=Now-start;
    }

    void Pump()
    {
        var frame=renderer.Poll(out bool cached);
        if(frame==null) return;
        long start=Now;
        if(!panelImage)
        {
            panelImage=new Texture2D(ui.PixelWidth,ui.PixelHeight,TextureFormat.RGBA32,false);
            panelImage.filterMode=FilterMode.Bilinear;
            panel.texture=panelImage;
        }
        var pin=GCHandle.Alloc(frame.Pixels,GCHandleType.Pinned);
        try { panelImage.LoadRawTextureData(pin.AddrOfPinnedObject(),ui.ByteCount); }
        finally { pin.Free(); }
        panelImage.Apply(false,false);
        uploaded=frame.Plan;
        timing.Current.Upload+=Now-start;
        timing.Current.Panel=cached ? "cached" : "worker";
        timing.Current.Worker=cached ? 0 : frame.Duration;
        Present();
    }

    void Present()
    {
        if(!visible)
        {
            SetEditing(true);
            native.alpha=0;
            visible=true;
        }
        else if(preview.gameObject.activeSelf!=(ui.Tab!=5)) preview.gameObject.SetActive(ui.Tab!=5);
        if(!reportReady) return;
        reportReady=false;
        timing.Current.Event??="settings.ready";
        timing.Current.Ready=Now-requested;
    }

    void ReleaseResources()
    {
        renderer?.Dispose();
        renderer=null;
        uploaded=null;
        if(panel) panel.texture=null;
        if(preview) preview.texture=null;
        watch?.Dispose();
        watch=null;
        if(panelImage) Object.Destroy(panelImage);
        panelImage=null;
    }

    void Close(bool resume=false)
    {
        if(native)
        {
            native.alpha=previous.alpha;
            native.interactable=previous.interactable;
            native.blocksRaycasts=previous.hit;
            if(ownGroup) Object.Destroy(native);
            if(native.gameObject.activeInHierarchy) Cursor.visible=cursorVisible;
        }
        native=null;
        var session=shortcut;
        shortcut=null;
        pending=0;
        if(root && panel && preview) SetEditing(false);
        renderer?.Cancel();
        watch?.Suspend();
        visible=reportReady=resident=false;
        ui?.Dispose();
        ui=null;
        if(session!=null)
        {
            long start=Now;
            session.Close(resume);
            timing.Current.Shortcut+=Now-start;
        }
    }

    internal void Tick(WorldMenuManager manager,Activity stats)
    {
        timing.Begin(Now);
        try { UpdateMenu(manager,stats); }
        finally { timing.End(Now); }
    }

    void UpdateMenu(WorldMenuManager manager,Activity stats)
    {
        var pause=manager.pauseMenuHost;
        if(!pause || !pause.isActiveAndEnabled) pause=manager.pauseMenuClient;
        bool active=pause && pause.isActiveAndEnabled;
        bool hotkey=Application.isFocused && Input.GetKeyDown(prefs.Settings);
        if(!active && shortcut==null && !Editing && hotkey && !WorldMenuManager.MenuLockedOpen)
        {
            var p=WorldManager.localPlayerCharacter;
            if(!p || p.menu==null || p.menu.localHasMenuOpen || p.menu.localHasSteamOverlay ||
               p.menu.localApplicationHasNoFocus || p.menu.lockMenu || ControlsManager.rebindModeActive ||
               ControlsManager.textInputModeActive ||
               p.misc?.isEditingSign==true || p.texter?.isLocalPlayerTextChatting==true) return;
            timing.Current.Event="shortcut.request";
            timing.Current.Via="shortcut";
            long start=Now;
            shortcut=new ShortcutMenu(manager,p);
            shortcut.Open();
            timing.Current.Shortcut+=Now-start;
            pending=12;
            pause=manager.pauseMenuForCurrentMode;
            active=pause && pause.isActiveAndEnabled;
        }
        if(!active)
        {
            waitingForGuide=false;
            bool hide=root && root.activeSelf;
            if(hide) timing.Current.Event=Editing ? "settings.dismiss" : "pause.hide";
            if(pending>0) pending--;
            if(Editing || shortcut!=null && pending==0) Close();
            if(hide) root.SetActive(false);
            return;
        }
        if(!root && preparingGuide is { IsCompleted:false } && !hotkey && pending==0)
        {
            if(!waitingForGuide) timing.Current.Event="pause.wait";
            waitingForGuide=true;
            return;
        }
        waitingForGuide=false;
        if(!root || !root.activeSelf) ShowPause();
        if(screenW!=Screen.width || screenH!=Screen.height) Layout();
        if(!Application.isFocused || scale<=0) return;
        if(language!=WatchModel.Language(WatchModel.CurrentLanguage))
        {
            timing.Current.Event="language.change";
            DrawEntry();
            if(Editing) Redraw(stats,true);
        }
        else if(preparingGuide is { IsCompleted:true }) DrawEntry();
        var pos=Input.mousePosition;
        float x=pos.x,y=screenH-pos.y;
        bool down=Input.GetMouseButtonDown(0);
        if(!Editing)
        {
            AlignEntry(pause.GetComponent<RectTransform>());
            bool hot=preparingGuide==null && HoverTab(x,y);
            if(pending>0 || hotkey || down && hot)
            {
                timing.Current.Via=pending>0 ? "shortcut" : hotkey ? "pause-key" : "button";
                pending=0;
                Open(pause.gameObject,stats);
            }
            return;
        }
        if(shortcut!=null) ShortcutMenu.FreePointer();
        else if(!Cursor.visible) Cursor.visible=true;
        bool dirty=false;
        if(ui.Capture!=0 && Input.anyKeyDown)
        {
            foreach(var key in bindings)
            {
                if(!Input.GetKeyDown(key)) continue;
                string keyName=key.ToString();
                ui.InvalidKey=keyName==(ui.Capture==1 ? ui.Draft.Settings : ui.Draft.Raise);
                if(!ui.InvalidKey)
                {
                    if(ui.Capture==1) ui.Draft.Raise=keyName;
                    else ui.Draft.Settings=keyName;
                    ui.Capture=0;
                }
                dirty=true;
                break;
            }
            if(!dirty && !down) { ui.InvalidKey=true; dirty=true; }
        }
        else if(hotkey) ui.Cancel=true;
        if(Input.GetKeyDown(KeyCode.Escape)) ui.Cancel=true;
        int px=(int)((x-left)/scale),py=(int)((y-top)/scale);
        bool held=Input.GetMouseButton(0);
        int tab=ui.Tab;
        // The hit map changes on request. Until that page is visible, only
        // accept the fixed tab strip, not a control on the outgoing page.
        bool aligned=visible && uploaded.Tab==ui.Tab && uploaded.Language==language;
        if(aligned || visible && py>=41 && py<90) dirty |= ui.Pointer(px,py,down,held);
        if(tab!=ui.Tab) timing.Current.Event="settings.tab";
        // Move a tiny overlay instead of re-uploading the high-resolution page on hover.
        var hover=held || !aligned ? default : ui.Hover(px,py);
        if(hover!=lastHover)
        {
            lastHover=hover;
            underline.gameObject.SetActive(hover.Width>0);
            if(hover.Width>0) Place(underline,left+hover.X*scale,top+hover.Y*scale,hover.Width*scale,2*scale);
        }
        if(ui.Cancel || ui.Apply)
        {
            timing.Current.Event=ui.Cancel ? "settings.cancel" : "settings.apply";
            timing.Current.Via=shortcut!=null ? "shortcut" : "pause";
            if(ui.Apply && !ui.Cancel)
            {
                long start=Now;
                prefs.Apply(ui.Draft);
                timing.Current.Save+=Now-start;
            }
            Close(true);
            DrawEntry();
            if(!pause || !pause.isActiveAndEnabled) root.SetActive(false);
            return;
        }
        if(dirty && !ui.Rotating) Redraw(stats);
        else Advance(stats,dirty);
    }

    internal static void Verify(Preferences prefs)
    {
        using var menu=new WatchMenu(prefs);
        var pause=RectObject("BigWatch test menu");
        try
        {
            if(!menu.preparingGuide.Wait(5000) || menu.preparingGuide.Result==null)
                throw new InvalidOperationException("Could not prepare the pause guide");
            menu.timing.Begin(Now);
            menu.ShowPause();
            menu.timing.End(Now);
            menu.root.SetActive(false);
            menu.timing.Begin(Now);
            menu.ShowPause();
            menu.timing.End(Now);
            var tabSize=menu.entry.rectTransform.sizeDelta;
            var guidePosition=menu.guide.rectTransform.anchoredPosition;
            float mid=menu.buttonX+EntryW*.5f*menu.entryScale;
            if(menu.guide.raycastTarget || !menu.entry.raycastTarget ||
               !menu.HoverTab(mid,menu.buttonY+30*menu.entryScale) ||
               menu.entry.rectTransform.sizeDelta.x<=tabSize.x ||
               menu.guide.rectTransform.anchoredPosition!=guidePosition ||
               menu.HoverTab(mid,menu.buttonY+94*menu.entryScale) ||
               menu.entry.rectTransform.sizeDelta!=tabSize)
                throw new InvalidOperationException("Settings tab and key guide are not independent");
            var today=new DateTime(2026,12,21);
            var history=new Daily(System.IO.Path.Combine(System.IO.Path.GetTempPath(),Guid.NewGuid().ToString("N")),
                today,Console.WriteLine);
            history.BindSlot("smoke test");
            int[] steps={874,3218,1876,0,4158,2670,1234};
            for(int i=0;i<steps.Length;i++)
            {
                if(steps[i]==0) continue;
                var sample=new Totals(steps[i],steps[i]*.415,steps[i]*.73,12+i*2,steps[i]*.031,false);
                int day=Journal.Key(today.AddDays(i-6));
                history.View(false).Add(day,sample);
                history.View(true).Add(day,sample);
            }
            var data=System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(history.View(true));
            var loaded=System.Text.Json.JsonSerializer.Deserialize<Journal>(data);
            loaded.Restore();
            if(loaded.On(today).Steps!=1234 || loaded.Awards.Count<2) throw new InvalidOperationException("Lost history");
            var stats=new Activity { Today=history,Steps=1234,Seconds=512,Meters=810,Climb=27 };
            // Emulate later Unity updates in the opt-in batch test only.
            void AwaitPage()
            {
                var expected=menu.ui.Plan(menu.language);
                long limit=Now+5*System.Diagnostics.Stopwatch.Frequency;
                while(!menu.visible || !expected.Matches(menu.uploaded))
                {
                    if(Now>=limit) throw new TimeoutException("Settings page not presented");
                    System.Threading.Thread.Sleep(1);
                    menu.timing.Begin(Now);
                    menu.Advance(stats);
                    menu.timing.End(Now);
                }
                menu.timing.Flush();
            }
            void SelectTab(int tab)
            {
                menu.ui.Tab=tab;
                menu.timing.Begin(Now);
                menu.timing.Current.Event="settings.tab";
                menu.Redraw(stats);
                menu.timing.End(Now);
                AwaitPage();
            }
            menu.timing.Begin(Now);
            menu.timing.Current.Via="button";
            menu.Open(pause,stats);
            menu.timing.End(Now);
            AwaitPage();
            var firstPreview=menu.watch;
            var firstTexture=menu.panelImage;
            if(menu.entry.gameObject.activeSelf || menu.guide.gameObject.activeSelf)
                throw new InvalidOperationException("Pause controls obscure settings");
            var ui=menu.ui;
            SelectTab(5);
            if(!ui.Pointer(524,64,true,true) || ui.Tab!=0)
                throw new InvalidOperationException("Could not open appearance tab");
            SelectTab(0);
            if(menu.timing.Current.Panel!="cached") throw new InvalidOperationException("Missed tab cache");
            if(!ui.Pointer(646,172,true,true) || ui.Draft.Colors[0]!=Options.Presets[1][0] ||
               prefs.Current.Colors==ui.Draft.Colors) throw new InvalidOperationException("Failed preview edit");
            for(int i=0;i<6;i++)
            {
                ui.Yaw=i*35;
                SelectTab(i);
            }
            if(menu.native.alpha!=0) throw new InvalidOperationException("Pause not hidden");
            if(menu.preview.gameObject.activeSelf) throw new InvalidOperationException("Watch obscures records");
            menu.Close();
            if(!menu.entry.gameObject.activeSelf || !menu.guide.gameObject.activeSelf)
                throw new InvalidOperationException("Pause controls not restored");
            if(pause.GetComponent<CanvasGroup>()?.alpha==0) throw new InvalidOperationException("Pause not restored");
            var second=RectObject("BigWatch second menu");
            try
            {
                var group=second.AddComponent<CanvasGroup>();
                group.alpha=.65f;
                menu.timing.Begin(Now);
                menu.timing.Current.Via="shortcut";
                menu.Open(second,stats);
                menu.timing.End(Now);
                AwaitPage();
                if(!menu.ui.Draft.Colors.AsSpan().SequenceEqual(prefs.Current.Colors)) throw new InvalidOperationException("Cancel leaked");
                if(firstPreview!=menu.watch || firstTexture!=menu.panelImage || menu.preview.texture!=menu.watch.Target)
                    throw new InvalidOperationException("Preview and panel were not reused");
                menu.Close();
                menu.timing.Begin(Now);
                menu.Open(second,stats);
                menu.timing.End(Now);
                AwaitPage();
                if(!menu.visible || menu.timing.Current.Panel!="resident")
                    throw new InvalidOperationException("Unchanged sheet was uploaded twice");
                menu.Close();
                if(Math.Abs(group.alpha-.65f)>.001f) throw new InvalidOperationException("Lost original menu opacity");
            }
            finally { Object.Destroy(second); }
        }
        finally { Object.Destroy(pause); }
    }

    public void Dispose()
    {
        timing.Flush();
        Close();
        ReleaseResources();
        if(root) Object.Destroy(root);
        if(buttonImage) Object.Destroy(buttonImage);
    }
}
