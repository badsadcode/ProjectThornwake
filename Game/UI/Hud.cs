using Godot;
using System;
using System.Linq;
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
            if (Row(485) || Row(550)) g.generation = "wake";
            if (Row(485)) g.size = p.X < 287 ? Math.Max(8, g.size / 2) : Math.Min(4096, g.size * 2);
            if (Row(550)) g.seed = Random.Shared.Next(1, 999999);
            // Settle: the left half is a Wake world, the right half the Isles (v2's terrain, Isles.cs).
            if (Row(630)) { if (p.X > 287) g.generation = "isles"; else if (g.generation == "isles") g.generation = "wake"; g.Begin(g.Slot); }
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
                    Button(g.Exists(g.Slot) ? g.generation == "valley" ? "Open original valley" : g.generation == "wild" ? "Open wilderness" : g.generation=="atlas"?"Open atlas world":g.generation=="divide"?"Open the Divide":g.generation=="headwaters"?"Open Headwaters":g.generation=="wake"?"Return to this world":g.generation=="isles"?"Return to the Isles":"Open river highlands" : "Settle a new world      ·      Settle the Isles", 630);
                    Text("Quit", 97, 752, 21, paper); Text("Cycle saved worlds", 271, 752, 21, gold);
                }
            }
            else
            {
                if (g.workshop && !g.loading)
                {
                    Builder();
                    return;
                }
                if (g.readingPlaque)
                {
                    Panel(514,808,572,54,.88f);
                    Text("Mountain seal on your map      ·      E   Step back",800,843,21,gold,true,true);
                    return;
                }
                if (g.Flying)
                {
                    if (!g.watch)
                    {
                        Panel(34, 31, 803, 62);
                        Text($"FLIGHT     /     {g.land.NameAt(d.X, d.Z)}     ·     X {d.X:F0}    Z {d.Z:F0}     ·     {g.altitude:F0} m     ·     {Engine.GetFramesPerSecond():F0} FPS", 53, 70, 21, gold);
                        Panel(105, 815, 1390, 53);
                        Text("WASD   Move     Space / Ctrl   Rise / fall     Shift   Fast     Alt   Slow     T   Light     M   Map     H   Hide" + (g.land.Highlands ? "     J   River tour" : "") + "     K   Alden     F6   Return", 800, 849, 20, paper, false, true);
                    }
                    if (g.map) Map(); return;
                }
                Panel(34, 31, 266, 82, .69f);
                Text($"Day {d.Day}   /   {(int)d.Hour:00}:{(int)(d.Hour % 1 * 60):00}   /   {(g.storm > .3 ? "Rain" : "Fair")}", 52, 64, 21, paper, true);
                DrawRect(new(53, 83, 225, 6), new Color(paper, .28f));
                DrawRect(new(53, 83, d.Vitality * 2.25f, 6), d.Vitality < 28 ? C("fb7354") : gold);
                // The pack: items marked "always" in Content/items.json, then anything else carried.
                // The panel grows leftward from the right edge to fit however many items there are.
                string pack = string.Join("       ", Part.ItemOrder.Where(i => i.Always || d.Count(i.Id) > 0).Select(i => $"{i.Label}   {d.Count(i.Id)}"));
                float packWidth = sans.GetStringSize(pack, HorizontalAlignment.Left, -1, 21).X + 64;
                Panel(1566 - packWidth, 31, packWidth, 56, .69f);
                Text(pack, 1566 - packWidth / 2, 67, 21, paper, false, true);
                if (!g.watch)
                {
                    Panel(34, 815, 1532, 53, .64f);
                    Text("WASD   Move      Shift   Run      Ctrl   Stalk      Space   Jump      F   Eat      B   Build      C   Craft      R   Rest      M   Map      F6   Fly      H   Tips      Esc   Pause", 800, 849, 20, paper, false, true);
                }
                if (g.craftingAt != null) CraftingPanel();
                else if (g.prompt != "")
                {
                    float w = sans.GetStringSize(g.prompt, HorizontalAlignment.Left, -1, 23).X + 52;
                    Panel(800 - w / 2, 710, w, 54); Text(g.prompt, 800, 746, 23, paper, false, true);
                }
                if (g.map) Map();
            }
            if (g.flash > 0) { Panel(470, 135, 660, 54); Text(g.notice, 800, 171, 23, gold, false, true); }
            if (g.lookValues != "")
            {
                float lw = sans.GetStringSize(g.lookValues, HorizontalAlignment.Left, -1, 16).X + 40;
                Panel(800 - lw / 2, 772, lw, 34, .85f); Text(g.lookValues, 800, 795, 16, gold, false, true);
            }
            if (g.loading) { Panel(0, 0, 1600, 900, 1); Emblem(800, 428); Text("Growing the valley", 800, 501, 35, paper, true, true); }
        }

        void Builder()
        {
            var g=game;
            Color mint=new("96f7cb"), coral=new("ff997c");
            Color status=g.valid?mint:coral;
            Panel(34,31,348,79,.87f);
            Text(g.creative?"CREATIVE    /    DOUBLE REACH":"WOODWORK    /    PRACTICE",53,61,17,gold);
            Text(g.selected.Resolve(g.material) is { } m ? $"{g.selected.Name}   ·   {Part.MaterialsById[m].Name}" : g.selected.Name,53,94,27,paper,true);
            Text($"{Mathf.PosMod(Mathf.RadToDeg(g.angle),360):0.#}°",278,92,21,paper);
            Panel(1030,31,536,56,.79f);
            Text("Wheel   Rotate      Alt   Fine      Shift   Free placement",1298,67,20,paper,false,true);
            if(g.choosing) { Catalogue(); return; }
            P aim=new(800,450);
            DrawCircle(aim,4,dark);
            DrawCircle(aim,2,paper);
            if(g.snapped && !g.cam.IsPositionBehind(g.joint))
            {
                P pt=g.cam.UnprojectPosition(g.joint)*new P(1600,900)/GetViewportRect().Size;
                DrawCircle(pt,10,dark);
                DrawArc(pt,8,0,Mathf.Tau,32,status,3,true);
                DrawCircle(pt,2,status);
            }
            string pin=g.socket<0?"Auto":g.selected.Type==PieceType.Post?(g.socket==1?"Top end":"Foot"):$"Point {g.socket+1}";
            string state=g.free?"Free":g.snapped?"Snapped":"Ground";
            string caption=g.valid?$"{state}    ·    {pin}":g.reason;
            float w=sans.GetStringSize(caption,HorizontalAlignment.Left,-1,20).X+40;
            Panel(800-w/2,488,w,41);
            Text(caption,800,516,20,status,false,true);
            Catalogue();
            if(g.flash>0) Text(g.notice,800,143,23,paper,false,true);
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
            if (d.WayfarerMark)
            {
                DrawArc(new(897,159),26,0,Mathf.Tau,48,gold,2,true);
                DrawCircle(new(905,150),4,gold);
                DrawPolyline([new(877,168),new(887,154),new(893,161),new(899,154),new(914,168),new(877,168)],gold,2,true);
            }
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
