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
    public Shape Ground = new();
    public List<Spot> Things = new();
}
partial class Land(int seed, bool classic = false)
{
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
        V Pt(int x, int z) => new(x, Height(x0 + x, z0 + z), z);
        var green = C("7d903e"); var moss = C("516e39"); var sand = C("b59b70"); var rock = C("747477");
        V[] row = new V[Span / step + 1];
        for (int x = 0; x <= Span; x += step) row[x / step] = Pt(x, 0);
        for (int z = 0; z < Span; z += step)
        {
            V a = row[0], d = Pt(0, z + step); row[0] = d;
            for (int x = 0; x < Span; x += step)
            {
                int k = x / step + 1; V b = row[k], c = Pt(x + step, z + step); row[k] = c;
                float y = (a.Y + b.Y + c.Y + d.Y) / 4;
                float slope = Max(Abs(c.Y - a.Y), Abs(b.Y - d.Y)) / step;
                float n = (float)Noise(x0 + x, z0 + z, 17);
                var col = green.Lerp(moss, n).Lerp(rock, (float)S((slope - .47f) * 1.4f + y / 250)).Lerp(sand, (float)S((1.85 - y) * .95));
                if (!classic)
                {
                    double wx = x0 + x + step * .5, wz = z0 + z + step * .5;
                    var zone = RegionAt(wx, wz);
                    float cliff = (float)S((slope - .42) * 1.32);
                    var baseColor = Palette(zone);
                    var stone = zone == Region.Redrock ? C("90402a").Lerp(C("d38c57"), .5f + .45f * MathF.Sin(y * 1.04f)) : rock;
                    col = Tint(baseColor, .77f + .4f * n).Lerp(stone, cliff);
                    if (zone != Region.Fen && zone != Region.Frostfell) col = col.Lerp(sand, (float)S((1.55 - y) * .95));
                }
                if (y > 99) col = col.Lerp(C("dfdfd1"), (float)S((y - 99) / 18));
                t.Ground.Quad(a, b, c, d, Tint(col, .95f + Hash(x + x0, z + z0) % 10 * .01f));
                void Skirt(V p, V q) => t.Ground.Quad(p, q, q + V.Down * 6, p + V.Down * 6, col);
                if (z == 0) Skirt(a, b); if (z + step == Span) Skirt(c, d); if (x == 0) Skirt(d, a); if (x + step == Span) Skirt(b, c);
                a = b; d = c;
            }
        }
        if (cell.Lod == 2) return t;
        Random r = new((int)Hash(cell.X, cell.Z)); double R() => r.NextDouble();
        int vi = (int)Round((x0 + 32) / 896d), vj = (int)Round((z0 + (classic ? 98 : 32)) / 487d);
        Spot village = Village(vi, vj);
        if (village.Id != null && village.X >= x0 && village.X < x0 + Span && village.Z >= z0 && village.Z < z0 + Span) t.Things.Add(village);
        for (int i = 0; i < (cell.Lod == 0 ? 3300 : 320); i++)
        {
            double x = x0 + Span * R(), z = z0 + Span * R(), p = R(), size = R(), spin = R() * 6.28;
            double b = Bank(x, z); if (b < -2) continue;
            double forest = Noise(x + 343, z, 75);
            bool clearing = village.Id != null && Abs(x - village.X) < 21 && Abs(z - village.Z) < 22;
            if (i < 320 && Abs(x + 36) < 8 && Abs(z - 6) < 11) continue;
            bool view = x > -43 && x < -6 && z > -53 && z < 10;
            int kind, skin = -1; float scale;
            var zone = Biome(x, z, b);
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
                if (b < .2 || clearing && p < .89 || Noise(x, z, 6) < .25) continue;
                kind = p < .048 ? 6 : 5; scale = (float)(.44 + size * .87) * (b < 2 ? 1.65f : 1);
            }
            if (cell.Lod == 1 && kind > 3) continue;
            if (!classic)
            {
                if (kind < 3)
                {
                    if (zone is Region.Redrock or Region.Sunmeadow && i % 4 != 0) continue;
                    skin = zone switch
                    {
                        Region.Fen => 11,
                        Region.Sunmeadow => 12,
                        Region.Redrock => 13,
                        Region.Frostfell => 14,
                        Region.Amberwood => i % 4 == 0 ? 15 : 2,
                        _ => kind
                    };
                    if (cell.Lod == 1) skin = skin switch { 11 or 12 => 19, 13 => 13, 14 => 20, 15 or 2 => 21, _ => 9 };
                }
                else if (kind is 5 or 6)
                {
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
                }
                else if (kind == 3 && zone == Region.Redrock) { skin = 23; scale *= 1.28f; }
            }
            t.Things.Add(new(x, z, scale, kind, i < 320 ? $"{cell.X}/{cell.Z}/{i}" : "", (float)spin, skin));
        }
        return t;
    }
}
