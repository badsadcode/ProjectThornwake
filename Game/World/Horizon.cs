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

// Trees for one distant sector: two cheap clump shapes, tinted per tree. Positions are local to the sector.
sealed class FarForest
{
    public readonly List<Transform3D> Cones=new(), Crowns=new();
    public readonly List<Color> ConeTint=new(), CrownTint=new();
}

partial class Land
{
    // Wake: distant forests beyond the detailed tiles, following the same rules as near trees
    // (forest noise, habitat, treeline, no trees on steep ground or by the water) on a 12 m
    // jittered grid. Thinned to about a third and drawn larger, so canopy cover still matches.
    public FarForest FarTrees(int x0,int z0)
    {
        var f=new FarForest();
        if(!wake) return f;
        const int step=12, n=256/step+1;
        var h=new float[(n+2)*(n+2)];
        for(int j=-1;j<=n;j++) for(int i=-1;i<=n;i++) h[(j+1)*(n+2)+i+1]=Height(x0+i*step,z0+j*step);
        float H(int i,int j)=>h[(j+1)*(n+2)+i+1];
        for(int j=0;j<n-1;j++) for(int i=0;i<n-1;i++)
        {
            uint key=Hash(x0/step+i+7919,z0/step+j-104729);
            double R(int bits)=>(key>>bits&1023)/1023d;
            double x=x0+(i+.5+.8*(R(0)-.5))*step, z=z0+(j+.5+.8*(R(10)-.5))*step;
            float y=H(i,j);
            if(Max(Abs(H(i+1,j)-H(i-1,j)),Abs(H(i,j+1)-H(i,j-1)))/(2*step)>.33f) continue;   // cliffs and scree
            if(y>164+Noise(x,z,88)*44) continue;                                                // treeline
            var water=SampleDivide(x,z,false).Water;
            if(water.Bank<5) continue;
            var zone=Biome(x,z,water.Bank,y,(R(20)-.5)*.13,(Hash(i,j)%1023/1023d-.5)*.13);
            double forest=Noise(x+343,z,75)*zone switch { Region.Redrock=>.34, Region.Sunmeadow=>.45, Region.Fen=>.68, Region.Frostfell=>.8, _=>1 };
            double keep=(.08+S((forest-.29)*2.8)*.62)*(zone is Region.Redrock or Region.Sunmeadow ? .25 : 1);
            if(Hash(i*31+x0,j*17+z0)%10000/10000d>keep) continue;
            double pick=Hash(i+x0*3,j-z0)%100/100d;
            bool cone=zone switch { Region.Frostfell=>true, Region.Pinewood=>pick<.7, Region.Amberwood=>pick<.15, _=>false };
            Color tint=zone switch
            {
                Region.Frostfell=>C("93a9ab"),
                Region.Pinewood=>cone?C("2d5743"):C("4c763b"),
                Region.Amberwood=>cone?C("2d5743"):pick<.45?C("c8802c"):pick<.75?C("d6a334"):pick<.9?C("a4512a"):C("5f8a3e"),
                Region.Fen=>C("6c8950"),
                Region.Redrock=>C("77783a"),
                _=>C("7b9845")
            };
            tint=Tint(tint,.9f+.2f*(float)R(5));
            float size=(float)(.8+.55*R(15))*1.35f;
            var t=new Transform3D(new Basis(V.Up,(float)R(25)*6.28f).Scaled(new V(size,size*(.85f+.3f*(float)R(3)),size)),new V((float)(x-x0),y,(float)(z-z0)));
            if(cone) { f.Cones.Add(t); f.ConeTint.Add(tint); } else { f.Crowns.Add(t); f.CrownTint.Add(tint); }
        }
        return f;
    }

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
    readonly Dictionary<(int x,int z),Task<(Shape Ground,FarForest Trees)>> distantJobs=new();
    ShaderMaterial farTrees;
    Mesh farCone, farCrown;
    // Far clumps: a 12-triangle cone for conifers and a 20-triangle crown for broadleaf trees,
    // white so each instance's tint colours it. One batch per shape per 256 m sector.
    void MakeFarTrees()
    {
        farTrees=ShaderOf("FarTrees");
        Shape cone=new(), crown=new();
        for(int i=0;i<6;i++)
        {
            V a=new V(Mathf.Cos(i*Mathf.Tau/6),0,Mathf.Sin(i*Mathf.Tau/6))*2.4f+V.Up*1.6f, b=new V(Mathf.Cos((i+1)*Mathf.Tau/6),0,Mathf.Sin((i+1)*Mathf.Tau/6))*2.4f+V.Up*1.6f;
            cone.Tri(a,V.Up*10.5f,b,Colors.White); cone.Tri(b,V.Up*1.2f,a,Tint(Colors.White,.7f));
        }
        V[] ring=new V[5];
        for(int i=0;i<5;i++) ring[i]=new V(Mathf.Cos(i*Mathf.Tau/5)*3f,6.2f,Mathf.Sin(i*Mathf.Tau/5)*3f);
        V top=V.Up*9.4f, bottom=V.Up*3f;
        for(int i=0;i<5;i++)
        {
            V a=ring[i], b=ring[(i+1)%5], m=(a+b)*.5f+new V(0,.9f,0)+(a+b).Normalized()*.4f;
            crown.Tri(a,m,b,Colors.White); crown.Tri(a,top,m,Colors.White); crown.Tri(m,top,b,Colors.White);
            crown.Tri(b,bottom,a,Tint(Colors.White,.72f));
        }
        farCone=cone.Bake(farTrees); farCrown=crown.Bake(farTrees);
    }
    void PlantFarTrees(Node3D sector,FarForest trees)
    {
        void Batch(Mesh mesh,List<Transform3D> where,List<Color> tint)
        {
            if(where.Count==0) return;
            var mm=new MultiMesh{ TransformFormat=MultiMesh.TransformFormatEnum.Transform3D, UseColors=true, Mesh=mesh, InstanceCount=where.Count };
            for(int i=0;i<where.Count;i++) { mm.SetInstanceTransform(i,where[i]); mm.SetInstanceColor(i,tint[i]); }
            var batch=Add(sector,new MultiMeshInstance3D{ Multimesh=mm, CastShadow=GeometryInstance3D.ShadowCastingSetting.Off });
            batch.ExtraCullMargin=12;
        }
        Batch(farCone,trees.Cones,trees.ConeTint);
        Batch(farCrown,trees.Crowns,trees.CrownTint);
    }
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
        if(farTrees==null) MakeFarTrees();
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
            farTrees.SetShaderParameter("centre",new Vector2(cx*64+32-ox,cz*64+32-oz));
        }
        if(distantJobs.Count>0)
        {
            foreach(var pair in distantJobs.ToArray())
            {
                if(!pair.Value.IsCompleted) continue;
                distantJobs.Remove(pair.Key);
                if(!farWanted.Contains(pair.Key)) continue;
                var model=Model(this,pair.Value.Result.Ground.Bake(distantMaterial),Origin(pair.Key));
                PlantFarTrees(model,pair.Value.Result.Trees);
                model.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
                skyline[pair.Key]=model;
            }
        }
        while(distantJobs.Count<6 && distantQueue.TryDequeue(out var key))
        {
            var owner=land;
            var sector=key;
            distantJobs[key]=Task.Run(()=>(owner.Skyline(sector.x*256,sector.z*256),owner.FarTrees(sector.x*256,sector.z*256)));
        }
    }
    (int,int,int,int) horizonOffset=(int.MinValue,0,0,0);
}
