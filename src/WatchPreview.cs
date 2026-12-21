using System;
using System.Linq;
using UnityEngine;

namespace BigWatch;

// Draw the same meshes as the wrist, without a second world camera or an active scene object.
internal sealed class WatchPreview : IDisposable
{
    readonly WatchModel model=new(0);
    readonly (Mesh Mesh,Material Material,Matrix4x4 Matrix)[] parts;
    internal readonly RenderTexture Target;
    long second=-1;
    internal bool Ready { get; private set; }
    internal long WorkerTicks=>model.WorkerTicks;
    Options style;
    (float Yaw,float Tilt,float Zoom) pose;

    internal WatchPreview(int density)
    {
        try
        {
            // The glass starts inactive. Include it without producing a dummy
            // watch face. In the preview only the view matrix moves, never a part.
            parts=model.Root.GetComponentsInChildren<MeshRenderer>(true).OrderBy(m=>m.sortingOrder)
                .Select(m=>(m.GetComponent<MeshFilter>().sharedMesh,m.sharedMaterial,m.transform.localToWorldMatrix))
                .ToArray();
            model.Root.SetActive(false);
            int size=512*density;
            Target=new RenderTexture(size,size,24,RenderTextureFormat.ARGB32);
            Target.filterMode=FilterMode.Bilinear;
        }
        catch { Dispose(); throw; }
    }

    internal void Draw(Options draft,Activity stats,float yaw,bool changed,bool wear,bool force=false)
    {
        long now=DateTime.Now.Ticks/TimeSpan.TicksPerSecond;
        if(!changed && !force && now==second && !model.Pending) return;
        float zoom=wear ? WatchPanel.FitZoom(draft.Scale,draft.Depth) : 1;
        bool restyle=style==null || !style.Colors.AsSpan().SequenceEqual(draft.Colors) ||
            !style.Slots.AsSpan().SequenceEqual(draft.Slots) || style.Clock12!=draft.Clock12 ||
            style.StepGoal!=draft.StepGoal || style.MinuteGoal!=draft.MinuteGoal ||
            style.Weight!=draft.Weight || style.PerSave!=draft.PerSave;
        if(restyle) model.Style(style=draft.Copy());
        bool uploaded=model.Display(true,stats,draft.Slots,force);
        second=now;
        if(!uploaded && (!Ready || !restyle && pose==(yaw,draft.Tilt,zoom))) return;
        Ready=true;
        pose=(yaw,draft.Tilt,zoom);
        float angle=yaw*Mathf.Deg2Rad;
        var rotation=Quaternion.Euler(0,yaw,0)*Quaternion.Euler(draft.Tilt,0,0);
        // Rotate around the middle of the housing rather than the sleeve.
        var focus=new Vector3(0,0,-.025f*(.5f+.5f*Mathf.Cos(angle)));
        var position=new Vector3(0,0,.42f/zoom)-rotation*focus;
        var original=RenderTexture.active;
        RenderTexture.active=Target;
        GL.PushMatrix();
        try
        {
            GL.Clear(true,true,new Color(0,0,0,0));
            GL.LoadProjectionMatrix(Matrix4x4.Perspective(25,1,.05f,1.2f));
            GL.modelview=Matrix4x4.Scale(new Vector3(1,1,-1))*Matrix4x4.TRS(position,rotation,Vector3.one);
            foreach(var part in parts)
            {
                if(part.Material.SetPass(0)) Graphics.DrawMeshNow(part.Mesh,part.Matrix);
            }
        }
        finally
        {
            GL.PopMatrix();
            RenderTexture.active=original;
        }
    }

    internal void Suspend()
    {
        model.Display(false,null,null);
        Ready=false;
        second=-1;
    }

    public void Dispose()
    {
        if(Target)
        {
            Target.Release();
            UnityEngine.Object.Destroy(Target);
        }
        model.Dispose();
    }
}
