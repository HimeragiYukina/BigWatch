using System;
using BepInEx;
using System.IO;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using UnityEngine;

namespace BigWatch;

[BepInPlugin("io.github.himeragiyukina.bigwatch", "BigWatch", "0.4.11")]
public sealed class Plugin : BasePlugin
{
    static Plugin plugin;
    readonly Harmony hooks = new("io.github.himeragiyukina.bigwatch");
    Preferences prefs;
    WatchMenu menu;
    FirstRaise boot=new();
    Daily daily;
    Activity stats = new();
    Wrist wrist;
    bool failed;
    bool inspecting;
    bool menuFailed;
    double nextSlotCheck;

    internal static void TraceMenu(string line) => plugin.Log.LogInfo(line);

    internal static void TraceInput(string state,PlayerCharacter p) =>
        plugin.Log.LogInfo($"Shortcut {state} | playerMenu={p.menu?.localHasMenuOpen} controlsMenu={ControlsManager.menuModeActive} " +
            $"headPaused={p.head?.bypassUpdate} cursor={Cursor.lockState} visible={Cursor.visible}");

    public override void Load()
    {
        plugin = this;
        prefs=new Preferences(Config);
        try { WatchModel.Icon=AppIcon.Load(Paths.ExecutablePath); }
        catch(Exception e) { Log.LogWarning("App icon unavailable: "+e.Message); }
        WatchModel.PrepareBoot();
        daily=new Daily(Path.Combine(Paths.ConfigPath,"BigWatch","history.json"),DateTime.Now,
            msg=>Log.LogWarning("History: "+msg));
        stats.Today=daily;
        hooks.PatchAll(typeof(Plugin));
        Log.LogInfo($"BigWatch ready | raise={prefs.Raise} | settings={prefs.Settings} | app icon={WatchModel.Icon!=null}");
        if (Environment.GetEnvironmentVariable("BIGWATCH_SMOKE") == "1")
        {
            Log.LogInfo($"Keyboard mapping check | mute action={RewiredConsts.Action.mute}");
            using var model = new WatchModel(0);
            model.VerifyReady(stats,prefs.Current.Slots,true);
            model.VerifyBoot();
            var slots=new Options().Slots;
            model.VerifyReady(stats,slots);
            model.VerifyDisplay();
            model.VerifyCrown(stats,slots);
            foreach(var language in Enum.GetValues<LocalizationLanguage>())
            {
                var expected=language switch
                {
                    LocalizationLanguage.SimplifiedChinese => "步数",
                    LocalizationLanguage.TraditionalChinese => "步數",
                    _ => "Steps"
                };
                if(WatchModel.Language(language).Steps!=expected)
                    throw new InvalidOperationException($"Wrong dial language for {language}");
            }
            Log.LogInfo($"Dial language checks passed: {Enum.GetValues<LocalizationLanguage>().Length} game languages");
            model.Display(false,stats,slots);
            WatchMenu.Verify(prefs);
            Log.LogInfo($"BigWatch smoke OK | boot + crown + 5 pages + settings + history | scroll={Input.mouseScrollDelta.y} | shader={model.ShaderName} | key={Input.GetKey(prefs.Raise)}");
        }
    }

    public override bool Unload()
    {
        hooks.UnpatchSelf();
        menu?.Dispose();
        Reset();
        return true;
    }

    void Reset()
    {
        inspecting=false;
        daily?.Save();
        wrist?.Dispose();
        wrist = null;
        stats = new Activity { Today=daily };
    }

    [HarmonyPatch(typeof(WorldManager), "OnDestroy"), HarmonyPrefix]
    static void LeftWorld()
    {
        plugin.menu?.Dispose();
        plugin.menu=null;
        plugin.menuFailed=false;
        plugin.boot=new FirstRaise();
        plugin.daily.BindSlot(null);
        plugin.nextSlotCheck=0;
        plugin.Reset();
    }

    [HarmonyPatch(typeof(WorldMenuManager), "Update"), HarmonyPostfix]
    static void Settings(WorldMenuManager __instance)
    {
        if(plugin.menuFailed) return;
        try
        {
            plugin.menu ??= new WatchMenu(plugin.prefs);
            plugin.menu.Tick(__instance,plugin.stats);
        }
        catch(Exception e)
        {
            plugin.menuFailed=true;
            plugin.Log.LogError("Watch settings disabled for this room: "+e);
            plugin.menu?.Dispose();
            plugin.menu=null;
        }
    }

    [HarmonyPatch(typeof(PlayerCharacter), "OnDisable"), HarmonyPrefix]
    static void Disabled(PlayerCharacter __instance)
    {
        if (plugin.wrist?.Owner == __instance.Pointer) plugin.Reset();
    }

    // Return the previous frame's visual transforms before the game computes the next pose.
    [HarmonyPatch(typeof(PlayerCharacter), "Update"), HarmonyPrefix]
    static void Restore(PlayerCharacter __instance)
    {
        if (plugin.wrist?.Owner == __instance.Pointer) plugin.wrist.Restore();
    }

    [HarmonyPatch(typeof(PlayerCharacter), "LateUpdate"), HarmonyPostfix]
    static void Draw(PlayerCharacter __instance)
    {
        if (plugin.failed) return;
        try { plugin.Frame(__instance); }
        catch (Exception ex)
        {
            plugin.failed = true;
            LogFailure(ex);
        }
    }

    static void LogFailure(Exception ex)
    {
        plugin.Log.LogError("Watch disabled for this launch: " + ex);
        plugin.Reset();
    }

    void Frame(PlayerCharacter p)
    {
        if (p != WorldManager.localPlayerCharacter) return;
        menu?.LateInput();
        var arm = p.arms?.localLeftArmSpline;
        if (!arm || !arm.startTransform || !arm.endTransform || !arm.handleTransform || !p.cameraTransform)
        {
            Reset();
            return;
        }
        if (wrist == null || wrist.Owner != p.Pointer || wrist.Arm != arm)
        {
            Reset();
            Log.LogInfo($"Local arm: {arm.handleTransform.name} -> {arm.endTransform.name}, thickness {arm.armThickness}");
            wrist = new Wrist(p.Pointer, arm);
        }
        var playerMenu = p.menu;
        var gesture = p.gestures;
        bool blocked = !Application.isFocused || Time.timeScale <= 0 || !arm.isActiveAndEnabled ||
            menu?.Editing==true || p.misc?.isEditingSign==true ||
            (playerMenu != null && (playerMenu.localHasMenuOpen || playerMenu.localApplicationHasNoFocus || playerMenu.localHasSteamOverlay)) ||
            p.texter?.isLocalPlayerTextChatting == true || p.hands?.isHoldingSomething == true ||
            (gesture != null && (gesture.leftArmPointing || gesture.leftArmWavingState.isActive ||
                                 gesture.sharedArmWavingState.isActive));
        var options=prefs.Current;
        stats.Weight=options.Weight;
        stats.WalkStride=options.WalkStride;
        stats.RunStride=options.RunStride;
        if(!daily.HasSlot && Time.unscaledTimeAsDouble>=nextSlotCheck)
        {
            nextSlotCheck=Time.unscaledTimeAsDouble+2;
            // A guest's SaveManager can still refer to a previously hosted world.
            try
            {
                if(p.isServer)
                {
                    daily.BindSlot(BaseManager.instance?.saveManager?.currentData?.filenameUid);
                    if(daily.HasSlot) Log.LogInfo("History | local and host save");
                }
            }
            catch(Exception e) { nextSlotCheck=double.MaxValue; Log.LogWarning("Local history only: "+e.Message); }
        }
        var before=Totals.Read(stats);
        Measure(p);
        daily.Add(DateTime.Now,Totals.Read(stats)-before);
        bool held = !blocked && (options.Toggle ? inspecting ^ Input.GetKeyDown(prefs.Raise) : Input.GetKey(prefs.Raise));
        if(held && !inspecting)
            Log.LogInfo($"Watch | steps={stats.Steps} estimate={stats.Estimated} active={stats.Seconds:F1}s distance={stats.Meters:F2}m climb={stats.Climb:F2}m");
        inspecting=held;
        bool changed=false;
        if(held && boot.Done)
        {
            for(int i=0;i<options.Slots.Length;i++)
            {
                if(!Input.GetKeyDown(KeyCode.Alpha1+i)) continue;
                options=options.Copy();
                options.Cycle(i);
                changed=true;
            }
            if(changed) prefs.Apply(options);
        }
        wrist.Tick(p.cameraTransform,blocked,held,options,stats,boot,changed);
    }

    void Measure(PlayerCharacter p)
    {
        var ground=p.ground;
        var mover=p.mover;
        if(ground==null || mover==null || !ground.isGrounded || ground.isSwimming ||
           p.sitter?.isSittingLocal==true || mover.localControlsVelocity.sqrMagnitude<.001f)
        {
            stats.Stop();
            return;
        }
        var velocity=mover.localKernalVelocityMinusPlatform;
        var feet=p.footstepSound;
        float delta=0;
        if(feet && feet.LeftFoot && feet.RightFoot)
            delta=feet.LeftFoot.position.y-feet.RightFoot.position.y;
        var platform=p.platformer?.stickyPlatform;
        var position=p.transform.position;
        float height=platform ? platform.transform.InverseTransformPoint(position).y : position.y;
        stats.Sample(Time.deltaTime,Math.Sqrt(velocity.x*velocity.x+velocity.z*velocity.z),
            height,delta,p.sprinter?.isSprinting==true,platform ? platform.GetInstanceID() : 0);
    }
}
