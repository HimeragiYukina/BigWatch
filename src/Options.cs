using System;

namespace BigWatch;

internal enum Paint { Face, Case, Band, Crown, Outer, Middle, Seconds }

internal sealed class Options
{
    // Game-world millimetres across the case, excluding the crown.
    internal const float CaseWidthMm=116;
    internal const int InnerSlot=4;
    // Keep the original materials and three activity colours as the first preset.
    internal static readonly int[][] Presets = {
        new[] { 0x06080c,0x50616a,0x173539,0x63767d,0xff426d,0xb0fa40,0x38dcff },
        new[] { 0x230f18,0xd38880,0xec6758,0xf0ac87,0xff6c78,0xffc669,0x7ee6da },
        new[] { 0x061d1b,0x7aaba5,0x4dbc99,0xc2dbcc,0x66f2bc,0xd8fa72,0x63cfff },
        new[] { 0x07152b,0x527daf,0x20579c,0x8eb3d4,0x51c6ff,0x85f2c9,0xffbe70 },
        new[] { 0xfff5df,0xc4aa85,0xe4d4ae,0xb49566,0xc32954,0x477421,0x116d95 }
    };
    internal int[] Colors = (int[])Presets[0].Clone();
    // Preserve Slot1–4 and their number keys. The centre is stored as Slot5.
    internal Metric[] Slots = { Metric.Steps, Metric.Active, Metric.Energy, Metric.Ascent, Metric.Seconds };
    internal float Scale=1, Depth=.38f, Tilt, Weight=65, WalkStride=.72f, RunStride=1.12f;
    internal int StepGoal=3000, MinuteGoal=20;
    internal bool Clock12, Reverse, Toggle, PerSave;
    internal string Raise="G", Settings="F8";

    internal Options Copy()
    {
        var result=(Options)MemberwiseClone();
        result.Colors=(int[])Colors.Clone();
        result.Slots=(Metric[])Slots.Clone();
        return result;
    }

    internal void Cycle(int i,int direction=1)
    {
        int n=(int)(i==InnerSlot ? Metric.Seconds : Metric.Off)+1;
        do { Slots[i]=(Metric)(((int)Slots[i]+direction+n)%n); }
        while(Slots[i]!=Metric.Off && Array.IndexOf(Slots,Slots[i])!=Array.LastIndexOf(Slots,Slots[i]));
    }

    internal string Time(DateTime now) => now.ToString(Clock12 ? "h:mm tt" : "HH:mm",
        System.Globalization.CultureInfo.InvariantCulture);

    internal void Normalize()
    {
        static float Bound(float value,float min,float max,float fallback) =>
            float.IsFinite(value) ? Math.Clamp(value,min,max) : fallback;
        Scale=Bound(Scale,.6f,1.6f,1);
        Depth=Bound(Depth,.28f,.65f,.38f);
        Tilt=Bound(Tilt,-30,30,0);
        Weight=Bound(Weight,1,500,65);
        WalkStride=Bound(WalkStride,.2f,2,.72f);
        RunStride=Bound(RunStride,.3f,3,1.12f);
        StepGoal=Math.Clamp(StepGoal,100,50000);
        MinuteGoal=Math.Clamp(MinuteGoal,1,720);
        for(int i=0;i<Slots.Length;i++)
        {
            var last=i==InnerSlot ? Metric.Seconds : Metric.Off;
            if((uint)Slots[i]>(uint)last) Slots[i]=last;
        }
    }
}
