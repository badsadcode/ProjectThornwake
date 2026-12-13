using Godot;
using System;
using System.Collections.Generic;
using static Shape;
using static System.Math;
using V = Godot.Vector3;

record struct Spot(double X, double Z, float Size, int Kind, string Id, float Spin = 0, int Skin = -1);
record struct Cell(int X, int Z, int Lod);
class Tile
{
    public Shape Ground = new(), Surface = new(), Spray = new();
    public List<Spot> Things = new();
    public float[] Elevations;
    public List<Transform3D> TuftAt = new(); public List<Color> TuftColor = new();   // grass (Tufts.cs), LOD 0 only
}
partial class Land(int seed, bool classic = false, bool highlands = true, bool atlas = false, bool divide = false, bool headwaters = false, bool wake = false)
{
    // Wake: Headwaters drainage with climate-driven biomes, rivers sized by flow and soft shores.
    // A separate family so existing Headwaters saves keep their geography.
    public bool Wake => wake;
    public const int Span = 64;
    public uint Hash(int x, int z)
    {
        uint h = (uint)(x * 73856093 ^ z * 19349663 ^ seed * 83492791);
        h = (h ^ (h >> 16)) * 0x7feb352d; h = (h ^ (h >> 15)) * 0x846ca68b; return h ^ (h >> 16);
    }
    static double S(double a) { a = Clamp(a, 0, 1); return a * a * (3 - 2 * a); }
    public double Noise(double x, double z, double scale)
    {
        x /= scale; z /= scale; int a = (int)Floor(x), b = (int)Floor(z);
        double u = S(x - a), v = S(z - b);
        return ((Hash(a, b) * (1 - u) + Hash(a + 1, b) * u) * (1 - v) + (Hash(a, b + 1) * (1 - u) + Hash(a + 1, b + 1) * u) * v) / uint.MaxValue;
    }
    public double River(double z, int i = 0) => i * 896 + 23 * Sin(z * .013 + i) + 8 * Sin(z * .029 + i) + 70 * (Noise(i * 213 + 177, z, 220) - Noise(i * 213 + 177, 0, 220));
    double OldBank(double x, double z) => Abs(x - River(z, (int)Round(x / 896))) - 11 - 3 * Sin(z * .047);
    float OldHeight(double x, double z)
    {
        int i = (int)Round(x / 896), j = (int)Round((z + 66) / 487);
        double vz = j * 487 - 66 + (j == 0 ? 0 : Hash(i, j) % 130);
        if (Abs(z - vz) < 19)
        {
            double vx = River(vz, i) + 34;
            double radius = Max(Abs(x - vx), Abs(z - vz));
            if (radius < 19) return (float)(5.1 + (Base(x, z) - 5.1) * S((radius - 11) / 8));
        }
        return Base(x, z);
    }
    float Base(double x, double z)
    {
        double b = OldBank(x, z);
        double low = Noise(x, z, 38), rough = Noise(x, z, 9);
        double hill = Noise(x, z, 140), peak = Noise(x + 53, z, 310);
        double h = Min(b * .42, 3.8) + S(b / 24) * (low * 6 - 1.6) + S(b / 105) * (hill * 37 - 4)
           + S((b - 44) / 175) * (10 + peak * peak * 155 + low * 12) + S(b / 40) * (rough - .5) * 1.5;
        return (float)Max(-3, h);
    }
    Spot OldVillage(int i, int j)
    {
        double z = j * 487 - 66 + (j == 0 ? 0 : Hash(i, j) % 130);
        return new(River(z, i) + 34, z, 1, 10, $"v{i}:{j}");
    }
    public Tile Make(Cell cell)
    {
        Tile t = new(); int step = cell.Lod == 0 ? 2 : cell.Lod == 1 ? 4 : 8;
        int x0 = cell.X * Span, z0 = cell.Z * Span;
        // LOD 0 keeps its vertex heights, colours and shore per square for the grass (Tufts.cs).
        bool near = cell.Lod == 0;
        float[] grid = near ? new float[(Span / 2 + 1) * (Span / 2 + 1)] : null, shores = near ? new float[Span / 2 * (Span / 2)] : null;
        Color[] shades = near ? new Color[Span / 2 * (Span / 2)] : null;
        V Pt(int x, int z) { V v = new(x, Height(x0 + x, z0 + z), z); if (near) grid[z / 2 * (Span / 2 + 1) + x / 2] = v.Y; return v; }
        var green = C("7d903e"); var moss = C("516e39"); var sand = C("b59b70"); var rock = C("747477");
        // Wake: one ground colour per corner instead of per square (see WakeGround).
        int corners = Span / step + 1;
        Color[] tint = wake ? GroundCorners(x0, z0, step, corners) : null;
        Color Corner(V p) => tint[(int)p.Z / step * corners + (int)p.X / step];
        V[] row = new V[Span / step + 1];
        for (int x = 0; x <= Span; x += step) row[x / step] = Pt(x, 0);
        for (int z = 0; z < Span; z += step)
        {
            V a = row[0], d = Pt(0, z + step); row[0] = d;
            for (int x = 0; x < Span; x += step)
            {
                int k = x / step + 1; V b = row[k], c = Pt(x + step, z + step); row[k] = c;
                float y = (a.Y + b.Y + c.Y + d.Y) / 4;
                float shore = y;
                if (Highlands)
                {
                    var flow = Water(x0 + x + step * .5, z0 + z + step * .5, true);
                    shore -= flow.Level;
                    if (shore < step * 2.5f || flow.Bank < step * 2.5f)
                    {
                        V SurfacePoint(V pt) => new(pt.X, Level(x0 + pt.X, z0 + pt.Z), pt.Z);
                        V wa = SurfacePoint(a), wb = SurfacePoint(b), wc = SurfacePoint(c), wd = SurfacePoint(d);
                        if (wa.Y >= a.Y || wb.Y >= b.Y || wc.Y >= c.Y || wd.Y >= d.Y)
                        {
                            // A hint of spray where fast water breaks: one faint puff on about a third of the
                            // whitewater squares. (Two dense puffs per square made a white curtain over rivers.)
                            if (cell.Lod == 0 && flow.Rapids > .8f && flow.Bank < -.4 && Hash(x0 + x, z0 + z + 71) % 3 == 0)
                            {
                                for (int puff = 0; puff < 1; puff++)
                                {
                                    float jitter = (Hash(x + x0 + 137 * puff, z + z0) % 1024) / 1024f;
                                    V source = new(x + .98f, flow.Level + .32f, z + 1);
                                    source += new V(flow.Flow.X, 0, flow.Flow.Y) * (jitter * 1.25f);
                                    t.Spray.Tri(source, source, source, Colors.White);
                                    t.Spray.Tri(source, source, source, Colors.White);
                                    int first = t.Spray.colors.Count - 6;
                                    for (int m = 0; m < 6; m++) t.Spray.colors[first + m] = new(m is 1 or 2 or 4 ? 1 : 0, m is 2 or 4 or 5 ? 1 : 0, jitter);
                                }
                            }
                            // Shared borders always sample the same two-metre waterline.
                            // Vertical skirts show through translucent water at steep drops.
                            if (step == 2 || x > 0 && z > 0 && x + step < Span && z + step < Span)
                                t.Surface.Quad(wa, wb, wc, wd, flow.Packed);
                            else
                            {
                                V middle = new(x + step * .5f, flow.Level, z + step * .5f);
                                void Edge(V p, V q, bool border)
                                {
                                    int parts = border ? step / 2 : 1;
                                    V from = p;
                                    for (int n = 1; n <= parts; n++)
                                    {
                                        V to = n == parts ? q : SurfacePoint(p.Lerp(q, n / (float)parts));
                                        t.Surface.Tri(from, to, middle, flow.Packed);
                                        from = to;
                                    }
                                }
                                Edge(wa, wb, z == 0); Edge(wb, wc, x + step == Span);
                                Edge(wc, wd, z + step == Span); Edge(wd, wa, x == 0);
                            }
                        }
                    }
                }
                if (near) shores[z / 2 * (Span / 2) + x / 2] = Highlands ? shore : y;
                if (wake)
                {
                    if (near) shades[z / 2 * (Span / 2) + x / 2] = (Corner(a) + Corner(b) + Corner(c) + Corner(d)) / 4;
                    t.Ground.Quad(a, b, c, d, Corner(a), Corner(b), Corner(c), Corner(d));
                    void Side(V p, V q) => t.Ground.Quad(p, q, q + V.Down * 6, p + V.Down * 6, Corner(p), Corner(q), Corner(q), Corner(p));
                    if (z == 0) Side(a, b); if (z + step == Span) Side(c, d); if (x == 0) Side(d, a); if (x + step == Span) Side(b, c);
                    a = b; d = c;
                    continue;
                }
                float slope = Max(Abs(c.Y - a.Y), Abs(b.Y - d.Y)) / step;
                float n = (float)Noise(x0 + x, z0 + z, 17);
                var col = green.Lerp(moss, n).Lerp(rock, (float)S((slope - .47f) * 1.4f + y / 250)).Lerp(sand, (float)S((1.85 - y) * .95));
                if (!classic)
                {
                    double wx = x0 + x + step * .5, wz = z0 + z + step * .5;
                    double margin=Bank(wx,wz);
                    var zone = Biome(wx,wz,margin,y);
                    float cliff = (float)S((slope - .42) * 1.32);
                    var baseColor = atlas ? Soil(wx,wz,margin,y) : Palette(zone);
                    var banded = C("90402a").Lerp(C("d38c57"), divide ? .5f+.24f*MathF.Sin(y*.245f+.65f*n) : .5f + .45f * MathF.Sin(y * 1.04f));
                    var stone = wake ? rock.Lerp(banded, Redness(wx,wz,margin,y)) : zone == Region.Redrock ? banded : rock;
                    col = Tint(baseColor, .77f + .4f * n).Lerp(stone, cliff);
                    // Wake: beaches only where the ground is gentle; a cliff meets the water as rock.
                    if (wake) col = col.Lerp(sand, (float)(S((2.1 - shore) * .8) * (1 - S((slope - .3) * 2.2))));
                    else if (zone != Region.Fen && zone != Region.Frostfell) col = col.Lerp(sand, (float)S((1.55 - shore) * .95));
                }
                if (y > 90 && !wake) col = col.Lerp(C("dfdfd1"), (float)S((y - 99 - (atlas?RidgeLine(x0+x,z0+z):0)) / 18));
                if (near) shades[z / 2 * (Span / 2) + x / 2] = col;
                t.Ground.Quad(a, b, c, d, Tint(col, .95f + Hash(x + x0, z + z0) % 10 * .01f));
                void Skirt(V p, V q) => t.Ground.Quad(p, q, q + V.Down * 6, p + V.Down * 6, col);
                if (z == 0) Skirt(a, b); if (z + step == Span) Skirt(c, d); if (x == 0) Skirt(d, a); if (x + step == Span) Skirt(b, c);
                a = b; d = c;
            }
        }
        if (near) Tufts(t, x0, z0, grid, shades, shores);
        if (cell.Lod == 2 && !atlas) return t;
        Random r = new((int)Hash(cell.X, cell.Z)); double R() => r.NextDouble();
        int vi = (int)Round((x0 + 32) / 896d), vj = (int)Round((z0 + (classic ? 98 : 32)) / 487d);
        Spot village = Village(vi, vj);
        if (village.Id != null && village.X >= x0 && village.X < x0 + Span && village.Z >= z0 && village.Z < z0 + Span) t.Things.Add(village);
        for (int i = 0; i < (cell.Lod == 0 ? 3300 : cell.Lod==1 ? 320 : 235); i++)
        {
            double x = x0 + Span * R(), z = z0 + Span * R(), p = R(), size = R(), spin = R() * 6.28;
            double b; float elevation = float.NaN;
            if (wake) { var probe = SampleDivide(x, z, false); b = probe.Water.Bank; elevation = probe.Height; }
            else b = Bank(x, z);
            if (cell.Lod<2 && Highlands && i < 235 && b > -5.8 && b < 5 && p < .78 && Water(x, z, true).Rapids > .18)
            {
                float radius = (float)(1.4 + size * 2.35);
                if (b < 0) radius = Math.Max(radius, (float)(-b * .67));
                t.Things.Add(new(x, z, radius, 3, $"{cell.X}/{cell.Z}/{i}", (float)spin));
                continue;
            }
            if (b < -2) continue;
            double forest = Noise(x + 343, z, 75);
            bool clearing = village.Id != null && Abs(x - village.X) < 21 && Abs(z - village.Z) < 22;
            if (i < 320 && (atlas ? Abs(x-Landing.X)<9 && Abs(z-Landing.Z)<9 : Abs(x + 36) < 8 && Abs(z - 6) < 11)) continue;
            bool view = atlas ? Abs(x-Landing.X)<20 && Abs(z-Landing.Z)<20 : x > -43 && x < -6 && z > -53 && z < 10;
            int kind, skin = -1; float scale;
            // Wake: each plant reads the climate slightly differently, so habitats mingle at borders.
            uint jitter = wake ? Hash(i * 31 + cell.X, cell.Z * 977 - i) : 0;
            var zone = wake ? Biome(x, z, b, elevation, ((jitter & 1023) / 1023d - .5) * .13, ((jitter >> 10 & 1023) / 1023d - .5) * .13)
                            : Biome(x, z, b);

            if (!classic && i < 235)
            {
                forest *= zone switch { Region.Redrock => .34, Region.Sunmeadow => .45, Region.Fen => .68, Region.Frostfell => .8, _ => 1 };
            }
            if (i < 235)
            {
                if (clearing || b < 4 || p > (view ? 0 : .08 + S((forest - .29) * 2.8) * .62)) continue;
                kind = (Noise(x, z + 221, 53) > .64 && i % 3 != 0 || i % 19 == 0) ? 2 : i % 2;
                scale = (float)(.71 + size * .78 + forest * .29);
            }
            else if (i < 320)
            {
                if (clearing || b < 0) continue;
                kind = b < 3 || p < .48 ? 3 : p < .76 ? 4 : 8;
                scale = kind == 3 ? (float)(.19 + size * size * (b < 3 ? .75 : 1.55)) : (float)(.8 + size * .45);
            }
            else
            {
                if (b < .2 || (Highlands && b < 5 && Water(x, z, true).Rapids > .2) || clearing && p < .89 || Noise(x, z, 6) < .25) continue;
                kind = p < .048 ? 6 : 5; scale = (float)(.44 + size * .87) * (b < 2 ? 1.65f : 1);
            }
            if (cell.Lod == 1 && kind > 3) continue;
            if (!classic)
            {
                if (kind < 3)
                {
                    if (zone is Region.Redrock or Region.Sunmeadow && i % 4 != 0) continue;
                    if(atlas) zone=ForestEdge(zone,x,z,b,i,spin);
                    skin = zone switch
                    {
                        Region.Fen => 11,
                        Region.Sunmeadow => 12,
                        Region.Redrock => 13,
                        Region.Frostfell => 14,
                        Region.Amberwood => i % 4 == 0 ? 15 : 2,
                        _ => kind
                    };
                    if (cell.Lod >= 1) skin = skin switch { 11 or 12 => 19, 13 => 13, 14 => 20, 15 or 2 => 21, _ => 9 };
                }
                else if (kind is 5 or 6)
                {
                    if(atlas) zone=ForestEdge(zone,x,z,b,i,spin);
                    skin = zone switch
                    {
                        Region.Fen => 16,
                        Region.Sunmeadow => i % 3 == 0 ? 17 : 5,
                        Region.Frostfell => 18,
                        Region.Redrock => 22,
                        Region.Amberwood => i % 4 == 0 ? 17 : 5,
                        _ => b < 1.6 ? 16 : kind
                    };
                    if (zone is Region.Redrock or Region.Frostfell && i % 5 != 0) continue;
                    if(divide && skin==16 && b>5) { skin=5; scale*=.75f; }
                    if(atlas && zone is Region.Pinewood or Region.Amberwood && forest>.49 && i%10==0) skin=24;
                }
                else if (kind == 3 && zone == Region.Redrock) { skin = 23; scale *= 1.28f; }
            }
            // Iron-bearing rocks (skin 25): rust-streaked boulders that yield iron ore, common high in the
            // mountains, rare in the lowlands, so ore is worth an expedition.
            if (kind == 3 && i >= 235 && skin != 23)
            {
                float y = float.IsNaN(elevation) ? Height(x, z) : elevation;
                if (Hash(i * 71 + cell.X * 13, cell.Z * 29 + i) % 100 < (y > 90 ? 24 : y > 45 ? 10 : 4)) { skin = 25; scale = Math.Max(scale, .55f); }
            }
            if(divide && i<320 && kind!=3)
            {
                double grade=Max(Abs(Height(x+2,z)-Height(x-2,z)),Abs(Height(x,z+2)-Height(x,z-2)));
                if(grade>(kind<3?3.05:1.9)) continue;
                if(kind<3 && Height(x,z)>164+Noise(x,z,88)*44) continue;
            }
            t.Things.Add(new(x, z, scale, kind, i < 320 ? $"{cell.X}/{cell.Z}/{i}" : "", (float)spin, skin));
        }
        // Keep terrain and river sampling off the render thread, including remounts after harvesting.
        if (AtSummit(x0+32,z0+32,45))
            t.Things.RemoveAll(s => s.Kind != 10 && AtSummit(s.X,s.Z,6+s.Size));
        t.Elevations = new float[t.Things.Count];
        for (int index = 0; index < t.Things.Count; index++)
        {
            var item = t.Things[index]; t.Elevations[index] = Height(item.X, item.Z);
        }
        return t;
    }
}
