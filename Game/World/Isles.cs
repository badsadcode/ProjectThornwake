using Godot;
using System;
using Thornwake.WorldGen;
using static System.Math;

// The Isles family (Tom, 13 Dec 2026: "can we use exact terrain generation ... like in original Thornwake?"):
// v2's own terrain generator (Game/WorldGen, copied verbatim from ThornwakeNEW) supplies the geography, retuned
// from continents to a 32 km world: three landmasses at the largest radius v2 allows, heights 0-300 m, rivers from
// 1.2 km² of catchment, v2's landform modules at 15% of their designed size (full-size volcanoes made a 1 km plateau).
// Everything else is the Wake family's (climate-by-height biomes, ground colours, plants, skyline), which reads
// height and water through SampleDivide; this file answers that call from v2's samples.
partial class Land
{
    TerrainSampler v2;
    public bool Isles => v2 != null;

    public static WorldProfile IslesProfile(WorldProfile b) => b with
    {
        Id = "isles", WorldSize = 32000, Continents = 3, Islands = 6, ContinentRadius = 8900, IslandRadius = 750,
        OceanDepth = 260, LowlandHeight = 55, HillHeight = 45, HillScale = 1400, RangesPerContinent = 2,
        MountainHeight = 230, MountainWidth = 1700,
    };
    public static readonly TerrainStyle IslesStyle = new()
    {
        LowlandDetail = 14, DetailWavelength = 650, RegionWavelength = 4200, RiverMinCatchmentKm2 = 1.2,
        RiverMinWidth = 2.5, RiverMaxWidth = 38, DeltaMinCatchmentKm2 = 90,
        Landforms = System.Linq.Enumerable.ToDictionary(LandformCatalog.All, l => l.Id, l => new LandformSetting(1, .15)),
    };
    static BiomeRegistry v2Biomes; static WorldProfile v2Base;
    static string ReadV2(string file) => Godot.FileAccess.GetFileAsString("res://Content/v2/" + file);

    public void UseIsles()
    {
        v2Biomes ??= BiomeRegistry.Parse(ReadV2("biomes.json"), ReadV2("asset_sets.json"));
        v2Base ??= System.Linq.Enumerable.First(WorldProfile.ParseCatalog(ReadV2("world_profiles.json")), p => p.Id == "balanced");
        var manifest = WorldManifest.Create(seed, IslesProfile(v2Base), worldId: $"{(uint)seed:x8}000000000000000000000000");
        v2 = new TerrainSampler(new WorldPlan(manifest, null, IslesStyle, v2Biomes));
        SurveyIsles();
    }

    // v2 sample -> v3 height and water. Bank is signed horizontal clearance (negative in water); the level is the
    // nearby water's surface by the water and a datum just under the ground elsewhere, so no water is drawn there.
    (float Height, Channel Water) IslesSample(double x, double z, bool movement)
    {
        var s = v2.Sample(x, z);
        float h = (float)s.Height;
        var rivers = v2.Plan.Hydrology;
        Span<RiverHit> hits = stackalloc RiverHit[16];
        int n = rivers.NearbyRivers(x, z, hits);
        double riverBank = 1e4; RiverHit best = default;
        for (int i = 0; i < n; i++)
        {
            double b = hits[i].Distance - v2.WaterHalfWidth(hits[i], out _);
            if (b < riverBank) { riverBank = b; best = hits[i]; }
        }
        float level; double bank;
        if (s.Water != WaterKind.None)
        {
            level = (float)s.WaterLevel;
            bank = s.Water == WaterKind.River && riverBank < 0 ? Min(riverBank, -.3) : -Max(.5, (level - h) * 2.5);
        }
        else
        {
            level = h - 3; bank = 400 + h;
            if (riverBank < 1e4) { bank = riverBank; if (riverBank < 30 && best.Surface < h) level = (float)best.Surface; }
            int lake = rivers.LakeDistance(x, z, out double cells);
            if (lake >= 0 && cells < 2)
            {
                double lakeLevel = rivers.Lakes[lake].Level, lakeBank = Max(.3, (h - lakeLevel) / .06);
                if (lakeBank < bank) { bank = lakeBank; level = (float)Min(lakeLevel, h - .05); }
            }
            if (h < 9)   // the sea's shore: v2's shores climb about 3.5% from the waterline
            {
                double seaBank = Max(.3, h / .035);
                if (seaBank < bank) { bank = seaBank; level = Min(0f, h - .05f); }
            }
        }
        Vector2 flow = default; float rapids = 0;
        if (movement && riverBank < 6 && best.Reach >= 0 && best.Reach < rivers.Reaches.Count)
            (flow, rapids) = ReachFlow(rivers.Reaches[best.Reach], x, z);
        return (h, new Channel(bank, level, flow, rapids));
    }

    // Downstream direction at the nearest point of a reach, and white water where it falls steeply (v2's TileBuilder.ReachFlow).
    static (Vector2 Flow, float Rapids) ReachFlow(RiverReach r, double x, double z)
    {
        int n = r.Points.Length; if (n < 2 || r.Along.Length != n) return default;
        int k = 0; double bestD = double.MaxValue;
        for (int i = 0; i < n; i++) { double d = (r.Points[i].X - x) * (r.Points[i].X - x) + (r.Points[i].Z - z) * (r.Points[i].Z - z); if (d < bestD) { bestD = d; k = i; } }
        int a = Max(0, k - 1), b = Min(n - 1, k + 1);
        double ex = r.Points[b].X - r.Points[a].X, ez = r.Points[b].Z - r.Points[a].Z, el = Sqrt(ex * ex + ez * ez);
        if (el < 1e-6) return default;
        int lo = k, hi = k;
        while (lo > 0 && r.Along[k] - r.Along[lo] < 60) lo--;
        while (hi < n - 1 && r.Along[hi] - r.Along[k] < 60) hi++;
        double grade = hi > lo ? (r.Surface[lo] - r.Surface[hi]) / Max(1, r.Along[hi] - r.Along[lo]) : 0;
        return (new Vector2((float)(ex / el), (float)(ez / el)), (float)Clamp((grade - .012) / .035, 0, 1));
    }
}

partial class Land
{
    // The Isles' places, surveyed once from v2's plan: the summit (highest dry ground with a level top), a river
    // (the reach with the most water inside the map), the biggest lake, a fork where rivers join, and a landing on
    // gentle dry ground near water, well inside the land. Wake's own pickers search near the map centre, which in
    // an island world can be open sea (and their loops run until they find land).
    (double X, double Z, float Yaw)[] islesViews;
    (int X, int Z) islesSummit;

    void SurveyIsles()
    {
        const double reach = 14500;
        var h = v2.Plan.Hydrology;
        bool Inside(double x, double z) => Abs(x) < reach && Abs(z) < reach;
        float Facing(double dx, double dz) => (float)Atan2(dx, -dz);   // yaw facing (dx, dz), as Landing uses
        // Summit: a coarse scan of the whole map, then the flattest spot near the top.
        double topH = double.MinValue, tx = 0, tz = 0;
        for (int j = -60; j <= 60; j++)
            for (int i = -60; i <= 60; i++)
            {
                double x = i * 240, z = j * 240; var s = v2.Sample(x, z, 30);
                if (s.Water == WaterKind.None && s.Height > topH) { topH = s.Height; tx = x; tz = z; }
            }
        double bestFlat = double.MaxValue; double sx = tx, sz = tz;
        for (int k = 0; k < 400; k++)
        {
            double x = tx + (int)(Hash(k, 71) % 241) - 120, z = tz + (int)(Hash(k, -71) % 241) - 120;
            float y = Height(x, z);
            double tilt = Max(Abs(Height(x + 4, z) - Height(x - 4, z)), Abs(Height(x, z + 4) - Height(x, z - 4)));
            double score = tilt * 3 - (y - topH);
            if (y > Level(x, z) + 4 && score < bestFlat) { bestFlat = score; sx = x; sz = z; }
        }
        islesSummit = ((int)Round(sx / 4) * 4, (int)Round(sz / 4) * 4);
        // River: the reach carrying the most water, at its middle; facing downstream.
        RiverReach river = null; double most = -1;
        foreach (var r in h.Reaches)
        {
            int m = r.Points.Length / 2;
            if (r.Points.Length >= 4 && Inside(r.Points[m].X, r.Points[m].Z) && r.Catchment[m] > most) { most = r.Catchment[m]; river = r; }
        }
        var view = new (double, double, float)[4];
        if (river != null)
        {
            int m = river.Points.Length / 2;
            view[0] = (river.Points[m].X, river.Points[m].Z, Facing(river.Points[m + 1].X - river.Points[m - 1].X, river.Points[m + 1].Z - river.Points[m - 1].Z));
        }
        // Lake: the biggest one inside the map, looking across it from its centre.
        Lake lake = null;
        foreach (var l in h.Lakes) if (Inside(l.Center.X, l.Center.Z) && (lake == null || l.Area > lake.Area)) lake = l;
        view[1] = lake != null ? (lake.Center.X, lake.Center.Z, 0f) : view[0];
        // Fork: the first point of a reach that two rivers flow into.
        RiverReach fork = null; double forkWater = -1;
        foreach (var r in h.Reaches)
            if (r.UpstreamReaches.Count >= 2 && r.Points.Length >= 2 && Inside(r.Points[0].X, r.Points[0].Z) && r.Catchment[0] > forkWater) { forkWater = r.Catchment[0]; fork = r; }
        view[2] = fork != null ? (fork.Points[0].X, fork.Points[0].Z, Facing(fork.Points[1].X - fork.Points[0].X, fork.Points[1].Z - fork.Points[0].Z)) : view[0];
        view[3] = (islesSummit.X, islesSummit.Z + 30, 0f);
        islesViews = view;
        // Landing: gentle dry ground 14-83 m from water, inside the land, scored like Wake's (open view, near water).
        double best = double.NegativeInfinity; Landing = ((int)sx, (int)sz, 0f);
        for (int i = 1; i <= 3000; i++)
        {
            double x = (int)(Hash(i, 386) % 26001) - 13000, z = (int)(Hash(i, -227) % 26001) - 13000;
            var w = Water(x, z); if (w.Bank < 14 || w.Bank > 83) continue;
            float y = Height(x, z); if (y < 3 || y > 90) continue;
            double tilt = Max(Abs(Height(x + 4, z) - Height(x - 4, z)), Abs(Height(x, z + 4) - Height(x, z - 4)));
            if (tilt > 4) continue;
            for (int j = 0; j < 8; j++)
            {
                double yaw = j * PI / 4, dx = Sin(yaw), dz = -Cos(yaw);
                var ahead = Water(x + dx * 63, z + dz * 63);
                double score = Min(30, -ahead.Bank) - tilt * 7 + .18 * Min(60, y - ahead.Level) + .21 * Min(145, Height(x + dx * 265, z + dz * 265)) - Abs(w.Bank - 33) * .14;
                if (score > best) { best = score; Landing = ((int)x, (int)z, (float)yaw); }
            }
        }
    }
}
