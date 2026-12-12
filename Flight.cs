using Godot;
using static System.Math;
using V = Godot.Vector3;

public partial class Main
{
    Journey grounded;
    bool Flying => grounded != null;
    float altitude, groundPitch;
    void ToggleFlight()
    {
        plan = -1; ghost.Visible = false; prompt = ""; map = false; flash = 0;
        if (!Flying)
        {
            Save(); grounded = data; data = data.ScoutCopy();
            groundPitch = pitch; pitch = .51f; altitude = Max(0, land.Height(data.X, data.Z)) + 31;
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
        altitude = Clamp(altitude + delta.Y, Max(0, land.Height(data.X, data.Z)) + 1.4f, 440);
    }
    void FlightCamera()
    {
        hero.Position = cam.Position = new((float)(data.X - ox), altitude, (float)(data.Z - oz));
        cam.LookAt(cam.Position + Forward * Mathf.Cos(pitch) - V.Up * Mathf.Sin(pitch));
    }
}
