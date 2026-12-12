using Godot;
using System;
using static Shape;
using V = Godot.Vector3;

public partial class Main
{
    class Bird
    {
        public MeshInstance3D body, left, right;
        public double x, z;
        public int species = -1;
    }
    Bird[] flock = new Bird[12];
    Mesh[] torso = new Mesh[4], wing = new Mesh[4];
    void MakeBirds()
    {
        for (int i = 0; i < 4; i++)
        {
            // Kestrel, heron, snowy owl and raven.
            var feather = C(new[] { "a34d25", "d3d9d4", "faf5ea", "272035" }[i]);
            Shape m = new(); m.Blob(V.Zero, new(.14f, .15f, .38f), feather);
            V head = i == 1 ? new(0, .15f, .77f) : new(0, .07f, .29f);
            if (i == 1)
            {
                m.Pole(new(0, 0, .19f), head, .087f, .054f, feather);
                for (int s = -1; s <= 1; s += 2) m.Pole(new(.06f * s, 0, -.2f), new(.09f * s, -.09f, -.89f), .024f, .013f, C("583924"));
            }
            m.Blob(head, V.One * (i == 2 ? .167f : .107f), feather);
            m.Pole(head, head + V.Back * (i == 1 ? .39f : .21f), .069f, .01f, C("eca241"));
            m.Blob(new(0, 0, -.37f), new(.17f, .036f, .23f), feather, 5);
            torso[i] = m.Bake(solid);
            m = new();
            m.Quad(new(0, 0, .2f), new(.61f, .09f, .18f), new(.72f, .06f, -.18f), new(0, 0, -.16f), feather);
            for (int j = 0; j < 5; j++) m.Tri(new(.57f, .09f, .18f - j * .07f), new(1.05f - j * .051f, 0, .12f - j * .121f), new(.55f, .08f, .04f - j * .07f), Tint(feather, .58f));
            wing[i] = m.Bake(solid);
        }
        for (int i = 0; i < flock.Length; i++)
        {
            var b = flock[i] = new(); b.body = Model(this, torso[0]); b.left = Model(b.body, wing[0]); b.right = Model(b.body, wing[0]);
        }
    }
    void Birds(float dt)
    {
        for (int i = 0; i < flock.Length; i++)
        {
            var b = flock[i];
            if (b.species < 0 || Dist(b.x, b.z) > 148)
            {
                double a = i * 2.4, r = 35 + i * 6;
                b.x = data.X + Math.Cos(a) * r; b.z = data.Z + Math.Sin(a) * r;
                var region = land.RegionAt(b.x, b.z);
                b.species = land.Bank(b.x, b.z) < 3 || region == Region.Fen ? 1 : region switch
                {
                    Region.Frostfell => 2,
                    Region.Redrock or Region.Sunmeadow => 0,
                    _ => 3
                };
                b.body.Mesh = torso[b.species]; b.left.Mesh = b.right.Mesh = wing[b.species];
                b.body.Scale = V.One * (b.species == 1 ? 1.18f : b.species == 3 ? .6f : .83f);
            }
            float t = time * (b.species == 0 ? .23f : .41f) + i * 2.4f;
            double x = b.x + Math.Sin(t) * 19, z = b.z + Math.Cos(t) * 19;
            float y = Math.Max(0, land.Height(x, z));
            float height = b.species == 1 && y < 1 ? 3 : 19 + i % 4 * 3;
            b.body.Position = new((float)(x - ox), y + height, (float)(z - oz));
            b.body.Rotation = new(0, t + Mathf.Pi / 2, .12f);
            float flap = .11f + Mathf.Sin(time * (b.species == 1 ? 4 : 9) + i) * (b.species == 0 ? .12f : .52f);
            b.left.Rotation = new(0, Mathf.Pi, -flap); b.right.Rotation = new(0, 0, flap);
        }
    }
}
