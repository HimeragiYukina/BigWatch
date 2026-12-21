using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BigWatch;

internal sealed partial class WatchModel : IDisposable
{
    internal readonly GameObject Root = new("BigWatch");
    readonly List<Object> resources = new();
    DialRenderer dial;
    static Task<int[]> startup;
    long revision;
    internal bool Pending { get; private set; }
    internal long WorkerTicks { get; private set; }
    internal long UploadTicks { get; private set; }
    internal int Uploads { get; private set; }
    internal static void PrepareBoot()
    {
        var icon=Icon;
        startup=Task.Run(() =>
        {
            using var canvas=new Dial();
            var pixels=new int[Dial.Width*Dial.Height];
            canvas.Boot(icon,pixels);
            return pixels;
        });
    }
    readonly Shader shader;
    readonly Shader solid;
    internal string ShaderName => shader.name + " / " + solid.name;
    internal void VerifyDisplay()
    {
        var bound = glass.GetComponent<MeshRenderer>().sharedMaterial.mainTexture;
        if (bound != screen) throw new InvalidOperationException("Watch texture is not bound");
        // Check the dark background and the cyan seconds track in Unity's actual texture.
        var background = screen.GetPixel(384, 864-1-69*3);
        var track = screen.GetPixel(76*3, 864-1-104*3);
        if (background.maxColorComponent > .15f || track.b <= track.r + .08f)
            throw new InvalidOperationException($"Invalid watch pixels: background={background}, track={track}, mips={screen.mipmapCount}");
    }
    readonly Texture2D screen;
    internal void VerifyBoot()
    {
        if(screen.GetPixel(40,40).maxColorComponent>.01f || !booting || Icon==null)
            throw new InvalidOperationException("Missing boot screen or game icon");
        int whites=0,blacks=0;
        foreach(int value in Icon)
        {
            if(value==0xffffff) whites++;
            if(value==0) blacks++;
        }
        if(whites<1000 || blacks<1000) throw new InvalidOperationException("Empty mask");
    }
    Material display;
    Action<int> paintBand;
    int[] colors=Options.Presets[0];
    Options style;
    bool booting,screenVisible;
    float brightness=1;
    internal static int[] Icon;
    internal static LocalizationLanguage CurrentLanguage =>
        BaseManager.instance?.localizationManager?.currentLanguage ?? (LocalizationLanguage)0;

    static Color Rgb(int rgb) => new((rgb>>16)/255f,((rgb>>8)&255)/255f,(rgb&255)/255f,1);

    static void Colorize(Material material,Color color)
    {
        if(material.HasProperty("_BaseColor")) material.SetColor("_BaseColor",color);
        if(material.HasProperty("_Color")) material.SetColor("_Color",color);
    }

    internal void Style(Options next)
    {
        if(ReferenceEquals(style,next)) return;
        bool refresh=style==null || !style.Slots.AsSpan().SequenceEqual(next.Slots) ||
            style.Clock12!=next.Clock12 || style.PerSave!=next.PerSave ||
            style.StepGoal!=next.StepGoal || style.MinuteGoal!=next.MinuteGoal || style.Weight!=next.Weight ||
            colors[0]!=next.Colors[0] || !colors.AsSpan((int)Paint.Outer).SequenceEqual(next.Colors.AsSpan((int)Paint.Outer));
        style=next;
        var current=next.Colors;
        if(colors[(int)Paint.Case]!=current[(int)Paint.Case]) paintCase(current[(int)Paint.Case]);
        if(colors[(int)Paint.Crown]!=current[(int)Paint.Crown]) paintCrown(current[(int)Paint.Crown]);
        if(colors[(int)Paint.Band]!=current[(int)Paint.Band]) paintBand(current[(int)Paint.Band]);
        colors=current;
        if(refresh) lastSecond=-1;
    }
    internal void VerifyCrown(Activity stats,Metric[] slots)
    {
        if(Vector3.Dot(crown.right,Root.transform.right)<.99999f)
            throw new InvalidOperationException("Crown axis is not normal to the case wall");
        var housing=Root.transform.Find("Case").GetComponent<MeshFilter>().sharedMesh.bounds;
        if(Mathf.Abs(1000*housing.size.x-Options.CaseWidthMm)>.01f)
            throw new InvalidOperationException("Case width doesn't match the fit setting");
        var wall=housing.max.x;
        var wheel=crown.GetComponent<MeshFilter>().sharedMesh.bounds;
        float penetration=wall-crown.localPosition.x-wheel.min.x;
        float exposed=crown.localPosition.x+wheel.max.x-wall;
        if(penetration<.001f || exposed<.005f || exposed>.008f)
            throw new InvalidOperationException($"Invalid crown fit: {penetration} m inset, {exposed} m exposed");
        Turn(-1,false,.07f);
        float mid=Quaternion.Angle(Quaternion.identity,crown.localRotation);
        if(mid<1 || mid>=60) throw new InvalidOperationException("Crown interpolation failed");
        Turn(0,false,.2f);
        VerifyReady(stats,slots);
        if(navigation.Page!=WatchPage.Walk || Mathf.Abs(Quaternion.Angle(Quaternion.identity,crown.localRotation)-60)>1)
            throw new InvalidOperationException("Crown step failed");
        Turn(-1,false,.2f);
        VerifyReady(stats,slots);
        if(navigation.Page!=WatchPage.Energy || screen.GetPixel(384,864-1-165*3).b<.1f)
            throw new InvalidOperationException("Energy page missing");
        foreach(var page in new[]{WatchPage.History,WatchPage.Awards})
        {
            Turn(-1,false,.2f);
            VerifyReady(stats,slots);
            if(navigation.Page!=page || screen.GetPixel((102+13*(int)page)*3,864-1-277*3).g<.65f)
                throw new InvalidOperationException($"Missing {page} page");
        }
        Turn(-1,false,.2f);
        VerifyReady(stats,slots);
        VerifyDisplay();
    }
    readonly GameObject glass;
    readonly Transform crown;
    readonly Navigation navigation = new();
    float rotation;
    bool pageChanged;
    long lastSecond = -1;
    internal static DialText Language(LocalizationLanguage language) => language switch
    {
        LocalizationLanguage.SimplifiedChinese => DialText.Simplified,
        LocalizationLanguage.TraditionalChinese => DialText.Traditional,
        _ => DialText.English
    };

    internal WatchModel(int layer)
    {
        try
        {
            Root.layer = layer;
            shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default")
                ?? Shader.Find("UI/Default") ?? Shader.Find("Unlit/Texture");
            if (!shader) throw new InvalidOperationException("No compatible watch shader.");
            var colored=Shader.Find("Hidden/Internal-Colored");
            solid=colored && colored.isSupported ? colored : shader;
            Band();
            BuildShell();
            crown=BuildCrown();
            // LoadRawTextureData requires every allocated mip level. Dial only supplies level 0.
            screen = new Texture2D(Dial.Width,Dial.Height,TextureFormat.RGBA32,false);
            screen.filterMode = FilterMode.Bilinear;
            resources.Add(screen);
            glass=Plate("Display",106,119.25f,24,52,52.3f,0xffffff,screen);
            display=glass.GetComponent<MeshRenderer>().sharedMaterial;
            glass.SetActive(false);
        }
        catch { Dispose(); throw; }
    }

    GameObject Part(string name,Vector3[] vertices,int[] indices,Vector2[] uv,int rgb,Texture2D texture=null,Color[] tint=null)
    {
        var go = new GameObject(name);
        go.transform.SetParent(Root.transform,false);
        go.layer=Root.layer;
        var mesh=new Mesh();
        resources.Add(mesh);
        mesh.vertices=vertices;
        if(uv!=null) mesh.uv=uv;
        if(tint!=null) mesh.colors=tint;
        mesh.triangles=indices;
        mesh.RecalculateBounds();
        mesh.RecalculateNormals();
        go.AddComponent<MeshFilter>().sharedMesh=mesh;
        var mat=new Material(texture ? shader : solid);
        resources.Add(mat);
        // Sprite materials normally paint both sides in draw order, even through the case.
        if(!texture && solid!=shader)
        {
            mat.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.One);
            mat.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.Zero);
            mat.SetInt("_ZWrite",1);
            mat.SetInt("_ZTest",(int)UnityEngine.Rendering.CompareFunction.LessEqual);
            mat.SetInt("_Cull",(int)UnityEngine.Rendering.CullMode.Off);
            mat.renderQueue=(int)UnityEngine.Rendering.RenderQueue.Geometry;
        }
        Colorize(mat,Rgb(rgb));
        if(texture)
        {
            mat.mainTexture=texture;
            if(mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap",texture);
        }
        var renderer=go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=mat;
        renderer.sortingOrder=Root.transform.childCount;
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows=false;
        return go;
    }

    GameObject Plate(string name,float width,float height,float radius,float back,float front,int rgb,Texture2D texture=null)
    {
        const int count=52;
        var v=new Vector3[count*2];
        var uv=new Vector2[v.Length];
        var tris=new List<int>();
        for(int i=0;i<count;i++)
        {
            int quadrant=i/13;
            float angle=(quadrant+(i%13)/12f)*Mathf.PI*.5f;
            float x=(quadrant==0||quadrant==3 ? 1 : -1)*(width*.5f-radius)+radius*Mathf.Cos(angle);
            float y=(quadrant<2 ? 1 : -1)*(height*.5f-radius)+radius*Mathf.Sin(angle);
            v[i]=new Vector3(x,y,-front)*.001f;
            v[i+count]=new Vector3(x,y,-back)*.001f;
            uv[i]=uv[i+count]=new Vector2(x/width+.5f,y/height+.5f);
            int j=(i+1)%count;
            tris.AddRange(new[]{i,j,j+count,i,j+count,i+count});
            if(i>0 && i<count-1) tris.AddRange(new[]{0,j,i,count,count+i,count+j});
        }
        return Part(name,v,tris.ToArray(),uv,rgb,texture);
    }

    internal void Turn(float scroll,bool editing,float dt,bool middle=false,Daily history=null)
    {
        if(editing) { navigation.Home(); pageChanged=true; }
        else if(middle && navigation.ToggleDate(history,style?.PerSave==true)) pageChanged=true;
        else pageChanged |= navigation.Scroll(scroll);
        if(rotation==navigation.Degrees) return;
        rotation=Mathf.MoveTowards(rotation,navigation.Degrees,dt*420f);
        crown.localRotation=Quaternion.AngleAxis(rotation,Vector3.right);
    }

    // Open, hollow strap around the forearm, with both ends tucked under the case.
    void Band()
    {
        const int n=64;
        var profile=new (float x,float r,float light)[] {
            (-.032f,.042f,.70f),(-.0314f,.0428f,1.08f),(-.030f,.043f,1.04f),
            (.030f,.043f,1f),(.0314f,.0428f,.84f),(.032f,.042f,.64f),
            (.032f,.039f,.56f),(.031f,.038f,.48f),(-.031f,.038f,.44f),(-.032f,.039f,.60f)
        };
        int count=profile.Length;
        var v=new Vector3[count*(n+1)];
        var shade=new float[v.Length];
        var colors=new Color[v.Length];
        var tris=new List<int>();
        for(int i=0;i<=n;i++)
        {
            float a=(i/(float)n-.5f)*5.1f;
            for(int j=0;j<count;j++)
            {
                var p=profile[j];
                int k=i*count+j, next=i*count+(j+1)%count;
                v[k]=new Vector3(p.x,p.r*Mathf.Sin(a),p.r*Mathf.Cos(a));
                shade[k]=p.light*(.87f+.16f*Mathf.Sin(a)+.10f*Mathf.Cos(a));
                if(i<n) tris.AddRange(new[]{k,next,next+count,k,next+count,k+count});
            }
        }
        bool linear=QualitySettings.activeColorSpace==ColorSpace.Linear;
        var mesh=Part("Strap",v,tris.ToArray(),null,0xffffff).GetComponent<MeshFilter>().sharedMesh;
        paintBand=rgb=>{
            Color baseColor=Rgb(rgb);
            for(int i=0;i<colors.Length;i++)
            {
                var c=baseColor*shade[i];
                c.a=1;
                colors[i]=linear ? c.linear : c;
            }
            mesh.colors=colors;
        };
        paintBand(Options.Presets[0][(int)Paint.Band]);
    }

    internal bool Display(bool awake,Activity stats,Metric[] slots,bool changed=false,
        bool splash=false,float intensity=1,bool raising=false)
    {
        if(!awake && !raising)
        {
            if(screenVisible) glass.SetActive(screenVisible=false);
            if(lastSecond!=-1 || Pending || booting)
            {
                dial?.Cancel();
                booting=Pending=false;
                lastSecond=-1;
            }
            navigation.Release();
            return false;
        }
        if(brightness!=intensity)
        {
            brightness=intensity;
            Colorize(display,new Color(brightness,brightness,brightness,1));
        }
        if(splash && !booting && startup is { IsCompletedSuccessfully:true })
        {
            booting=true;
            Upload(startup.Result);
        }
        if(!splash && booting)
        {
            booting=false;
            if(screenVisible) glass.SetActive(screenVisible=false);
        }
        var now=DateTime.Now;
        long second=now.Ticks/TimeSpan.TicksPerSecond;
        // A page change invalidates in-flight work. On a clock tick consume a
        // finished image first, including the one prepared during the boot logo.
        bool uploaded=false;
        if(!changed && !pageChanged && lastSecond!=-1 && awake && !splash && Pending && dial.Poll() is {} frame)
        {
            Pending=false;
            WorkerTicks+=frame.Duration;
            Upload(frame.Pixels);
            uploaded=true;
        }
        if(changed || pageChanged || second!=lastSecond)
        {
            long current=stats.Today?.Revision??0;
            bool records=navigation.Page is WatchPage.History or WatchPage.Awards;
            if(changed || pageChanged || lastSecond==-1 || !records || revision!=current)
            {
                dial??=new DialRenderer();
                dial.Request(new DialFrame(now,stats,slots,navigation.Page,Language(CurrentLanguage),style,
                    navigation.DaysAgo,navigation.SelectingDate));
                Pending=true;
                revision=current;
            }
            pageChanged=false;
            lastSecond=second;
        }
        return uploaded;
    }

    void Upload(int[] pixels)
    {
        long start=MenuTiming.Now;
        var pin=GCHandle.Alloc(pixels,GCHandleType.Pinned);
        try { screen.LoadRawTextureData(pin.AddrOfPinnedObject(),Dial.Width*Dial.Height*4); }
        finally { pin.Free(); }
        screen.Apply(false,false);
        if(!screenVisible) glass.SetActive(screenVisible=true);
        Uploads++;
        UploadTicks+=MenuTiming.Now-start;
    }

    // Batch verification has no Unity update loop.
    internal void VerifyReady(Activity stats,Metric[] slots,bool splash=false)
    {
        if(splash && !startup.Wait(5000)) throw new TimeoutException("Boot image");
        Display(true,stats,slots,splash:splash);
        long limit=MenuTiming.Now+5*System.Diagnostics.Stopwatch.Frequency;
        while(!splash && Pending)
        {
            if(MenuTiming.Now>=limit) throw new TimeoutException("Watch dial");
            System.Threading.Thread.Sleep(1);
            Display(true,stats,slots);
        }
    }

    public void Dispose()
    {
        if(Root) Object.Destroy(Root);
        foreach(var resource in resources) if(resource) Object.Destroy(resource);
        dial?.Dispose();
    }
}
