using System;

namespace BigWatch;

public enum Metric { Steps, Active, Distance, Ascent, Energy, Speed, Cadence, Off, Seconds }

// A session lives as long as the local character. No raw positions are stored.
internal sealed class Activity
{
    public double Meters, Seconds, Climb, Speed, RunningMeters;
    public int Steps;
    public double Weight = 65;
    internal Daily Today;
    internal double WalkStride=.72, RunStride=1.12;
    Totals? frozenDay;
    internal Activity Snapshot(Options style) => new() {
        Weight=style?.Weight??Weight, frozenDay=Today?.View(style?.PerSave==true).On(Today.Day),
        Steps=Steps, Seconds=Seconds,
        Meters=Meters, RunningMeters=RunningMeters, Speed=Speed, Climb=Climb, Estimated=Estimated };
    public bool Estimated;
    public double Energy => Weight * (.0005 * (Meters + RunningMeters) + .009 * Climb);
    double sinceStep, stepDistance, previousFeet, floor, peak, smoothed, lastHeight;
    double pendingStrides, partialStride;
    int reference;
    int side;
    bool tracking, rising, feetSeen;

    public void Stop()
    {
        if (tracking && !feetSeen) Estimate();
        Speed = 0;
        tracking = rising = feetSeen = false;
        sinceStep = stepDistance = previousFeet = pendingStrides = 0;
        side = 0;
    }

    void Estimate()
    {
        partialStride += pendingStrides;
        pendingStrides = 0;
        int count = (int)partialStride;
        partialStride -= count;
        Steps += count;
        Estimated |= count > 0;
    }

    public void Sample(double dt, double speed, double height, double footDelta, bool running, int support=0)
    {
        if (!double.IsFinite(dt+speed+height+footDelta) || dt <= 0 || dt > .25 || speed < .12 || speed > 14)
        {
            Stop();
            return;
        }
        if (!tracking || support!=reference || Math.Abs(height-lastHeight) > .6+dt*speed)
        {
            tracking = true;
            rising = false;
            reference = support;
            floor = peak = smoothed = height;
        }
        lastHeight=height;
        double distance = speed * dt;
        Meters += distance;
        if (running) RunningMeters += distance;
        Seconds += dt;
        Speed += (speed-Speed) * (1-Math.Exp(-dt*8));

        // Hysteresis: wait for a real climb, then account for its full height.
        smoothed += (height-smoothed) * (1-Math.Exp(-dt*12));
        if (!rising)
        {
            floor = Math.Min(floor, smoothed);
            if (smoothed-floor >= .14)
            {
                Climb += smoothed-floor;
                peak = smoothed;
                rising = true;
            }
        }
        else if (smoothed > peak)
        {
            Climb += smoothed-peak;
            peak = smoothed;
        }
        else if (peak-smoothed >= .14) { rising = false; floor = smoothed; }

        // Alternate raised feet. Do not count the same half-cycle twice.
        pendingStrides += distance/(running ? RunStride : WalkStride);
        sinceStep += dt;
        stepDistance += distance;
        double filtered = previousFeet + (footDelta-previousFeet)*(1-Math.Exp(-dt*40));
        previousFeet = filtered;
        int next = filtered > .026 ? 1 : filtered < -.026 ? -1 : 0;
        if (next != 0 && next != side && sinceStep >= .14 && stepDistance >= .10)
        {
            if (side != 0) feetSeen = true;
            side = next;
            Steps++;
            sinceStep = stepDistance = pendingStrides = 0;
        }
        if (sinceStep > (feetSeen ? 1.35 : .85)) Estimate();
    }

    internal (string Label,string Value,double Fraction) Read(Metric metric, DialText text,Options overview=null,
        DateTime? clock=null)
    {
        if(metric==Metric.Seconds)
        {
            int second=(clock ?? DateTime.Now).Second;
            return (text.Seconds,second.ToString("00"),second/60d);
        }
        bool daily=overview!=null && (Today!=null || frozenDay.HasValue);
        var v=daily ? frozenDay??Today.View(overview.PerSave).On(Today.Day) : Totals.Read(this);
        double seconds=v.Seconds;
        string stepsLabel=daily ? (text==DialText.English ? "Steps today" : "今日"+text.Steps) : text.Steps;
        if(v.Estimated) stepsLabel=daily ? "≈"+stepsLabel : text.EstimatedSteps;
        string active=daily ? (text==DialText.English ? "Active today" : text==DialText.Simplified ? "今日活动" : "今日活動") : text.Active;
        return metric switch
        {
            Metric.Steps => (stepsLabel, v.Steps.ToString(), v.Steps/(double)(overview?.StepGoal??3000)),
            Metric.Active => (active, seconds < 3600 ? $"{(int)seconds/60:00}:{(int)seconds%60:00}" : $"{(int)seconds/3600}h{(int)seconds/60%60:00}", seconds/((overview?.MinuteGoal??20)*60)),
            Metric.Distance => v.Meters < 1000 ? (text.Distance+" m", $"{v.Meters:F1}", v.Meters/2000) : (text.Distance+" km", $"{v.Meters/1000:F2}", v.Meters/2000),
            Metric.Ascent => (text.Ascent, $"{v.Climb:F1}", v.Climb/50),
            Metric.Energy => (text.Energy, $"{v.Kcal:F1}", v.Kcal/100),
            Metric.Speed => (text.Speed, $"{Speed:F1}", Speed/6),
            Metric.Cadence => (text.Cadence, seconds < 5 ? "—" : $"{v.Steps*60/seconds:F0}", seconds < 5 ? 0 : v.Steps*60/seconds/180),
            _ => ("","",0)
        };
    }
}
