using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using V = Godot.Vector3;

// Reference shot board: `--path . -- test look [family] [night]`, family = headwaters (default) or wake.
// `night` shoots only the lights-of-home views: a homestead by the landing and the nearest village.
// Captures the same views of seeds 911 and 1729 so visual changes are judged side by side.
// Shots land in Artifacts/Captures as view<family>-<seed>-<name>.png.
public partial class Main
{
    const int LookStart=9000;
    readonly Queue<(string Name,Action Setup)> lookShots=new();
    string lookFamily, lookCurrent;
    int lookSettle;

    void TestLook()
    {
        if(frame==LookStart)
        {
            var args=OS.GetCmdlineUserArgs();
            lookFamily=args.Contains("isles")?"isles":args.Contains("wake")?"wake":"headwaters";
            ui.Visible=false;
            if(args.Contains("pieces")) { QueuePieces(); return; }
            if(args.Contains("pier")) { QueuePier(); return; }
            if(args.FirstOrDefault(a=>a.EndsWith(".json")) is { } saved) { QueueSaved(saved); return; }
            foreach(int seed in new[]{911,1729}) if(args.Contains("night")) QueueNight(seed); else QueueLook(seed);
        }
        if(lookCurrent!=null)
        {
            if(StreamBusy) { lookSettle=0; lookStreamed=lookClock.Elapsed.TotalSeconds; return; }
            if(++lookSettle<40) return; // let fades, shadows, LOD swaps and the sky radiance (several frames) finish
            Snapshot($"{lookFamily}-{lookCurrent}");
            GD.Print("LOOK ",lookFamily,"-",lookCurrent,System.FormattableString.Invariant($"   streamed in {lookStreamed:0.0} s"));
            lookCurrent=null;
        }
        if(lookShots.Count==0) { GetTree().Quit(fail?1:0); return; }
        var (name,setup)=lookShots.Dequeue();
        // A shot whose setup throws would silently capture the previous camera; fail loudly instead.
        try { setup(); }
        catch(Exception e) { GD.PrintErr($"LOOK setup failed for {name}: {e}"); Check(false,$"shot {name} set up"); }
        lookCurrent=name; lookSettle=0; lookStreamed=0; lookClock.Restart();
    }
    readonly System.Diagnostics.Stopwatch lookClock=new(); double lookStreamed;

    void QueueLook(int seed)
    {
        void View(int index,float lift,float tilt)
        {
            var v=land.Viewpoint(index);
            data.X=v.X; data.Z=v.Z; data.Yaw=v.Yaw;
            altitude=land.Top(data.X,data.Z)+lift; pitch=tilt; map=false;
        }
        lookShots.Enqueue(($"{seed}-ground",()=>
        {
            if(Flying) ToggleFlight();
            StartWorld(seed,lookFamily);
            hero.Rotation=new(0,Mathf.Pi-data.Yaw,0);
        }));
        string[] names=["river","lake","fork","summit"];
        for(int i=0;i<4;i++)
        {
            int index=i;
            lookShots.Enqueue(($"{seed}-{names[i]}",()=>{ if(!Flying) ToggleFlight(); data.Hour=15; View(index,124,.49f); }));
        }
        lookShots.Enqueue(($"{seed}-lakeshore",()=>View(1,26,.28f)));
        lookShots.Enqueue(($"{seed}-riverside",()=>View(0,14,.2f)));
        lookShots.Enqueue(($"{seed}-wading",()=>{ data.Hour=15; View(0,3.2f,.42f); }));
        lookShots.Enqueue(($"{seed}-eyelevel",()=>View(0,1.7f,.04f)));
        lookShots.Enqueue(($"{seed}-rain",()=>{ data.Hour=14; storm=1; View(0,9,.3f); }));
        lookShots.Enqueue(($"{seed}-dawn",()=>{ storm=0; data.Hour=6.7f; View(0,30,.12f); }));
        lookShots.Enqueue(($"{seed}-dusk",()=>{ data.Hour=17.7f; View(2,60,.22f); }));
    }

    // `-- test look pier`: the joinery test's pier on the 1729 reach lake (an older, non-atlas world),
    // in Tom's afternoon light, turning a full circle so one view faces the sun.
    void QueuePier()
    {
        for(int i=0;i<4;i++)
        {
            int k=i;
            lookShots.Enqueue(($"pier-{k*90}",()=>
            {
                if(k==0) { Begin("reach-1729-32.json"); pierYaw=data.Yaw; }
                data.Hour=16.28f; storm=0; data.Yaw=pierYaw+k*Mathf.Pi/2; pitch=.12f; map=false;
                hero.Rotation=new(0,Mathf.Pi-data.Yaw,0);
            }));
        }
        lookShots.Enqueue(("pier-high",()=>{ if(!Flying) ToggleFlight(); data.Yaw=pierYaw; altitude=land.Top(data.X,data.Z)+140; pitch=.35f; }));
    }
    float pierYaw;

    // `-- test look <save>.json`: open a save copied into user://verification/, print what is under the
    // traveller's feet, and shoot the view as saved. For reproducing a player's screenshot.
    void QueueSaved(string file)
    {
        lookShots.Enqueue(($"saved-{file.Replace(".json","")}",()=>
        {
            Begin(file);
            double x=data.X, z=data.Z;
            GD.Print(System.FormattableString.Invariant($"SAVED at {x:0.0},{z:0.0} {data.Hour:0.00}h  height {land.Height(x,z):0.00}  level {land.Level(x,z):0.00}  depth {land.Depth(x,z):0.00}  floor {FloorY(x,z):0.00}  footing {data.Footing:0.00}  hero {hero.Position.Y:0.00}  blocked {Blocked(x,z)}  rapids {land.Water(x,z,true).Rapids:0.00}  bank {land.Bank(x,z):0.00}"));
            double gx=Math.Floor(x/2)*2, gz=Math.Floor(z/2)*2;
            GD.Print(System.FormattableString.Invariant($"SAVED grid corners {land.Height(gx,gz):0.00} {land.Height(gx+2,gz):0.00} {land.Height(gx+2,gz+2):0.00} {land.Height(gx,gz+2):0.00}  at {(x-gx):0.00},{(z-gz):0.00}"));
            for(int k=-3;k<=3;k++) GD.Print(System.FormattableString.Invariant($"SAVED  dx {k*2,3}  height {land.Height(x+k*2,z):0.00}  level {land.Level(x+k*2,z):0.00}"));
        }));
        // The same view with fog off, then with the distance haze off (F8's layers), to tell atmosphere from colour.
        lookShots.Enqueue(($"saved-{file.Replace(".json","")}-nofog",()=>
        {
            lookDebug=2; double x=data.X, z=data.Z;
            var near=loaded.Values.Where(v=>v.key.Lod==0).ToList();
            GD.Print($"SAVED near tiles {near.Count}  tufts per tile {(near.Count>0?near.Average(v=>v.tile.TuftAt.Count):0):0}  most {(near.Count>0?near.Max(v=>v.tile.TuftAt.Count):0)}");
            if(loaded.TryGetValue(((int)Math.Floor(x/64),(int)Math.Floor(z/64)),out var here))
                GD.Print($"SAVED tile lod {here.key.Lod} tufts {here.tile.TuftAt.Count} drawn {(here.node.FindChild("Tufts",false,false) is MultiMeshInstance3D t ? t.Multimesh.InstanceCount : -1)}");
        }));
        lookShots.Enqueue(($"saved-{file.Replace(".json","")}-nohaze",()=>lookDebug=5));
        lookShots.Enqueue(($"saved-{file.Replace(".json","")}-again",()=>lookDebug=0));
    }

    // `-- test look wake pieces`: every workshop piece laid out on open ground, plus the catalogue.
    void QueuePieces()
    {
        double ox0=0, oz0=0;
        void Look(double dx,double dz,float lift,float tilt,float yaw)
        {
            data.X=ox0+dx; data.Z=oz0+dz; data.Yaw=yaw; altitude=land.Top(data.X,data.Z)+lift; pitch=tilt; data.Hour=14; storm=0; map=false;
        }
        lookShots.Enqueue(("pieces-front",()=>
        {
            if(Flying) ToggleFlight();
            StartWorld(911,"wake");
            ox0=land.Landing.X; oz0=land.Landing.Z-14;
            data.Pieces.Clear();
            int i=0;
            foreach(var part in Part.All)
            {
                double x=ox0+(i%8-3.5)*4, z=oz0-(i/8)*5;
                data.Pieces.Add(new Timber(part,x,land.Height(x,z)+part.Lift,z,0));
                i++;
            }
            StreamTimber(); ToggleFlight(); ui.Visible=false;
            Look(0,9,4.5f,.32f,0);
        }));
        lookShots.Enqueue(("pieces-side",()=>Look(19,4,6f,.4f,-1.1f)));
        // The camp pieces up close: a little camp by the landing, a lean-to with a fire in front.
        void Camp(float hour)
        {
            if(!data.Pieces.Any(p=>p.Kind.Id=="lean_to" && p.Z>oz0+5))
            {
                double fx=ox0-.6, fz=oz0+8.6, lx=ox0+1.4, lz=oz0+7;
                data.Pieces.Add(new Timber(Part.Get("campfire"),fx,land.Height(fx,fz),fz,0));
                data.Pieces.Add(new Timber(Part.Get("lean_to"),lx,land.Height(lx,lz),lz,-.5f));
                StreamTimber();
            }
            Look(1.2,13.5,1.5f,.22f,0); data.Hour=hour;
        }
        lookShots.Enqueue(("pieces-camp",()=>Camp(14)));
        lookShots.Enqueue(("pieces-camp-dusk",()=>Camp(19.4f)));
        // Wedge walls: a steep shed roof on two walls, closed at both ends by steep wedges (one turned round).
        lookShots.Enqueue(("pieces-wedges",()=>
        {
            double bx=ox0-6, bz=oz0+9; float gy=land.Ground(bx,bz);
            foreach(var p in new[]{
                new Timber(Part.Get("floor"),bx,gy+.19f,bz,0),
                new Timber(Part.Get("wall"),bx,gy+.19f,bz+1,0), new Timber(Part.Get("wall"),bx,gy+.19f,bz-1,0),
                new Timber(Part.Get("steep_roof"),bx,gy+2.19f,bz,0),
                new Timber(Part.Get("steep_wedge_wall"),bx-1,gy+2.19f,bz,Mathf.Pi/2), new Timber(Part.Get("steep_wedge_wall"),bx+1,gy+2.19f,bz,Mathf.Pi/2),
                new Timber(Part.Get("wedge_wall"),bx+3,gy+.05f,bz,0)})
                data.Pieces.Add(p);
            StreamTimber();
            Look(-3.5,15.5,2.4f,.2f,.25f); data.Hour=14;
        }));
        // The iron-bearing rock nearest the landing, with a plain rock for comparison if one is close.
        lookShots.Enqueue(("pieces-iron",()=>
        {
            var rocks=loaded.Values.SelectMany(v=>v.tile.Things).Where(s=>s.Kind==3 && s.Skin==25 && s.Id!="" && land.Depth(s.X,s.Z)<0)
                .OrderBy(s=>Math.Abs(s.X-ox0)+Math.Abs(s.Z-oz0)).ToList();
            if(rocks.Count==0) return;
            var r=rocks[0]; data.Hour=14; storm=0; map=false;
            data.X=r.X; data.Z=r.Z+3.2+r.Size; data.Yaw=0; altitude=land.Top(data.X,data.Z)+1.6f; pitch=.3f;
        }));
        // Built with the real snapping code: two floors side by side, triangles off their front edges,
        // diagonal walls along the triangles' long edges, and walls, a window and a doorway.
        lookShots.Enqueue(("pieces-assembly",()=>
        {
            data.Pieces.Clear();
            double ax=ox0+30, az=oz0;
            var a=new Timber(Part.Get("floor"),ax,land.Height(ax,az)+.6f,az,0);
            data.Pieces.Add(a);
            Timber Attach(Timber host,string piece,V aim)
            {
                selected=Part.Get(piece); socket=-1; anchorOffset=0; twist=0;
                V t=Connect(host,Origin(host)+aim); // aim: a world direction from the host's centre
                var placed=new Timber(selected,ox+(double)t.X,t.Y,oz+(double)t.Z,angle);
                data.Pieces.Add(placed);
                return placed;
            }
            var b=Attach(a,"floor",new V(.98f,0,0));
            var ta=Attach(a,"triangle_floor",new V(0,0,-.98f));
            var tb=Attach(b,"triangle_floor",new V(0,0,-.98f));
            Attach(ta,"diagonal_wall",new V(.05f,0,-.05f));
            Attach(tb,"diagonal_window",new V(.05f,0,-.05f));
            Attach(a,"wall",new V(-.98f,0,0));
            Attach(a,"window",new V(0,0,.98f));
            Attach(b,"doorway",new V(0,0,.98f));
            Attach(b,"wall",new V(.98f,0,0));
            StreamTimber();
            Look(31.5f,-9,4.5f,.36f,Mathf.Pi+.2f); // from the triangle side, looking back at the house
        }));
        // Roofs: a hip roof from four outer corners turned around a centre, and a ridge line
        // extended sideways with the real snapping code (it must keep the ridge's orientation).
        lookShots.Enqueue(("pieces-roofs",()=>
        {
            data.Pieces.Clear();
            double hx=ox0+45, hz=oz0;
            float y=land.Height(hx,hz)+2.2f;
            foreach(var (dx,dz,turn) in new[]{(1,1,0f),(-1,1,-Mathf.Pi/2),(-1,-1,Mathf.Pi),(1,-1,Mathf.Pi/2)})
                data.Pieces.Add(new Timber(Part.Get("outer_corner"),hx+dx,y,hz+dz,turn));
            var ridge=new Timber(Part.Get("steep_ridge"),hx+6,y,hz,0);
            data.Pieces.Add(ridge);
            selected=Part.Get("steep_ridge"); socket=-1; anchorOffset=0; twist=0;
            V t=Connect(ridge,Origin(ridge)+new V(.98f,0,0));
            data.Pieces.Add(new Timber(selected,ox+(double)t.X,t.Y,oz+(double)t.Z,angle));
            StreamTimber();
            Look(48,8,3.8f,.2f,-.1f);
        }));
        // Materials, rendered in isolation like the catalogue icons: five roof shapes, one row per material.
        SubViewport showcase=null;
        lookShots.Enqueue(("pieces-materials",()=>
        {
            showcase=Add(this,new SubViewport { Size=new(1250,760), OwnWorld3D=true, TransparentBg=false, Msaa3D=Viewport.Msaa.Msaa2X,
                RenderTargetUpdateMode=SubViewport.UpdateMode.Always });
            var camera=Add(showcase,new Camera3D { Projection=Camera3D.ProjectionType.Orthogonal,Size=11.5f,Position=new(0,7,9),Current=true });
            camera.LookAt(new V(0,.5f,0));
            camera.Environment=new Godot.Environment { BackgroundMode=Godot.Environment.BGMode.Color, BackgroundColor=new Color("46505a"),
                AmbientLightSource=Godot.Environment.AmbientSource.Color, AmbientLightColor=Colors.White, AmbientLightEnergy=.6f };
            Add(showcase,new DirectionalLight3D { Rotation=new(-.9f,-.5f,0),LightEnergy=1.4f });
            string[] shapes=["roof","steep_roof","ridge","outer_corner","steep_roof_peak"];
            string[] mats=["tile","thatch","slate"];
            for(int r=0;r<mats.Length;r++) for(int c=0;c<shapes.Length;c++)
                Model(showcase,KitFor(Part.Get(shapes[c]),mats[r]),new V((c-2)*3.3f,0,(r-1)*3.4f));
        }));
        lookShots.Enqueue(("pieces-materials-saved",()=>
        {
            showcase.GetTexture().GetImage().SavePng(CapturePath("RoofMaterials"));
            showcase.QueueFree();
        }));
        lookShots.Enqueue(("pieces-assembly-back",()=>Look(30.5f,9,4.5f,.36f,-.15f)));
        lookShots.Enqueue(("pieces-catalogue",()=>
        {
            if(Flying) ToggleFlight();
            ui.Visible=true; SelectPart(Part.Get("log_foundation")); Picker(true);
            icons.GetTexture().GetImage().SavePng(CapturePath("PieceIcons")); // every piece, rendered in isolation
        }));
        lookShots.Enqueue(("pieces-crafting",()=>
        {
            Picker(false); StopBuilding();
            double bx=data.X+Forward.X*2.2, bz=data.Z+Forward.Z*2.2;
            data.Pieces.Add(new Timber(Part.Get("workbench"),bx,land.Height(bx,bz),bz,data.Yaw)); StreamTimber();
            data.SetCount("wood",4); data.SetCount("plant_fibre",1);
            craftingAt="workbench";
        }));
        lookShots.Enqueue(("pieces-lookdebug",()=>{ craftingAt=null; lookDebug=1; }));   // the F8 overlay
    }

    void QueueNight(int seed)
    {
        Spot village=default; Build home=null;
        void Look(double x,double z,float lift,float tilt,float hour,float rain)
        {
            data.X=x; data.Z=z; data.Yaw=0; altitude=land.Top(x,z)+lift; pitch=tilt; data.Hour=hour; storm=rain; map=false;
        }
        lookShots.Enqueue(($"{seed}-home-day",()=>
        {
            if(Flying) ToggleFlight();
            StartWorld(seed,lookFamily);
            // A finished homestead beside the landing, front (+Z) toward the camera.
            home=new Build(data.X+5,data.Z-7,3,data.Day); data.Camp.Add(home); Rebuild();
            double best=double.MaxValue; int vi=(int)Math.Round(data.X/896), vj=(int)Math.Round(data.Z/487);
            for(int i=-3;i<=3;i++) for(int j=-3;j<=3;j++)
            {
                var v=land.Village(vi+i,vj+j); if(v.Id==null) continue;
                double d=Math.Pow(v.X-data.X,2)+Math.Pow(v.Z-data.Z,2);
                if(d<best) { best=d; village=v; }
            }
            ToggleFlight(); Look(home.X+2,home.Z+15,2.4f,.04f,15,0); Corner();
        }));
        // Three-quarter view of the home, so a side window and its light on the ground show.
        void Corner() { double x=home.X+10,z=home.Z+12; Look(x,z,2.4f,.06f,data.Hour,storm); data.Yaw=(float)Math.Atan2(home.X-x,z-home.Z); }
        lookShots.Enqueue(($"{seed}-home-bluehour",()=>{ data.Hour=18.5f; Corner(); }));
        lookShots.Enqueue(($"{seed}-home-night",()=>{ data.Hour=21.8f; storm=0; Corner(); }));
        lookShots.Enqueue(($"{seed}-home-rain",()=>{ data.Hour=20.6f; storm=1; Corner(); }));
        lookShots.Enqueue(($"{seed}-village-bluehour",()=>Look(village.X+1,village.Z+27,3.5f,.05f,18.5f,0)));
        lookShots.Enqueue(($"{seed}-village-night",()=>Look(village.X+1,village.Z+27,3.5f,.05f,21.8f,0)));
        lookShots.Enqueue(($"{seed}-valley-night",()=>{ var v=land.Viewpoint(0); Look(v.X,v.Z,40,.18f,22.5f,0); data.Yaw=v.Yaw; }));
    }

    void StartWorld(int seed,string family)
    {
        bool isles=family=="isles", wake=isles || family=="wake";
        Reset(new Journey { Seed=seed, Hour=15 },atlas:true,fresh:true,divide:true,headwaters:true,wake:wake,isles:isles);
        last=$"{family}-{seed}-32.json";
    }
}
