using Godot;
using System;
using static System.Math;
using static Shape;

enum Region { Pinewood, Sunmeadow, Fen, Redrock, Frostfell, Amberwood }
partial class Land
{
    public bool Classic => classic;
    // Warp two drainage fields independently. Their zero contours form channels,
    // with an additional basin field opening broad stretches of standing water.
    double Drainage(double x, double z)
    {
        double u = x + 210 * (Noise(x + 650, z, 293) - .5) + 44 * (Noise(x, z - 310, 87) - .5);
        double v = z + 174 * (Noise(x - 439, z, 241) - .5) + 35 * (Noise(x, z, 76) - .5);
        double river = Abs(Noise(.8 * u + .6 * v + 180, .8 * v - .6 * u - 83, 376) - .49) * 615 - 7 - Noise(x, z, 152) * 9;
        double creek = Abs(Noise(u - 928, v + 295, 192) - .53) * 281 - 4 + 59 * S((Noise(x + 94, z, 428) - .46) * 6);
        double lake = (.798 - Noise(.91 * u - .41 * v + 862, .41 * u + .91 * v + 1431, 288)) * 356;
        double field = Min(lake, Min(river, creek));
        if (atlas)
        {
            // Coastal shelves and inland basins share sea level with tributary mouths.
            double shelf=(Noise(u-375,v+645,936)-.265)*1040+89*(Noise(u,v,167)-.5);
            return Min(shelf,Min(lake,Min(river,creek+32*S((Relief(x,z)-.39)*4))));
        }
        // A forked inlet leads from the first bend into a lake with a rocky island.
        if (Abs(x) > 530 || Abs(z) > 630) return field;
        double bend = River(z);
        double start = Abs(x - bend) - 11 - 3 * Sin(z * .047);
        double inlet = S((Abs(x) - 72) / 129) * 100 + S((Abs(z) - 165) / 194) * 100;
        double skew = Noise(201, 80, 107) - .5;
        double basin = (Sqrt(Pow((x + 44 + (z + 296) * skew) / 149, 2) + Pow((z + 296) / 112, 2)) - 1) * 125
            + 54 * (Noise(x, z, 61) - .5) + 17 * (Noise(x + 84, z, 24) - .5);
        double island = 29 - Sqrt(Pow(x + 69 + skew * 25, 2) + Pow((z + 302) * 1.3, 2)) + 24 * (Noise(x, z, 25) - .5);
        double protection = 150 * S((197 - Sqrt(x * x + z * z)) / 82);
        double local = Max(island, Min(basin, Min(start + inlet, field + protection)));
        double fade = S((Max(Abs(x) / 530, Abs(z) / 630) - .78) / .22);
        return local + (field - local) * fade;
    }
    public double Bank(double x, double z) => Water(x, z).Bank;
    double Relief(double x, double z) => Noise(x + 457, z - 540, 426) * .78 + Noise(x + 53, z + 338, 173) * .22;
    double Heat(double x, double z) => Noise(.85 * x - .53 * z - 517, .53 * x + .85 * z + 306, 395) * .81 + Noise(x, z + 110, 115) * .19;
    double Moisture(double x, double z) => Noise(.8 * x + .6 * z + 233, .8 * z - .6 * x - 846, 348) * .8 + Noise(x + 71, z, 120) * .2;
    // Wake climate: air cools about 0.2 heat units per 100 m, so snow and firs follow the
    // mountains instead of a map-wide noise field. Water nearby makes the ground wetter.
    // A floor keeps snowfields off ground below about 33 m and fades out by about 100 m.
    double Temperature(double x, double z, double elevation) => !wake ? Heat(x, z) :
        Max(Heat(x, z) + .12 - .0021 * Max(0, elevation - 8), .4 - .0035 * elevation);
    double Wetness(double x, double z, double bank) =>
        Moisture(x, z) + (wake ? .1 * (1 - S(bank / 90)) : 0);
    // elevation: pass it when known (NaN samples it). shiftHeat/shiftWet blur borders per plant.
    public Region Biome(double x, double z, double bank, double elevation = double.NaN, double shiftHeat = 0, double shiftWet = 0)
    {
        if (classic || !atlas && x * x + z * z < 6400 + 2300 * Noise(x, z, 41)) return Region.Pinewood;
        if (wake && double.IsNaN(elevation)) elevation = Height(x, z);
        double heat = Temperature(x, z, elevation) + shiftHeat, wet = Wetness(x, z, bank) + shiftWet;
        if (heat < .285 || !atlas && Relief(x, z) > .73 && bank > 65) return Region.Frostfell;
        if (wet > .56 && bank < 34 || wet > .74 && bank < 78) return Region.Fen;
        if (heat > .58 && wet < .49) return Region.Redrock;
        if (wet < .39 || heat > .69) return Region.Sunmeadow;
        if (heat > .49 || wet > .68) return Region.Amberwood;
        return Region.Pinewood;
    }
    public Region RegionAt(double x, double z) => Biome(x, z, Bank(x, z));
    public string NameAt(double x, double z)
    {
        if (classic) return "Old valley";
        var w = Water(x, z, true);
        if (w.Bank < 0 && w.Rapids > .5f) return "Rapids";
        if (w.Bank < 0 && w.Flow.LengthSquared() > .1f) return "River";
        return w.Bank < 0 ? "Open water" : RegionAt(x, z).ToString();
    }
    static readonly Color[] ground = [C("648040"), C("b4a74b"), C("526f48"), C("ca7547"), C("bfced1"), C("a77b32")];
    public static Color Palette(Region r) => ground[(int)r];
    float WildHeight(double x, double z)
    {
        if(divide) return SampleDivide(x,z,false).Height;
        var sample = Water(x, z); double b = sample.Bank;
        if (b < 0) return sample.Level + (float)Max(-8, b * .4);
        if (atlas) return AtlasHeight(x,z,sample);
        double low = Noise(x, z, 39), rough = Noise(x + 18, z, 11), high = Relief(x, z);
        double heat = Heat(x, z), wet = Moisture(x, z);
        double arid = S((heat - .49) * 7) * S((.57 - wet) * 7);
        double marsh = S((wet - .47) * 5) * (1 - S((b - 23) / 55));
        double ridge = 1 - Abs(Noise(x + 64 * low, z + 42 * rough * .25, 145) * 2 - 1);
        double alpine = S((high - .47) * 3.9);
        double hills = 5 + high * 25 + low * 11 + rough * 2 + alpine * (28 + ridge * ridge * 107);
        double mesa = Noise(.6 * x + .8 * z + low * 42, .6 * z - .8 * x + rough * 9, 96);
        double towers = 10 + S((mesa - .38) * 16) * 29 + S((mesa - .63) * 26) * 36 + low * 9;
        double plateau = hills * (1 - arid) + towers * arid;
        double y = Min(4, b * .4) + S(b / 23) * (low * 5 - 1.6) + S(b / (119 - arid * 63)) * plateau;
        y = y * (1 - marsh) + marsh * (Min(1.3, b * .19) + rough * .53 * S(b / 5));
        double blend = S((Sqrt(x * x + z * z) - 74) / 64);
        if (blend < 1) y = y * blend + Base(x, z) * (1 - blend);
        if (Highlands && sample.Level > 20) y = y * (1 - .48 * S((sample.Level - 20) / 18)) + S(b / 30) * 12 * S((sample.Level - 20) / 18);
        return (float)y + sample.Level;
    }
    public Spot Village(int i, int j, bool siteOnly = false)
    {
        if (classic || !atlas && i == 0 && j == 0) return OldVillage(i, j);
        uint h = Hash(i + 93, j - 873);
        if (h % 5 == 0) return default;
        double x = i * 896 + (int)(h % 599) - 299, z = j * 487 + (int)((h >> 10) % 289) - 144;
        if(divide && !siteOnly && (Abs(WildHeight(x+12,z)-WildHeight(x-12,z))>6 || Abs(WildHeight(x,z+12)-WildHeight(x,z-12))>6)) return default;
        if (!siteOnly && (Bank(x, z) < 27 || WildHeight(x, z) > 76)) return default;
        return new(x, z, 1, 10, $"v{i}:{j}");
    }
    public float Height(double x, double z)
    {
        if (classic) return OldHeight(x, z);
        int i = (int)Round(x / 896), j = (int)Round(z / 487);
        float h = WildHeight(x, z);
        if (Abs(x - i * 896) > 319 || Abs(z - j * 487) > 165) return h;
        var v = Village(i, j, true);
        if (v.Id == null) return h;
        double radius = Max(Abs(x - v.X), Abs(z - v.Z));
        if (radius >= 19 || Village(i, j).Id == null) return h;
        float center = !atlas && i == 0 && j == 0 ? 5.1f + Level(v.X, v.Z) : WildHeight(v.X, v.Z);
        return (float)(center + (h - center) * S((radius - 11) / 8));
    }
}
