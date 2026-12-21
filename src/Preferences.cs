using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;

namespace BigWatch;

internal sealed class Preferences
{
    readonly ConfigFile config;
    readonly List<Action<Options>> setters=new();
    internal Options Current { get; private set; }=new();
    internal KeyCode Raise { get; private set; }
    internal KeyCode Settings { get; private set; }

    internal Preferences(ConfigFile file)
    {
        config=file;
        void Bind<T>(string section,string name,Func<Options,T> read,Action<Options,T> write,string note="")
        {
            var entry=config.Bind(section,name,read(Current),note);
            write(Current,entry.Value);
            setters.Add(o=>entry.Value=read(o));
        }
        var save=config.SaveOnConfigSet;
        config.SaveOnConfigSet=false;
        try
        {
            Bind("Watch","Raise",o=>Enum.Parse<KeyCode>(o.Raise),(o,k)=>o.Raise=k.ToString());
            Bind("Watch","Settings",o=>Enum.Parse<KeyCode>(o.Settings),(o,k)=>o.Settings=k.ToString());
            Bind("Watch","Scale",o=>o.Scale,(o,v)=>o.Scale=v);
            Bind("Watch","Depth",o=>o.Depth,(o,v)=>o.Depth=v);
            Bind("Watch","Tilt",o=>o.Tilt,(o,v)=>o.Tilt=v,"Rotation around the forearm in degrees.");
            Bind("Watch","Toggle",o=>o.Toggle,(o,v)=>o.Toggle=v);
            Bind("Watch","ReverseScroll",o=>o.Reverse,(o,v)=>o.Reverse=v);
            Bind("Activity","AvatarKg",o=>o.Weight,(o,v)=>o.Weight=v);
            Bind("Activity","StepGoal",o=>o.StepGoal,(o,v)=>o.StepGoal=v);
            Bind("Activity","MinuteGoal",o=>o.MinuteGoal,(o,v)=>o.MinuteGoal=v);
            Bind("Activity","PerSave",o=>o.PerSave,(o,v)=>o.PerSave=v,"Prefer the current host save. Guests use local history.");
            Bind("Activity","WalkStride",o=>o.WalkStride,(o,v)=>o.WalkStride=v);
            Bind("Activity","RunStride",o=>o.RunStride,(o,v)=>o.RunStride=v);
            Bind("Display","Clock12",o=>o.Clock12,(o,v)=>o.Clock12=v);
            for(int i=0;i<Current.Slots.Length;i++)
            {
                int slot=i;
                Bind("Display","Slot"+(i+1),o=>o.Slots[slot],(o,v)=>o.Slots[slot]=v,
                    slot==Options.InnerSlot ? "Inner ring and centre value." : "Seconds is available on the inner ring only.");
            }
            foreach(var part in Enum.GetValues<Paint>())
            {
                int i=(int)part;
                Bind("Colors",part.ToString(),o=>o.Colors[i].ToString("X6"),(o,v)=>{
                    if(int.TryParse(v.TrimStart('#'),System.Globalization.NumberStyles.HexNumber,null,out var rgb)
                       && rgb>=0 && rgb<=0xffffff) o.Colors[i]=rgb;
                },"RRGGBB");
            }
        }
        finally { config.SaveOnConfigSet=save; }
        Apply(Current);
    }

    internal static bool Allowed(KeyCode key) =>
        (key>=KeyCode.A && key<=KeyCode.Z && key!=KeyCode.V) ||
        (key>=KeyCode.F1 && key<=KeyCode.F12) || key==KeyCode.Mouse3 || key==KeyCode.Mouse4;

    internal void Apply(Options next)
    {
        next.Normalize();
        if(!Enum.TryParse(next.Raise,out KeyCode raise) || !Allowed(raise)) raise=KeyCode.G;
        if(!Enum.TryParse(next.Settings,out KeyCode settings) || !Allowed(settings) || settings==raise)
            settings=raise==KeyCode.F8 ? KeyCode.F9 : KeyCode.F8;
        next.Raise=raise.ToString();
        next.Settings=settings.ToString();
        var save=config.SaveOnConfigSet;
        config.SaveOnConfigSet=false;
        try
        {
            foreach(var setter in setters) setter(next);
            config.Save();
        }
        catch
        {
            foreach(var setter in setters) setter(Current);
            throw;
        }
        finally { config.SaveOnConfigSet=save; }
        Raise=raise;
        Settings=settings;
        Current=next;
    }
}
