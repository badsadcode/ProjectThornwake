using Godot;
using System;
using System.Linq;
using static System.Math;
using V = Godot.Vector3;

public partial class Main
{
    bool workshop, creative, snapped, free, doorFits, wallFits;
    Part selected = Part.Get("floor");
    string material;   // the selected piece's material (X cycles); null means its default
    int socket = -1, anchorOffset;
    float twist, angle;
    V joint;
    Timber aimed;
    string reason = "";
    void SelectPart(Part kind)
    {
        plan = -1; map = false; workshop = true; selected = kind; material = kind.DefaultMaterial;
        category=Array.FindIndex(groups,g=>g.Contains(kind));
        socket = -1; anchorOffset = 0; twist = 0; flash = 0;
    }
    void StopBuilding()
    {
        if(choosing) Picker(false);
        workshop = false; plan = -1; ghost.Visible = false;
        ghost.Rotation = V.Zero;
    }
    bool WorkshopKey(InputEventKey key)
    {
        Key code=key.Keycode;
        if(code==Key.F7)
        {
            creative=!creative;
            if(creative && !workshop) SelectPart(Part.Get("floor"));
            Tell(creative?"Creative building   ·   Double reach and free camps":"Creative building off");
            return true;
        }
        if(code==Key.B)
        {
            if(workshop) StopBuilding(); else SelectPart(selected);
            return true;
        }
        if(!workshop) return false;
        if(code==Key.Tab) { Picker(true); return true; }
        if(code==Key.X && selected.Materials.Count>1)
        {
            int next=(selected.Materials.ToList().IndexOf(selected.Resolve(material))+1)%selected.Materials.Count;
            material=selected.Materials[next];
            Tell($"{selected.Name}   ·   {Part.MaterialsById[material].Name}   ·   {CostText(selected,material)}");
            return true;
        }
        if(code==Key.V)
        {
            var list=groups[category];
            SelectPart(list[(Array.IndexOf(list,selected)+1)%list.Length]); return true;
        }
        if(code>=Key.Key1 && code<=Key.Key8)
        {
            var quick=Part.BySlot((int)code-(int)Key.Key1+1);
            if(quick!=null) SelectPart(quick);
            return true;
        }
        if(code is Key.Key9 or Key.Key0)
        {
            StopBuilding(); plan=code==Key.Key9?0:1; return true;
        }
        if(code is Key.Q or Key.E)
        {
            int dir=code==Key.E?1:-1;
            if(key.CtrlPressed) anchorOffset+=dir;
            else
            {
                int count=selected.Joints.Length+1;
                socket=(socket+1+dir+count)%count-1;
            }
            return true;
        }
        if(code==Key.M) StopBuilding();
        return false;
    }
    void WorkshopMouse(InputEventMouseButton e)
    {
        if(e.ButtonIndex==MouseButton.Right) { StopBuilding(); return; }
        if(e.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
        {
            float delta=(e.AltPressed?2.5f:22.5f)*(e.ButtonIndex==MouseButton.WheelUp?1:-1);
            twist=Mathf.Wrap(twist+Mathf.DegToRad(delta),-Mathf.Pi,Mathf.Pi);
            return;
        }
        Preview();
        if(e.ButtonIndex==MouseButton.Middle)
        {
            if(aimed==null) { Tell("Aim at a timber piece"); return; }
            int hanging=creative?0:LeftHanging(aimed);
            if(hanging>0) { Tell(hanging==1?"Remove the piece resting on this first":$"Remove the {hanging} pieces resting on this first"); return; }
            data.Pieces.Remove(aimed);
            Refund(aimed);
            if(aimed.Kind.Deck) RegrowTufts(aimed.X,aimed.Z);
        }
        else if(e.ButtonIndex==MouseButton.Left)
        {
            if(!valid) { Tell(reason); return; }
            data.Pieces.Add(new(selected,ox+(double)target.X,target.Y,oz+(double)target.Z,angle,!creative,selected.Resolve(material)));
            if(selected.Deck) RegrowTufts(ox+(double)target.X,oz+(double)target.Z);
            if(!creative) Spend(selected,material);
        }
        else return;
        StreamTimber(); Do("Craft"); Save();
        anchorOffset=0;
    }

    // Aim through the centre of the screen. A narrow magnet around the hit
    // lets the reticle run just beyond the silhouette of a floor or beam.
    Timber Pick(V eye,V ray,out V hit,out bool ground,out bool direct)
    {
        float reach=eye.DistanceTo(hero.Position)+(creative?17:8);
        ground=false;
        for(float t=.12f;t<=reach;t+=.12f)
        {
            V p=eye+ray*t;
            if(p.Y>land.Top(ox+(double)p.X,oz+(double)p.Z)) continue;
            reach=t; ground=true; break;
        }
        hit=eye+ray*reach;
        Timber choice=null;
        float best=reach+.35f;
        direct=false;
        foreach(var p in rendered.Keys)
        {
            V centre=Origin(p);
            if(centre.DistanceSquaredTo(hero.Position)>(creative?400:121)) continue;
            V o=Turn(eye-centre,-p.Angle), r=Turn(ray,-p.Angle);
            float near=-o.Dot(r);
            if((o+r*near).LengthSquared()>8) continue;
            for(float t=Max(.1f,near-2.7f);t<=Min(reach+.06f,near+2.7f);t+=.046f)
            {
                V q=o+r*t;
                if(!Inside(p.Kind,q,.22f)) continue;
                bool exact=Inside(p.Kind,q,.008f);
                if(direct && !exact || exact==direct && t>=best) continue;
                choice=p; direct=exact; best=t; hit=eye+ray*t;
                if(exact) break;
            }
        }
        return choice;
    }
    static bool Deck(Part k) => k.Deck;
    V Connect(Timber host,V hit)
    {
        V origin=Origin(host);
        V local=Turn(hit-origin,-host.Angle);
        var points=host.Kind.Joints;
        int nearest=0;
        float min=float.MaxValue;
        for(int i=0;i<points.Length;i++)
        {
            if(Deck(host.Kind) && anchorOffset==0)
            {
                bool edge=!float.IsNaN(host.Kind.EdgeYaw[i]);
                if(selected.Type==PieceType.Post && edge) continue;   // posts go on corners
                if(selected.Type!=PieceType.Post && !edge) continue;  // everything else on edges
            }
            float d=local.DistanceSquaredTo(points[i]);
            if(d<min) { min=d; nearest=i; }
        }
        int index=((nearest+anchorOffset)%points.Length+points.Length)%points.Length;
        V anchor=points[index];
        joint=origin+Turn(anchor,host.Angle);
        float basis=host.Angle;
        int source=0;
        // A deck edge knows which way it faces (EdgeYaw), at any angle: a triangle's long edge too.
        if(Deck(host.Kind) && !float.IsNaN(host.Kind.EdgeYaw[index]))
        {
            float edge=host.Kind.EdgeYaw[index];
            if(Deck(selected))
            {
                // Prefer to keep the host's orientation, joining by the new deck's edge that faces this
                // one: floors keep their planks, roofs continue their slope sideways or downhill.
                int facing=Array.FindIndex(selected.EdgeYaw,y=>!float.IsNaN(y) && Abs(Mathf.AngleDifference(y,edge+Mathf.Pi))<.01f);
                if(selected.Stairs && Flat(host.Kind))
                {
                    basis+=edge; source=1;           // stairs hang down from a floor's edge by their top
                }
                else if(facing>=0) source=facing;
                else basis+=edge+Mathf.Pi;           // no facing edge (a triangle's long edge): reach across
            }
            else basis+=Mathf.PosMod(edge,Mathf.Pi); // walls and beams run along the edge
        }
        else if(Panel(host.Kind)||host.Kind.Type==PieceType.Beam)
        {
            if(Abs(anchor.X)>host.Kind.HalfWidth*.9f && (Panel(selected)||selected.Type==PieceType.Beam))
            {
                source=selected.Type==PieceType.Beam ? (anchor.X>0?0:1) : (anchor.X>0?1:2);
            }
            if(selected.Type==PieceType.Post && anchor.Y<.1f) source=1;
        }
        else if(host.Kind.Type==PieceType.Post)
        {
            if(selected.Type==PieceType.Post && index==0) source=1;
            if(selected.Type==PieceType.Beam) source=0;
            if(Flat(selected)) source=4;
        }
        angle=basis+twist;
        return joint-Turn(selected.Joints[socket<0?source:socket],angle);
    }
    void Preview()
    {
        V ray=-cam.GlobalBasis.Z;
        Timber host=Pick(cam.Position,ray,out V hit,out bool ground,out bool direct);
        aimed=direct?host:null;
        free=Input.IsPhysicalKeyPressed(Key.Shift);
        // Fixtures (stations, furniture) go where you aim, on the ground or a floor, never onto joints.
        snapped=host!=null&&!free&&selected.Type!=PieceType.Fixture;
        angle=twist;
        doorFits=false; wallFits=false;
        if(selected.Door && host!=null && FitDoor(host,out var doorAt,out var doorAngle))
        {
            snapped=true; doorFits=true; target=doorAt; angle=doorAngle+twist; joint=doorAt;
        }
        else if(selected.WallMount)
        {
            if(host!=null && direct && HangOnWall(host,hit,cam.Position,out var wallAt,out var wallAngle)) { wallFits=true; target=wallAt; angle=wallAngle; }
            else target=hit;
        }
        else if(snapped) target=Connect(host,hit);
        else
        {
            if(!ground && host==null) hit=hero.Position+Forward*5.5f;
            target=hit;
            if(host==null || !direct)
            {
                double x=ox+(double)hit.X,z=oz+(double)hit.Z;
                target.Y=Max(land.Level(x,z),land.Ground(x,z))+selected.Lift;
            }
            if(socket>=0) target-=Turn(selected.Joints[socket],angle);
        }
        reason=!ground && host==null && ray.Y>.08f ? "Aim at an existing piece" : PlacementError();
        valid=reason=="";
        ghost.Mesh=KitFor(selected,material); ghost.Position=target; ghost.Rotation=V.Up*angle; ghost.Visible=!choosing && (host!=null || ground || ray.Y<=.08f);
        ((StandardMaterial3D)ghost.MaterialOverride).AlbedoColor=valid?new(.38f,1,.77f,.57f):new(1,.24f,.08f,.55f);
    }
    string PlacementError()
    {
        double x=ox+(double)target.X,z=oz+(double)target.Z;
        if(target.DistanceTo(hero.Position)>(creative?18:9) || Max(Abs(x),Abs(z))>data.Size*500-2) return "Out of reach";
        if(land.AtSummit(x,z,5) || data.Camp.Any(b=>Max(Abs(x-b.X),Abs(z-b.Z))<4) ||
            Nearby(x,z,17).Any(s=>s.Kind==10)) return "Leave space for existing buildings";
        V foot=Turn(hero.Position-target,-angle);
        if(Inside(selected,foot+V.Up*.45f,.13f)||Inside(selected,foot+V.Up*1.35f,.13f)) return "Step clear";
        foreach(var p in rendered.Keys)
        {
            if(p.Kind!=selected || Origin(p).DistanceSquaredTo(target)>.0025f) continue;
            float period=Flat(selected)&&selected.Width==selected.Depth?Mathf.Pi/2:Deck(selected)?Mathf.Tau:Mathf.Pi;
            if(selected.Type==PieceType.Post || Abs(Math.IEEERemainder(angle-p.Angle,period))<.012) return "Already built";
        }
        if(selected.Door && !doorFits) return "Fit the door into a doorway";
        if(selected.WallMount && !wallFits) return "Hang it on a wall";
        if(!creative && !WouldStand(new(selected,x,target.Y,z,angle))) return "Needs support: touch the ground or a supported piece";
        if(!Affordable(selected,material)) return Shortfall(selected,material);
        return "";
    }
}
