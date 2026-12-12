using Godot;
using static System.MathF;
using V = Godot.Vector3;
partial class Shape
{
    public static Shape RegionalPlant(int k)
    {
        Shape m = new();
        V D(int i) => new(Cos(i * 2.4f), 0, Sin(i * 2.4f));
        Color bark = C("63412f"), leaf = C("6f923d"), ice = C("e0f0f9");
        if (k is 11 or 12 or 15)
        {
            bool willow = k == 11;
            m.Pole(V.Down * .7f, V.Up * 4, .44f, .24f, bark);
            for (int i = 0; i < 9; i++)
            {
                V a = D(i) * (1.2f + i % 3 * .65f) + V.Up * (4.4f + i % 4 * .76f);
                m.Pole(V.Up * 2.6f, a, .19f, .065f, bark, 5);
                Color c = Tint(k == 15 ? C("bf4320") : willow ? C("578362") : leaf, .78f + .12f * (i % 4));
                m.Blob(a, new(1.95f, 1.42f, 2), c, 6);
                if (willow) for (int j = 0; j < 4; j++)
                {
                    V p = a + D(i) * 1.24f + D(j) * .67f;
                    m.Pole(p, p - V.Up * (2 + j * .39f), .51f, .065f, c, 4);
                }
            }
        }
        else if (k == 13)
        {
            m.Pole(V.Down * .4f, V.Up * 3.4f, .23f, .16f, bark);
            for (int i = 0; i < 5; i++)
            {
                V a = D(i) * (1.3f + i % 2 * .67f) + V.Up * (3 + i % 3 * .56f);
                m.Pole(V.Up * 1.6f, a, .13f, .043f, bark, 5);
                m.Blob(a, new(1.74f, .59f, 1.61f), C("899037"), 5);
            }
        }
        else if (k == 14 || k == 20)
        {
            m.Pole(V.Down, V.Up * 9, .29f, .08f, bark, 5);
            for (int i = 0; i < 5; i++)
            {
                V a = V.Up * (1.9f + i * 1.54f); float w = 2.2f - i * .33f;
                m.Pole(a, a + V.Up * 3, w, .04f, C("22454c"), 7);
                m.Pole(a + V.Up * .45f, a + V.Up * 3.26f, w * .91f, .025f, ice, 7);
            }
        }
        else if (k == 19 || k == 21)
        {
            m.Pole(V.Down, V.Up * 6, .32f, .11f, bark, 4);
            m.Blob(V.Up * (k == 21 ? 7 : 5.5f), new(3, k == 21 ? 4 : 2.6f, 3), k == 21 ? C("cc722b") : leaf, 5);
        }
        else if (k == 23)
        {
            for (int i = 0; i < 3; i++) m.Pole(V.Up * (i * .46f - .37f), V.Up * (i * .46f + .13f), 1 - i * .14f, .97f - i * .16f, i == 1 ? C("963f2a") : C("d67e46"), 6);
        }
        else for (int i = 0; i < 7; i++)
        {
            V d = D(i), p = d * .27f - V.Up * .09f;
            V tip = p + V.Up * (k == 16 ? 1.13f + i * .095f : k == 17 ? .76f : .38f) + d * (k == 22 ? .48f : .13f);
            V side = D(i + 2) * (k == 22 ? .13f : .055f);
            m.Tri(p - side, p + side, tip, k == 16 ? C("81963f") : k == 18 ? C("657e86") : C("94a35b"));
            if (i % 3 != 0) continue;
            if (k == 16) m.Pole(tip, tip + V.Up * .28f, .045f, .035f, C("783f25"), 4);
            if (k == 17 || k == 18) m.Blob(tip, new(.095f, .137f, .09f), k == 18 ? ice : i == 0 ? C("ffe384") : C("ac6bf4"), 4);
        }
        return m;
    }
}
