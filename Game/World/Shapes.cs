using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using V = Godot.Vector3;

partial class Shape
{
    public readonly List<V> points = new(), normals = new();
    public readonly List<Color> colors = new();
    public static Color C(string s) => new(s);
    public static Color Tint(Color c, float b) => new(c.R * b, c.G * b, c.B * b);
    public void Tri(V a, V b, V c, Color color)
    {
        var n = (c - a).Cross(b - a).Normalized();
        points.Add(a); points.Add(b); points.Add(c);
        for (int i = 0; i < 3; i++) { normals.Add(n); colors.Add(color); }
    }
    public void Quad(V a, V b, V c, V d, Color col) { Tri(a, b, c, col); Tri(a, c, d, col); }
    // Flat-shaded facet with a colour per corner: the shape stays faceted, the colour flows.
    public void Tri(V a, V b, V c, Color ca, Color cb, Color cc)
    {
        var n = (c - a).Cross(b - a).Normalized();
        points.Add(a); points.Add(b); points.Add(c);
        normals.Add(n); normals.Add(n); normals.Add(n);
        colors.Add(ca); colors.Add(cb); colors.Add(cc);
    }
    public void Quad(V a, V b, V c, V d, Color ca, Color cb, Color cc, Color cd) { Tri(a, b, c, ca, cb, cc); Tri(a, c, d, ca, cc, cd); }
    public void Box(V p, V size, Color c, float roll = 0, float pitch = 0)
    {
        V[] v = new V[8];
        for (int i = 0; i < 8; i++) v[i] = p + (new V((i & 1) - .5f, ((i >> 1) & 1) - .5f, (i >> 2) - .5f) * size).Rotated(V.Back, roll).Rotated(V.Right, pitch);
        void Q(int a, int b, int d, int e) => Quad(v[a], v[b], v[d], v[e], c);
        Q(0, 1, 3, 2); Q(4, 6, 7, 5); Q(2, 3, 7, 6); Q(0, 4, 5, 1); Q(0, 2, 6, 4); Q(1, 5, 7, 3);
    }
    public void Pole(V a, V b, float r, float end, Color c, int sides = 7)
    {
        V axis = (b - a).Normalized(), u = axis.Cross(Abs(axis.X) < .9f ? V.Right : V.Up).Normalized();
        for (int i = 0; i < sides; i++)
        {
            var j = u.Rotated(axis, Tau * i / sides); var k = u.Rotated(axis, Tau * (i + 1) / sides);
            Quad(a + r * j, b + end * j, b + end * k, a + r * k, c);
            Tri(b, b + end * k, b + end * j, c); Tri(a, a + r * j, a + r * k, c);
        }
    }
    public void Blob(V p, V size, Color c, int n = 7)
    {
        V P(int i, float y, float s, float spin) => p + size * new V(Cos(i * Tau / n + spin) * s, y, Sin(i * Tau / n + spin) * s);
        for (int i = 0; i < n; i++)
        {
            V a = P(i, -.4f, .91f, 0), b = P(i + 1, -.4f, .91f, 0), d = P(i, .45f, .85f, .31f), e = P(i + 1, .45f, .85f, .31f);
            Tri(a, b, d, c); Tri(d, b, e, Tint(c, .94f)); Tri(d, e, p + size.Y * V.Up, c); Tri(b, a, p - size.Y * V.Up, c);
        }
    }
    public ArrayMesh Bake(Material mat)
    {
        // `using` keeps the native array alive until the engine has copied it. Without it the
        // GC finalizer could free it mid-call: "array.cpp _ref !success" and rare hard crashes.
        using var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max);
        a[0] = points.ToArray(); a[1] = normals.ToArray(); a[3] = colors.ToArray();
        var mesh = new ArrayMesh(); mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a);
        mesh.SurfaceSetMaterial(0, mat); return mesh;
    }
    public static Shape Plant(int kind)
    {
        Shape m = new(); Random rng = new(159 + kind);
        float R() => rng.NextSingle();
        V Rad(float a) => new(Cos(a), 0, Sin(a));
        var bark = C("533b2c");
        if (kind < 3)
        {
            bool gold = kind == 2;
            if (gold) bark = C("bca67d");
            m.Pole(V.Down * .65f, V.Up * 10, .29f, .055f, bark);
            for (int i = 0; i < 6; i++) m.Pole(V.Up * .84f, Rad(i) * .78f + V.Down * .25f, .19f, .07f, bark, 4);
            for (int i = 0; i < (gold ? 17 : 40); i++)
            {
                float t = i / (gold ? 17f : 40f), y = 3.35f + t * 6.85f, a = i * 2.4f;
                V dir = Rad(a), baseP = V.Up * y;
                float w = (2.65f - 2 * t) * (.68f + .42f * R());
                if (gold)
                {
                    V p = baseP + dir * w + V.Up * 1.6f;
                    m.Pole(baseP, p, .09f, .025f, bark, 4);
                    m.Blob(p, new(1.38f, 1.66f, 1.42f), Tint(i % 3 == 0 ? C("cc6924") : C("e6a438"), .78f + .34f * R()), 6); continue;
                }
                V tip = baseP + dir * w - V.Up * .56f;
                if (i < 14) m.Pole(baseP + .45f * V.Up, tip, .065f, .02f, bark, 4);
                Color col = Tint(kind == 1 ? C("49714c") : C("29574a"), .69f + .47f * t + .21f * R());
                V side = Rad(a + PI / 2) * w * .46f, l = baseP + side + dir * w * .5f, r = l - 2 * side, h = baseP + V.Up * 1.65f, mid = baseP + dir * w * .62f + V.Up * .6f;
                m.Tri(h, mid, l, col); m.Tri(h, r, mid, col); m.Tri(l, mid, tip, col); m.Tri(mid, r, tip, col);
                m.Tri(l, tip, baseP, Tint(col, .63f)); m.Tri(baseP, tip, r, Tint(col, .63f));
            }
            if (!gold) m.Pole(V.Up * 9, V.Up * 11.7f, .77f, .01f, C("427355"));
        }
        else if (kind == 3) m.Blob(V.Zero, new(1, .72f, .89f), C("777676"));
        else if (kind == 4)
        {
            for (int j = 0; j < 7; j++)
            {
                V a = Rad(j) * .34f + V.Up * .34f; m.Blob(a, new(.45f, .42f, .44f), j % 2 == 0 ? C("52742f") : C("789032"), 5);
                for (int i = 0; i < 5; i++) m.Blob(a + Rad(j) * .36f + Rad(i) * .13f + V.Up * (.1f + .23f * R()), V.One * .087f, C("ee3332"), 4);
            }
        }
        else if (kind == 5 || kind == 6)
        {
            for (int i = 0; i < 10; i++)
            {
                V d = Rad(i * 2.4f), p = d * R() * .38f + V.Down * .055f, side = Rad(i + 1.5f) * .055f;
                V h = p + d * .14f + V.Up * (.25f + R() * .42f);
                m.Tri(p - side, p + side, h, Tint(kind == 5 ? C("a9aa48") : C("728d42"), .75f + R() * .43f));
                if (kind == 6 && i % 3 == 0) m.Blob(h, new(.08f, .055f, .08f), i == 0 ? C("ffd35a") : C("fff2cd"), 4);
            }
        }
        else if (kind == 7) m.Pole(V.Down * .3f, V.Up * .32f, .31f, .29f, bark);
        else if (kind == 8) m.Pole(V.Left * .85f + V.Up * .11f, V.Right * .85f + V.Up * .11f, .15f, .12f, bark);
        else FarFir(m,false);
        return m;
    }
}
