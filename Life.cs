using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using static Shape;
using V = Godot.Vector3;
public partial class Main
{
    class Hare
    {
        public Node3D model;
        public double x, z;
        public float heading, phase;
        public string id;
        public Region habitat;
    }
    List<Hare> hares = new();
    Hare prey; Mesh rabbit, snowHare, frog, lizard;
    void SetupLife()
    {
        MakeStags(); Shape m = new(); var fur = C("ac7c54");
        m.Blob(new(0, .27f, 0), new(.25f, .28f, .42f), fur);
        m.Blob(new(0, .47f, .31f), new(.2f, .21f, .23f), fur);
        m.Blob(new(0, .28f, -.41f), V.One * .13f, C("efe5ce"));
        for (int i = -1; i <= 1; i += 2)
        {
            m.Pole(new(.06f * i, .58f, .26f), new(.16f * i, .93f, .15f), .085f, .04f, fur);
            m.Blob(new(.15f * i, .51f, .43f), V.One * .045f, C("201a13"));
            m.Blob(new(.18f * i, .12f, -.09f), new(.15f, .17f, .26f), fur);
        }
        rabbit = m.Bake(solid);
        for (int i = 0; i < m.colors.Count; i++) if (m.colors[i] == fur) m.colors[i] = C("edf3f4");
        snowHare = m.Bake(solid); MakeBirds();
        m = new Shape();
        m.Blob(new(0, .14f, 0), new(.19f, .14f, .22f), C("66963b"));
        for (int i = -1; i <= 1; i += 2)
        {
            m.Blob(new(.15f * i, .075f, -.09f), new(.09f, .09f, .18f), C("446837"));
            m.Blob(new(.097f * i, .25f, .095f), V.One * .056f, C("17202b"));
        }
        frog = m.Bake(solid);
        m = new Shape(); var scales = C("b55c28");
        m.Blob(new(0, .125f, 0), new(.14f, .115f, .37f), scales);
        m.Blob(new(0, .16f, .32f), new(.155f, .104f, .17f), C("395d50"));
        m.Pole(new(0, .126f, -.24f), new(.12f, .034f, -.89f), .083f, .012f, scales);
        for (int i = -1; i <= 1; i += 2)
        {
            m.Blob(new(.117f * i, .203f, .38f), V.One * .03f, C("17202b"));
            for (int j = -1; j <= 1; j += 2) m.Pole(new(0, .14f, j * .152f), new(.236f * i, .026f, .22f * j), .045f, .021f, scales);
        }
        lizard = m.Bake(solid);
        rain = Add(this, new GpuParticles3D
        {
            Amount = 3200,
            Lifetime = 1,
            Emitting = false,
            VisibilityAabb = new Aabb(-20, -20, -20, 40, 40, 40),
            ProcessMaterial = new ParticleProcessMaterial
            {
                EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box,
                EmissionBoxExtents = new(12, 1, 12),
                Direction = V.Down,
                Spread = 2,
                InitialVelocityMin = 19,
                InitialVelocityMax = 22,
                Gravity = new(1, -4, 0)
            },
            DrawPass1 = new BoxMesh { Size = new(.012f, .28f, .012f), Material = new StandardMaterial3D { AlbedoColor = new(.63f, .78f, .87f, .38f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha } }
        });
        rain.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
    }
    void ResetLife() { foreach (var s in herd) s.body.Visible = false; foreach (var h in hares) h.model.QueueFree(); hares.Clear(); prey = null; }
    void Life(float dt)
    {
        Graze(dt); Birds(dt);
        int period = data.Day * 24 + (int)data.Hour;
        bool wet = land.Hash(period, 779) % 4 == 0 && period != 41;
        storm = Mathf.MoveToward(storm, wet ? 1 : 0, dt * .13f);
        rain.Position = hero.Position + V.Up * 11; rain.Emitting = storm > .28f;
        keeper.Visible = false;
        foreach (var v in Nearby(data.X, data.Z, 100)) if (v.Kind == 10)
        {
            double x = v.X - 3, z = v.Z + 4.4;
            keeper.Visible = true; keeper.Position = Pos(x, z);
            keeper.Rotation = new(0, Mathf.Atan2(hero.Position.X - keeper.Position.X, hero.Position.Z - keeper.Position.Z), 0);
            if (keeperAnim.CurrentAnimation == "Wave" && keeperAnim.CurrentAnimationPosition > keeperAnim.CurrentAnimationLength - .12) keeperAnim.Play("Idle", .2);
        }
        prey = null;
        int a = (int)Math.Floor(data.X / 40), b = (int)Math.Floor(data.Z / 40);
        for (int i = a - 1; i <= a + 1; i++) for (int j = b - 1; j <= b + 1; j++)
        {
            string id = $"hare/{i}/{j}/{data.Day}";
            if (data.Taken.Contains(id) || hares.Any(h => h.id == id)) continue;
            double x = i * 40 + land.Hash(i, j) % 35, z = j * 40 + land.Hash(j, i) % 35;
            if (i == -1 && j == 0) { x = -32; z = 1; }
            var region = land.RegionAt(x, z);
            if (land.Bank(x, z) < .5) continue;
            hares.Add(new() { id = id, x = x, z = z, habitat = region, model = Model(this, region switch { Region.Frostfell => snowHare, Region.Fen => frog, Region.Redrock => lizard, _ => rabbit }), phase = land.Hash(i, j) % 15 });
        }
        for (int i = hares.Count - 1; i >= 0; i--)
        {
            var h = hares[i]; double d = Dist(h.x, h.z);
            if (d > 105 || !h.id.EndsWith("/" + data.Day)) { h.model.QueueFree(); hares.RemoveAt(i); continue; }
            if (d < 3.6 && h.habitat is not (Region.Redrock or Region.Fen)) prey = h;
            bool flee = !Flying && d < 6 && !Input.IsPhysicalKeyPressed(Key.Ctrl) && mode == "play";
            h.phase += dt;
            if (flee) h.heading = (float)Math.Atan2(h.x - data.X, h.z - data.Z);
            else h.heading += dt * .47f;
            float speed = flee ? 4.7f : h.phase % 9 < 2 ? 1.2f : 0;
            double x = h.x + Math.Sin(h.heading) * speed * dt, z = h.z + Math.Cos(h.heading) * speed * dt;
            if (land.Bank(x, z) > 1 && !Blocked(x, z)) { h.x = x; h.z = z; }
            h.model.Position = Pos(h.x, h.z, h.habitat == Region.Redrock ? 0 : Mathf.Abs(Mathf.Sin(h.phase * 11)) * speed * .05f);
            h.model.Rotation = new(0, h.heading, 0);
        }
    }
    bool Hunt()
    {
        if (prey == null) return false;
        data.Taken.Add(prey.id); data.Raw++; prey.model.QueueFree(); hares.Remove(prey); prey = null; Tell("Hare caught   /   Cook at your fire"); Do("SearchLow"); return true;
    }
    int frame;
    V traderSpot;
    void Test()
    {
        if (pending.Count + queue.Count > 0 && frame == 0) return;
        frame++;
        if (frame == 15 || frame == 45 || frame == 75)
        {
            GetViewport().GetTexture().GetImage().SavePng(ProjectSettings.GlobalizePath("res://view" + frame + ".png"));
            GD.Print("frame ", frame, " fps ", Engine.GetFramesPerSecond(), " position ", hero.Position, " camera ", cam.Position, " actor ", Find<MeshInstance3D>(hero).GetAabb());
        }
        if (frame == 16) { Mode("play"); hero.Rotation = new(0, Mathf.Pi - data.Yaw, 0); }
        if (frame == 46) { data.X = land.River(-66) + 28; data.Z = -51; data.Hour = 18.45f; }
        if (frame == 55) traderSpot = keeper.Position;
        if (frame == 73) Check(keeper.Visible && traderSpot == keeper.Position && anim.HasAnimation("Walk") && anim.HasAnimation("Run"), "stationary trader and regular clips");
        if (frame == 76)
        {
            last = "reach-1729-32.json";
            var log = Nearby(-36, 6, 40).First(s => s.Kind < 3);
            focus = log; action = 0; prey = null; Use();
            Check(data.Wood == 5 && data.Taken.Contains(log.Id), "tree harvest");
            data.X = -36; data.Z = 6; data.Yaw = 0; Camera(0);
            data.Wood = 26; data.Stone = 10; plan = 1; Interact();
            Check(valid, "starting meadow accepts a shelter");
            if (!valid) { GetTree().Quit(1); return; }
            Place(); Interact(); Upgrade(); Interact(); Upgrade(); Interact(); Rest(); Save();
            Check(data.Camp.Count == 1 && data.Camp[0].Tier == 3 && data.Wood == 0 && data.Stone == 0, "build and upgrade costs");
            Begin(last);
            Check(data.Camp[0].Tier == 3 && data.Day == 2 && data.Taken.Contains(log.Id), "reload home, day and stump");
            data.X = -36; data.Z = 10; data.Yaw = 0; data.Hour = 18.23f;
        }
        if (frame == 77 && pending.Count + queue.Count > 0) { frame--; return; }
        if (frame == 99)
        {
            Snapshot("Home");
            data.X = -36; data.Z = 4; Camera(0); Interact();
            int before = data.Food;
            _Input(new InputEventKey { Pressed = true, Keycode = Key.G });
            Interact(); _Input(new InputEventKey { Pressed = true, Keycode = Key.G });
            Check(data.Food == before + 3, "one porch harvest per day");
            data.Raw = 1; action = 0; Use();
            Check(data.Food == before + 5 && data.Raw == 0, "hearth cooking");
            data.Z = 10;
        }
        if (frame >= 100 && frame < 400)
        {
            if (frame == 100) { data.Hour = 13; data.Yaw = -Mathf.Pi / 2; startTime = Time.GetTicksMsec(); hero.Rotation = new(0, -Mathf.Pi / 2, 0); }
            data.X -= .58;
            if (frame % 50 == 0) GD.Print("crossing ", frame, " fps ", Engine.GetFramesPerSecond(), " tiles ", loaded.Count, " queue ", queue.Count);
            if (frame == 180) Snapshot("Forest");
        }
        if (frame == 400)
        {
            GD.Print("300 frame crossing, ms ", Time.GetTicksMsec() - startTime);
            Reset(new Journey { X = 2047991.38, Z = -2047998.7, Size = 4096, Seed = 911 });
        }
        if (frame == 401 && pending.Count + queue.Count > 0) { frame--; return; }
        if (frame == 414) map = true;
        if (frame == 420)
        {
            Check(loaded.Count == 441 && hero.Position.Length() < 300 && float.IsFinite(hero.Position.Y), "4096 km corner stream and origin");
            Check(new Land(911).Height(data.X, data.Z) == land.Height(data.X, data.Z), "seed repeatability");
            Reset(new Journey { Hour = 15.8f });
            last = "reach-1729-32.json";
        }
        if (frame is 421 or 452 or 483 or 514 && pending.Count + queue.Count > 0) { frame--; return; }
        if (frame == 422)
        {
            var areas = new HashSet<Region>();
            for (int x = -1600; x < 1600; x += 50) for (int z = -1600; z < 1600; z += 50)
            {
                if (land.Bank(x, z) < 25) continue;
                var area = land.RegionAt(x, z);
                if (areas.Add(area)) GD.Print(area, " ", x, " ", z);
            }
            Check(areas.Count == 6, "regional diversity");
            Check(land.Bank(-128, -296) < 0 && land.Bank(-69, -302) > 0, "lake and island");
            _Input(new InputEventKey { Pressed = true, Keycode = Key.F6 });
            data.Yaw = 0; pitch = .73f; altitude = 154; data.Z = -89;
        }
        if (frame == 450) Snapshot("Lake");
        if (frame == 451) { data.X = 799; data.Z = 437; pitch = 1.13f; altitude = 280; }
        if (frame == 480) Snapshot("Survey");
        if (frame == 482)
        {
            Save(); var read = System.Text.Json.JsonSerializer.Deserialize<Journey>(System.IO.File.ReadAllText(path + last));
            Check(Flying && read.X == -36 && read.Z == 6 && ox > 384, "flight origin shift and save isolation");
            _Input(new InputEventKey { Pressed = true, Keycode = Key.F6 });
            Check(!Flying && data.X == -36 && data.Z == 6 && hero.Visible, "return to Alden");
        }
        if (frame == 495)
        {
            bool downhill = true, wet = true;
            foreach (int seed in new[] { 1, 73, 911, 1729, 7777, 997313 })
            {
                Land testLand = new(seed); float previous = 100;
                for (int z = 436; z >= -210; z--)
                {
                    double x = testLand.StreamX(z); float l = testLand.Level(x, z);
                    downhill &= l <= previous + .001; wet &= testLand.Depth(x, z) > .05;
                    previous = l;
                }
            }
            Check(downhill && wet, "six connected downhill river profiles");
            data.Hour = 15.3f; _Input(new InputEventKey { Pressed = true, Keycode = Key.F6 }); SurveyRiver();
        }
        if (frame is 496 or 517 or 539 or 566 && pending.Count + queue.Count > 0) { frame--; return; }
        if (frame == 515) Snapshot("Rapids");
        if (frame == 516) SurveyRiver();
        if (frame == 537) Snapshot("Tarn");
        if (frame == 538) SurveyRiver();
        if (frame == 559) Snapshot("Fork");
        if (frame == 565)
        {
            Reset(new Journey { Z = 436, X = land.StreamX(436), Hour = 15 });
        }
        if (frame == 585)
        {
            Check(anim.CurrentAnimation == "Swim" && Math.Abs(hero.Position.Y - 54.03) < .1, "Alden swims on the raised lake");
            Snapshot("Swim");
            data.X = land.StreamX(120); data.Z = 120;
            Move(.05f);
            Check(data.Z < 120 && land.Depth(data.X, data.Z) > 1, "river current carries the swimmer downstream");
            Reset(new(), false, false);
            Check(!land.Highlands && land.Level(0, 200) == 0, "wilderness generation preserved");
            Reset(new(), true);
        }
        if (frame == 603 && pending.Count + queue.Count > 0) { frame--; return; }
        if (frame == 603)
        {
            Check(land.Classic && land.Height(-36, 6) == 8.404568f, "original valley compatible");
            GetTree().Quit(fail ? 1 : 0);
        }
    }
    bool fail;
    ulong startTime;
    void Snapshot(string id) => GetViewport().GetTexture().GetImage().SavePng(ProjectSettings.GlobalizePath("res://view" + id + ".png"));
    void Check(bool success, string label)
    {
        GD.Print(success ? "PASS " : "FAIL ", label); fail |= !success;
    }
}
