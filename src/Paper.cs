using System;

namespace BigWatch;

internal sealed partial class WatchPanel
{
    // Stable edges and a feathered shadow are baked once per layout. All coordinates in
    // the hit map stay in logical points, independent of the raster density.
    const uint Ink=0x142f2c, Muted=0x3e6059, Accent=0x006859, Page=0xe0f1e2,
        Slip=0xbadfce, Rule=0x8db7a3, PaperWhite=0xf2f8e9, Rust=0xa94026;
    int[] paper;
    byte[] opacity;

    void Stationery(bool entry=false)
    {
        if(paper==null)
        {
            paper=new int[data.Length];
            opacity=new byte[data.Length];
            if(entry)
            {
                Sheet(TabX,TabY,TabX+TabW,TabY+TabH,.003f,-1,Accent,147);
                Sheet(7,GuideSplit+9,EntryW-7,EntryH-11,-.014f,1.4f,Slip,791);
            }
            else
            {
                Sheet(17,44,491,657,-.019f,1,Slip,147);
                Sheet(450,17,W-17,666,.013f,-1,Page,355);
            }
        }
        Array.Copy(paper,data,paper.Length);
    }

    static double Noise(int seed,int n)
    {
        uint hash=unchecked((uint)(seed*997+n)*2654435761u);
        hash=unchecked((hash^(hash>>17))*2246822519u);
        return (hash>>16)/32768d-1;
    }

    static double Tear(int seed,double x)
    {
        double Segment(double period)
        {
            double p=x/period;
            int n=(int)p;
            return Noise(seed,n)+(Noise(seed,n+1)-Noise(seed,n))*(p-n);
        }
        return 3.2*Segment(93)+1.6*Segment(33)+.85*Segment(12)+.46*Segment(3)+.27*Segment(.66);
    }

    void Sheet(int left,int top,int right,int bottom,float slope,float skew,uint color,int seed)
    {
        bool small=height==EntryH*scale;
        double rough=small ? .47 : 1;
        var upper=new float[width];
        var lower=new float[width];
        for(int x=0;x<width;x++)
        {
            double at=(x+.5)/scale;
            double rise=(at-left)*slope;
            upper[x]=(float)(top+rise+rough*Tear(seed,at));
            lower[x]=(float)(bottom+rise+rough*Tear(seed+31,at));
        }
        for(int row=0;row<height;row++)
        {
            float y=(row+.5f)/scale;
            if(y<top-20 || y>bottom+24) continue;
            float dx=skew*(y-(top+bottom)*.5f)*(small ? .024f : .012f);
            float start=(left+dx)*scale,end=(right+dx)*scale;
            int index=(height-1-row)*width;
            int min=Math.Max(0,(int)start-12*scale),max=Math.Min(width,(int)end+12*scale);
            for(int x=min;x<max;x++)
            {
                float side=Math.Max(start-x-.5f,x+.5f-end)/scale;
                float gap=Math.Max(upper[x]-y,y-lower[x]);
                int i=index+x;
                if(side<=0 && gap<=0)
                {
                    paper[i]=(int)color;
                    opacity[i]=255;
                }
                else
                {
                    float distance=Math.Max(side,Math.Max(upper[x]-y+3,y-lower[x]-3));
                    if(distance>10) continue;
                    float fade=Math.Clamp(1-distance*.1f,0,1);
                    int shadow=(int)(fade*fade*50);
                    if(opacity[i]==255)
                        paper[i]=Blend(paper[i],Ink,shadow/255d);
                    else if(shadow>opacity[i])
                    {
                        paper[i]=0x081613;
                        opacity[i]=(byte)shadow;
                    }
                }
            }
        }
    }

    static int Blend(int under,uint color,double coverage)
    {
        int Channel(int n) => (int)(((under>>n)&255)*(1-coverage)+((color>>n)&255)*coverage);
        return Channel(16)<<16 | Channel(8)<<8 | Channel(0);
    }

    // Blots, strokes and small strips of coloured paper use a different contour from
    // the large sheets. Keep the texture still while sliders and tabs are being used.
    void PaintBlot(int x,int y,int radius,uint c)
    {
        int r=radius*scale;
        for(int row=-r;row<r;row++)
        {
            double dy=row+.5;
            double span=Math.Sqrt(r*r-dy*dy);
            int a=(int)Math.Round(span+Noise(x+17,row)*.4*scale);
            int b=(int)Math.Round(span+Noise(y+23,row)*.4*scale);
            Array.Fill(data,(int)c,(height-1-y*scale-row)*width+x*scale-a,a+b);
        }
    }

    void PaintStroke(int x,int y,int w,int thickness,uint c)
    {
        if(w<=0) return;
        int t=thickness*scale;
        for(int i=0;i<w*scale;i++)
        {
            double xPos=i/(double)scale;
            int offset=(int)Math.Round(scale*(.15*Noise(x,i)+.28*Math.Sin(.083*xPos)+.42*Math.Sin(xPos*.019+y)));
            int count=t+(int)Math.Round(Noise(y,i)*Math.Min(t*.15,scale*.54));
            for(int j=0;j<count;j++)
                data[(height-1-y*scale-offset-j)*width+x*scale+i]=(int)c;
        }
    }

    // The filled left button indicates a click, even before a pointer hovers the tab.
    void MouseLeft(int x,int y)
    {
        for(int row=-11*scale;row<11*scale;row++)
        for(int col=-8*scale;col<8*scale;col++)
        {
            double dx=(col+.5)/scale,dy=(row+.5)/scale;
            double cap=Math.Max(0,Math.Abs(dy)-3);
            double d=dx*dx+cap*cap;
            if(d>64) continue;
            if(d>=36 || dy< -1 && dx<1 || Math.Abs(dy+1)<1)
                data[(height-1-y*scale-row)*width+x*scale+col]=(int)PaperWhite;
        }
    }

    void Serif(string s,int x,int y,int size,int w,uint color=Ink,bool latin=false)
    {
        string font=latin || text==DialText.English ? "Georgia" : "Noto Serif SC";
        labels.Add(new(s,x,y,size,w,color,false,font,700));
    }
}
