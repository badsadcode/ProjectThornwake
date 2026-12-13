using Godot;
using static System.Math;

// Bank is signed horizontal clearance. The level is a datum under dry banks,
// so a later ground edit can change the bed independently of the surface.
readonly record struct Channel(double Bank, float Level, Vector2 Flow, float Rapids)
{
    public Color Packed => new(.5f + Flow.X * .5f, .5f + Flow.Y * .5f, Rapids);
}

partial class Land
{
    public bool Highlands => !classic && highlands;
    public const int WatershedSpan = 1728;
    public const double Falls = 186, Head = 436;
    public double StreamX(double t)
    {
        double join = S((-t - 104) / 108);
        return (1 - join) * River(t) - 44 * join;
    }
    static double Stage(double t, double drop)
    {
        double run = Clamp((t + 165) / 535, 0, 1);
        return run * 16 + S((t - 45) / 96) * 6 + S((t - drop + 8) / 16) * 13
             + S((t - 238) / 45) * 9 + S((t - 294) / 76) * 11;
    }
    public Channel Water(double x, double z, bool movement = false)
    {
        if (divide) return SampleDivide(x,z,movement).Water;
        if (!Highlands) return new(classic ? OldBank(x, z) : Drainage(x, z), 0, default, 0);
        // Every watershed is evaluated in a seed-dependent local frame, never
        // in render coordinates. No neighbouring chunks need to be resident.
        int i = (int)Round(x / WatershedSpan), j = (int)Round(z / WatershedSpan);
        bool central = i==0 && j==0;
        bool first = !atlas && central;
        uint key = Hash(i + 231, j - 139);
        double dx = x - i * WatershedSpan, dz = z - j * WatershedSpan;
        Channel Lowland() => new(Drainage(x, z), 0, default, 0);
        if (!first && (!central && key % 5 == 0 || dx * dx + dz * dz > 800 * 800)) return Lowland();
        double angle = first ? 0 : key * (Tau / uint.MaxValue);
        double c = Cos(angle), s = Sin(angle);
        double u = dx * c + dz * s, t = -dx * s + dz * c;
        if (t < -495 || t > 637 || Abs(u) > 448) return Lowland();
        double scale = first ? 1 : .74 + ((key >> 8) % 55) * .01;
        double drop = first ? Falls : 148 + (key >> 4) % 68;
        double phase = (key % 1500) + 23;
        double Curve(double a) => first ? StreamX(a) : atlas ? Meander(a,angle,key) : 48 * Sin(a * .012 + angle) + 72 * (Noise(phase, a, 158) - .5) + 9 * Sin(a * .032);
        double center = Curve(t), across = u - center;
        double width = first && t < 88 ? 11 + 3 * Sin(t * .047) : 7 + 5 * Noise(phase, t, 86);
        if (first && t >= 88) width += (11 + 3 * Sin(t * .047) - width) * (1 - S((t - 88) / 48));
        if(atlas) width *= .8 + (key%74)*.01;
        double scatter = (Noise(u, t, 18) - .5) * 3 * S((t - 95) / 42);
        double main = Abs(across) + scatter - width + Max(0, t - Head) + Max(0, -242 - t);
        // The fork and the main stream have the same head at the junction.
        double side = first ? 1 : ((key & 2) == 0 ? 1 : -1);
        double forkAt = atlas ? 24 + (key>>11)%104 : 86;
        double Fork(double a) => Curve(forkAt) + side * ((a - forkAt) * .77 + Sin((a - forkAt) * .036) * 14);
        double tributary = Abs(u - Fork(t)) + scatter - 5.4 + Max(0, forkAt - t) * 2 + Max(0, t - 327);
        double outlet = first ? -44 : Curve(-244);
        double basin = first ? (t < -160 ? Drainage(x, z) : 180) : (Sqrt(Pow((u - outlet) / (atlas?75+key%123:113), 2) + Pow((t + 271) / 95, 2)) - 1) * 90
            + 28 * (Noise(x, z, 53) - .5);
        // Only the downstream part of the starter valley shares its old lake.
        if (first && t < -236) return Lowland();
        double lake = first ? basin + Max(0, t + 178) * 12 : basin + Max(0, t + 166) * 2;
        double headX = Curve(Head);
        double tarn = (Sqrt(Pow((u - headX) / (atlas?48+(key>>7)%87:87), 2) + Pow((t - Head) / 65, 2)) - 1) * 72
            + 22 * (Noise(x, z, 48) - .5) + 8 * (Noise(x, z, 17) - .5);
        tarn = Max(tarn, 370 - t);
        double bank = Min(Min(main, tributary), Min(tarn, lake));
        double coast = Min(S((448 - Abs(u)) / 144), Min(S((637 - t) / 100), S((t + 495) / 95)));
        if (first) coast *= S((t + 236) / 57);
        double edge = coast * (1 - S((bank - 56) / 105));
        if (edge < 1) bank = bank * edge + Drainage(x, z) * (1 - edge);
        // The escarpment cuts across both branches at different angles.
        double lip = drop + 25 * S((side * (u - Curve(drop)) - 9) / 55) + 3.6 * Sin(u * .17) + 2 * Sin(u * .41);
        float level = (float)(Stage(t, lip) * scale * edge);
        if (!movement || edge <= 0) return new(bank, level, default, 0);
        bool fork = tributary < main;
        double slope = fork ? Fork(t + 1) - Fork(t) : Curve(t + 1) - Curve(t);
        float current = (float)(S((370 - t) / 36) * S((t + 213) / 54) * edge);
        var dir = new Vector2((float)(s - c * slope), (float)(-c - s * slope)).Normalized();
        float white = (float)(S((16 - Abs(t - lip + 2)) / 7) + .42 * S((30 - Abs(t - 261)) / 23));
        return new(bank, level, dir * current, white * current);
    }
    public float Level(double x, double z) => Highlands ? Water(x, z).Level : 0;
    public float Depth(double x, double z) => Level(x, z) - Height(x, z);
    public float Top(double x, double z) => Max(Level(x, z), Height(x, z));
    // The ground as drawn up close: the 2 m terrain mesh, split along the same diagonal (Shape.Quad:
    // a-b-c and a-c-d), so feet and placed pieces meet the visible surface. The full-detail Height can
    // rise most of a metre above the mesh on sharp, bumpy ridges, which left travellers floating.
    public float Ground(double x, double z)
    {
        double gx = Floor(x / 2) * 2, gz = Floor(z / 2) * 2, u = (x - gx) / 2, v = (z - gz) / 2;
        float a = Height(gx, gz), b = Height(gx + 2, gz), c = Height(gx + 2, gz + 2), d = Height(gx, gz + 2);
        return (float)(u >= v ? a + u * (b - a) + v * (c - b) : a + u * (c - d) + v * (d - a));
    }
}
