using Godot;
using System.Collections.Generic;
using static System.Math;

partial class Land
{
    // Segments are added in reach order. One cross-section per river avoids
    // drawing an independent channel and two banks for each short segment.
    struct Section
    {
        public double Distance,Height,Half,Grade,DX,DZ;
    }

    static Section CrossSection(List<Reach> edges,ref int first,double x,double z)
    {
        int id=edges[first].Id;
        Section s=new(){Distance=double.MaxValue};
        double weight=0;
        while(first<edges.Count && edges[first].Id==id)
        {
            Reach r=edges[first++];
            double dx=x-r.X,dz=z-r.Z;
            double f=Clamp((dx*r.Dx+dz*r.Dz)/r.Length2,0,1);
            dx-=f*r.Dx; dz-=f*r.Dz;
            double dist=64*Sqrt(dx*dx+dz*dz);
            if(dist>94) continue;
            s.Distance=Min(dist,s.Distance);
            double q=dist*dist+20;
            double w=(1-S((dist-69)/25))/(q*q);
            double inv=1/Sqrt(r.Length2);
            s.Height+=w*(r.Start-f*r.Fall);
            s.Half+=w*(r.Width+f*r.Widen);
            s.Grade+=w*r.Fall*inv/64;
            s.DX+=w*r.Dx*inv; s.DZ+=w*r.Dz*inv;
            weight+=w;
        }
        if(weight>0)
        {
            s.Height/=weight; s.Half/=weight; s.Grade/=weight;
            s.DX/=weight; s.DZ/=weight;
        }
        return s;
    }

    (float Height,Channel Water) SampleHeadwaters(Basin map,int k,double gx,double gz,
        double u,double v,double x,double z,double bed,double lake,double detail,bool moving)
    {
        // Standing water belongs only to the sea and retained lake basins.
        // Fine detail cannot flood an otherwise dry inland depression.
        double land=bed+detail*(.2+.8*S(Abs(bed-lake)/14));
        if(bed>lake) land=Max(land,lake+.12*S((bed-lake)*3));
        // Preserve submerged basins even where mountain detail exceeds
        // the local water depth. Allow small shoreline variations.
        else land=Min(land,bed+.5+.45*(lake-bed));
        double clearance=(land-lake)*4;
        bool standing=land<lake;
        double minimum=land, bankTop=land, closest=double.PositiveInfinity;
        double wetDepth=0,stage=lake,weight=0,total=0;
        Section primary=default;
        if(map.Channels[k] is { } edges)
        {
            double grain=Noise(x+57,z-92,21)-.5;
            for(int i=0;i<edges.Count;)
            {
                var r=CrossSection(edges,ref i,gx,gz);
                if(r.Distance>=90) continue;
                double radius=r.Half*(1+.18*grain);
                double edge=r.Distance-radius;
                if(edge>68) continue;
                if(edge<closest) { closest=edge; primary=r; }
                double influence=1-S(Max(0,edge)/68);
                double depth=.5+.35*Sqrt(2*radius);
                double side=Clamp(r.Distance/radius,0,1);
                double cut=depth*(1-Pow(side,2.4));
                double bank=Max(0,edge);
                double lip=(.64+.16*depth)*S(bank/Min(8,radius)) + bank*(.073+.25*S(r.Grade*3));
                double profile=r.Height+lip-cut;
                minimum=Min(minimum,land+Min(0,profile-land)*influence);
                if(!standing && edge>=0)
                    bankTop=Max(bankTop,land+Max(0,profile-land)*(1-S(edge/19)));
                // Treat intersecting channels as a single wetted section. A
                // neighbouring reach cannot place a levee down its centre.
                if(edge<5)
                {
                    double w=1-S((edge+2)/7);
                    total+=r.Height*w; weight+=w;
                }
                wetDepth=Max(wetDepth,cut);
            }
        }
        Vector2 flow=default;
        float rapids=0;
        if(closest<68)
        {
            stage=weight>0 ? total/weight : primary.Height;
            if(standing) stage=lake;
            else if(closest<0)
            {
                // A river owns both the bed and its water surface. Limit
                // excavation to that one profile instead of a second slot.
                land=stage-wetDepth;
            }
            else
            {
                double floor=minimum+(bankTop-land);
                land=Max(floor,stage+Min(.35,closest*.15));
                if(closest>5)
                {
                    double fade=S((closest-5)/63);
                    land=Max(floor,stage+.35+(floor-stage-.35)*fade);
                    stage+=(lake-stage)*fade;
                }
                land=Max(land,stage+.02);
            }
            if(standing)
            {
                land=Min(land,lake-wetDepth*(1-S((lake-land)/3)));
            }
            else if(moving && closest<0)
            {
                var a=Unwarp(u,v); var b=Unwarp(u+primary.DX,v+primary.DZ);
                flow=new Vector2((float)(b.X-a.X),(float)(b.Z-a.Z)).Normalized();
                rapids=(float)S((primary.Grade-.077)*4);
            }
            clearance=standing ? (land-stage)*4 : Min(closest,(land-stage)*4);
        }
        return ((float)land,new Channel(clearance,(float)stage,flow,rapids));
    }
}
