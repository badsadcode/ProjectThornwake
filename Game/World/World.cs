using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using static Shape;
using static System.Math;
using V = Godot.Vector3;

public partial class Main
{
    Land land;
    Dictionary<(int, int), (Cell key, Node3D node, Tile tile)> loaded = new();
    Dictionary<Cell, Task<Tile>> pending = new();
    Queue<Cell> queue = new();
    HashSet<Cell> wanted = new();
    int ox, oz, cx = int.MinValue, cz;
    Mesh[] assets = new Mesh[26];   // 25: iron-bearing rock
    Mesh tuft;                      // grass (Tufts.cs)
    StandardMaterial3D solid = new() { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, CullMode = BaseMaterial3D.CullModeEnum.Disabled, Roughness = 1 };
    ShaderMaterial water = new(), sky = new(), spray, terrain;
    MeshInstance3D lake;
    Camera3D cam = new() { Near = .08f, Far = 2450, Fov = 66 };
    DirectionalLight3D sun = new() { ShadowEnabled = true, DirectionalShadowMaxDistance = 108, ShadowBlur = 1.6f, ShadowBias = .05f };
    // Cool moonlight for nights you can read. Only one of sun and moon is visible, so only one casts shadows.
    DirectionalLight3D moon = new() { ShadowEnabled = true, DirectionalShadowMaxDistance = 70, ShadowBlur = 2.4f, ShadowBias = .06f, LightColor = new Color("9db4e6") };
    Godot.Environment env = new();
    Node3D structures = new();
    V Pos(double x, double z, float dy = 0) => new((float)(x - ox), land.Height(x, z) + dy, (float)(z - oz));
    V Local(Spot s) => Pos(s.X, s.Z);
    static T Add<T>(Node n, T child) where T : Node { n.AddChild(child); return child; }
    static MeshInstance3D Model(Node n, Mesh m, V p = default) => Add(n, new MeshInstance3D { Mesh = m, Position = p });
    static ShaderMaterial ShaderOf(string name) => new() { Shader = GD.Load<Shader>("res://Assets/Shaders/" + name + ".gdshader") };
    void Setup()
    {
        var foliage = ShaderOf("Leaves");
        var grass = ShaderOf("Grass");
        tuft = Shape.Tuft().Bake(ShaderOf("Tufts"));
        for (int i = 0; i < assets.Length; i++) assets[i] = (i < 11 ? Plant(i) : RegionalPlant(i)).Bake(i is 5 or 6 or 16 or 17 or 18 or 22 or 24 ? grass : i < 3 || i is >= 11 and <= 15 ? foliage : solid);
        Add(this, structures); Add(this, cam); Add(this, sun); Add(this, moon);
        sky = ShaderOf("Sky"); water = ShaderOf("Water");
        // Foam masks; a StreamedTexture2D, so its mipmaps load by on-screen size.
        water.SetShaderParameter("foam", GD.Load<Texture2D>("res://Assets/Textures/Water/foam.png"));
        spray = ShaderOf("Spray"); spray.RenderPriority = 1;
        terrain = ShaderOf("Terrain"); // ground of the streamed tiles
        lake = Model(this, new PlaneMesh { Size = new(1700, 1700), Material = water });
        lake.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        env = new()
        {
            BackgroundMode = Godot.Environment.BGMode.Sky,
            // Light from the sky itself: blue fill at noon, warm fill at dusk. The radiance map
            // refreshes over several frames, which suits a sky that changes slowly.
            Sky = new Sky { SkyMaterial = sky, ProcessMode = Sky.ProcessModeEnum.Incremental, RadianceSize = Sky.RadianceSizeEnum.Size128 },
            AmbientLightSource = Godot.Environment.AmbientSource.Sky,
            AmbientLightSkyContribution = .75f,
            AmbientLightColor = C("b4d2ff"),
            ReflectedLightSource = Godot.Environment.ReflectionSource.Sky,
            FogEnabled = true,
            FogDensity = .0045f,
            FogSkyAffect = .06f,
            FogSunScatter = .055f,
            // AgX keeps bright sunsets and warm windows from turning garish.
            TonemapMode = Godot.Environment.ToneMapper.Agx,
            TonemapExposure = 1.1f,
            TonemapAgxWhite = 7f,
            TonemapAgxContrast = 1.38f,
            // Short-range volumetric fog for light shafts and mist; High detail only.
            VolumetricFogEnabled = true,
            VolumetricFogLength = 120,
            VolumetricFogAnisotropy = .62f,
            VolumetricFogAlbedo = C("e8ecf2"),
            VolumetricFogTemporalReprojectionEnabled = true,
            VolumetricFogSkyAffect = 0,
            SsilEnabled = true,
            SsilRadius = 4,
            SsilIntensity = .8f,
            GlowEnabled = true,
            GlowIntensity = .49f,
            GlowBloom = .015f,
            SsaoEnabled = true,
            SsaoRadius = 1.65f,
            SsaoIntensity = 1.8f,
            AdjustmentEnabled = true,
            AdjustmentSaturation = 1.26f,
            AdjustmentContrast = 1.02f
        };
        Add(this, new WorldEnvironment { Environment = env });
        MakeBuildings();
    }
    void Light(float dt)
    {
        float a = (data.Hour - 6) * Mathf.Pi / 12;
        float alt = Mathf.Sin(a);
        float day = Mathf.SmoothStep(-.16f, .16f, alt);
        V dir = new V(-Mathf.Cos(a) * .84f, alt, -.54f * Mathf.Abs(Mathf.Cos(a)) - .001f).Normalized();
        sun.LookAt(-dir);
        sun.LightColor = C("ff9952").Lerp(C("fff2d5"), Mathf.SmoothStep(.06f, .64f, alt));
        sun.LightEnergy = day * (1 - storm * .85f) * (2.27f - .88f * Mathf.Max(0, alt));
        sun.LightSpecular = 1 - .95f * Mathf.SmoothStep(.2f, .8f, storm); // overcast light makes no sharp glints
        sun.Visible = sun.LightEnergy > .001f;
        float night = 1 - Mathf.SmoothStep(-.2f, .02f, alt);
        V moonDir = new V(Mathf.Cos(a) * .55f, .62f, .48f).Normalized();
        moon.LookAt(-moonDir);
        moon.LightEnergy = .3f * night * (1 - storm * .75f);
        moon.Visible = moon.LightEnergy > .001f;
        // Eyes adjust a little: nights stay dark but readable.
        env.TonemapExposure = 1.1f + .55f * night;
        env.AdjustmentSaturation = 1.26f - .38f * night; // colour fades in moonlight
        Lamps(1 - Mathf.SmoothStep(-.04f, .2f, alt), storm);

        env.AmbientLightEnergy = .16f + .48f * day;
        env.FogLightColor = C("445579").Lerp(C("ffc694").Lerp(C("a7c7de"), Mathf.SmoothStep(.07f, .43f, alt)).Lerp(C("9caebb"), storm), day);
        env.FogLightEnergy = .22f + .61f * day;
        bool aerial = Flying && altitude > 65;
        env.FogMode = aerial ? Godot.Environment.FogModeEnum.Depth : Godot.Environment.FogModeEnum.Exponential;
        env.FogSkyAffect = aerial ? 1 : .06f;
        env.FogDepthBegin = Flying ? Mathf.Max(80, altitude * .88f) : 0;
        env.FogDepthEnd = Flying ? 575 + altitude * .21f : 600;
        env.FogDepthCurve = 1.44f;
        env.FogDensity = aerial ? 1 : .0032f + .007f * storm + .002f * (1 - day);
        // Every world family shares this atmosphere. (Older valley/reach/wild worlds used to fall back to
        // dense exponential fog, white toward the sun, and full depth fog when flying above 65 m.)
        {
            // The strongest haze hangs near the ground, with clearer air above it.
            float low = 1-Mathf.SmoothStep(12,150,cam.Position.Y);
            float twilight = 1-Mathf.SmoothStep(.01f,.43f,alt);
            // Older families only draw land about 640 m out, so their haze is full by that edge.
            float limit=land.Atlas ? (quality?1910:1180) : Flying ? 760+altitude*.5f : 700;
            env.FogMode=Godot.Environment.FogModeEnum.Depth;
            // Distance fog builds late (curve above 1): nearby and middle distance stay crisp, far hills
            // fade, and it still reaches full at the edge of the streamed world. Storms bring it close.
            // Aerial perspective: distance fades toward the sky's own horizon colour (the radiance map,
            // which keeps the sun's disc and glare out), so far land turns lighter and bluer, not darker.
            env.FogDepthBegin=Flying ? Max(30,altitude*.35f) : 30;
            env.FogDepthEnd=Mathf.Lerp(limit,495,storm);
            env.FogDepthCurve=Mathf.Lerp(1.55f+.15f*(1-low),1f,storm);   // late: middle distance stays clear
            env.FogDensity=1;
            env.FogHeight=8;
            env.FogHeightDensity=.0008f+.004f*twilight+.005f*storm;   // a trace by day; mist is a dawn event
            env.FogLightColor=C("354462").Lerp(C("86b0dc").Lerp(C("ffaf77"),twilight).Lerp(C("8fa4b2"),storm),day);   // blue, not milk
            env.FogLightEnergy=.12f+.6f*day;
            env.FogSunScatter=.07f;
            env.FogSkyAffect=.15f;
            // Valley mist: height fog sits on the local valley floor, thickest after dawn
            // and burnt off by mid-morning. Distance takes on the colour of the sky.
            float mist=Mathf.SmoothStep(4.8f,6.3f,data.Hour)*(1-Mathf.SmoothStep(7.6f,10.4f,data.Hour));
            if(--floorTimer<=0) { floorTimer=30; floorTarget=ValleyFloor(); }
            valleyFloor=Mathf.Abs(floorTarget-valleyFloor)>40 ? floorTarget : Mathf.Lerp(valleyFloor,floorTarget,.08f);
            env.FogHeight=valleyFloor+4+14*mist;
            env.FogHeightDensity+=.016f*mist;
            env.FogAerialPerspective=.7f*day;
            env.VolumetricFogEnabled=quality;
            env.VolumetricFogDensity=.006f*mist+.003f*twilight*day+.006f*storm;
            ApplyLookDebug(mist,twilight);   // F8 (LookDebug.cs)
        }
        if (distantMaterial != null && land.Atlas)
        {
            distantMaterial.SetShaderParameter("sunlight",dir);
            distantMaterial.SetShaderParameter("day",day*(1-storm*.79f));
        }
        terrain.SetShaderParameter("wet", Mathf.SmoothStep(.15f, .8f, storm));
        sky.SetShaderParameter("sun", dir); sky.SetShaderParameter("day", day); sky.SetShaderParameter("storm", storm);
        // Spray is unshaded, so its brightness follows the light level by hand.
        spray.SetShaderParameter("daylight", day * (1 - .65f * storm) * (.55f + .45f * Mathf.SmoothStep(.05f, .45f, alt))); water.SetShaderParameter("sunlight", dir); water.SetShaderParameter("day", day * (1 - storm * .79f));
    }
    float valleyFloor, floorTarget; int floorTimer;
    // The lowest ground within 300 m of the camera, where cold air and mist collect.
    float ValleyFloor()
    {
        float low=land.Top(data.X,data.Z);
        for(int k=0;k<12;k++)
        {
            double a=k*Mathf.Tau/12, r=k%2==0?150:300;
            low=Mathf.Min(low,land.Top(data.X+Math.Cos(a)*r,data.Z+Math.Sin(a)*r));
        }
        return low;
    }
    int radius = 10;
    void Stream()
    {
        int x = (int)Floor(data.X / 64), z = (int)Floor(data.Z / 64);
        if (x != cx || z != cz)
        {
            cx = x; cz = z;
            if (Abs(ox - data.X) > 384 || Abs(oz - data.Z) > 384)
            {
                ox = x * 64; oz = z * 64; Rebuild();
            }
            lake.Visible = !land.Highlands;
            StreamMonument(); StreamTimber();
            lake.Position = new(x * 64 - ox, 0, z * 64 - oz);
            water.SetShaderParameter("channels", land.Highlands);
            water.SetShaderParameter("offset", new Vector2(ox % 6283, oz % 6283));
            terrain.SetShaderParameter("offset", new Vector2(ox % 6283, oz % 6283));
            wanted.Clear(); queue.Clear();
            for (int d = 0; d <= radius; d++)
                for (int i = -d; i <= d; i++) for (int j = -d; j <= d; j++)
                {
                    if (Max(Abs(i), Abs(j)) != d) continue;
                    Cell key = new(x + i, z + j, d <= 2 ? 0 : d <= 5 ? 1 : 2);
                    wanted.Add(key);
                    if (!pending.ContainsKey(key) && (!loaded.TryGetValue((x + i, z + j), out var old) || old.key != key)) queue.Enqueue(key);
                }
            foreach (var pair in loaded.ToArray())
            {
                var (i, j) = pair.Key;
                if (Max(Abs(i - x), Abs(j - z)) > radius) { pair.Value.node.QueueFree(); loaded.Remove(pair.Key); }
                else pair.Value.node.Position = new(i * 64 - ox, 0, j * 64 - oz);
            }
        }
        DistantLand();
        ulong start = Time.GetTicksUsec();
        foreach (var pair in pending.ToArray())
        {
            if (!pair.Value.IsCompleted) continue;
            pending.Remove(pair.Key);
            if (wanted.Contains(pair.Key)) Mount(pair.Key, pair.Value.Result);
            if (Time.GetTicksUsec() - start > (loading ? 14000UL : 2100UL)) break;
        }
        while (pending.Count < 8 && queue.TryDequeue(out var key))
        {
            var world = land;
            pending[key] = Task.Run(() => world.Make(key));
        }
        loading = loaded.Count < 49;
    }
    void Mount(Cell key, Tile tile)
    {
        int x = key.X, z = key.Z;
        if (loaded.Remove((x, z), out var old)) old.node.QueueFree();
        Node3D node = Add(this, new Node3D { Position = new(x * 64 - ox, 0, z * 64 - oz) });
        loaded[(x, z)] = (key, node, tile);
        var nearby = data.Camp.Where(b => b.Tier > 0 && Abs(b.X - x * 64 - 32) < 40 && Abs(b.Z - z * 64 - 32) < 40).ToArray();
        if (nearby.Length > 0)
        {
            for (int i = 0; i < tile.Ground.points.Count; i++)
            {
                var v = tile.Ground.points[i];
                foreach (var b in nearby)
                {
                    double range = Max(Abs(x * 64 + v.X - b.X), Abs(z * 64 + v.Z - b.Z));
                    if (range < 4.4) v.Y = Min(v.Y, land.Height(b.X, b.Z) - .03f);
                }
                tile.Ground.points[i] = v;
            }
        }
        if (tile.Surface.points.Count > 0) Model(node, tile.Surface.Bake(water)).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        if (tile.Spray.points.Count > 0)
        {
            var mist = Model(node, tile.Spray.Bake(spray)); mist.ExtraCullMargin = 5;
            mist.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        }
        var ground = Model(node, tile.Ground.Bake(terrain));
        if (key.Lod > 0) ground.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        List<Transform3D>[] groups = new List<Transform3D>[assets.Length];
        for (int index = 0; index < tile.Things.Count; index++)
        {
            var s = tile.Things[index];
            int k = s.Kind;
            if (nearby.Length > 0 && Array.Exists(nearby, b => Abs(b.X - s.X) < 3.05 && s.Z - b.Z > -2.95 && s.Z - b.Z < 4.1)) continue;
            V p = new((float)(s.X - x * 64), tile.Elevations[index], (float)(s.Z - z * 64));
            if (k == 10) { Village(node, p, key.Lod); continue; }
            if (k < 9 && s.Id != "" && data.Taken.Contains(s.Id))
            {
                if (k > 2) continue; k = 7;
            }
            if (k != 7 && s.Skin >= 0) k = s.Skin;
            else if (key.Lod >= 1 && k < 3) k = 9;
            (groups[k] ??= new()).Add(new(new Basis(V.Up, s.Spin).Scaled(V.One * s.Size), p));
        }
        for (int k = 0; k < assets.Length; k++)
        {
            var items = groups[k]; if (items == null) continue;
            MultiMesh mm = new() { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = assets[k], InstanceCount = items.Count };
            for (int i = 0; i < items.Count; i++) mm.SetInstanceTransform(i, items[i]);
            var batch = Add(node, new MultiMeshInstance3D { Multimesh = mm });
            if (k is >= 5 and <= 9 or >= 16 and <= 22 || key.Lod > 0) batch.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            if (k is 5 or 6 or 16 or 17 or 18 or 22 or 24) batch.VisibilityRangeEnd = 75;
        }
        Tufts(node, tile, x, z);
    }
    IEnumerable<Spot> Nearby(double x, double z, float reach)
    {
        for (int a = (int)Floor((x - reach) / 64); a <= Floor((x + reach) / 64); a++)
            for (int b = (int)Floor((z - reach) / 64); b <= Floor((z + reach) / 64); b++)
                if (loaded.TryGetValue((a, b), out var tile))
                    foreach (var s in tile.tile.Things)
                    {
                        if (s.Kind == 5 || s.Kind == 6) break;
                        if (Abs(s.X - x) < reach && Abs(s.Z - z) < reach && !data.Taken.Contains(s.Id)) yield return s;
                    }
    }
}
