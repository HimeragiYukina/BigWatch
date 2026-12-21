using System;
using System.Runtime.InteropServices;

namespace BigWatch;

internal sealed partial class Dial
{
    string T(string cn,string tw,string en) => text==DialText.Simplified ? cn :
        text==DialText.Traditional ? tw : en;

    void History(DialFrame frame)
    {
        var first=frame.First;
        int selected=6-frame.DaysAgo%7;
        var date=first.AddDays(selected);
        var day=frame.Week[selected];
        bool selecting=frame.Selecting;
        Span<long> steps=stackalloc long[7];
        long peak=1;
        for(int i=0;i<7;i++)
        {
            steps[i]=frame.Week[i].Steps;
            peak=Math.Max(peak,steps[i]);
        }
        for(int i=0;i<7;i++)
        {
            int h=(int)Math.Round(steps[i]*44d/peak);
            int x=27+31*i;
            uint color=i==selected ? Green : Mix(background,Blue,.56);
            Bar(x,85-Math.Max(3,h),16,Math.Max(3,h),i==selected || h>0 ? color : Line);
        }
        Bar(23,148,210,1,Line);
        Marshal.Copy(data,0,Pixels,data.Length);
        Text(T("运动历史","運動紀錄","History"),62,24,18,95,Green);
        Text($"{date:yyyy.MM.dd}",181,24,16,109,White,true);
        for(int i=0;i<7;i++)
            Text(first.AddDays(i).Day.ToString(),35+31*i,96,13,26,i==selected ? Green : Gray,true);
        Text(day.Estimated ? text.EstimatedSteps : text.Steps,62,127,16,86,Gray);
        Text($"{day.Steps:N0}",166,125,29,134,White,true);
        void Stat(string label,string value,int x,int y,uint color)
        {
            Text(label,x,y,13,103,Gray);
            Text(value,x,y+20,20,102,color,true);
        }
        Stat(text.Distance,day.Meters<1000 ? $"{day.Meters:F0} m" : $"{day.Meters/1000:F2} km",67,162,Blue);
        Stat(text.Active,day.Seconds<3600 ? $"{(int)day.Seconds/60:00}:{(int)day.Seconds%60:00}" :
            $"{(int)day.Seconds/3600}h{(int)day.Seconds/60%60:00}",188,162,Green);
        Stat(text.Ascent,$"{day.Climb:F1}",67,211,White);
        Stat(text.Energy,$"{day.Kcal:F1}",188,211,Red);
        Text(selecting ? T("滚动选日 · 中键返回","滾動選日 · 中鍵返回","Scroll days · Click to exit") :
            T("按下滚轮选日期","按下滾輪選日期","Click wheel for dates"),128,258,13,196,selecting ? Green : Gray);
    }

    void Awards(DialFrame frame)
    {
        int earned=0;
        Span<int> dates=stackalloc int[Journal.Badges.Length];
        Span<int> percent=stackalloc int[Journal.Badges.Length];
        for(int i=0;i<Journal.Badges.Length;i++)
        {
            var (date,progress)=frame.Badges[i];
            bool done=date!=0;
            dates[i]=date;
            if(done) earned++;
            percent[i]=(int)Math.Floor(100*progress);
            int y=68+i*37;
            Bar(23,y,210,4,Line);
            Bar(23,y,(int)Math.Round(210*progress),4,done ? Green : Blue);
        }
        Marshal.Copy(data,0,Pixels,data.Length);
        Text(T("长期成就","長期成就","Achievements"),89,24,18,142,Green);
        Text($"{earned} / {Journal.Badges.Length}",202,24,18,61,White,true);
        string[] names={
            T("走满 100 步","走滿 100 步","100 steps"),
            T("徒步 10 公里","健行 10 公里","Walk 10 km"),
            T("爬升 100 米","爬升 100 公尺","Climb 100 m"),
            T("活动 1 小时","活動 1 小時","Active hour"),
            T("运动 7 天","運動 7 天","7 active days"),
            T("马拉松","馬拉松","Marathon")
        };
        for(int i=0;i<names.Length;i++)
        {
            bool done=dates[i]!=0;
            int y=53+i*37;
            Text(names[i],82,y,15,121,White);
            Text(done ? $"{Journal.Date(dates[i]):yyyy.MM.dd}" : $"{percent[i]}%",
                191,y,14,87,done ? Green : Blue,true);
        }
    }
}
