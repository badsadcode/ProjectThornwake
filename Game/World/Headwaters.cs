using System;
using System.Collections.Generic;
using System.Linq;
using static System.Math;

// New implementation of the original Thornwake drainage stages, on the
// bounded regions used by this project's streamer. Distances below are metres.
partial class Land
{
    public bool Headwaters => headwaters;
    const int FirstStream=74; // 0.30 km² at the regional 64 m sample spacing
    const double Gradient=.00001;
    static readonly int[] neighbours=[1,Row+1,Row,Row-1,-1,-Row-1,-Row,1-Row];

    static Basin DrainHeadwaters(Basin b)
    {
        int count=b.Bed.Length;
        var order=new int[count];
        var queue=new PriorityQueue<int,(double,int)>();
        for(int pass=0;pass<=10;pass++)
        {
            Array.Fill(b.Down,-2);
            Array.Fill(b.Area,1);
            // The sea is already drained. Only its shoreline seeds the flood.
            for(int k=0;k<count;k++)
            {
                if(b.Bed[k]>0) continue;
                b.Down[k]=-1; b.Spill[k]=0;
                if(k%Row==0 || k%Row==Cells || k<Row || k>=count-Row) continue;
                foreach(int offset in neighbours)
                    if(b.Bed[k+offset]>0) { queue.Enqueue(k,(0,k)); break; }
            }
            int n=0;
            while(queue.TryDequeue(out int k,out _))
            {
                if(b.Bed[k]>0) order[n++]=k;
                foreach(int offset in neighbours)
                {
                    int next=k+offset;
                    if(b.Down[next]!=-2) continue;
                    b.Down[next]=k;
                    double surface=Max(b.Bed[next],b.Spill[k]+Gradient);
                    b.Spill[next]=surface;
                    queue.Enqueue(next,(surface,next));
                }
            }
            // A flood predecessor is a valid escape path but is often a poor
            // channel. Reroute to the steepest drop per metre after filling.
            for(int a=n-1;a>=0;a--)
            {
                int k=order[a];
                double steepest=0;
                for(int d=0;d<8;d++)
                {
                    int next=k+neighbours[d];
                    double grade=(b.Spill[k]-b.Spill[next])*((d&1)==0?1:.7071067811865476);
                    if(grade<=steepest) continue;
                    b.Down[k]=next; steepest=grade;
                }
                b.Area[b.Down[k]]+=b.Area[k];
            }
            if(pass==10) break;
            for(int a=0;a<n;a++)
            {
                int k=order[a], dest=b.Down[k];
                bool diagonal=Abs(dest-k)!=1 && Abs(dest-k)!=Row;
                double power=.006*Sqrt(b.Area[k]/(diagonal?2d:1d));
                double drop=Max(0,b.Bed[k]-Max(0,b.Bed[dest]));
                b.Bed[k]-=drop*power/(1+power);
            }
        }
        KeepLakes(b);
        TraceNetwork(b);
        return b;
    }

    static void KeepLakes(Basin b)
    {
        int budget=(int)(b.Bed.Count(v=>v>0)*.03);
        var bodies=new List<(List<int> cells,double volume,double depth,double outlet)>();
        var seen=new bool[b.Bed.Length];
        for(int start=0;start<seen.Length;start++)
        {
            if(seen[start] || b.Spill[start]-b.Bed[start]<.01 || b.Bed[start]<=0) continue;
            var cells=new List<int>{start};
            seen[start]=true;
            double sum=0, deepest=0, outlet=double.PositiveInfinity;
            for(int j=0;j<cells.Count;j++)
            {
                int k=cells[j];
                double depth=b.Spill[k]-b.Bed[k];
                sum+=depth; deepest=Max(deepest,depth); outlet=Min(outlet,b.Spill[k]);
                foreach(int step in neighbours)
                {
                    int m=k+step;
                    if(seen[m] || b.Bed[m]<=0 || b.Spill[m]-b.Bed[m]<.01) continue;
                    seen[m]=true; cells.Add(m);
                }
            }
            bodies.Add((cells,sum,deepest,outlet));
        }
        b.LakeId=new int[b.Bed.Length];
        int id=0;
        foreach(var body in bodies.OrderByDescending(c=>c.volume))
        {
            if(body.cells.Count<4 || body.depth<8 || body.cells.Count>budget)
            {
                foreach(int k in body.cells) b.Bed[k]=b.Spill[k];
                continue;
            }
            budget-=body.cells.Count;
            id++;
            foreach(int k in body.cells)
            {
                b.LakeId[k]=id;
                b.Surface[k]=body.outlet;
                b.Lakes.Add(k);
            }
        }
        // Lake planes continue into the bank for interpolation. No plane is
        // assigned to dry uplands from the runoff elevation alone.
        for(int k=0;k<b.Bed.Length;k++)
        {
            if(b.Bed[k]>b.Bed[b.Summit]) b.Summit=k;
            if(b.LakeId[k]!=0 || b.Bed[k]<=0) continue;
            foreach(int step in neighbours)
            {
                int m=k+step;
                if(b.LakeId[m]>0) b.Surface[k]=Max(b.Surface[k],Min(b.Bed[k],b.Surface[m]));
            }
        }
    }

    static bool HasStream(Basin b,int k) =>
        k>=0 && b.Bed[k]>0 && b.LakeId[k]==0 && b.Area[k]>=FirstStream;

    static void TraceNetwork(Basin b)
    {
        int size=b.Bed.Length;
        int[] donors=new int[size], fromLake=new int[size];
        Array.Fill(fromLake,-1);
        for(int k=0;k<size;k++)
        {
            int m=b.Down[k];
            if(!HasStream(b,m)) continue;
            if(HasStream(b,k)) donors[m]++;
            else if(b.LakeId[k]>0 && b.Area[k]>=FirstStream) fromLake[m]=k;
        }
        int reachId=0;
        for(int k=0;k<size;k++)
        {
            if(!HasStream(b,k) || donors[k]==1 && fromLake[k]<0) continue;
            if(donors[k]>1) b.Junctions.Add(k);
            List<int> chain=new();
            if(fromLake[k]>=0) chain.Add(fromLake[k]);
            int m=k;
            do
            {
                chain.Add(m);
                if(b.Area[m]>FirstStream*2 && b.Spill[m]>1) b.Runs.Add(m);
                m=b.Down[m];
            } while(HasStream(b,m) && donors[m]==1 && fromLake[m]<0);
            if(m>=0) chain.Add(m);
            if(chain.Count>=2) SmoothChannel(b,chain,++reachId);
        }
    }

    static double Spline(double a,double b,double c,double d,double f)
    {
        // Cubic Hermite with centred endpoint tangents (Catmull-Rom).
        double m=(c-a)*.5,n=(d-b)*.5;
        return b+f*(m+f*(3*(c-b)-2*m-n+f*(m+n-2*(c-b))));
    }

    static void SmoothChannel(Basin b,List<int> path,int id)
    {
        int last=path.Count-1;
        double[] x=new double[last+1],z=new double[last+1],surface=new double[last+1],width=new double[last+1];
        for(int j=0;j<=last;j++)
        {
            int k=path[j];
            x[j]=k%Row; z[j]=k/Row;
            double stage=b.LakeId[k]>0?b.Surface[k]:b.Spill[k];
            surface[j]=j==0?stage:Min(surface[j-1],stage);
            // Half-width in metres. Wake: width grows with the square root of catchment,
            // from a 3.5 m creek at 0.3 km² to about 28 m where a region's river is 4 km².
            width[j]=b.Wake ? Clamp(8.4*Sqrt(b.Area[k]*.004096)-2.8,1.7,32)
                            : Clamp(6.6*Sqrt(b.Area[k]*.004096),4.8,20);
        }
        // Keep the ends shared at junctions. Smooth the interior of each
        // chain, not each grid edge in isolation.
        for(int pass=0;pass<2;pass++)
        {
            double px=x[0],pz=z[0];
            for(int j=1;j<last;j++)
            {
                double oldX=x[j],oldZ=z[j];
                x[j]+=.2*(px+x[j+1]-2*oldX);
                z[j]+=.2*(pz+z[j+1]-2*oldZ);
                px=oldX;pz=oldZ;
            }
        }
        for(int j=0;j<last;j++)
        {
            int a=Max(0,j-1),d=Min(last,j+2);
            double At(double[] v,double t)=>Spline(v[a],v[j],v[j+1],v[d],t);
            double x0=x[j],z0=z[j];
            const int pieces=4;
            double fall=(surface[j]-surface[j+1])/pieces;
            double widen=(width[j+1]-width[j])/pieces;
            double gentle=1-S(fall/1.1);
            for(int step=1;step<=pieces;step++)
            {
                double t=(double)step/pieces;
                double x1=At(x,t),z1=At(z,t);
                double dx=x[j+1]-x[j],dz=z[j+1]-z[j];
                double bend=(b.Wake?.15:.095)*gentle*Sin((j+t)*2.1+id)*Sin(PI*(j+t)/last);
                x1-=dz*bend; z1+=dx*bend;
                dx=x1-x0; dz=z1-z0;
                double len=dx*dx+dz*dz;
                if(len<1e-14) continue;
                Reach r=new(x0,z0,dx,dz,len,surface[j]-fall*(step-1),fall,
                    width[j]+widen*(step-1),widen,id);
                for(int ix=Max(0,(int)Floor(Min(x0,x1)-1.5));ix<=Min(Cells-1,(int)Floor(Max(x0,x1)+1.5));ix++)
                    for(int iz=Max(0,(int)Floor(Min(z0,z1)-1.5));iz<=Min(Cells-1,(int)Floor(Max(z0,z1)+1.5));iz++)
                        (b.Channels[ix+Row*iz]??=new()).Add(r);
                x0=x1; z0=z1;
            }
        }
    }
}
