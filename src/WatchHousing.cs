using System;
using UnityEngine;

namespace BigWatch;

internal sealed partial class WatchModel
{
    // All dimensions are local model millimetres. The case and the dial share
    // the same corner centres, so the glass follows the rounded shoulder.
    const float HalfWidth = Options.CaseWidthMm*.5f;
    const float AxisDepth = 39.5f;
    const float AxisHeight = 21f;
    Action<int> paintCase,paintCrown;

    void BuildShell()
    {
        // Front glass lip, rolled edge, side wall, and back, in that order.
        // On the first-person layer we paint the broad values into the mesh.
        var profile = new (float depth, float inset, int color)[] {
            (52.0f, 5.0f, 0x070a0f),
            (51.9f, 4.0f, 0x0f151d),
            (51.3f, 2.9f, 0x1f2a35),
            (50.5f, 2.1f, 0x303c48),
            (49.7f, 1.5f, 0x677983),
            (48.5f,  .9f, 0x788c93),
            (46.5f,  .3f, 0x50616a),
            (43.5f,   0f, 0x3d5059),
            (35.5f,   0f, 0x35464e),
            (32.5f,  .3f, 0x2c3c46),
            (30.0f, 1.1f, 0x23313b),
            (28.0f, 2.7f, 0x19262d),
            (26.5f, 5.8f, 0x162027)
        };
        Surface("Case",profile.Length,52,(row,i) =>
        {
            var p=profile[row];
            int q=i/13;
            float angle=(q+(i%13)/12f)*Mathf.PI*.5f;
            float x=Mathf.Cos(angle), y=Mathf.Sin(angle);
            float radius=HalfWidth-29-p.inset;
            float cx=q==0 || q==3 ? 29 : -29;
            float cy=q<2 ? 35.625f : -35.625f;
            var point=new Vector3(cx+radius*x,cy+radius*y,-p.depth);
            return (point,p.color,1f+.14f*y-.07f*x);
        });
    }

    Transform BuildCrown()
    {
        // The root penetrates the case wall. No rectangular spacer, no exposed
        // spindle. Flutes fade at both ends of the rounded grip.
        var profile = new (float x, float radius, float flute, int color)[] {
            (-2.00f, 7.60f, 0, 0x142129),
            (-0.25f, 8.80f, 0, 0x1b2830),
            ( 0.30f, 9.25f, 0, 0x2b3b46),
            ( 1.10f, 9.85f, .45f, 0x465963),
            ( 2.00f,10.15f, 1, 0x63767d),
            ( 3.60f,10.20f, 1, 0x71858c),
            ( 4.85f,10.00f, 1, 0x62767f),
            ( 5.75f, 9.55f, .45f, 0x526670),
            ( 6.45f, 8.70f, 0, 0x70848b),
            ( 6.85f, 7.55f, 0, 0x8c9da0),
            ( 6.90f, 6.80f, 0, 0x47555e),
            ( 6.80f, 6.30f, 0, 0x1b2832),
            ( 6.86f, 5.90f, 0, 0x2f404a)
        };
        const int flutes=28;
        var rotor=Surface("Crown",profile.Length,flutes*4,(row,i) =>
        {
            var p=profile[row];
            float angle=i*Mathf.PI/(flutes*2);
            float groove=(i%4==0 ? 1f : 0f)*p.flute;
            float radius=p.radius-.27f*groove;
            float light=1f-.54f*groove+(i%4==1 ? .15f*p.flute : 0f);
            var point=new Vector3(p.x,radius*Mathf.Cos(angle),radius*Mathf.Sin(angle));
            return (point,p.color,light);
        });
        rotor.GetComponent<MeshRenderer>().sortingOrder=-2;
        rotor.transform.localPosition=new Vector3(HalfWidth,AxisHeight,-AxisDepth)*.001f;
        var mark=Plate("Index",1.65f,3.3f,.8f,0,.22f,0xe79957);
        mark.transform.SetParent(rotor.transform,false);
        mark.transform.localRotation=Quaternion.Euler(0,-90,0);
        mark.transform.localPosition=new(.0068f,.0035f,0);
        mark.GetComponent<MeshRenderer>().sortingOrder=-1;
        return rotor.transform;
    }

    // Stitch matching loops into one watertight mesh with a single draw call.
    GameObject Surface(string name,int rows,int count,
        Func<int,int,(Vector3 position,int rgb,float light)> sample)
    {
        var vertices=new Vector3[rows*count];
        var colors=new Color[vertices.Length];
        var indices=new int[(vertices.Length-2)*6];
        int write=0;
        bool linear=QualitySettings.activeColorSpace==ColorSpace.Linear;
        for(int row=0;row<rows;row++)
        for(int i=0;i<count;i++)
        {
            var (position,rgb,light)=sample(row,i);
            int a=row*count+i, b=row*count+(i+1)%count;
            vertices[a]=position*.001f;
            var tint=new Color((rgb>>16)*light/255f,((rgb>>8)&255)*light/255f,(rgb&255)*light/255f,1);
            colors[a]=linear ? tint.linear : tint;
            if(row==rows-1) continue;
            indices[write++]=a; indices[write++]=b; indices[write++]=a+count;
            indices[write++]=b; indices[write++]=b+count; indices[write++]=a+count;
        }
        int last=(rows-1)*count;
        for(int i=1;i<count-1;i++)
        {
            indices[write++]=0; indices[write++]=i+1; indices[write++]=i;
            indices[write++]=last; indices[write++]=last+i; indices[write++]=last+i+1;
        }
        var result=Part(name,vertices,indices,null,0xffffff,tint:colors);
        var mesh=result.GetComponent<MeshFilter>().sharedMesh;
        int original=Options.Presets[0][(int)(name=="Case" ? Paint.Case : Paint.Crown)];
        // Always shade from the original profile to avoid compounding colour edits.
        var shades=Array.ConvertAll(colors,c=>linear ? c.gamma : c);
        var painted=new Color[colors.Length];
        void Tint(int rgb)
        {
            if(rgb==original) { mesh.colors=colors; return; }
            var tint=Rgb(rgb);
            var basis=Rgb(original);
            for(int i=0;i<painted.Length;i++)
            {
                var pixel=shades[i];
                float f=pixel.g/basis.g;
                var shaded=f<=1 ? tint*f : Color.Lerp(tint,Color.white,(f-1)*.48f);
                shaded.a=1;
                painted[i]=linear ? shaded.linear : shaded;
            }
            mesh.colors=painted;
        }
        if(name=="Case") paintCase=Tint;
        else paintCrown=Tint;
        return result;
    }
}
