using Godot;
using System;
using System.Linq;
using static Shape;
using V = Godot.Vector3;

public record Build(double X, double Z, int Tier, int Harvest = 0);
public partial class Main
{
    Mesh[] homes = new Mesh[4], windows = new Mesh[4];
    Mesh flame;
    StandardMaterial3D ember = new() { AlbedoColor = C("ffdb83"), EmissionEnabled = true, Emission = C("ff8d2b"), EmissionEnergyMultiplier = 5 };
    // Window glass: dark by day, warm at dusk, at night and in storms (see Lamps).
    StandardMaterial3D glow = new() { AlbedoColor = C("3a3530"), Roughness = .15f, EmissionEnabled = true, Emission = C("ffb35c"), EmissionEnergyMultiplier = .1f };
    float lamps = -1;
    // lit: 0 in daylight, 1 from late dusk. Storms bring the lamps on early.
    void Lamps(float lit, float rain)
    {
        float level = Mathf.Clamp(Mathf.Max(lit, .75f * Mathf.SmoothStep(.3f, .9f, rain)), 0, 1);
        if (Mathf.Abs(level - lamps) < .01f) return;
        lamps = level;
        glow.AlbedoColor = C("3a3530").Lerp(C("ffcf8a"), level);
        glow.EmissionEnergyMultiplier = .1f + 2.6f * level;
        foreach (var node in GetTree().GetNodesInGroup("homelight"))
            if (node is Light3D light)
            {
                light.LightEnergy = (float)light.GetMeta("full") * level;
                light.Visible = level > .02f;
            }
    }
    void MakeBuildings()
    {
        Shape f = new();
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.Tau / 8;
            f.Pole(new(.22f * Mathf.Cos(a), .12f, .22f * Mathf.Sin(a)), new(0, .5f + i % 3 * .17f, 0), .14f, .014f, Colors.White, 5);
        }
        flame = f.Bake(ember);
        for (int t = 0; t <= 3; t++)
        {
            Shape m = new(), glass = new();
            var wood = C("905432"); var trim = C("4e3124"); var roof = t == 3 ? C("863e27") : C("483933");
            void B(float x, float y, float z, float w, float h, float d, Color c, float roll = 0) => m.Box(new(x, y, z), new(w, h, d), c, roll);
            if (t == 0)
            {
                for (int i = 0; i < 10; i++) m.Blob(new V(.59f, .08f, 0).Rotated(V.Up, i * Mathf.Tau / 10), new(.25f, .2f, .21f), C("73706b"), 5);
                for (int i = 0; i < 3; i++) m.Pole(new V(-.44f, .13f, i * .18f - .18f), new(.44f, .2f, i * .18f - .18f), .1f, .1f, trim);
                homes[t] = m.Bake(solid); continue;
            }
            float w = t == 1 ? 1.7f : 2.55f, d = t == 1 ? 1.75f : 2.4f, h = t == 1 ? .18f : 2.65f;
            B(0, -.8f, 0, w * 2, 1.66f, d * 2, trim);
            for (int j = 0; j < 12; j++) B((j - 5.5f) * w / 6, .066f, 0, w / 6 - .012f, .065f, d * 2, wood);
            for (int side = -1; side <= 1; side += 2)
            {
                int s = side;
                float angle = t == 1 ? .93f : .62f;
                float slope = w / Mathf.Cos(angle);
                for (int i = 0; i < 11; i++)
                {
                    float q = (i + .45f) / 10;
                    B(s * w * q, h + (1 - q) * w * Mathf.Tan(angle), 0, slope * .124f, .18f, 2 * d + .94f, Tint(t == 1 ? C("ad873e") : roof, 1 - i % 3 * .06f), -s * angle);
                }
                for (int j = -1; j <= 1; j++)
                {
                    B(s * w * .5f, h + w * .5f * Mathf.Tan(angle) - .1f, j * (d + .41f), slope + .76f, .24f, .2f, trim, -s * angle);
                    if (t > 1) B(s * w, 1.35f, j * d, .24f, 2.96f, .24f, trim);
                }
                if (t == 1) continue;
                for (int j = 0; j < 10; j++)
                {
                    float y = .15f + j * .269f;
                    Color c = Tint(wood, 1 - j % 3 * .08f);
                    if (j >= 4 && j <= 7)
                    {
                        for (int k = -1; k <= 1; k += 2) B(s * w, y, k * 1.52f, .18f, .273f, 1.76f, c);
                    }
                    else B(s * w, y, 0, .18f, .273f, d * 2, c);
                    B(0, y, -d, w * 2, .273f, .18f, c);
                    B(s * 1.64f, y, d, 1.84f, .273f, .18f, c);
                    if (j >= 8 && s == 1) B(0, y, d, 1.5f, .273f, .18f, c);
                }
                glass.Box(new(s * w, 1.63f, 0), new(.08f, 1.12f, 1.32f), Colors.White);
                for (int j = -1; j <= 1; j++) B(s * w, 1.63f, j * .65f, .26f, 1.22f, .09f, trim);
                B(s * w, 1.64f, 0, .26f, .09f, 1.42f, trim);
                B(s * w, 1.05f, 0, .36f, .13f, 1.59f, trim);
                for (int j = 0; j < 7; j++) B(0, 2.78f + j * .24f, s * d, 4.85f - j * .66f, .26f, .18f, wood);
                B(s * .76f, 1.13f, d, .16f, 2.26f, .27f, trim);
                if (t == 3)
                {
                    B(s * 2, 1.16f, 3.8f, .17f, 2.36f, .17f, trim);
                    B(s * 2, .62f, 3.09f, .12f, .12f, 1.6f, wood);
                }
            }
            B(0, h + w * Mathf.Tan(t == 1 ? .93f : .62f), 0, .28f, .24f, d * 2 + 1.1f, trim);
            B(-.82f, .24f, -.2f, .97f, .28f, 2, C("d0ab71"));
            B(-.82f, .41f, -.84f, .91f, .19f, .43f, C("efe5c8"));
            if (t >= 2)
            {
                B(1.61f, 2.34f, -1.37f, .78f, 4.8f, .79f, C("686059"));
                B(1.61f, 4.68f, -1.37f, .97f, .19f, .99f, trim);
                B(1.58f, .81f, -.93f, .96f, 1.52f, .29f, C("59514c"));
                glass.Box(new(1.58f, .61f, -.76f), new(.66f, .74f, .06f), Colors.White);
                if (t == 3)
                {
                    B(0, 0, 3.2f, 4.4f, .19f, 1.83f, wood); B(0, 2.42f, 3.2f, 4.49f, .2f, 1.97f, roof);
                    B(1.78f, .52f, 1.46f, 1.21f, .9f, .79f, trim);
                    B(1.78f, 1, 1.46f, 1.41f, .12f, .88f, wood);
                    for (int i = -1; i <= 1; i += 2)
                    {
                        B(1.89f, .41f, 3.14f + i * .54f, .64f, .54f, .08f, trim);
                        B(1.89f + i * .32f, .41f, 3.14f, .08f, .54f, 1.11f, wood);
                    }
                    B(1.89f, .4f, 3.14f, .6f, .37f, 1.08f, C("372218"));
                }
                windows[t] = glass.Bake(glow);
            }
            homes[t] = m.Bake(solid);
        }
    }
    // own: the player's home gets area lights in its windows (High detail); villages use cheap spots.
    void House(Node3D root, V p, int tier, bool lit, bool own = false)
    {
        Model(root, homes[tier], p);
        if (tier == 0)
        {
            var fire = Model(root, flame, p);
            fire.AddToGroup("flames");
        }
        if (tier > 1) Model(root, windows[tier], p);
        if (lit && tier != 1)
        {
            var hearth = Add(root, new OmniLight3D { LightColor = C("ff9c45"), LightEnergy = 3.7f, OmniRange = 8, Position = p + (tier == 0 ? V.Up : new V(0, 1.6f, 2.1f)) });
            if (tier > 0) HomeLight(hearth, 3.7f); // a campfire burns day and night
        }
        if (!lit || tier < 2) return;
        // Light falling out of both side windows (glass at x = ±2.55, 1.63 m up), toward the outside.
        for (int s = -1; s <= 1; s += 2)
        {
            Light3D spill = own && quality
                ? new AreaLight3D { AreaSize = new(1.3f, 1.1f), AreaRange = 9, AreaAttenuation = 1.4f, ShadowEnabled = false }
                : new SpotLight3D { SpotRange = 9, SpotAngle = 62, SpotAttenuation = 1.3f, ShadowEnabled = false };
            spill.LightColor = C("ffa95a");
            spill.Position = p + new V(s * 2.72f, 1.63f, 0);
            spill.Rotation = new V(0, -s * Mathf.Pi / 2, 0); // lights shine along -Z; turn that to face outward
            Add(root, spill);
            HomeLight(spill, own && quality ? 4.5f : 4f);
        }
    }
    void HomeLight(Light3D light, float full)
    {
        light.SetMeta("full", full);
        light.AddToGroup("homelight");
        light.LightEnergy = full * Mathf.Max(lamps, 0);
        light.Visible = lamps > .02f;
    }
    static readonly (int x, int z)[] houses = [(0, 0), (-8, -6), (8, 5)];
    void Village(Node3D node, V p, int lod)
    {
        foreach (var (x, z) in houses)
        {
            V q = p + new V(x, 0, z); q.Y = land.Height(ox + node.Position.X + q.X, oz + node.Position.Z + q.Z);
            House(node, q, x == 0 ? 3 : 2, lod == 0);
        }
        House(node, p + new V(-5, land.Height(ox + node.Position.X + p.X - 5, oz + node.Position.Z + p.Z + 5) - p.Y, 5), 0, lod == 0);
    }
    void Rebuild()
    {
        foreach (var n in structures.GetChildren()) n.QueueFree();
        foreach (var b in data.Camp) if (Dist(b.X, b.Z) < 1000)
        {
            V pos = Pos(b.X, b.Z); House(structures, pos, b.Tier, true, own: true);
            if (b.Tier == 3) for (int j = -1; j <= 1; j++)
            {
                var bush = Model(structures, assets[b.Harvest < data.Day ? 4 : 5], pos + new V(1.89f, .56f, 3.14f + j * .32f));
                bush.Scale = V.One * .47f;
            }
        }
    }
    bool Wall(double x, double z, double hx, double hz, int t)
    {
        double a = System.Math.Abs(x - hx), b = z - hz;
        if (t == 0) return false;
        if (t == 1) return a > 1 && a < 1.92 && System.Math.Abs(b) < 1.9;
        return (a < 2.86 && System.Math.Abs(b) < 2.7 && (a > 2.2 || b < -2.05 || b > 2.08 && a > .47)) ||
               (x - hx > 1 && x - hx < 2.2 && b > -2 && b < -.46);
    }
    bool Blocked(double x, double z)
    {
        if (TimberBlocks(x,z,hero.Position.Y,false) || land.AtSummit(x,z,2)) return true;
        foreach (var s in Nearby(x, z, 15))
        {
            if (s.Kind == 10)
            {
                foreach (var (a, b) in houses) if (Wall(x, z, s.X + a, s.Z + b, 2)) return true;
            }
            else if (s.Kind <= 3 && Math.Pow(x - s.X, 2) + Math.Pow(z - s.Z, 2) < Math.Pow(.25 + s.Size * (s.Kind == 3 ? .76 : .27), 2)) return true;
        }
        return data.Camp.Any(b => Wall(x, z, b.X, b.Z, b.Tier));
    }
    float FloorY(double x, double z)
    {
        foreach (var b in data.Camp) if (b.Tier > 0 && Math.Abs(x - b.X) < (b.Tier == 1 ? 1.65 : 2.6) && z - b.Z > -(b.Tier == 1 ? 1.8 : 2.48) && z - b.Z < (b.Tier == 1 ? 1.8 : b.Tier == 3 ? 4.1 : 2.48)) return land.Height(b.X, b.Z) + .1f;
        foreach (var s in Nearby(x, z, 14)) if (s.Kind == 10)
            foreach (var (a, b) in houses) if (Math.Abs(x - s.X - a) < 2.6 && Math.Abs(z - s.Z - b) < 2.48) return land.Height(s.X + a, s.Z + b) + .1f;
        return WalkingSurface(x,z,land.Height(x,z));
    }
}
