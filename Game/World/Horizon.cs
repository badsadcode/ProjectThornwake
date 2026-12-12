using Godot;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using static System.Math;
using static Shape;
using V = Godot.Vector3;

partial class Land
{
    // One background job per 256 m sector. Sample shared boundaries in world
    // coordinates so neighbouring sectors meet even at continental distances.
    public Shape Skyline(int x0,int z0)
    {
        Shape m=new();
        const int stride=32;
        if(wake) return WakeSkyline(m,x0,z0,stride);
        V Point(int x,int z) => new(x,Top(x0+x,z0+z),z);
        V[] row=new V[9];
        for(int i=0;i<9;i++) row[i]=Point(i*stride,0);
        for(int z=0;z<256;z+=stride)
        {
            V a=row[0], d=Point(0,z+stride);
            row[0]=d;
            for(int i=1;i<=8;i++)
            {
                V b=row[i], c=Point(i*stride,z+stride);
                double x=x0+i*stride-16, t=z0+z+16;
                float h=(a.Y+b.Y+c.Y+d.Y)*.25f;
                var w=Water(x,t);
                Color col=Tint(Soil(x,t,w.Bank,h),.82f);
                col=col.Lerp(C("777777"),Mathf.SmoothStep(11,39,Max(Abs(c.Y-a.Y),Abs(b.Y-d.Y))));
                col=col.Lerp(C("d3dcdb"),Mathf.SmoothStep(94,132,h));
                if(w.Bank<0 && h<w.Level+2) col.A=0;
                m.Quad(a,b,c,d,col);
                a=b; d=c; row[i]=c;
            }
        }
        return m;
    }
}

partial class Land
{
    // Wake: colour per corner, like the near tiles, so distant slopes and snow have no 32 m squares.
    // Water squares keep alpha 0 on all four corners for the Horizon shader.
    Shape WakeSkyline(Shape m,int x0,int z0,int stride)
    {
        const int n=9;
        var p=new V[n*n]; var col=new Color[n*n];
        for(int j=0;j<n;j++) for(int i=0;i<n;i++) p[j*n+i]=new(i*stride,Top(x0+i*stride,z0+j*stride),j*stride);
        float Y(int i,int j)=>p[Clamp(j,0,n-1)*n+Clamp(i,0,n-1)].Y;
        for(int j=0;j<n;j++) for(int i=0;i<n;i++)
        {
            double x=x0+i*stride, t=z0+j*stride;
            float h=Y(i,j), grade=Max(Abs(Y(i+1,j)-Y(i-1,j)),Abs(Y(i,j+1)-Y(i,j-1)))*.5f;
            var c=Tint(Soil(x,t,Water(x,t).Bank,h),.82f);
            col[j*n+i]=c.Lerp(C("777777"),Mathf.SmoothStep(11,39,grade));
        }
        var clear=new Color(0,0,0,0);
        for(int j=0;j<n-1;j++) for(int i=0;i<n-1;i++)
        {
            V a=p[j*n+i], b=p[j*n+i+1], c=p[(j+1)*n+i+1], d=p[(j+1)*n+i];
            var w=Water(x0+i*stride+16,z0+j*stride+16);
            float h=(a.Y+b.Y+c.Y+d.Y)*.25f;
            if(w.Bank<0 && h<w.Level+2) m.Quad(a,b,c,d,clear);
            else m.Quad(a,b,c,d,col[j*n+i],col[j*n+i+1],col[(j+1)*n+i+1],col[(j+1)*n+i]);
        }
        return m;
    }
}

public partial class Main
{
    readonly Dictionary<(int x,int z),MeshInstance3D> skyline=new();
    readonly Dictionary<(int x,int z),Task<Shape>> distantJobs=new();
    readonly Queue<(int x,int z)> distantQueue=new();
    readonly HashSet<(int x,int z)> farWanted=new();
    ShaderMaterial distantMaterial;
    Land horizonLand;
    (int x,int z,int extent) horizonCentre;
    void DistantLand()
    {
        int hx=(int)Floor(data.X/256),hz=(int)Floor(data.Z/256);
        int extent=land.Atlas ? (quality?8:5) : 0;
        if(horizonLand!=land)
        {
            foreach(var mesh in skyline.Values) mesh.QueueFree();
            skyline.Clear(); distantJobs.Clear(); distantQueue.Clear(); farWanted.Clear();
            horizonCentre=default; horizonLand=land;
        }
        if(extent==0) return;
        distantMaterial ??= ShaderOf("Horizon");
        V Origin((int x,int z) key) => new(key.x*256-ox,0,key.z*256-oz);
        if(horizonCentre!=(hx,hz,extent))
        {
            horizonCentre=(hx,hz,extent);
            farWanted.Clear(); distantQueue.Clear();
            for(int r=2;r<=extent;r++) for(int i=-r;i<=r;i++) for(int j=-r;j<=r;j++)
            {
                if(Max(Abs(i),Abs(j))!=r || i*i+j*j>(extent+1)*(extent+1)) continue;
                var key=(hx+i,hz+j);
                farWanted.Add(key);
                if(!skyline.ContainsKey(key)&&!distantJobs.ContainsKey(key)) distantQueue.Enqueue(key);
            }
            foreach(var key in skyline.Keys.ToArray())
                if(!farWanted.Contains(key)) { skyline[key].QueueFree(); skyline.Remove(key); }
        }
        if (horizonOffset!=(ox,oz,cx,cz))
        {
            horizonOffset=(ox,oz,cx,cz);
            foreach(var pair in skyline) pair.Value.Position=Origin(pair.Key);
            distantMaterial.SetShaderParameter("centre",new Vector2(cx*64+32-ox,cz*64+32-oz));
        }
        if(distantJobs.Count>0)
        {
            foreach(var pair in distantJobs.ToArray())
            {
                if(!pair.Value.IsCompleted) continue;
                distantJobs.Remove(pair.Key);
                if(!farWanted.Contains(pair.Key)) continue;
                var model=Model(this,pair.Value.Result.Bake(distantMaterial),Origin(pair.Key));
                model.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
                skyline[pair.Key]=model;
            }
        }
        while(distantJobs.Count<6 && distantQueue.TryDequeue(out var key))
        {
            var owner=land;
            var sector=key;
            distantJobs[key]=Task.Run(()=>owner.Skyline(sector.x*256,sector.z*256));
        }
    }
    (int,int,int,int) horizonOffset=(int.MinValue,0,0,0);
}
