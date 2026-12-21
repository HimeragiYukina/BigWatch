using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace BigWatch;

internal readonly record struct Totals(long Steps,double Seconds,double Meters,double Climb,double Kcal,bool Estimated)
{
    internal static Totals Read(Activity a) => new(a.Steps,a.Seconds,a.Meters,a.Climb,a.Energy,a.Estimated);
    public static Totals operator -(Totals a,Totals b) => new(a.Steps-b.Steps,a.Seconds-b.Seconds,
        a.Meters-b.Meters,a.Climb-b.Climb,a.Kcal-b.Kcal,a.Estimated);
    public static Totals operator +(Totals a,Totals b) => new(a.Steps+b.Steps,a.Seconds+b.Seconds,
        a.Meters+b.Meters,a.Climb+b.Climb,a.Kcal+b.Kcal,a.Estimated || b.Estimated);
    internal bool Valid => Steps>=0 && Seconds>=0 && Meters>=0 && Climb>=0 && Kcal>=0 &&
        double.IsFinite(Seconds+Meters+Climb+Kcal);
}

// Only these two dictionaries are persisted. Lifetime totals are reconstructed on load.
internal sealed class Journal
{
    public Dictionary<int,Totals> Days { get; set; }=new();
    public Dictionary<string,int> Awards { get; set; }=new();
    internal Totals Lifetime;
    internal static readonly string[] Badges={"first100","walk10k","gain100","activeHour","sevenDays","marathon"};
    internal static readonly double[] Targets={100,10000,100,3600,7,42195};
    internal double Progress(int id) => id switch
    {
        0=>Lifetime.Steps, 2=>Lifetime.Climb, 3=>Lifetime.Seconds, 4=>Days.Count, _=>Lifetime.Meters
    };
    internal static int Key(DateTime date) => date.Year*10000+date.Month*100+date.Day;
    internal static DateTime Date(int key) => new(key/10000,(key/100)%100,key%100);
    internal Totals On(DateTime date) => Days.GetValueOrDefault(Key(date));

    internal bool Add(int day,Totals delta)
    {
        Days[day]=Days.GetValueOrDefault(day)+delta;
        Lifetime+=delta;
        bool unlocked=false;
        for(int i=0;i<Badges.Length;i++)
            if(Progress(i)>=Targets[i]) unlocked |= Awards.TryAdd(Badges[i],day);
        return unlocked;
    }

    internal void Restore()
    {
        Lifetime=default;
        foreach(var (day,value) in Days)
        {
            Date(day);
            if(!value.Valid) throw new InvalidDataException("Invalid activity totals");
            Lifetime+=value;
        }
        foreach(int date in Awards.Values) Date(date);
    }

    internal Journal Snapshot() => new() { Days=new(Days), Awards=new(Awards) };
}

internal sealed class Daily
{
    sealed class Archive
    {
        public int Version { get; set; }
        public Dictionary<string,Journal> Profiles { get; set; }
    }

    readonly string path;
    readonly Action<string> warn;
    Dictionary<string,Journal> profiles=new();
    readonly Journal global;
    Journal slot;
    internal DateTime Day { get; private set; }
    internal long Revision { get; private set; }
    internal bool HasSlot=>slot!=null;
    internal bool StorageError { get; private set; }
    internal Journal View(bool perSave) => perSave && HasSlot ? slot : global;
    double unsaved;
    bool dirty,recovered,readOnly;
    Task write;

    internal Daily(string path,DateTime date,Action<string> warn)
    {
        this.path=path;
        this.warn=warn;
        Day=date.Date;
        if(File.Exists(path) || File.Exists(path+".bak"))
        {
            if(!Load(path))
            {
                recovered=Load(path+".bak");
                readOnly=StorageError=!recovered;
                warn(recovered ? "Recovered history from backup" : "History unreadable, preserving original files");
            }
        }
        global=Get("local");
    }

    bool Load(string file)
    {
        try
        {
            var archive=JsonSerializer.Deserialize<Archive>(File.ReadAllBytes(file));
            if(archive?.Version!=1 || !archive.Profiles.ContainsKey("local")) return false;
            foreach(var journal in archive.Profiles.Values) journal.Restore();
            profiles=archive.Profiles;
            return true;
        }
        catch(Exception e) { warn(e.Message); return false; }
    }

    Journal Get(string key)
    {
        if(!profiles.TryGetValue(key,out var value)) profiles.Add(key,value=new Journal());
        return value;
    }

    internal void BindSlot(string uid)
    {
        Revision++;
        slot=string.IsNullOrWhiteSpace(uid) ? null :
            Get("save-"+Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(uid))));
    }

    // A delta is consumed once by each independent view. Switching the displayed scope
    // never copies totals between profiles. Guests contribute only to the local history.
    internal void Add(DateTime now,Totals delta)
    {
        if(Day!=now.Date) Revision++;
        Day=now.Date;
        if(!delta.Valid || (delta.Steps==0 && delta.Seconds==0)) return;
        Revision++;
        int key=Journal.Key(Day);
        bool unlocked=global.Add(key,delta);
        if(slot!=null) unlocked |= slot.Add(key,delta);
        dirty=true;
        unsaved+=delta.Seconds;
        if(unlocked || unsaved>=30) Save(false);
    }

    // The worker only touches copies of managed values. Never access Unity objects off-thread.
    void FinishWrite()
    {
        try { write.GetAwaiter().GetResult(); recovered=false; StorageError=false; }
        catch(Exception e) { warn(e.Message); StorageError=dirty=true; }
        write=null;
    }

    internal void Save(bool flush=true)
    {
        if(readOnly) return;
        if(write!=null)
        {
            if(!flush && !write.IsCompleted) return;
            FinishWrite();
        }
        if(!dirty) return;
        dirty=false;
        unsaved=0;
        var copy=new Archive { Version=1, Profiles=new() };
        foreach(var (key,journal) in profiles) copy.Profiles.Add(key,journal.Snapshot());
        bool keepBackup=recovered;
        write=Task.Run(()=>{
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path+".tmp",JsonSerializer.SerializeToUtf8Bytes(copy));
            if(File.Exists(path)) File.Replace(path+".tmp",path,keepBackup ? path+".corrupt" : path+".bak");
            else File.Move(path+".tmp",path);
        });
        if(flush) FinishWrite();
    }
}
