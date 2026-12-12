using Godot;
using System;
using System.Linq;
using static System.Math;
using V = Godot.Vector3;

// Doors fit a doorway's opening and open with E; wall-mounted pieces (paintings) hang on walls.
public partial class Main
{
    static string DoorKey(Timber p) => $"{p.X:F2}/{p.Y:F2}/{p.Z:F2}";
    bool IsOpen(Timber p) => data.OpenDoors.Contains(DoorKey(p));

    // A door goes exactly where a doorway panel stands, turned like it.
    bool FitDoor(Timber host,out V at,out float turn)
    {
        at=Origin(host); turn=host.Angle;
        return host.Kind.Panel && host.Kind.Opening is { } gap && gap.Bottom<0;
    }

    // A painting hangs on the face of a wall panel you aim at, facing you, centred on the aim.
    bool HangOnWall(Timber host,V hit,V eye,out V at,out float turn)
    {
        at=hit; turn=0;
        if(!host.Kind.Panel) return false;
        V q=Turn(hit-Origin(host),-host.Angle);
        float side=Turn(eye-Origin(host),-host.Angle).Z>=0?1:-1;   // which face the viewer is on
        q.Z=side*(.106f+selected.HalfDepth+.005f);
        q.Y=Mathf.Clamp(q.Y-selected.Height/2,0,HeightOf(host.Kind)-selected.Height);
        at=Origin(host)+Turn(q,host.Angle);
        turn=host.Angle+(side>0?0:Mathf.Pi);   // its front (+Z) faces the viewer
        return true;
    }

    // The nearest door within reach of the traveller.
    Timber NearDoor() => rendered.Keys.Where(p=>p.Kind.Door && Dist(p.X,p.Z)<2.2)
        .OrderBy(p=>Dist(p.X,p.Z)).FirstOrDefault();

    void ToggleDoor(Timber door)
    {
        if(!data.OpenDoors.Remove(DoorKey(door))) data.OpenDoors.Add(DoorKey(door));
        StreamTimber(); Do("Craft",.4f);
    }
}
