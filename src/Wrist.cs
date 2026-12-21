using System;
using UnityEngine;

namespace BigWatch;

internal sealed class Wrist : IDisposable
{
    internal readonly IntPtr Owner;
    internal readonly LimbSpline Arm;
    readonly WatchModel model;
    readonly Transform elbow, hand;
    Vector3 baseElbow, baseHand;
    Quaternion baseRotation;
    bool posed,shown=true;
    float lift,lastScale=1;
    // Aggregate locally. A look at the watch produces one summary on release
    // and one short sample of lowered frames, never per-frame log traffic.
    struct Sample
    {
        internal int Frames,Uploads;
        internal long Start,Total,Peak,Worker,Upload,Bytes;
    }
    Sample sample;
    bool measuring;
    int lowered;

    internal Wrist(IntPtr owner, LimbSpline arm)
    {
        Owner = owner;
        Arm = arm;
        elbow = arm.handleTransform;
        hand = arm.endTransform;
        model = new WatchModel(arm.meshRenderer ? arm.meshRenderer.gameObject.layer : arm.gameObject.layer);
    }

    internal void Restore()
    {
        if (!posed) return;
        posed = false;
        if (elbow) elbow.localPosition = baseElbow;
        if (hand)
        {
            hand.localPosition = baseHand;
            hand.localRotation = baseRotation;
        }
    }

    internal void Tick(Transform camera, bool blocked, bool held, Options options,
        Activity stats, FirstRaise boot, bool changed)
    {
        if(!measuring && !held && lowered==0)
        {
            UpdatePose(camera,blocked,held,options,stats,boot,changed);
            return;
        }
        bool startLook=held && !measuring;
        if(startLook)
        {
            measuring=true;
            lowered=0;
        }
        long start=MenuTiming.Now;
        if(startLook || sample.Frames==0)
            sample=new Sample { Start=start,Uploads=model.Uploads,Worker=model.WorkerTicks,Upload=model.UploadTicks };
        long allocated=GC.GetAllocatedBytesForCurrentThread();
        UpdatePose(camera,blocked,held,options,stats,boot,changed);
        long elapsed=MenuTiming.Now-start;
        sample.Bytes+=GC.GetAllocatedBytesForCurrentThread()-allocated;
        sample.Frames++;
        sample.Total+=elapsed;
        sample.Peak=Math.Max(sample.Peak,elapsed);
        if(measuring ? held || lift>0 : --lowered>0) return;
        static double Ms(long ticks) => ticks*1000d/System.Diagnostics.Stopwatch.Frequency;
        Plugin.TraceMenu(FormattableString.Invariant(
            $"WristTiming state={(measuring ? "raised" : "lowered")} frames={sample.Frames} spanMs={Ms(MenuTiming.Now-sample.Start):F2} avgMs={Ms(sample.Total)/sample.Frames:F4} peakMs={Ms(sample.Peak):F3} uploads={model.Uploads-sample.Uploads} uploadMs={Ms(model.UploadTicks-sample.Upload):F2} workerMs={Ms(model.WorkerTicks-sample.Worker):F2} bytesPerFrame={sample.Bytes/sample.Frames}"));
        sample=default;
        if(measuring) lowered=240;
        measuring=false;
    }

    void UpdatePose(Transform camera, bool blocked, bool held, Options options,
        Activity stats, FirstRaise boot, bool changed)
    {
        float scale=options.Scale, depth=options.Depth;
        bool visible = Arm.isActiveAndEnabled && (!Arm.meshRenderer || Arm.meshRenderer.enabled);
        if(visible!=shown) model.Root.SetActive(shown=visible);
        float dt=Time.unscaledDeltaTime;
        lift = blocked || !visible ? 0 : Mathf.MoveTowards(lift,held ? 1 : 0,dt/(held ? .35f : .24f));
        if(!visible)
        {
            if(!boot.Done) boot.Show(false,0,false);
            model.Display(false,stats,options.Slots);
            return;
        }
        float t = lift * lift * (3 - 2 * lift);
        if (t > 0)
        {
            baseElbow = elbow.localPosition;
            baseHand = hand.localPosition;
            baseRotation = hand.localRotation;
            posed = true;
            // Only affect the local first-person spline. Its handle is a curve control point.
            Vector3 target = camera.position + camera.forward * depth - camera.up * .055f;
            Vector3 axis = (camera.right + camera.up * .045f).normalized;
            Vector3 goal = target + axis * (.126f * scale);
            Vector3 bend = target - axis * .32f - camera.up * .035f;
            Vector3 oldAxis = hand.position - elbow.position;
            Quaternion rotation = hand.rotation;
            elbow.position = Vector3.Lerp(elbow.position, bend, t);
            hand.position = Vector3.Lerp(hand.position, goal, t);
            if (oldAxis.sqrMagnitude > .00001f)
                hand.rotation = Quaternion.FromToRotation(oldAxis, hand.position - elbow.position) * rotation;
            Arm.Refresh();
        }

        // Follow the curve near the hand instead of anchoring to the third-person skeleton.
        Vector3 a = Arm.startTransform.position, b = elbow.position, c = hand.position;
        float u = Mathf.Clamp(1 - .136f * scale / Mathf.Max(.001f, 2 * Vector3.Distance(b, c)), .60f, .98f);
        Vector3 ab = Vector3.Lerp(a, b, u), bc = Vector3.Lerp(b, c, u);
        Vector3 x = (bc - ab).normalized;
        Vector3 y = Vector3.Cross(camera.forward, x).normalized;
        if (y.sqrMagnitude < .001f) y = Vector3.ProjectOnPlane(camera.up, x).normalized;
        if (x.sqrMagnitude < .001f) { model.Root.SetActive(shown=false); return; }
        var root=model.Root.transform;
        root.SetPositionAndRotation(Vector3.Lerp(ab, bc, u),
            Quaternion.LookRotation(Vector3.Cross(x, y), y)*Quaternion.Euler(options.Tilt,0,0));
        if(scale!=lastScale) root.localScale=Vector3.one*(lastScale=scale);
        bool awake=t>.15f;
        bool splash=!boot.Done && boot.Show(held && awake,Time.realtimeSinceStartupAsDouble,
            held && awake && (int)WatchModel.CurrentLanguage>0);
        model.Style(options);
        model.Turn(held && !splash ? Input.mouseScrollDelta.y*(options.Reverse ? -1 : 1) : 0,
            changed,dt,held && awake && !splash && Input.GetMouseButtonDown(2),stats.Today);
        model.Display(awake,stats,options.Slots,changed,splash,splash ? boot.Brightness : 1,held);
    }

    public void Dispose()
    {
        Restore();
        model.Dispose();
    }
}
