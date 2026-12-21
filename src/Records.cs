using System;
using System.Linq;

namespace BigWatch;

internal sealed partial class WatchPanel
{
    int weeks,dayIndex=6;

    void Records()
    {
        if(History==null)
        {
            Label(T("暂无运动记录","暫無運動紀錄","No history yet"),W/2,H/2,22,500);
            return;
        }
        bool host=History.HasSlot;
        bool local=!host || !Draft.PerSave;
        var journal=History.View(!local);
        void Change(bool perSave) { Draft.PerSave=perSave; weeks=0; dayIndex=6; }
        Button(T("本机累计","本機累計","All rooms"),31,107,126,44,()=>Change(false),local);
        if(host) Button(T("当前存档","目前存檔","This save"),169,107,126,44,()=>Change(true),!local);
        else Label(T("当前存档不可用","目前存檔無法使用","Save unavailable"),232,129,15,132,Muted);
        Button(T("回到今天","回到今天","Today"),307,107,126,44,()=>{weeks=0; dayIndex=6;});
        var today=History.Day;
        int maxWeeks=journal.Days.Count==0 ? 0 : Math.Max(0,(today-Journal.Date(journal.Days.Keys.Min())).Days/7);
        weeks=Math.Clamp(weeks,0,maxWeeks);
        var first=today.AddDays(-6-7*weeks);
        var date=first.AddDays(dayIndex);
        var v=journal.On(date);
        Stroke(44,165,372,1,Rule);
        if(weeks<maxWeeks) Button("‹",35,176,54,36,()=>weeks++,true);
        if(weeks>0) Button("›",370,176,54,36,()=>weeks--,true);
        Serif($"{date:yyyy-MM-dd}  ·  {text.Steps}",230,194,21,276);
        long top=1;
        for(int i=0;i<7;i++) top=Math.Max(top,journal.On(first.AddDays(i)).Steps);
        for(int i=0;i<7;i++)
        {
            int day=i,x=68+54*i;
            var when=first.AddDays(day);
            var count=journal.On(when).Steps;
            bool selected=dayIndex==i;
            int h=(int)Math.Round(count*80.0/top);
            Label(count.ToString(),x,242,15,51,selected ? Accent : Ink,true);
            Stroke(x-11,340-Math.Max(4,h),22,Math.Max(4,h),selected ? Accent : 0x589786u);
            Label($"{when:MM/dd}",x,360,14,51,selected ? Accent : Muted,true);
            if(selected) Blot(x,379,5,Accent);
            areas.Add(new(x-26,221,52,165,_=>dayIndex=day));
        }
        string[] labels={v.Estimated ? text.EstimatedSteps : text.Steps,text.Active,text.Distance,
            text.Ascent,text.Energy,text.Cadence};
        string[] numbers={v.Steps.ToString(),$"{(int)v.Seconds/3600:00}:{(int)v.Seconds%3600/60:00}:{(int)v.Seconds%60:00}",
            v.Meters>=1000 ? $"{v.Meters/1000:F2} km" : $"{v.Meters:F1} m",
            $"{v.Climb:F1}",$"{v.Kcal:F1}",v.Seconds>=5 ? $"{v.Steps*60/v.Seconds:F0}" : "—"};
        Stroke(44,398,372,1,Rule);
        for(int i=0;i<6;i++)
        {
            int x=98+i%3*132,y=410+i/3*87;
            Label(labels[i],x,y+25,16,127,Muted);
            Serif(numbers[i],x,y+56,23,125,Ink,true);
        }
        var life=journal.Lifetime;
        Serif(T("长期成就","長期成就","Achievements"),590,131,24,203);
        Label($"{journal.Awards.Count} / {Journal.Badges.Length}",979,131,21,120,Accent,true);
        string summary=$"{journal.Days.Count} "+T("天","天","days")+$"    ·    {life.Steps:N0} "+T("步","步","steps")+
            $"    ·    {life.Meters/1000:F2} km    ·    {life.Kcal:F0} kcal";
        Label(summary,758,170,16,536,Muted);
        string[] goals={
            T("走满 100 步","走滿 100 步","Walk 100 steps"),
            T("徒步 10 公里","健行 10 公里","Walk 10 km"),
            T("爬升 100 米","爬升 100 公尺","Climb 100 m"),
            T("活动 1 小时","活動 1 小時","Move for an hour"),
            T("运动 7 天","運動 7 天","Be active on 7 days"),
            T("马拉松 · 42.195 公里","馬拉松 · 42.195 公里","Marathon · 42.195 km")
        };
        for(int i=0;i<goals.Length;i++)
        {
            int y=202+i*67;
            bool earned=journal.Awards.TryGetValue(Journal.Badges[i],out int dateKey);
            double progress=Math.Min(1,journal.Progress(i)/Journal.Targets[i]);
            uint color=earned ? Accent : 0x245c78u;
            Blot(515,y+28,16,earned ? Accent : Slip);
            Label(earned ? "✓" : (i+1).ToString(),515,y+28,18,31,earned ? PaperWhite : Muted,true);
            Label(goals[i],689,y+22,18,263,Ink);
            string status=earned ? $"{Journal.Date(dateKey):yyyy-MM-dd}" : $"{Math.Floor(progress*100)}%";
            Label(status,956,y+22,16,142,color,true);
            Stroke(550,y+43,476,4,Rule);
            Stroke(550,y+43,(int)(476*progress),4,color);
        }
        string note=host ? T("切换范围只影响显示，两种进度分别保留。","切換範圍只影響顯示，兩種進度分別保留。",
            "Both histories are saved. Switching only changes the view.") :
            T("未识别到房主存档，当前只记录本机进度。","未辨識到房主存檔，目前只記錄本機進度。",
            "No host save detected. Only local totals are being recorded.");
        if(History.StorageError) note=T("历史文件读写失败，请查看日志。","歷史檔案讀寫失敗，請查看記錄。",
            "Could not read or save history. Check the log.");
        Label(note,230,610,15,390,History.StorageError ? Rust : Muted);
    }
}
