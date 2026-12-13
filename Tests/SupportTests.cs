using Godot;
using System;
using System.Linq;
using V = Godot.Vector3;

// The "simple chain" support rule (Game/Building/Support.cs), checked on a Wake world:
// a post on the ground, a beam on the post, a beam in mid-air, a pier started on the bank,
// refusal to dismantle a load-bearing piece, creative mode, and older floating pieces.
public partial class Main
{
    void TestSupport()
    {
        if(frame==1640) { StartWorld(911,"wake"); data.Pieces.Clear(); }
        if(frame==1641 && StreamBusy) { frame--; return; }
        if(frame!=1650) return;
        TestContent();
        creative=false;
        double gx=land.Landing.X, gz=land.Landing.Z;
        float ground=land.Height(gx,gz);
        var post=new Timber(Part.Get("post"),gx,ground-.04f,gz,0);
        Check(WouldStand(post),"post on the ground stands");
        data.Pieces.Add(post);
        // A beam whose end meets the top of the post.
        var beam=new Timber(Part.Get("beam"),gx+1,post.Y+2,gz,0);
        Check(WouldStand(beam),"beam resting on a post stands");
        data.Pieces.Add(beam);
        var floating=new Timber(Part.Get("beam"),gx+1,post.Y+4.5f,gz,0);
        Check(!WouldStand(floating),"beam in mid-air is refused");
        Check(LeftHanging(post)==1 && LeftHanging(beam)==0,"the post carries the beam; the beam carries nothing");

        // A foundation's legs reach the ground; lifted too high, they do not.
        var footing=Part.Get("log_foundation");
        var raised=new Timber(footing,gx+6,land.Height(gx+6,gz)+footing.Lift,gz,0);
        Check(WouldStand(raised),"log foundation stands on its legs");
        Check(!WouldStand(raised with { Y=raised.Y+2.5f }),"a foundation lifted beyond its legs is refused");

        // The same through the workshop, with the hero standing a few metres away.
        data.X=gx-4; data.Z=gz; Camera(0);
        selected=Part.Get("beam"); angle=0; target=Origin(floating);
        Check(PlacementError().StartsWith("Needs support"),"workshop explains the missing support");
        creative=true;
        Check(PlacementError()=="","creative mode builds without support");
        creative=false;

        // A pier: the first floor on the bank, then outward over the water.
        var shore=Shoreline();
        if(shore==null) { Check(false,"found an open-water shore"); GetTree().Quit(1); return; }
        var (bx,bz,yaw)=shore.Value;
        float deck=land.Top(bx,bz)+.19f;
        var first=new Timber(Part.Get("floor"),bx,deck,bz,yaw);
        Check(WouldStand(first),"first pier floor on the bank stands");
        data.Pieces.Add(first);
        V out2=Turn(V.Forward*2,yaw);
        var second=new Timber(Part.Get("floor"),bx+out2.X,deck,bz+out2.Z,yaw);
        var third=new Timber(Part.Get("floor"),bx+2*out2.X,deck,bz+2*out2.Z,yaw);
        Check(WouldStand(second),"pier extends from the bank floor");
        data.Pieces.Add(second);
        Check(WouldStand(third),"and on outward over the water");
        data.Pieces.Add(third);
        var adrift=new Timber(Part.Get("floor"),bx+8*out2.X,land.Level(bx+8*out2.X,bz+8*out2.Z)+.19f,bz+8*out2.Z,yaw);
        Check(!WouldStand(adrift),"a floor floating out on the water is refused");
        Check(LeftHanging(first)>0 || LeftHanging(second)>0,"pier floors carry the ones beyond them");

        // Materials: the workshop names the shortfall, and only paid pieces refund (in full).
        V out4=Turn(V.Forward*2,yaw)*3;
        var fourth=new Timber(Part.Get("floor"),bx+out4.X,deck,bz+out4.Z,yaw);
        data.X=bx; data.Z=bz; Camera(0);
        selected=Part.Get("floor"); angle=yaw; target=Origin(fourth);
        data.Wood=1; data.Stone=0;
        Check(PlacementError()=="Needs 1 more wood (from felling trees or fallen logs)","workshop names the missing wood and where it comes from");
        data.Wood=5;
        Check(PlacementError()=="","with enough wood the floor can be built");
        var paid=new Timber(Part.Get("roof"),bx,deck,bz,yaw,Paid:true,Material:"slate");
        int wood=data.Wood, stone=data.Stone;
        Refund(paid);
        Check(data.Wood==wood+1 && data.Stone==stone+2,"a paid piece refunds in full");
        Refund(fourth);
        Check(data.Wood==wood+1 && data.Stone==stone+2,"a free piece refunds nothing");
        // Thatch costs branches and plant fibre, as in the original Thornwake.
        selected=Part.Get("roof"); material="thatch"; data.Items.Remove("branch"); data.Items.Remove("plant_fibre");
        Check(Shortfall(selected,material)=="Needs 2 more branches (from felling trees or fallen logs) and 5 more plant fibre (from berry bushes)","thatch names the branches and fibre it needs");
        data.Add("branch",2); data.Add("plant_fibre",5);
        Check(Affordable(selected,material),"with branches and fibre the thatch can be built");
        Spend(selected,material);
        Check(data.Count("branch")==0 && data.Count("plant_fibre")==0,"building thatch spends them");
        material=null;
        data.Pieces.Add(new Timber(Part.Get("floor"),bx+out4.X,deck,bz+out4.Z,yaw,Paid:true));

        // Stations: a workbench stands on the ground or on a floor, opens with E, and crafts.
        var bench=Part.Get("workbench");
        double sx=gx+3, sz=gz+3;
        var onGround=new Timber(bench,sx,land.Height(sx,sz),sz,0);
        Check(WouldStand(onGround),"a workbench stands on the ground");
        Check(WouldStand(new Timber(bench,bx,deck,bz,0)),"a workbench stands on a floor");
        data.X=sx; data.Z=sz+1.5; Camera(0);   // stand beside it first: only nearby pieces are shown
        data.Pieces.Add(onGround); StreamTimber(); Interact();
        Check(prompt.Contains("Workbench"),"walking up to a workbench offers to craft");
        Use();
        Check(craftingAt=="workbench" && CraftList.Any(r=>r.Id=="planks"),"E opens the workbench's recipes");
        data.SetCount("wood",2); data.SetCount("plank",0);
        CraftingKey(Key.Key1+CraftList.FindIndex(r=>r.Id=="planks"));
        Check(data.Count("wood")==0 && data.Count("plank")==3,"crafting planks spends wood and adds planks");
        Craft(CraftList.First(r=>r.Id=="planks"));
        Check(notice.StartsWith("Needs 2 more wood (") && data.Count("plank")==3,"a recipe names what it is missing");
        CraftingKey(Key.Escape);
        Check(craftingAt==null,"Esc closes the workbench");
        data.SetCount("plant_fibre",3);
        _Input(new InputEventKey { Pressed=true, Keycode=Key.C });
        Check(craftingAt=="hand","C opens hand crafting anywhere");
        CraftingKey(Key.Key1);
        Check(data.Count("rope")==1 && data.Count("plant_fibre")==0,"rope is made by hand from fibre");
        CraftingKey(Key.Escape);

        // A door fits a doorway, blocks it when closed and opens with E; decor hangs, glows and lies flat.
        double dx=sx+5, dz=sz;
        var doorway=new Timber(Part.Get("doorway"),dx,land.Height(dx,dz),dz,0);
        data.X=dx; data.Z=dz+1.4; Camera(0);
        data.Pieces.Add(doorway); StreamTimber();
        selected=Part.Get("door");
        Check(FitDoor(doorway,out var doorAt,out float doorTurn) && doorAt.IsEqualApprox(Origin(doorway)) && doorTurn==doorway.Angle,"a door fits a doorway");
        Check(!FitDoor(new Timber(Part.Get("window"),dx,doorway.Y,dz,0),out _,out _),"a door does not fit a window");
        var door=new Timber(Part.Get("door"),dx,doorway.Y,dz,0);
        data.Pieces.Add(door); StreamTimber();
        Check(TimberBlocks(dx,dz,doorway.Y,false),"a closed door blocks the doorway");
        Interact();
        Check(prompt=="E   Open the door","walking up to a door offers to open it");
        action=0;   // the crafting just before is still animating; in play it would have finished
        Use();
        Check(IsOpen(door) && !TimberBlocks(dx,dz,doorway.Y,false),"E opens the door and the way is clear");
        Check(!Mathf.IsEqualApprox(rendered[door].Rotation.Y,door.Angle),"an open door swings on its hinge");
        var wall=new Timber(Part.Get("wall"),dx+3,land.Height(dx+3,dz),dz,0);
        selected=Part.Get("painting");
        Check(HangOnWall(wall,Origin(wall)+new V(0,1.2f,.1f),Origin(wall)+new V(0,1.5f,3),out var hung,out float faces)
              && Mathf.IsEqualApprox(faces,wall.Angle) && Turn(hung-Origin(wall),-wall.Angle).Z>.1f,"a painting hangs on the wall face you look at");
        HangOnWall(wall,Origin(wall)+new V(0,1.2f,-.1f),Origin(wall)+new V(0,1.5f,-3),out _,out float back);
        Check(Mathf.IsEqualApprox(Mathf.PosMod(back-wall.Angle,Mathf.Tau),Mathf.Pi),"and turns to face you from the other side");
        var lantern=new Timber(Part.Get("lantern"),dx+1,land.Height(dx+1,dz),dz-1.5,0);
        var rug=new Timber(Part.Get("rug"),dx-2,land.Height(dx-2,dz),dz,0);
        data.Pieces.Add(lantern); data.Pieces.Add(rug); StreamTimber();
        Check(rendered[lantern].GetChildren().OfType<OmniLight3D>().Any(l=>l.IsInGroup("homelight")),"a lantern carries a light that comes on at dusk");
        Check(!TimberBlocks(rug.X,rug.Z,rug.Y,false),"you can walk across a rug");

        // Camp pieces: a campfire cooks (a recipe at its station), warms and glows; a lean-to is somewhere
        // to sleep and counts as home.
        double fx=dx+7, fz=dz+5;
        var fire=new Timber(Part.Get("campfire"),fx,land.Height(fx,fz),fz,0);
        var shelter=new Timber(Part.Get("lean_to"),fx-4,land.Height(fx-4,fz),fz,0);
        data.Pieces.Add(fire); data.Pieces.Add(shelter); StreamTimber();
        data.X=fx; data.Z=fz+1.2; Camera(0); Interact();
        Check(NearStation()==fire && Part.RecipesAt("campfire").Any(r=>r.Inputs.ContainsKey("raw_meat")),"a campfire is a station where you cook the catch");
        Check(NearWarmth() && rendered[fire].GetChildren().OfType<OmniLight3D>().Any(),"a campfire warms you and glows");
        data.X=shelter.X; data.Z=shelter.Z; Camera(0); Interact();
        Check(NearShelter()==shelter && RestHere()==9 && !TimberBlocks(shelter.X,shelter.Z,shelter.Y,false),"you can crawl into a lean-to to sleep");
        float before=data.Vitality=40; int day=data.Day; data.Hour=21;
        _Input(new InputEventKey { Pressed=true, Keycode=Key.R });
        Check(data.Vitality==before+9 && data.Day==day+1 && data.Hour<7,"R sleeps until dawn in a lean-to");
        if(!data.Camp.Any(b=>b.Tier>0)) Check(Home() is { } h && h.X==shelter.X && h.Z==shelter.Z,"a lean-to is home when you collapse");
        data.Hour=15;

        // Iron ore: rust-streaked rocks in the land yield it, so the forge's nails can be made.
        var ironRocks=loaded.Values.SelectMany(v=>v.tile.Things).Where(s=>s.Kind==3 && s.Skin==25 && s.Id!="").ToList();
        Check(ironRocks.Count>0,$"iron-bearing rocks are scattered through the land ({ironRocks.Count} of {loaded.Values.SelectMany(v=>v.tile.Things).Count(s=>s.Kind==3 && s.Id!="")} rocks nearby)");
        if(ironRocks.Count>0)
        {
            var vein=ironRocks.OrderBy(r=>Math.Abs(r.X-data.X)+Math.Abs(r.Z-data.Z)).First(); int ore=data.Count("iron_ore");
            double backX=data.X, backZ=data.Z;
            data.X=vein.X; data.Z=vein.Z+1.2; Camera(0); Interact();
            focus=vein; action=0; Use();
            Check(data.Count("iron_ore")==ore+2,"mining an iron rock yields iron ore");
            data.X=backX; data.Z=backZ; Camera(0);   // walk back, so later key checks do not land mid-stream (keys wait while loading)
        }

        // Feet meet the ground as drawn: the 2 m mesh, not the full-detail height that can rise above it.
        double gx0=Mathf.Floor((float)(sx-20)/2)*2, gz0=Mathf.Floor((float)(sz-20)/2)*2;
        bool corners=true, follows=true; float worst=0;
        for(int k=0;k<200;k++)
        {
            double qx=gx0+(k%20)*1.37, qz=gz0+(k/20)*1.91;
            if(k<20) corners&=Mathf.IsEqualApprox(land.Ground(gx0+k*2,gz0),land.Height(gx0+k*2,gz0));
            if(!rendered.Keys.Any(p=>Math.Abs(p.X-qx)<4 && Math.Abs(p.Z-qz)<4)) follows&=Mathf.IsEqualApprox(FloorY(qx,qz),land.Ground(qx,qz));
            worst=Mathf.Max(worst,land.Height(qx,qz)-land.Ground(qx,qz));
        }
        Check(corners && follows,$"feet follow the drawn ground (full detail rises up to {worst:0.00} m above it here)");

        // Grass (v2-style tufts): plenty on open ground near you, none under a floor once it is built.
        var nearTiles=loaded.Values.Where(v=>v.key.Lod==0).ToList();
        Check(nearTiles.Sum(v=>v.tile.TuftAt.Count)>nearTiles.Count*500,$"grass grows on the near ground ({nearTiles.Sum(v=>v.tile.TuftAt.Count)/Math.Max(1,nearTiles.Count)} tufts a tile)");
        var lawn=nearTiles.OrderByDescending(v=>v.tile.TuftAt.Count).First();
        var tuftAt=lawn.tile.TuftAt[lawn.tile.TuftAt.Count/2].Origin;
        double lx=lawn.key.X*64+tuftAt.X, lz=lawn.key.Z*64+tuftAt.Z;
        var lawnFloor=new Timber(Part.Get("floor"),lx,land.Ground(lx,lz)+.19f,lz,0);
        data.Pieces.Add(lawnFloor); RegrowTufts(lx,lz);
        var drawnTufts=(MultiMeshInstance3D)loaded[(lawn.key.X,lawn.key.Z)].node.FindChild("Tufts",false,false);
        bool under=false;
        for(int i=0;i<drawnTufts.Multimesh.InstanceCount;i++)
        {
            var o=drawnTufts.Multimesh.GetInstanceTransform(i).Origin;
            if(Math.Abs(lawn.key.X*64+o.X-lx)<.9 && Math.Abs(lawn.key.Z*64+o.Z-lz)<.9) under=true;
        }
        Check(!under && drawnTufts.Multimesh.InstanceCount<lawn.tile.TuftAt.Count,"no grass pokes through a floor built on it");
        data.Pieces.Remove(lawnFloor); RegrowTufts(lx,lz); StreamTimber();

        // Built over yourself (or wedged under a low foundation): you can always walk out.
        double ux=sx-9, uz=sz+6;
        var over=new Timber(Part.Get("log_foundation"),ux,land.Height(ux,uz)+1.1f,uz,0);
        data.Pieces.Add(over); StreamTimber();
        data.X=ux; data.Z=uz; lift=velocity=0; data.Footing=land.Ground(ux,uz); Camera(0);   // arriving on the ground beneath it
        Check(Blocked(ux,uz),"standing under a low foundation counts as inside it");
        testWalk=V.Right;
        for(int f=0;f<90;f++) Move(1/30f);
        testWalk=V.Zero;
        Check(!Blocked(data.X,data.Z),"and you can walk out from under it");
        data.Pieces.Remove(over); StreamTimber();

        // T steps the time of day on foot (it used to work only in flight).
        data.Hour=15;
        _Input(new InputEventKey { Pressed=true, Keycode=Key.T });
        Check(data.Hour==17.45f && notice.StartsWith("Time"),"T steps the time of day on foot");
        data.Hour=15;

        // F8 look debug: shows the live values, then switches layers off one at a time.
        _Input(new InputEventKey { Pressed=true, Keycode=Key.F8 }); Light(0);
        Check(lookValues.StartsWith("VALUES") && lookValues.Contains("rain") && lookValues.Contains("haze"),"F8 shows the live atmosphere values");
        _Input(new InputEventKey { Pressed=true, Keycode=Key.F8 }); Light(0);
        Check(lookValues.StartsWith("NO FOG") && env.FogDensity==0,"pressing again switches the fog off");
        while(lookDebug!=0) _Input(new InputEventKey { Pressed=true, Keycode=Key.F8 });
        Light(0);
        Check(lookValues=="" && env.FogDensity>0 && env.GlowEnabled,"cycling round returns to normal");

        // A floating piece from an older save stays, and does not count as support.
        data.Pieces.Add(floating);
        Check(!Standing.Contains(floating) && LeftHanging(post)==1,"older floating pieces stay but carry nothing");
        int count=data.Pieces.Count, standing=Standing.Count;
        Save(); Begin(last);
        Check(data.Pieces.Count==count && Standing.Count==standing,"support survives a save and reload");
        Check(data.Pieces.Count(p=>p.Paid)==1,"paid pieces are remembered across a save");
        Check(data.OpenDoors.Count==1 && IsOpen(door),"an open door stays open across a save");
        GetTree().Quit(fail?1:0);
    }

    // A bank of the seed's lake: walk out from the lake lookout until the ground is dry, keeping a
    // direction with open water (deep for the last 20 m before the bank). Heading points at the lake.
    (double X,double Z,float Yaw)? Shoreline()
    {
        var lake=land.Viewpoint(1);
        for(int k=0;k<32;k++)
        {
            float yaw=k*Mathf.Tau/32;
            V dir=Turn(V.Forward,yaw);
            for(int r=2;r<=1500;r+=2)
            {
                double x=lake.X+dir.X*r, z=lake.Z+dir.Z*r;
                if(land.Depth(x,z)>0) continue;
                bool open=r>24;
                for(int s=4;s<=22 && open;s+=2) open=land.Depth(x-dir.X*s,z-dir.Z*s)>.7f;
                if(open) return (x,z,yaw+Mathf.Pi);
                break;
            }
        }
        return null;
    }
}
