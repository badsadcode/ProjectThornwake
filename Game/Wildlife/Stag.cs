using Godot;
using System;
using static Shape;
using V = Godot.Vector3;
public partial class Main
{
    class Stag
    {
        public Node3D body, head;
        public Node3D[] leg = new Node3D[4];
        public double x, z;
        public float angle, phase;
    }
    Stag[] herd = new Stag[3];
    Mesh bodyMesh, headMesh, legMesh;
    void MakeStags()
    {
        var brown = C("98552b"); var cream = C("f2cf95"); var hoof = C("3d281c");
        Shape m = new();
        m.Blob(new(0, 1.02f, 0), new(.38f, .46f, .94f), brown, 9);
        m.Blob(new(0, .92f, -.76f), new(.26f, .26f, .21f), cream);
        m.Pole(new(0, 1.19f, -.71f), new(0, .98f, -1.02f), .1f, .04f, brown);
        bodyMesh = m.Bake(solid);
        m = new();
        m.Pole(V.Zero, new(0, .72f, .32f), .33f, .175f, brown);
        m.Blob(new(0, .76f, .41f), new(.21f, .24f, .32f), brown);
        m.Pole(new(0, .74f, .51f), new(0, .59f, .83f), .158f, .1f, cream);
        m.Blob(new(0, .61f, .84f), new(.107f, .075f, .09f), hoof);
        for (int i = -1; i <= 1; i += 2)
        {
            m.Blob(new(i * .16f, .8f, .54f), V.One * .046f, hoof);
            m.Pole(new(i * .12f, .85f, .31f), new(i * .41f, 1.06f, .23f), .094f, .016f, brown);
            V a = new(i * .13f, .87f, .38f), b = new(i * .45f, 1.23f, .22f), c = new(i * .52f, 1.54f, .04f);
            m.Pole(a, b, .059f, .043f, cream); m.Pole(b, c, .044f, .017f, cream);
            m.Pole(b, new(i * .44f, 1.55f, .39f), .031f, .005f, cream);
            m.Pole(a.Lerp(b, .58f), new(i * .27f, 1.31f, .62f), .036f, .009f, cream);
        }
        headMesh = m.Bake(solid);
        m = new();
        m.Pole(V.Zero, new(0, -.47f, -.08f), .146f, .068f, brown);
        m.Pole(new(0, -.47f, -.08f), new(0, -.91f, 0), .068f, .047f, Tint(brown, .62f));
        m.Box(new(0, -.91f, .02f), new(.13f, .12f, .18f), hoof); legMesh = m.Bake(solid);
        for (int j = 0; j < herd.Length; j++)
        {
            Stag s = herd[j] = new(); s.body = Model(this, bodyMesh); s.body.Scale = V.One * (1 - j * .15f);
            s.head = Model(s.body, headMesh, new(0, 1.13f, .51f));
            for (int i = 0; i < 4; i++) s.leg[i] = Model(s.body, legMesh, new(i % 2 == 0 ? .19f : -.19f, .96f, i < 2 ? .53f : -.55f));
        }
    }
    void Graze(float dt)
    {
        for (int i = 0; i < herd.Length; i++)
        {
            var s = herd[i]; double distance = Dist(s.x, s.z);
            if (distance > 108 || !s.body.Visible)
            {
                double a = Math.Floor(data.X / 80) * 80, b = Math.Floor(data.Z / 80) * 80;
                s.x = a + 53 + i * 3; s.z = b - 14 + i * 4;
                if (land.Bank(s.x, s.z) < 4) s.x -= 22;
                s.angle = 1.92f; s.phase = i * 2.7f; s.body.Visible = true;
            }
            if (land.Bank(s.x, s.z) < 1 || land.RegionAt(s.x, s.z) is Region.Redrock or Region.Fen or Region.Frostfell) { s.body.Visible = false; continue; }
            s.phase += dt;
            bool flee = !Flying && distance < 12 && mode == "play";
            if (flee) s.angle = Mathf.LerpAngle(s.angle, (float)Math.Atan2(s.x - data.X, s.z - data.Z), dt * 4);
            float speed = flee ? 6.6f : s.phase % 17 < 4 ? .81f : 0;
            double x = s.x + Math.Sin(s.angle) * speed * dt, z = s.z + Math.Cos(s.angle) * speed * dt;
            if (land.Bank(x, z) > 1 && !Blocked(x, z)) { s.x = x; s.z = z; } else s.angle += dt * 3;
            float stride = Mathf.Sin(s.phase * (flee ? 12 : 5)) * (flee ? .72f : speed * .37f);
            s.body.Position = Pos(s.x, s.z, Mathf.Abs(stride) * .17f);
            s.body.Rotation = new(0, s.angle, 0);
            s.head.Rotation = new(speed > 0 ? 0 : Mathf.SmoothStep(-.2f, .4f, Mathf.Sin(s.phase * .64f)) * 1.74f, .18f * Mathf.Cos(s.phase), 0);
            for (int j = 0; j < 4; j++) s.leg[j].Rotation = new(j is 1 or 2 ? stride : -stride, 0, 0);
        }
    }
}
