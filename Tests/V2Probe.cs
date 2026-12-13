using Godot;
using System;
using System.Diagnostics;
using System.Linq;
using Thornwake.WorldGen;

// `-- test v2probe`: measures v2's terrain generator (Game/WorldGen, copied from ThornwakeNEW) at its native
// continent size and retuned to a 32 km world: plan build time, sample speed, height range, water, and an
// overhead map of each (Artifacts/Captures/v2map-*.png) to judge the terrain before wiring it into Land.
public partial class Main
{
    static WorldProfile SmallProfile(WorldProfile b) => b with
    {
        Id = "small", WorldSize = 32000, Continents = 3, Islands = 6, ContinentRadius = 8900, IslandRadius = 750,
        OceanDepth = 260, LowlandHeight = 55, HillHeight = 45, HillScale = 1400, RangesPerContinent = 2,
        MountainHeight = 230, MountainWidth = 1700,
    };
    static readonly TerrainStyle SmallStyle = new()
    {
        LowlandDetail = 14, DetailWavelength = 650, RegionWavelength = 4200, RiverMinCatchmentKm2 = 1.2,
        RiverMinWidth = 2.5, RiverMaxWidth = 38, DeltaMinCatchmentKm2 = 90,
    };

    void V2Probe()
    {
        string folder = ProjectSettings.GlobalizePath("res://Content/v2/");
        var biomes = BiomeRegistry.Parse(System.IO.File.ReadAllText(folder + "biomes.json"), System.IO.File.ReadAllText(folder + "asset_sets.json"));
        var native = WorldProfile.LoadCatalog(folder + "world_profiles.json").First(p => p.Id == "balanced");
        var none = LandformCatalog.All.ToDictionary(l => l.Id, l => new LandformSetting(0, 1));
        var shrunk = LandformCatalog.All.ToDictionary(l => l.Id, l => new LandformSetting(1, .15));
        foreach (var (name, profile, style) in new (string, WorldProfile, TerrainStyle)[] {
            ("small-bare", SmallProfile(native), SmallStyle with { Landforms = none }),
            ("small-shrunk", SmallProfile(native), SmallStyle with { Landforms = shrunk }) })
        {
            var clock = Stopwatch.StartNew();
            var manifest = WorldManifest.Create(4242, profile, worldId: "0123456789abcdef0123456789abcdef");
            var plan = new WorldPlan(manifest, null, style, biomes);
            var sampler = new TerrainSampler(plan);
            double build = clock.Elapsed.TotalSeconds;
            // Overhead map of the whole world (512 px), timed.
            const int px = 512; double size = profile.WorldSize, half = size / 2;
            var image = Image.CreateEmpty(px, px, false, Image.Format.Rgb8);
            double lo = double.MaxValue, hi = double.MinValue; int water = 0, rivers = 0, lakes = 0;
            var heights = new double[px * px];
            clock.Restart();
            for (int j = 0; j < px; j++)
                for (int i = 0; i < px; i++)
                {
                    var s = sampler.Sample(-half + (i + .5) * size / px, -half + (j + .5) * size / px);
                    heights[j * px + i] = s.Height;
                    if (s.Water != WaterKind.None) { water++; if (s.Water == WaterKind.River) rivers++; if (s.Water == WaterKind.Lake) lakes++; }
                    else { lo = Math.Min(lo, s.Height); hi = Math.Max(hi, s.Height); }
                    image.SetPixel(i, j, s.Water switch
                    {
                        WaterKind.Ocean => new Color(.16f, .3f, .5f),
                        WaterKind.Lake or WaterKind.Pond => new Color(.2f, .55f, .75f),
                        WaterKind.River => new Color(.25f, .65f, .9f),
                        _ => Shade(s.Height / Math.Max(1, profile.MountainHeight + profile.LowlandHeight)),
                    });
                }
            double map = clock.Elapsed.TotalSeconds;
            // Hill shading from the sampled heights, so landforms read.
            for (int j = 1; j < px; j++)
                for (int i = 1; i < px; i++)
                {
                    var c = image.GetPixel(i, j); if (c.B > c.G) continue;
                    double slope = (heights[j * px + i] - heights[j * px + i - 1] + heights[j * px + i] - heights[(j - 1) * px + i]) / (size / px);
                    image.SetPixel(i, j, c.Lightened((float)Math.Clamp(slope * 4, -.35, .35)).Darkened((float)Math.Clamp(-slope * 4, 0, .35)));
                }
            image.SavePng(ProjectSettings.GlobalizePath($"res://Artifacts/Captures/v2map-{name}.png"));
            // A close 2 km x 2 km window around the most interesting land near the centre, at walking resolution.
            var close = Image.CreateEmpty(px, px, false, Image.Format.Rgb8);
            for (int j = 0; j < px; j++)
                for (int i = 0; i < px; i++)
                {
                    var s = sampler.Sample(-1000 + i * 2000.0 / px, -1000 + j * 2000.0 / px);
                    close.SetPixel(i, j, s.Water != WaterKind.None ? new Color(.25f, .6f, .85f) : Shade(s.Height / Math.Max(1, profile.MountainHeight + profile.LowlandHeight)));
                }
            close.SavePng(ProjectSettings.GlobalizePath($"res://Artifacts/Captures/v2map-{name}-close.png"));
            foreach (var (qx, qz) in new[] { (0.0, 0.0), (2000.0, 3000.0), (-4000.0, 6000.0), (5000.0, 5000.0), (-6000, -2000.0) })
            {
                var s = sampler.Sample(qx * size / 32000, qz * size / 32000);
                GD.Print(FormattableString.Invariant($"V2PROBE {name} at {qx * size / 32000:0},{qz * size / 32000:0}: height {s.Height:0.0} land {s.Land:0.00} mountain {s.Mountain:0.00} detail {s.Detail:0.0} water {s.Water}"));
            }
            GD.Print(FormattableString.Invariant($"V2PROBE {name}: world {size / 1000:0} km  plan {build:0.00} s  {map / (px * px) * 1e6:0.00} us/sample  land {lo:0}..{hi:0} m  water {100.0 * water / (px * px):0}%  rivers {rivers} lakes {lakes} px  reaches {plan.Hydrology.Reaches.Count}"));
        }
    }
    static Color Shade(double t)
    {
        t = Math.Clamp(t, 0, 1);
        return t < .3 ? new Color(.33f, .52f, .26f).Lerp(new Color(.55f, .6f, .32f), (float)(t / .3))
             : t < .7 ? new Color(.55f, .6f, .32f).Lerp(new Color(.52f, .45f, .38f), (float)((t - .3) / .4))
             : new Color(.52f, .45f, .38f).Lerp(new Color(.92f, .93f, .95f), (float)((t - .7) / .3));
    }
}
