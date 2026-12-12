using Godot;
using System;
using System.Collections.Generic;
using System.Threading;
using static System.Math;

// Each hydrological region ends in deep water. The same horizontal distortion
// applies to the bed, banks and channels. No routing depends on loaded tiles.
partial class Land
{
    public bool Divide => divide;
    const int Cells=128, Row=Cells+1, RegionSpan=Cells*64;
    readonly record struct Reach(double X,double Z,double Dx,double Dz,double Length2,
        double Start,double Fall,double Width,double Widen,int Id=0);
    sealed class Basin
    {
        public readonly double[] Bed=new double[Row*Row], Spill=new double[Row*Row];
        public readonly double[] Surface=new double[Row*Row];
        public readonly int[] Down=new int[Row*Row], Area=new int[Row*Row];
        public readonly List<Reach>[] Channels=new List<Reach>[Row*Row];
        public readonly List<int> Lakes=new(), Junctions=new(), Runs=new();
        public int[] LakeId;
        public int Summit;
        public bool Wake; // Wake family: rivers sized by catchment, livelier meanders
    }
    readonly Dictionary<(int,int),Lazy<Basin>> basins=new();
    readonly Queue<(int,int)> basinOrder=new();
    [ThreadStatic] static (WeakReference<Land> Owner,int I,int J,Basin Map) recent;
    Basin BasinAt(int i,int j)
    {
        if(recent.I==i && recent.J==j && recent.Owner!=null && recent.Owner.TryGetTarget(out var owner) && owner==this)
            return recent.Map;
        Lazy<Basin> entry;
        lock(basins)
        {
            if(!basins.TryGetValue((i,j),out entry))
            {
                if(basins.Count>=12) basins.Remove(basinOrder.Dequeue());
                basinOrder.Enqueue((i,j));
                basins[(i,j)]=entry=new Lazy<Basin>(()=>Route(i,j),LazyThreadSafetyMode.ExecutionAndPublication);
            }
        }
        var result=entry.Value;
        recent=(new WeakReference<Land>(this),i,j,result);
        return result;
    }

    // Long broken folds, secondary spurs and a continental shelf. The shoreline
    // separates catchments before the flood, including around offshore islands.
    double Uplift(double x,double z,double edge)
    {
        double u=x+490*(Noise(x-229,z,735)-.5);
        double v=z+405*(Noise(x,z+791,685)-.5);
        double shelf=Noise(.8*u+.6*v,.8*v-.6*u,1240);
        double massif=S((Noise(u+1907,v-2141,870)-.29)*1.95);
        double fold=1-Abs(Noise(u,v*.44+614,372)*2-1);
        double ridge=fold*fold;
        double spurs=Noise(u*.6-v*.8,u*.8+v*.6,222);
        double h=(shelf-.405)*191 + 41*(Noise(u,v,345)-.5)
            +massif*(32+ridge*(118+127*spurs)) + (spurs-.5)*(22+massif*30);
        double boundary=285+880*Noise(x+475,z,611);
        return -39+S(edge/boundary)*(h+39);
    }

    Basin Route(int i,int j)
    {
        Basin b=new(){Wake=wake};
        for(int z=0;z<Row;z++) for(int x=0;x<Row;x++)
        {
            int k=x+z*Row;
            double edge=64*Min(Min(x,z),Min(Cells-x,Cells-z));
            b.Bed[k]=Uplift(i*RegionSpan+(x-64)*64,j*RegionSpan+(z-64)*64,edge);
        }
        if(headwaters) return DrainHeadwaters(b);
        int[] order=new int[b.Bed.Length];
        // Priority flood from the open boundary. A depression fills to its lowest
        // outlet. Stable index tie breaks make flat lakes repeatable across loads.
        void Flood()
        {
            Array.Fill(b.Down,-2);
            Array.Fill(b.Area,1);
            PriorityQueue<int,(double,int)> queue=new();
            for(int k=0;k<b.Bed.Length;k++)
                if(k%Row==0 || k%Row==Cells || k/Row==0 || k/Row==Cells)
                {
                    b.Down[k]=-1; b.Spill[k]=0; queue.Enqueue(k,(0,k));
                }
            int count=0;
            while(queue.TryDequeue(out int k,out _))
            {
                order[count++]=k;
                int x=k%Row,z=k/Row;
                for(int dz=-1;dz<=1;dz++) for(int dx=-1;dx<=1;dx++)
                {
                    if((uint)(x+dx)>Cells || (uint)(z+dz)>Cells) continue;
                    int n=k+dx+dz*Row;
                    if(b.Down[n]!=-2) continue;
                    b.Down[n]=k;
                    double surface=Max(b.Bed[n],b.Spill[k]);
                    b.Spill[n]=surface;
                    queue.Enqueue(n,(surface,n));
                }
            }
            for(int k=count-1;k>=0;k--)
            {
                int n=order[k],dest=b.Down[n];
                if(dest>=0) b.Area[dest]+=b.Area[n];
            }
        }
        // Incise connected valleys and relax their sides before routing again.
        for(int pass=0;pass<2;pass++)
        {
            Flood();
            double[] cut=new double[b.Bed.Length];
            foreach(int k in order)
            {
                int next=b.Down[k];
                if(next<0 || b.Spill[k]<=0) continue;
                double slope=Max(0,b.Bed[k]-b.Spill[next]);
                double incision=Min(slope*.65,Log(1+b.Area[k])*(1.9+Min(3,slope*.1)));
                cut[k]=Max(cut[k],incision);
                for(int dz=-1;dz<=1;dz++) for(int dx=-1;dx<=1;dx++)
                {
                    int n=k+dx+dz*Row;
                    cut[n]=Max(cut[n],Min(incision*.47,Max(0,b.Bed[n]-b.Bed[k])*.23));
                }
            }
            for(int k=0;k<cut.Length;k++) b.Bed[k]-=cut[k];
        }
        Flood();
        int[] feeds=new int[order.Length];
        foreach(int k in order)
        {
            if(b.Bed[k]>b.Bed[b.Summit]) b.Summit=k;
            if(b.Spill[k]>1 && b.Spill[k]-b.Bed[k]>2) b.Lakes.Add(k);
            int next=b.Down[k];
            if(next<0 || b.Area[k]<13 || b.Spill[k]<=0) continue;
            if(++feeds[next]==2 && b.Spill[next]>0) b.Junctions.Add(next);
            if(b.Area[k]>28 && b.Spill[k]>b.Spill[next] && b.Spill[k]-b.Spill[next]<16) b.Runs.Add(k);
            double x=k%Row,z=k/Row;
            double dx=next%Row-x,dz=next/Row-z;
            double Width(int id) => Min(24,2.4+Sqrt(b.Area[id])*.99);
            double width=Width(k);
            var reach=new Reach(x,z,dx,dz,dx*dx+dz*dz,b.Spill[k],b.Spill[k]-b.Spill[next],
                width,Min(Width(next),width+4)-width);
            for(int a=-2;a<=1;a++) for(int c=-2;c<=1;c++)
            {
                if((uint)(x+a)>=Cells || (uint)(z+c)>=Cells) continue;
                (b.Channels[k+a+c*Row]??=new()).Add(reach);
            }
        }
        // Extend a lake's level one sample under its shore for interpolation.
        for(int k=0;k<b.Bed.Length;k++)
        {
            if(b.Spill[k]<=0) continue;
            if(b.Bed[k]<b.Spill[k]) { b.Surface[k]=b.Spill[k]; continue; }
            double under=Max(0,b.Bed[k]-36);
            for(int dz=-1;dz<=1;dz++) for(int dx=-1;dx<=1;dx++)
            {
                int n=k+dx+dz*Row;
                if(b.Bed[n]<b.Spill[n])
                    under=Min(b.Bed[k],b.Spill[n]);
            }
            b.Surface[k]=under;
        }
        return b;
    }
}
