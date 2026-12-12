using Godot;
using System;
using System.Linq;
using V = Godot.Vector3;

public partial class Main
{
    void TestJoinery()
    {
        void Press(Key key) => _Input(new InputEventKey { Pressed=true, Keycode=key });
        void Click(MouseButton b,bool fine=false) => _Input(new InputEventMouseButton { Pressed=true, ButtonIndex=b, AltPressed=fine });
        void Aim(V p) { cam.LookAt(p); Preview(); }
        // These checks are about snapping geometry over open water, so they build in creative mode;
        // the support rule has its own test (SupportTests.cs).
        creative=true;
        Press(Key.B);
        Click(MouseButton.WheelUp);
        Check(workshop && Math.Abs(Mathf.RadToDeg(twist)-22.5)<.01,"open workshop and turn");
        Click(MouseButton.WheelUp,true);
        Check(Math.Abs(Mathf.RadToDeg(twist)-25)<.01,"fine rotation");
        Press(Key.Key1);
        pitch=.12f; Camera(0); Preview();
        Check(valid && !snapped,"first floor at water surface");
        V first=target;
        Click(MouseButton.Left);
        if(data.Pieces.Count!=1) { Check(false,"place first floor"); return; }
        float y=first.Y;
        var tile=data.Pieces.Single();
        // Inspect from above the platform.
        Check(!Blocked(tile.X,tile.Z),"swimmer can climb low dock");
        data.X=tile.X; data.Z=tile.Z; Camera(0);
        Check(Math.Abs(hero.Position.Y-y)<.01 && WaterAtFeet()<0,"walk on raised dock");
        cam.Position=first+new V(0,4,3);
        Aim(first+V.Forward*.93f);
        Check(snapped && valid && target.DistanceTo(first+V.Forward*2)<.01,"extend deck edge to edge");
        Click(MouseButton.Left);
        Press(Key.Key2); Press(Key.Q);
        Aim(first+new V(.92f,0,.92f));
        V foot=first+new V(1,-2,1);
        Check(snapped && valid && target.DistanceTo(foot)<.01,"attach top of post beneath corner");
        Click(MouseButton.Left);
        Preview();
        Check(!valid && data.Pieces.Count==3,"reject duplicate post");
        Press(Key.Key4);
        Aim(first+V.Left*.94f);
        Check(valid && snapped && target.DistanceTo(first+V.Left)<.01 && Math.Abs(Mathf.Cos(angle))<.01,"wall follows side edge");
        Click(MouseButton.Left);
        Check(Blocked(data.X-1,data.Z),"wall collision");
        Aim(first+new V(-1,1,0));
        Click(MouseButton.Middle);
        Check(data.Pieces.Count==3 && !Blocked(data.X-1,data.Z),"dismantle targeted wall");
        Click(MouseButton.Right);
        Check(!workshop && !ghost.Visible,"exit workshop");
        Begin(last);
        Check(rendered.Count==3 && data.Pieces.Contains(tile) && Math.Abs(hero.Position.Y-y)<.01,"reload dock and footing");
        Check(Inside(Part.Get("wall"),V.Up,0) && !Inside(Part.Get("doorway"),V.Up,0),"door opening");
        // Stage a partly framed pier for a render check.
        void AddPiece(Part k,float x,float dy,float z,float a=0) =>
            data.Pieces.Add(new(k,tile.X+x,y+dy,tile.Z+z,a));
        for(int i=-1;i<=1;i++) for(int j=0;j<3;j++)
        {
            AddPiece(Part.Get("floor"),i*2,0,-2*j);
            AddPiece(Part.Get("post"),i*2-1,-2,-2*j-1);
        }
        AddPiece(Part.Get("window"),-2,0,-5);
        AddPiece(Part.Get("wall"),0,0,-5);
        AddPiece(Part.Get("doorway"),2,0,-5);
        AddPiece(Part.Get("wall"),-3,0,-4,Mathf.Pi/2);
        AddPiece(Part.Get("post"),-3,0,-1);
        AddPiece(Part.Get("beam"),-3,2,-2,Mathf.Pi/2);
        AddPiece(Part.Get("post"),3,0,-3);
        StreamTimber();
        data.Yaw=.62f; pitch=.34f; Camera(0);
    }
}
