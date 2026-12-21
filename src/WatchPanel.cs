using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace BigWatch;

// The game ships no single UI font covering all three scripts. Use the dial's Windows font
// renderer for the menu as well. Rebuild the hit regions and pixels only after an edit.
internal sealed partial class WatchPanel : BitmapSurface
{
    internal const int W=1080,H=694, Left=34, Top=127, Side=392;
    internal const int EntryW=432,EntryH=264,GuideSplit=62;
    internal const int TabW=296,TabH=44,TabX=(EntryW-TabW)/2,TabY=8;
    const int X=485, Span=546;
    internal Options Draft;
    internal int Tab, Capture;
    internal bool InvalidKey, Apply, Cancel;
    internal float Yaw=24;
    internal Daily History;
    int part;
    internal readonly record struct Glyph(string Value,int X,int Y,int Size,int Width,uint Color,
        bool Numeric,string Font,int Weight);
    internal readonly record struct Mark(int X,int Y,int Width,int Height,uint Color,bool Round);
    // A page contains values only. No delegates, draft arrays or journal objects
    // cross the thread boundary. The exact same description is the cache key.
    internal sealed class PagePlan
    {
        internal readonly int Tab;
        internal readonly DialText Language;
        internal readonly Mark[] Shapes;
        internal readonly Glyph[] Labels;
        internal PagePlan(int tab,DialText language,Mark[] shapes,Glyph[] labels)
            =>(Tab,Language,Shapes,Labels)=(tab,language,shapes,labels);

        internal bool Matches(PagePlan other) => other!=null && Tab==other.Tab && Language==other.Language &&
            Shapes.AsSpan().SequenceEqual(other.Shapes) && Labels.AsSpan().SequenceEqual(other.Labels);
    }
    readonly List<Mark> shapes=new();
    readonly List<Glyph> labels=new();
    readonly List<Area> areas=new();
    readonly record struct Area(int X,int Y,int Width,int Height,Action<float> Edit,bool Drag=false);
    Area? dragging;
    int lastX;
    internal bool Rotating=>dragging is Area a && a.Width==Side;
    internal (int X,int Y,int Width) Hover(int x,int y)
    {
        foreach(var a in areas)
        {
            if(a.Drag || x<a.X || x>=a.X+a.Width || y<a.Y || y>=a.Y+a.Height) continue;
            int w=Math.Min(48,a.Width/2);
            return (a.X+(a.Width-w)/2,a.Y+a.Height,w);
        }
        return default;
    }

    // Keep input and layout in logical units. Glyphs and vector edges are rasterized
    // at a higher density than the final canvas to preserve strokes on scaled displays.
    internal int PixelWidth=>width;
    internal int PixelHeight=>height;
    internal int ByteCount=>width*height*4;
    internal WatchPanel(bool button=false,int density=2,bool layoutOnly=false) :
        base((button ? EntryW : W)*density,(button ? EntryH : H)*density,density,!layoutOnly,scratch:button) {}

    internal bool Pointer(int x,int y,bool down,bool held)
    {
        if(!held && !down)
        {
            bool refresh=Rotating;
            dragging=null;
            return refresh;
        }
        if(down)
        {
            dragging=null;
            foreach(var area in areas)
            {
                if(x<area.X || y<area.Y || x>=area.X+area.Width || y>=area.Y+area.Height) continue;
                Capture=0;
                InvalidKey=false;
                if(area.Drag) { dragging=area; lastX=x; }
                area.Edit(Math.Clamp((x-area.X)/(float)(area.Width-1),0,1));
                return true;
            }
        }
        else if(held && dragging is Area a && x!=lastX)
        {
            lastX=x;
            a.Edit(Math.Clamp((x-a.X)/(float)(a.Width-1),0,1));
            return true;
        }
        return false;
    }

    string T(string cn,string tw,string en) => text==DialText.Simplified ? cn :
        text==DialText.Traditional ? tw : en;

    void Label(string s,int x,int y,int size,int w,uint color=Ink,bool number=false)
        =>labels.Add(new(s,x,y,size,w,color,number,null,number ? 600 : 500));

    void Blot(int x,int y,int radius,uint color) => shapes.Add(new(x,y,radius,0,color,true));
    void Stroke(int x,int y,int w,int h,uint color) => shapes.Add(new(x,y,w,h,color,false));

    void Button(string title,int x,int y,int w,int h,Action action,bool selected=false,bool primary=false)
    {
        int cx=x+w/2,cy=y+h/2;
        if(primary) Stroke(x+5,y+3,w-10,h-6,Accent);
        if(w<62)
            Label(title,cx,cy-1,29,w-4,Ink,true);
        else
        {
            if(selected && !primary) Stroke(cx-Math.Min(37,w/4),cy+15,Math.Min(74,w/2),2,Accent);
            Serif(title,cx,cy,primary ? 23 : 20,w-12,primary ? PaperWhite : selected ? Accent : Ink);
        }
        areas.Add(new(x,y,w,h,_=>action()));
    }

    void Finish(ReadOnlySpan<Glyph> captions,int[] output=null)
    {
        Marshal.Copy(data,0,Pixels,data.Length);
        foreach(var g in captions) Text(g.Value,g.X,g.Y,g.Size,g.Width,g.Color,g.Numeric,g.Font,g.Weight);
        Flush(opacity,output);
    }

    string KeyName(string key) => key switch
    {
        "Mouse3"=>T("侧键 1","側鍵 1","Side 1"),
        "Mouse4"=>T("侧键 2","側鍵 2","Side 2"),
        _=>key
    };

    string SlotName(int slot,bool shortName=false) => slot switch
    {
        0=>T("外圈","外圈",shortName ? "Outer" : "Outer ring"),
        1=>T("中圈","中圈",shortName ? "Middle" : "Middle ring"),
        2=>T("左下","左下",shortName ? "Lower L" : "Bottom left"),
        3=>T("右下","右下",shortName ? "Lower R" : "Bottom right"),
        Options.InnerSlot=>T("内圈","內圈",shortName ? "Inner" : "Inner ring"),
        _=>throw new ArgumentOutOfRangeException(nameof(slot))
    };

    internal static bool OnSettingsTab(float x,float y) =>
        x>=TabX && x<TabX+TabW && y>=TabY && y<TabY+TabH;

    // The 660-unit pause sheet sits to the left of the native controls. Tuck the
    // card into its blank bottom margin, scaling down if there is less room.
    internal static (float X,float Y,float Scale) EntryPlacement(int w,int h,
        float x=0,float bottom=0,float sheetWidth=0)
    {
        float s=sheetWidth/495f;
        if(s<=0 || x<0 || x>=w || bottom<=0 || bottom>=h)
        {
            s=Math.Min(w/1440f,h/810f);
            x=w*.5f-361*s;
            bottom=h*.5f+87*s;
        }
        float y=Math.Max(0,bottom-31*s);
        s=Math.Min(s,Math.Min((w-x)/EntryW,(h-y)/EntryH));
        return (x,y,s);
    }

    // Flush leaves a complete RGBA copy in data. The bitmap and device context
    // can be released on the rendering thread before Unity uses that copy.
    internal static int[] RenderEntry(DialText language,Options controls)
    {
        using var sheet=new WatchPanel(true,3);
        sheet.Entry(language,controls);
        return sheet.data;
    }

    internal void Entry(DialText language,Options controls)
    {
        text=language;
        Stationery(true);
        // Match the pause screen's serif menu and compact sans-serif controls.
        // Use installed fonts only, with a system fallback for each language.
        string titleFace=text==DialText.English ? PreferFont("Noto Serif","Georgia") :
            PreferFont("Noto Serif SC SemiBold","Noto Serif SC");
        string bodyFace=PreferFont(text==DialText.English ? "Noto Sans" : "Noto Sans SC Medium",text.Font);
        if(text==DialText.Traditional)
        {
            titleFace=PreferFont("Noto Serif TC SemiBold",titleFace);
            bodyFace=PreferFont("Noto Sans TC Medium",bodyFace);
        }
        const uint guideInk=0x0c1b18;
        const int bodySize=15;
        int bodyWeight=bodyFace==text.Font ? 600 : 500;
        int titleY=TabY+TabH/2;
        MouseLeft(TabX+23,titleY);
        string title=T("Big Watch 设置","Big Watch 設定","Big Watch Settings");
        labels.Add(new(title,EntryW/2,titleY,20,TabW-76,PaperWhite,false,titleFace,600));
        Label("›",TabX+TabW-22,titleY-2,28,25,PaperWhite,true);

        void Keycap(string name,int x,int y,bool centered=false)
        {
            bool latin=text==DialText.English || name[0]<128;
            string face=latin ? "Arial" : bodyFace;
            int weight=latin ? 700 : bodyWeight;
            const int size=12,max=70,pad=3;
            int w=Math.Max(16,MeasureText(name,size,max,face,weight)+2*pad);
            w+=w%2;
            int cx=centered ? x : x-w/2;
            PaintStroke(cx-w/2,y-8,w,16,guideInk);
            labels.Add(new(name,cx,y,size,w-2*pad,PaperWhite,false,face,weight));
        }

        void Caption(string value,int x,int y,int max) =>
            labels.Add(new(value,x,y,bodySize,max,guideInk,false,bodyFace,bodyWeight));

        // Align the inside edges so that a short key stays next to its action.
        void Hint(int end,int y,string key,string action,int max)
        {
            Keycap(key,end,y);
            int w=MeasureText(action,bodySize,max,bodyFace,bodyWeight);
            Caption(action,end+16+w/2,y,max);
        }
        const int left=96,right=294;
        Hint(left,94,KeyName(controls.Settings),T("打开设置","開啟設定","Open settings"),108);
        Hint(right,94,KeyName(controls.Raise),controls.Toggle ? T("切换抬腕","切換抬腕","Toggle wrist") :
            T("按住抬腕","按住抬腕","Hold to raise"),102);
        string wheel=T("滚轮","滾輪","Wheel");
        string previous=T("上一页","上一頁","Previous page");
        string next=T("下一页","下一頁","Next page");
        Hint(left,126,wheel+" ↑",controls.Reverse ? next : previous,108);
        Hint(right,126,wheel+" ↓",controls.Reverse ? previous : next,102);
        Hint(left,158,T("中键","中鍵","Middle"),T("在历史页按下后滚动选日期，再按返回",
            "在紀錄頁按下後捲動選日期，再按返回",
            "History · Click, scroll to a day, click again"),296);
        PaintStroke(24,182,384,1,Rule);

        Caption(T("切换指标","切換指標","Cycle stats"),63,215,79);
        for(int slot=0;slot<controls.Slots.Length;slot++)
        {
            int x=136+61*slot;
            Keycap((slot+1).ToString(),x,203,true);
            Caption(SlotName(slot,true),x,230,57);
        }
        Finish(CollectionsMarshal.AsSpan(labels));
        labels.Clear();
    }

    internal void Draw(DialText language) => Render(Plan(language),null);

    internal void Render(PagePlan page,int[] output)
    {
        // Reuse the destination for the pre-GDI pass as well. It has already
        // been removed from the cache and isn't being uploaded by Unity.
        data=output??data??new int[width*height];
        text=page.Language;
        Stationery();
        foreach(var m in page.Shapes)
        {
            if(m.Round) PaintBlot(m.X,m.Y,m.Width,m.Color);
            else PaintStroke(m.X,m.Y,m.Width,m.Height,m.Color);
        }
        Finish(page.Labels,output);
    }

    internal PagePlan Plan(DialText language)
    {
        text=language;
        areas.Clear();
        labels.Clear();
        shapes.Clear();
        string[] names={ T("外观","外觀","Look"),T("表盘","錶面","Dial"),T("佩戴","佩戴","Fit"),
            T("运动","運動","Activity"),T("操作","操作","Controls"),T("记录","紀錄","History") };
        for(int i=0;i<names.Length;i++)
        {
            int tab=i;
            const int w=92;
            int x=482+i*w;
            int cx=x+w/2;
            if(i==Tab)
            {
                Blot(x+5,64,5,Accent);
                Stroke(cx-20,82,43,3,Accent);
            }
            Serif(names[i],cx,64,23,w-27,i==Tab ? Accent : Ink);
            areas.Add(new(x,41,w,49,_=>Tab=tab));
        }
        Stroke(X,97,Span,1,Rule);
        if(Tab==5) Records();
        else WatchControls();
        Stroke(X,603,Span,1,Rule);
        if(Tab!=5) Label(T("拖动手表旋转预览","拖曳手錶旋轉預覽","Drag the watch to rotate"),230,609,16,375,Muted);
        Button(T("取消","取消","Cancel"),737,613,133,46,()=>Cancel=true);
        Button(T("应用","套用","Apply"),885,613,148,46,()=>Apply=true,false,true);
        return new(Tab,language,shapes.ToArray(),labels.ToArray());
    }

    void WatchControls()
    {
        Serif("Big Watch",230,92,37,340,Ink,true);
        Stroke(144,116,173,3,Ink);
        float origin=0,atStart=0;
        bool fresh=true;
        areas.Add(new(Left,Top,Side,Side,t=>{
            if(fresh) { fresh=false; origin=t; atStart=Yaw; }
            Yaw=(atStart+(origin-t)*360+360)%360;
        },true));
        Button(T("正面","正面","Front"),Left+5,526,118,46,()=>Yaw=0,Yaw<31 || Yaw>=330);
        Button(T("侧面","側面","Side"),Left+137,526,118,46,()=>Yaw=62,Yaw>=31 && Yaw<116 || Yaw>=244 && Yaw<330);
        Button(T("表带","錶帶","Band"),Left+269,526,118,46,()=>Yaw=155,Yaw>=116 && Yaw<244);
        if(Tab==0) Appearance();
        if(Tab==1) Face();
        if(Tab==2) Wear();
        if(Tab==3) ActivityOptions();
        if(Tab==4) Controls();
    }

    void Heading(string title,int y) => Serif(title,X+Span/2,y,21,Span,Ink);

    void Appearance()
    {
        Heading(T("整套配色","整組配色","Colour presets"),128);
        string[] names={ T("午夜","午夜","Midnight"),T("珊瑚","珊瑚","Coral"),T("薄荷","薄荷","Mint"),
            T("海洋","海洋","Ocean"),T("奶油白","奶油白","Cream") };
        for(int i=0;i<5;i++)
        {
            var palette=Options.Presets[i];
            int x=X+i*111;
            bool active=Draft.Colors.AsSpan().SequenceEqual(palette);
            for(int n=0;n<3;n++)
                Blot(x+29+n*22,172,14,(uint)palette[n==0 ? 2 : n==1 ? 1 : 4]);
            Label(names[i],x+51,204,17,96,active ? Accent : Ink);
            if(active) Stroke(x+31,217,40,3,Accent);
            areas.Add(new(x,151,102,71,_=>Draft.Colors=(int[])palette.Clone()));
        }
        Stroke(X,236,Span,1,Rule);
        string[] parts={T("表盘","錶面","Face"),T("表壳","錶殼","Case"),T("表带","錶帶","Band"),
            T("表冠","錶冠","Crown"),T("外圈","外圈","Outer"),T("中圈","中圈","Middle"),T("内圈","內圈","Inner")};
        for(int i=0;i<parts.Length;i++)
        {
            int target=i;
            int w=i<4 ? 129 : 175;
            int x=X+(i<4 ? 139*i : 185*(i-4)),y=i<4 ? 250 : 306;
            int center=x+w/2;
            if(part==i)
            {
                Blot(center-29,y+23,16,Accent);
                Blot(center-29,y+23,13,Page);
                Stroke(center-5,y+37,40,2,Accent);
            }
            Blot(center-29,y+23,10,(uint)Draft.Colors[i]);
            Label(parts[i],center+15,y+23,18,w-49,part==i ? Accent : Ink);
            areas.Add(new(x,y,w,46,_=>{part=target; Yaw=target==2 ? 155 : target==3 ? 63 : target==1 ? 40 : 0;}));
        }
        int rgb=Draft.Colors[part];
        Stroke(X,365,Span,1,Rule);
        Stroke(X+14,385,75,28,(uint)rgb);
        Serif(parts[part],X+151,399,20,97);
        Label($"#{rgb:X6}",X+461,399,21,150,Accent,true);
        for(int i=0;i<3;i++)
        {
            int shift=(2-i)*8;
            int y=457+i*53;
            int component=rgb>>shift&255;
            uint c=i==0 ? 0xb03f2fu : i==1 ? 0x207046u : 0x215b8cu;
            void Set(int v) => Draft.Colors[part]=(Draft.Colors[part]&~(255<<shift))|(Math.Clamp(v,0,255)<<shift);
            Label("RGB"[i].ToString(),X+20,y,19,38,c,true);
            Button("−",X+45,y-18,36,36,()=>Set(component-1));
            int pos=X+102+(int)Math.Round(290*component/255d);
            Stroke(X+102,y-1,290,3,Rule);
            Stroke(X+102,y-1,pos-X-102,3,c);
            Blot(pos,y,9,c);
            areas.Add(new(X+102,y-19,291,38,t=>Set((int)Math.Round(t*255)),true));
            Button("+",X+414,y-18,36,36,()=>Set(component+1));
            Label(component.ToString(),X+504,y,20,70,Ink,true);
        }
    }

    void Choice(int y,string label,string value,Action next,Action previous=null)
    {
        Label(label,X+111,y,20,216,Ink);
        if(previous==null) Button(value,X+245,y-24,301,48,next,true);
        else
        {
            Button("‹",X+245,y-24,44,48,previous);
            Button(value,X+297,y-24,196,48,next,true);
            Button("›",X+501,y-24,45,48,next);
        }
    }

    void Face()
    {
        Heading(T("总览指标","總覽指標","Overview metrics"),135);
        string[] values={text.Steps,text.Active,text.Distance,text.Ascent,text.Energy,text.Speed,text.Cadence,
            T("隐藏","隱藏","Hidden"),text.Seconds};
        void Slot(int y,int slot)
        {
            Choice(y,SlotName(slot),values[(int)Draft.Slots[slot]],()=>Draft.Cycle(slot),()=>Draft.Cycle(slot,-1));
        }
        Slot(185,0);
        Slot(247,1);
        Slot(309,Options.InnerSlot);
        Slot(371,2);
        Slot(433,3);
        Choice(502,T("时间格式","時間格式","Clock"),Draft.Clock12 ? "12 h" : "24 h",()=>Draft.Clock12=!Draft.Clock12);
        Label(T("已选指标会跳过。抬腕时按 5 切换内圈。","已選指標會跳過。抬腕時按 5 切換內圈。",
            "Used metrics are skipped. Press 5 while raised to change the inner ring."),
            X+Span/2,562,16,Span,Muted);
    }

    void Setting(int y,string label,string value,Action<int> step)
        =>Choice(y,label,value,()=>{ step(1); Draft.Normalize(); },()=>{ step(-1); Draft.Normalize(); });

    // Match the usual fit exactly. Compress the ends of the range so each
    // size and distance step still moves the preview inside its square.
    internal static float FitZoom(float scale,float depth)
    {
        float zoom=scale*.38f/depth*.82f;
        if(zoom<.54f) return .54f+(zoom-.54f)*.45f;
        if(zoom>.94f) return .94f+(zoom-.94f)*.24f;
        return zoom;
    }

    void Wear()
    {
        Heading(T("抬腕姿势","抬腕姿勢","Wrist position"),135);
        Setting(215,T("手表大小","手錶大小","Watch size"),text.WatchSize(Draft.Scale),v=>Draft.Scale=MathF.Round(Draft.Scale+.05f*v,2));
        Label(T("表壳宽度，不含表冠","錶殼寬度，不含錶冠","Case width without crown"),X+111,243,15,216,Muted);
        Setting(308,T("抬腕距离","抬腕距離","Viewing distance"),$"{Draft.Depth*100:F0} cm",v=>Draft.Depth=MathF.Round(Draft.Depth+.01f*v,2));
        Setting(401,T("倾斜角度","傾斜角度","Tilt"),$"{Draft.Tilt:F0}°",v=>Draft.Tilt+=v);
        Button(T("恢复默认姿势","還原預設姿勢","Reset fit"),X+130,503,286,49,
            ()=>{Draft.Scale=1; Draft.Depth=.38f; Draft.Tilt=0;});
    }

    void ActivityOptions()
    {
        Heading(T("每日目标","每日目標","Daily goals"),132);
        Setting(191,text.Steps,Draft.StepGoal.ToString(),v=>Draft.StepGoal+=v*100);
        Setting(258,text.Active,Draft.MinuteGoal+" min",v=>Draft.MinuteGoal+=v);
        Stroke(X,306,Span,1,Rule);
        Heading(T("角色与估算参数","角色與估算參數","Avatar and estimates"),341);
        Setting(403,T("角色体重","角色體重","Avatar weight"),$"{Draft.Weight:F0} kg",v=>Draft.Weight+=v);
        Setting(477,T("估算步长 · 步行","估算步長 · 步行","Walking step length"),$"{Draft.WalkStride*100:F0} cm",v=>Draft.WalkStride+=.01f*v);
        Setting(551,T("估算步长 · 跑步","估算步長 · 跑步","Running step length"),$"{Draft.RunStride*100:F0} cm",v=>Draft.RunStride+=.01f*v);
    }

    void Controls()
    {
        Heading(T("按键与滚轮","按鍵與滾輪","Keys and wheel"),135);
        string wait=T("按下新按键…","按下新按鍵…","Press a key…");
        Choice(208,T("抬腕","抬腕","Raise wrist"),Capture==1 ? wait : KeyName(Draft.Raise),()=>Capture=1);
        Choice(286,T("打开设置","開啟設定","Settings"),Capture==2 ? wait : KeyName(Draft.Settings),()=>Capture=2);
        Choice(364,T("抬腕方式","抬腕方式","Raise mode"),Draft.Toggle ? T("切换","切換","Toggle") : T("按住","按住","Hold"),()=>Draft.Toggle=!Draft.Toggle);
        Choice(442,T("滚轮方向","滾輪方向","Scroll direction"),Draft.Reverse ? T("反向","反向","Reverse") : T("默认","預設","Default"),()=>Draft.Reverse=!Draft.Reverse);
        Label(InvalidKey ? T("按键不可用或重复","按鍵不可用或重複","Unavailable or duplicate key") :
            T("支持字母、F1–F12 和鼠标侧键，V 留给静音","支援字母、F1–F12 及滑鼠側鍵，V 保留給靜音",
              "Letters, F1–F12 and side buttons. V is reserved for mute."),
            X+Span/2,550,17,Span,InvalidKey ? Rust : Muted);
    }
}
