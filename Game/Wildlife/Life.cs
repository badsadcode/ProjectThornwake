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
}
