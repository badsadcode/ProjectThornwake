using Godot;
using static System.Math;

// Sample the drainage map in a bent coordinate frame. The inverse is also
// used by the flight tour, so lookouts follow the actual rivers in each seed.
partial class Land
{
    readonly double axis=(uint)seed*2.39996323 % Tau;
    (double U,double V) Warp(double x,double z)
    {
        double c=Cos(axis),s=Sin(axis);
        double u=c*x+s*z,v=c*z-s*x;
        // Reversible shears keep every drainage path continuous.
        u+=Distort(v,113);
        v+=Distort(u,-370);
        return (u,v);
    }
    double Distort(double t,int phase) => 450*(Noise(t,phase,1090)-.5)
        +75*(Noise(t,phase,173)-.5)+15*(Noise(t,phase,42)-.5);
    (double X,double Z) Unwarp(double u,double v)
    {
        v-=Distort(u,-370);
        u-=Distort(v,113);
        return (Cos(axis)*u-Sin(axis)*v,Sin(axis)*u+Cos(axis)*v);
    }

    static double Surface(double[] values,int k,double a,double b) =>
        (values[k]*(1-a)+values[k+1]*a)*(1-b)+(values[k+Row]*(1-a)+values[k+Row+1]*a)*b;

    (float Height,Channel Water) SampleDivide(double x,double z,bool movement)
    {
        if (v2 != null) return IslesSample(x,z,movement);   // the Isles family: v2's terrain (Isles.cs)
        var (u,v)=Warp(x,z);
        int i=(int)Floor(u/RegionSpan+.5), j=(int)Floor(v/RegionSpan+.5);
        var map=BasinAt(i,j);
        double gx=Clamp((u-i*RegionSpan)/64+64,0,Cells-1e-8);
        double gz=Clamp((v-j*RegionSpan)/64+64,0,Cells-1e-8);
        int k=(int)gz*Row+(int)gx;
        double fx=gx-(int)gx,fz=gz-(int)gz;
        double sx=.56*fx+.44*S(fx), sz=.56*fz+.44*S(fz);
        double h=Surface(map.Bed,k,sx,sz), level=Surface(map.Surface,k,sx,sz);
        double ridge=S((h-41)/128);
        double ribs=1-Abs(Noise(.71*x+.7*z,.71*z-.7*x,48)*2-1);
        double relief=(ribs-.49)*(4+ridge*24)+(Noise(x+39,z,17)-.5)*(1.3+ridge*6)
            +(Noise(x,z-176,7)-.5)*(.48+ridge*2);
        if(headwaters) return SampleHeadwaters(map,k,gx,gz,u,v,x,z,h,level,relief,movement);
        // Keep the outline of drowned basins irregular without adding spikes to beaches.
        h+=relief*(.35+.65*S((h-level)/9));
        double bank=(h-level)*4;
        double distance=60,river=0,grade=0;
        Reach chosen=default;
        if(map.Channels[k] is { } reaches)
        {
            foreach(var r in reaches)
            {
                double a=gx-r.X,b=gz-r.Z;
                double t=Clamp((a*r.Dx+b*r.Dz)/r.Length2,0,1);
                a-=t*r.Dx; b-=t*r.Dz;
                double d=Sqrt(a*a+b*b)*64-r.Width-r.Widen*t;
                if(d>=distance) continue;
                distance=d; chosen=r; river=r.Start-t*r.Fall;
                grade=r.Fall/(64*Sqrt(r.Length2));
            }
        }
        Vector2 flow=default;
        float rapids=0;
        if(distance<42)
        {
            double shelf=1-S(distance/42);
            double thalweg=river+Min(0,distance*.37)+Max(0,distance)*(.14+.55*S(grade*3));
            // Incision only removes material. Raising a submerged lake floor
            // to the river datum left spurious parallel levees across deep water.
            h+=Min(0,thalweg-h)*shelf;
            level+=(river-level)*shelf;
            bank=Min(distance,(h-level)*4);
            if(movement && distance<4 && grade>0)
            {
                var a=Unwarp(u,v);
                var b=Unwarp(u+chosen.Dx,v+chosen.Dz);
                flow=new Vector2((float)(b.X-a.X),(float)(b.Z-a.Z)).Normalized();
                rapids=(float)S((grade-.084)*4.1);
            }
        }
        return ((float)h,new Channel(bank,(float)level,flow,rapids));
    }

    (double X,double Z,float Yaw) RiverView(int index)
    {
        var b=BasinAt(0,0);
        int Pick(System.Collections.Generic.List<int> list)
        {
            int best=b.Summit;
            double score=double.NegativeInfinity;
            foreach(int n in list)
            {
                if(Abs(n%Row-64)>41 || Abs(n/Row-64)>41 || b.Down[n]<0) continue;
                if(index!=1 && b.Spill[n]-b.Bed[n]>.1) continue;
                double relief=0, wet=0;
                for(int dx=-4;dx<=4;dx+=2) for(int dz=-4;dz<=4;dz+=2)
                {
                    int s=n+dx+dz*Row;
                    relief=Max(relief,b.Bed[s]-b.Spill[n]);
                    if(b.Bed[s]<b.Spill[s]) wet++;
                }
                double value=Min(130,relief)*.48+Min(70,b.Area[n])*.55
                    -Abs(wet-(index==1?11:2))*7-Abs(70-b.Spill[n])*.15;
                if(value>score) { score=value; best=n; }
            }
            return best;
        }
        int k=index switch { 0=>Pick(b.Runs),1=>Pick(b.Lakes),2=>Pick(b.Junctions),_=>b.Summit };
        (double X,double Z) Point(int n) => Unwarp((n%Row-64)*64,(n/Row-64)*64);
        var p=Point(k);
        var q=Point(b.Down[k]>=0?b.Down[k]:k);
        return (p.X,p.Z,(float)Atan2(q.X-p.X,p.Z-q.Z));
    }
}
