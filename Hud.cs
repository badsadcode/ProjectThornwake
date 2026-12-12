using Godot;
using System;
using static Shape;
using P = Godot.Vector2;
public partial class Main
{
    partial class Hud : Control
    {
        public Main game;
        SystemFont serif = new() { FontNames = ["Constantia", "Georgia"] }, sans = new() { FontNames = ["Segoe UI"] };
        Color paper = C("fff3d3"), gold = C("f4c278"), dark = C("12201e");
        void Text(string s, float x, float y, int size, Color c, bool title = false, bool center = false)
        {
            Font f = title ? serif : sans;
            if (center) x -= f.GetStringSize(s, HorizontalAlignment.Left, -1, size).X / 2;
            DrawString(f, new(x + 1, y + 2), s, HorizontalAlignment.Left, -1, size, new(0, 0, 0, .53f));
            DrawString(f, new(x, y), s, HorizontalAlignment.Left, -1, size, c);
        }
        void Panel(float x, float y, float w, float h, float a = .83f) => DrawRect(new(x, y, w, h), new Color(dark, a));
        bool Hit(float x, float y, float w, float h) => new Rect2(x, y, w, h).HasPoint(GetLocalMousePosition());
        void Button(string s, int y, bool primary = false)
        {
            var rect = new Rect2(95, y, 384, 58);
            bool hover = rect.HasPoint(GetLocalMousePosition());
            DrawRect(rect, primary ? (hover ? paper : gold) : new Color(dark, hover ? .95f : .6f));
            DrawRect(rect, new Color(gold, .6f), false, 1);
            DrawString(sans, new(116, y + 37), s, HorizontalAlignment.Left, -1, 22, primary ? dark : paper);
            DrawLine(new(433, y + 29), new(455, y + 29), primary ? dark : gold, 2, true);
            DrawPolyline([new(447, y + 21), new(455, y + 29), new(447, y + 37)], primary ? dark : gold, 2, true);
        }
        void Emblem(float x, float y)
        {
            for (int i = -1; i <= 1; i += 2)
            {
                P p = new(x, y);
                for (int j = 0; j < 7; j++)
                {
                    P q = p + new P(i * (16 - j * 1.65f), -4 - j * 1.8f);
                    DrawLine(p, q, gold, 2, true);
                    DrawLine(q, q + new P(i * (j % 2 == 0 ? 14 : -4), j % 2 == 0 ? -4 : -15), gold, 2, true); p = q;
                }
            }
            DrawColoredPolygon([new(x, y - 13), new(x - 8, y - 30), new(x, y - 58), new(x + 8, y - 30)], gold);
        }
        public void Click(P p)
        {
            var g = game;
            bool Row(int y) => new Rect2(95, y, 384, 58).HasPoint(p);
            if (g.mode == "pause")
            {
                if (Row(380)) g.Mode("play");
                if (Row(453)) { g.Save(); g.Mode("title"); g.Reset(new()); }
                if (Row(526)) { g.Save(); GetTree().Quit(); }
                return;
            }
            if (Row(375))
            {
                if (g.Exists(g.last)) g.Begin(g.last); else g.Begin(g.Slot);
            }
            if (Row(485) || Row(550)) g.generation = "reach";
            if (Row(485)) g.size = p.X < 287 ? Math.Max(8, g.size / 2) : Math.Min(4096, g.size * 2);
            if (Row(550)) g.seed = Random.Shared.Next(1, 999999);
            if (Row(630)) g.Begin(g.Slot);
            if (Row(715)) { if (p.X < 210) GetTree().Quit(); else g.SelectSave(); }
        }
        public override void _Draw()
        {
            var g = game; var d = g.data;
            if (g.mode != "play")
            {
                for (int i = 0; i < 180; i++) Panel(i * 5, 0, 5, 900, .96f * Mathf.Pow(1 - i / 180f, 1.58f));
                Emblem(169, 201);
                Text("Wayfarer’s Wake", 90, 292, 72, paper, true);
                Text(g.mode == "pause" ? "J O U R N E Y    P A U S E D" : "A L D E N    W A Y F A R E R", 98, 333, 17, gold);
                if (g.mode == "pause")
                {
                    Button("Return to the wilds", 380, true); Button("Save and return to title", 453); Button("Save and quit", 526); Text("F3   Toggle performance mode during play", 95, 640, 18, paper); Text("F5   Save world", 95, 672, 18, paper);
                }
                else
                {
                    Button(g.Exists(g.last) ? g.last.StartsWith("valley-") ? "Continue original valley" : "Continue journey" : "Enter the valley", 375, true);
                    Text("W O R L D   S I Z E", 96, 475, 14, gold);
                    Panel(95, 485, 384, 55); Text("−", 117, 522, 28, gold); Text("+", 438, 522, 26, gold);
                    Text($"{g.size:N0} × {g.size:N0} km", 287, 521, 22, paper, false, true);
                    Button("Seed    " + g.seed + "      ·      Reroll", 550);
                    Button(g.Exists(g.Slot) ? g.generation == "valley" ? "Open original valley" : g.generation == "wild" ? "Open wilderness" : "Open river highlands" : "Settle the river highlands", 630);
                    Text("Quit", 97, 752, 21, paper); Text("Cycle saved worlds", 271, 752, 21, gold);
                }
            }
            else
            {
                if (g.Flying)
                {
                    if (!g.watch)
                    {
                        Panel(34, 31, 803, 62);
                        Text($"FLIGHT     /     {g.land.NameAt(d.X, d.Z)}     ·     X {d.X:F0}    Z {d.Z:F0}     ·     {g.altitude:F0} m     ·     {Engine.GetFramesPerSecond():F0} FPS", 53, 70, 21, gold);
                        Panel(105, 815, 1390, 53);
                        Text("WASD   Move     Space / Ctrl   Rise / fall     Shift   Fast     Alt   Slow     T   Light     M   Map     H   Hide" + (g.land.Highlands ? "     J   River tour" : "") + "     F6   Return", 800, 849, 21, paper, false, true);
                    }
                    if (g.map) Map(); return;
                }
                Panel(34, 31, 266, 82, .69f);
                Text($"Day {d.Day}   /   {(int)d.Hour:00}:{(int)(d.Hour % 1 * 60):00}   /   {(g.storm > .3 ? "Rain" : "Fair")}", 52, 64, 21, paper, true);
                DrawRect(new(53, 83, 225, 6), new Color(paper, .28f));
                DrawRect(new(53, 83, d.Vitality * 2.25f, 6), d.Vitality < 28 ? C("fb7354") : gold);
                Panel(1030, 31, 536, 56, .69f);
                Text($"Wood   {d.Wood}       Stone   {d.Stone}       Meals   {d.Food}       Raw   {d.Raw}", 1298, 67, 21, paper, false, true);
                if (!g.watch)
                {
                    Panel(34, 815, 1532, 53, .64f);
                    Text("WASD   Move      Shift   Run      Ctrl   Stalk      Space   Jump      F   Eat      B   Build      R   Rest      M   Map      F6   Fly      H   Tips      Esc   Pause", 800, 849, 20, paper, false, true);
                }
                if (g.prompt != "")
                {
                    float w = sans.GetStringSize(g.prompt, HorizontalAlignment.Left, -1, 23).X + 52;
                    Panel(800 - w / 2, 710, w, 54); Text(g.prompt, 800, 746, 23, paper, false, true);
                }
                if (g.map) Map();
            }
            if (g.flash > 0) { Panel(470, 135, 660, 54); Text(g.notice, 800, 171, 23, gold, false, true); }
            if (g.loading) { Panel(0, 0, 1600, 900, 1); Emblem(800, 428); Text("Growing the valley", 800, 501, 35, paper, true, true); }
        }
        Land chartLand;
        ImageTexture chart;
        double chartX, chartZ;
        void Map()
        {
            var g = game; var d = g.data;
            Panel(470, 119, 660, 663, .96f);
            Text(g.land.NameAt(d.X, d.Z), 500, 175, 36, paper, true);
            Text("N   ↑      1.2 km", 947, 171, 20, gold);
            P Point(double x, double z) => new(800 + (float)(x - d.X) * .48f, 459 + (float)(z - d.Z) * .414f);
            if (chartLand != g.land || Math.Abs(chartX - d.X) > 112 || Math.Abs(chartZ - d.Z) > 112)
            {
                chartLand = g.land; chartX = d.X; chartZ = d.Z;
                using var pixels = Image.CreateEmpty(144, 144, false, Image.Format.Rgb8);
                for (int i = 0; i < 144; i++) for (int j = 0; j < 144; j++)
                {
                    double x = chartX + (i - 72) * 10, z = chartZ + (j - 72) * 10;
                    float h = g.land.Height(x, z);
                    Color c = h < g.land.Level(x, z) ? C("337d97") : Land.Palette(g.land.RegionAt(x, z)).Darkened(Mathf.Clamp(h / 280, 0, .45f));
                    pixels.SetPixel(i, j, c);
                }
                if (chart == null) chart = ImageTexture.CreateFromImage(pixels); else chart.Update(pixels);
            }
            DrawTextureRectRegion(chart, new Rect2(512, 210.6f, 576, 496.8f), new Rect2(12 + (float)(d.X - chartX) / 10, 12 + (float)(d.Z - chartZ) / 10, 120, 120));
            void Pin(double x, double z, Color color)
            {
                if (Math.Abs(x - d.X) < 600 && Math.Abs(z - d.Z) < 600) DrawCircle(Point(x, z), 7, color);
            }
            int a = (int)Math.Round(d.X / 896), b = (int)Math.Round(d.Z / 487);
            for (int i = a - 1; i <= a + 1; i++) for (int j = b - 2; j <= b + 2; j++) { var v = g.land.Village(i, j); if (v.Id != null) Pin(v.X, v.Z, gold); }
            foreach (var t in d.Camp) Pin(t.X, t.Z, paper);
            P p = new(800, 459), f = new(g.Forward.X, g.Forward.Z);
            DrawColoredPolygon([p + f * 14, p + f.Rotated(2.4f) * 10, p + f.Rotated(-2.4f) * 10], C("f55736"));
            Text($"Gold   Village      Ivory   Camp        X {d.X:F0}    Z {d.Z:F0}       Seed {d.Seed}", 800, 749, 18, paper, false, true);
        }
    }
}
