using Godot;
using static System.Math;
using V = Godot.Vector3;

public partial class Main
{
    Journey grounded;
    bool Flying => grounded != null;
    float altitude, groundPitch;
    int lookout;
    void SurveyRiver()
    {
        if (!land.Highlands) return;
        if (land.Atlas)
        {
            var v=land.Viewpoint(lookout++ % 4);
            double limit=data.Size*500-4;
            data.X=Clamp(v.X,-limit,limit); data.Z=Clamp(v.Z,-limit,limit); data.Yaw=v.Yaw;
            altitude=land.Top(data.X,data.Z)+124; pitch=land.Divide?.49f:1.02f; map=false;
            return;
        }
        switch (lookout++ % 4)
        {
            case 0:
                data.Z = 155; data.X = land.StreamX(data.Z) - 4; altitude = 26;
                data.Yaw = Mathf.Pi - .075f; pitch = -.046f; break;
            case 1:
                data.Z = 555; data.X = land.StreamX(436) + 30; altitude = 147; data.Yaw = -.18f; pitch = .54f; break;
            case 2:
                data.Z = 48; data.X = land.StreamX(86) + 34; altitude = 80; data.Yaw = Mathf.Pi + .1f; pitch = .77f; break;
            default:
                data.Z = -89; data.X = -36; altitude = 154; data.Yaw = 0; pitch = .73f; break;
        }
        map = false;
    }
    void ToggleFlight()
    {
        plan = -1; ghost.Visible = false; prompt = ""; map = false; flash = 0;
        if (!Flying)
        {
            lookout = 0; Save(); grounded = data; data = data.ScoutCopy();
            groundPitch = pitch; pitch = .51f; altitude = land.Top(data.X, data.Z) + 31;
            hero.Visible = false; close = null;
        }
        else
        {
            data = grounded; grounded = null; pitch = groundPitch;
            hero.Visible = true; ResetLife(); Stream(); Camera(0);
        }
    }
    void Fly(float dt)
    {
        int Held(Key k) => Input.IsPhysicalKeyPressed(k) ? 1 : 0;
        float speed = Held(Key.Shift) > 0 ? 115 : Held(Key.Alt) > 0 ? 7 : 34;
        V delta = (Forward * (Held(Key.W) - Held(Key.S)) + Forward.Cross(V.Up) * (Held(Key.D) - Held(Key.A)) +
            V.Up * (Max(Held(Key.Space), Held(Key.E)) - Max(Held(Key.Ctrl), Held(Key.Q)))).Normalized() * speed * dt;
        double edge = data.Size * 500 - 1;
        data.X = Clamp(data.X + delta.X, -edge, edge); data.Z = Clamp(data.Z + delta.Z, -edge, edge);
        altitude = Clamp(altitude + delta.Y, land.Top(data.X, data.Z) + 1.4f, land.Divide?650:440);
    }
    void FlightCamera()
    {
        hero.Position = cam.Position = new((float)(data.X - ox), altitude, (float)(data.Z - oz));
        cam.LookAt(cam.Position + Forward * Mathf.Cos(pitch) - V.Up * Mathf.Sin(pitch));
    }
}
