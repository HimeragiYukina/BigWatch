using System;
using System.Globalization;

namespace BigWatch;

internal sealed class DialText
{
    internal readonly string Font, WalkTitle, EnergyTitle, Steps, EstimatedSteps, Active, Distance,
        Ascent, Energy, Speed, Cadence, Climb, Run, Walk, ElevationGain;

    internal string Seconds => this==English ? "Seconds" : this==Traditional ? "秒數" : "秒数";

    internal string WatchSize(float scale)
    {
        string mm=(Options.CaseWidthMm*scale).ToString("0.#",CultureInfo.InvariantCulture);
        return this==English ? $"{mm} mm ({scale*100:0}%)" : $"{mm} mm（{scale*100:0}%）";
    }

    internal string InnerLabel(Metric metric,string label) => metric switch
    {
        Metric.Seconds=>this==English ? "sec" : "秒",
        Metric.Steps=>(label.StartsWith("≈") ? "≈" : "")+Steps,
        Metric.Active=>this==English ? "Active" : this==Traditional ? "活動" : "活动",
        Metric.Distance=>label.EndsWith(" km",StringComparison.Ordinal) ? "km" : "m",
        Metric.Ascent=>this==English ? "Gain m" : "爬升 m",
        Metric.Speed=>"m/s",
        Metric.Cadence=>this==English ? "spm" : "步/分",
        Metric.Energy=>"kcal",
        _=>""
    };

    DialText(string font, string walkTitle, string energyTitle,
        string steps, string estimatedSteps, string active, string distance,
        string ascent, string energy, string speed, string cadence,
        string climb, string run, string walk, string elevationGain)
    {
        (Font, WalkTitle, EnergyTitle) = (font, walkTitle, energyTitle);
        (Steps, EstimatedSteps, Active, Distance) = (steps, estimatedSteps, active, distance);
        (Ascent, Energy, Speed, Cadence) = (ascent, energy, speed, cadence);
        (Climb, Run, Walk, ElevationGain) = (climb, run, walk, elevationGain);
    }

    internal static readonly DialText English = new(
        "Segoe UI", "This walk", "Energy",
        "Steps", "Est. steps", "Active time", "Distance",
        "Gain (m)", "Est. kcal", "Speed (m/s)", "Steps/min",
        "Climb", "Run", "Walk", "Elev. gain");

    internal static readonly DialText Simplified = new(
        "Microsoft YaHei UI", "本次徒步", "能量消耗",
        "步数", "估算步数", "活动时间", "路程",
        "爬升 m", "估算 kcal", "速度 m/s", "步/分钟",
        "爬升", "跑步", "步行", "累计爬升");

    internal static readonly DialText Traditional = new(
        "Microsoft JhengHei UI", "本次健行", "熱量消耗",
        "步數", "估算步數", "活動時間", "距離",
        "爬升 m", "估算 kcal", "速度 m/s", "步/分鐘",
        "爬升", "跑步", "步行", "累計爬升");

    internal string Weekday(DateTime now) => this == English
        ? now.ToString("ddd", CultureInfo.InvariantCulture)
        : (this == Traditional ? "週" : "周") + "日一二三四五六"[(int)now.DayOfWeek];

    internal string Date(DateTime now) =>
        now.ToString(this == English ? "MMM d" : "MM/dd", CultureInfo.InvariantCulture);
}
