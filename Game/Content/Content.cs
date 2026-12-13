using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using V = Godot.Vector3;

// Data-driven content (Tom, 12 Dec 2026): workshop pieces and items live in Content/*.json and are
// loaded on first use. Add a piece or item there; code only describes behaviour.

// Fixture: a free-standing object set on the ground or a floor (stations, later furniture).
public enum PieceType { Deck, Panel, Post, Beam, Fixture }
public enum Surface { None, Floor, Stairs, Roof }   // decks: what kind of surface the top is
// Decks: a full rectangle, or the half of it on the -X side of the diagonal from (+x, +z) to (-x, -z).
public enum Footprint { Rectangle, Triangle }
// Decks: how the top rises. slope climbs toward -Z; ridge peaks along the middle (an A-frame);
// outer is a hip corner (eaves on +Z and +X); inner is a valley corner; peak is a pyramid.
public enum Profile { Slope, Ridge, Outer, Inner, Peak }

// A gap in a panel (doorway, window, portico), used by collision and aiming.
public readonly record struct Opening(float HalfWidth, float Top, float Bottom);

// One box of a recipe shape: centre, size, palette colour, tilt (about X) and roll (about Z),
// optionally repeated along a step with a tint cycled per copy.
// Or a convex polygon (points in one plane) extruded along a vector: triangles and diagonal cuts.
public sealed record RecipeBox(V Centre, V Size, string Color, float Tilt, float Roll, int Repeat, V Step, float[] Tints,
    float Yaw = 0, V[] Polygon = null, V Extrude = default);

// Label: the short name in the pack display. Always: shown in the pack even at zero.
// A crafting recipe (Content/recipes.json): made at a station piece, or "hand" for anywhere.
public sealed record Recipe(string Id, string Name, string Station, IReadOnlyDictionary<string, int> Inputs, IReadOnlyDictionary<string, int> Outputs);

// A light a piece carries (a lantern): colour, energy, range and where it sits on the piece.
// It switches with the lights of home: on from dusk, at night and in storms.
public sealed record PieceLight(Color Color, float Energy, float Range, V At);

public sealed record Item(string Id, string Name, string Plural, string Label, bool Always, string From = null);

// A material a piece can be built in (X cycles them in the workshop): its name, and palette colours
// it overrides in the piece's recipe (slate turns the "tile" colour slate-grey).
public sealed record BuildMaterial(string Id, string Name, IReadOnlyDictionary<string, Color> Palette);

// A workshop part, defined by Content/pieces.json.
[JsonConverter(typeof(PartJson))]
public sealed class Part
{
    public string Id { get; init; }
    public string Name { get; init; }
    public string Category { get; init; }
    public int Slot { get; init; }          // quick key 1-8, 0 for none
    public int Index { get; init; }         // load order: icon atlas cell
    public PieceType Type { get; init; }
    public float Rise { get; init; }        // decks: metres climbed across the depth toward -Z
    public Surface Surface { get; init; }   // decks: floor and stairs can be walked on, roofs not
    public float Width { get; init; } = 2;  // along local X
    public float Depth { get; init; } = 2;  // decks, along local Z
    public float Height { get; init; } = 2; // panels
    public float Lift { get; init; }        // height above bare ground when placed freely
    public float Legs { get; init; }        // foundations: how far legs reach below the top
    public Footprint Footprint { get; init; }
    public bool Solid { get; init; } = true;   // false: you can walk over or through it (a rug)
    public bool WallMount { get; init; }       // hangs on a wall panel where you aim (a painting)
    public bool Door { get; init; }            // fits a doorway's opening and opens with E
    public int Rest { get; init; }             // a shelter: R sleeps here (+vitality), and it counts as home
    public bool Warm { get; init; }            // a fire: standing near it slowly restores vitality
    public PieceLight Light { get; init; }
    public Profile Profile { get; init; }
    // Per joint: the outward direction (yaw, local) of the deck edge it sits on, NaN for corners.
    public float[] EdgeYaw { get; set; }
    public float HalfWidth => Width / 2;
    public float HalfDepth => Depth / 2;
    // Leg feet count as ground contact for support (Support.cs), not as joints.
    public V[] Feet => Legs <= 0 ? [] : Footprint == Footprint.Triangle
        ? [new(-HalfWidth, -Legs, -HalfDepth), new(-HalfWidth, -Legs, HalfDepth), new(HalfWidth, -Legs, HalfDepth)]
        : [new(-HalfWidth, -Legs, -HalfDepth), new(HalfWidth, -Legs, -HalfDepth), new(-HalfWidth, -Legs, HalfDepth), new(HalfWidth, -Legs, HalfDepth)];
    // Is the point (local X, Z) over this deck's footprint?
    public bool Covers(float x, float z, float margin) =>
        System.Math.Abs(x) <= HalfWidth + margin && System.Math.Abs(z) <= HalfDepth + margin &&
        (Footprint != Footprint.Triangle || x / HalfWidth - z / HalfDepth <= margin * 2 / HalfWidth);
    public bool GableOutline { get; init; }
    public bool WedgeOutline { get; init; }   // a right triangle: full height at -X, none at +X (turn it to mirror)
    public Opening? Opening { get; init; }
    public IReadOnlyDictionary<string, int> Cost { get; init; }
    public string Builder { get; init; }    // a hand-made mesh in Joinery.cs, or null for a recipe
    public IReadOnlyList<RecipeBox> Recipe { get; init; }
    // Materials it comes in (first is the default; empty for none), with optional cost and shape per material.
    public IReadOnlyList<string> Materials { get; init; } = [];
    public IReadOnlyDictionary<string, IReadOnlyDictionary<string, int>> MaterialCosts { get; init; }
    public IReadOnlyDictionary<string, (string Builder, IReadOnlyList<RecipeBox> Recipe)> MaterialShapes { get; init; }
    public string DefaultMaterial => Materials.Count > 0 ? Materials[0] : null;
    public string Resolve(string material) => Materials.Count == 0 ? null : material != null && Materials.Contains(material) ? material : DefaultMaterial;
    public IReadOnlyDictionary<string, int> CostFor(string material) =>
        Resolve(material) is { } m && MaterialCosts.TryGetValue(m, out var c) ? c : Cost;
    public V[] Joints { get; set; }

    public bool Deck => Type == PieceType.Deck;
    public bool Flat => Deck && Surface == Surface.Floor;
    public bool Pitched => Deck && Surface == Surface.Roof;
    public bool Stairs => Deck && Surface == Surface.Stairs;
    public bool Panel => Type == PieceType.Panel;
    public override string ToString() => Id;

    // Registry
    static Dictionary<string, Part> byId;
    static List<Part> all;
    static string[] legacy;
    public static IReadOnlyList<Part> All { get { Ensure(); return all; } }
    public static IReadOnlyList<string> Categories { get; private set; }
    public static IReadOnlyDictionary<string, Color> Palette { get; private set; }
    public static IReadOnlyDictionary<string, Item> Items { get; private set; }
    public static IReadOnlyList<Item> ItemOrder { get; private set; }
    // What gathering each kind of thing yields: source -> item -> count.
    public static IReadOnlyDictionary<string, IReadOnlyDictionary<string, int>> Gather { get; private set; }
    public static IReadOnlyDictionary<string, string> Sources { get; private set; }   // gather source id -> words ("rocks")

    // Where an item comes from, in words, for "Needs 2 more lime (made at a kiln)": an item's own
    // "from", else what yields it in the land, else the stations whose recipes make it.
    public static string Origin(string item)
    {
        Ensure();
        if (Items.TryGetValue(item, out var it) && it.From != null) return it.From;
        var found = Gather.Where(g => g.Value.ContainsKey(item)).Select(g => Sources.TryGetValue(g.Key, out var w) ? w : g.Key).ToList();
        if (found.Count > 0) return "from " + string.Join(" or ", found);
        var made = Recipes.Where(r => r.Outputs.ContainsKey(item))
            .Select(r => r.Station == "hand" ? "by hand (C)" : "at a " + All.First(p => p.Id == r.Station).Name.ToLowerInvariant())
            .Distinct().ToList();
        return made.Count > 0 ? "made " + string.Join(" or ", made) : null;
    }
    public static IReadOnlyDictionary<string, BuildMaterial> MaterialsById { get; private set; }
    public static IReadOnlyList<Recipe> Recipes { get; private set; }
    public static IEnumerable<Recipe> RecipesAt(string station) { Ensure(); return Recipes.Where(r => r.Station == station); }
    static Dictionary<string, (string Piece, string Material)> aliases;
    // A piece id, or a retired id now meaning a piece in a material ("thatch" is a roof in thatch).
    public static (Part Part, string Material) Lookup(string id)
    {
        Ensure();
        if (aliases.TryGetValue(id, out var a)) return (Get(a.Piece), a.Material);
        return (Get(id), null);
    }
    public static string LegacyId(int number) { Ensure(); return legacy[number]; }
    public static Part Get(string id) { Ensure(); return byId.TryGetValue(id, out var p) ? p : throw new KeyNotFoundException($"No piece '{id}' in Content/pieces.json"); }
    public static Part BySlot(int slot) { Ensure(); return all.FirstOrDefault(p => p.Slot == slot); }
    public static Part FromLegacy(int number) { Ensure(); return Get(legacy[number]); }
    public static Part[][] Groups { get { Ensure(); return Categories.Select(c => all.Where(p => p.Category == c).ToArray()).ToArray(); } }

    static void Ensure() { if (all == null) Load(); }
    static string Read(string file) => Godot.FileAccess.GetFileAsString("res://Content/" + file);

    static void Load()
    {
        using var items = JsonDocument.Parse(Read("items.json"));
        ItemOrder = items.RootElement.GetProperty("items").EnumerateArray()
            .Select(e => new Item(e.GetProperty("id").GetString(), e.GetProperty("name").GetString(), e.GetProperty("plural").GetString(),
                e.TryGetProperty("label", out var l) ? l.GetString() : e.GetProperty("name").GetString(),
                e.TryGetProperty("always", out var a) && a.GetBoolean(),
                e.TryGetProperty("from", out var f) ? f.GetString() : null))
            .ToArray();
        Items = ItemOrder.ToDictionary(i => i.Id);
        Gather = items.RootElement.GetProperty("gather").EnumerateObject().ToDictionary(g => g.Name,
            g => (IReadOnlyDictionary<string, int>)g.Value.EnumerateObject().ToDictionary(i => i.Name, i => i.Value.GetInt32()));
        Sources = items.RootElement.GetProperty("sources").EnumerateObject().ToDictionary(s => s.Name, s => s.Value.GetString());

        using var recipes = JsonDocument.Parse(Read("recipes.json"));
        IReadOnlyDictionary<string, int> Counts(JsonElement e) => e.EnumerateObject().ToDictionary(c => c.Name, c => c.Value.GetInt32());
        Recipes = recipes.RootElement.GetProperty("recipes").EnumerateArray()
            .Select(r => new Recipe(r.GetProperty("id").GetString(), r.GetProperty("name").GetString(), r.GetProperty("station").GetString(),
                Counts(r.GetProperty("inputs")), Counts(r.GetProperty("outputs"))))
            .ToArray();

        using var doc = JsonDocument.Parse(Read("pieces.json"));
        var root = doc.RootElement;
        Palette = root.GetProperty("palette").EnumerateObject().ToDictionary(p => p.Name, p => new Color(p.Value.GetString()));
        Categories = root.GetProperty("categories").EnumerateArray().Select(c => c.GetString()).ToArray();
        legacy = root.GetProperty("legacy").EnumerateArray().Select(c => c.GetString()).ToArray();
        MaterialsById = root.GetProperty("materials").EnumerateObject().ToDictionary(m => m.Name, m => new BuildMaterial(m.Name,
            m.Value.GetProperty("name").GetString(),
            m.Value.GetProperty("palette").EnumerateObject().ToDictionary(c => c.Name, c => new Color(c.Value.GetString()))));
        aliases = root.TryGetProperty("aliases", out var al)
            ? al.EnumerateObject().ToDictionary(a => a.Name, a => (a.Value[0].GetString(), a.Value[1].GetString()))
            : new();
        all = new();
        foreach (var e in root.GetProperty("pieces").EnumerateArray())
        {
            float F(string name, float fallback) => e.TryGetProperty(name, out var v) ? v.GetSingle() : fallback;
            var shape = e.GetProperty("shape");
            Opening? opening = null;
            if (e.TryGetProperty("opening", out var o))
                opening = new(o.GetProperty("halfWidth").GetSingle(), o.GetProperty("top").GetSingle(),
                    o.TryGetProperty("bottom", out var b) ? b.GetSingle() : float.NegativeInfinity);
            var type = Enum.Parse<PieceType>(e.GetProperty("type").GetString(), true);
            var surface = e.TryGetProperty("surface", out var sf) ? Enum.Parse<Surface>(sf.GetString(), true) : Surface.None;
            var part = new Part
            {
                Id = e.GetProperty("id").GetString(),
                Name = e.GetProperty("name").GetString(),
                Category = e.GetProperty("category").GetString(),
                Slot = e.TryGetProperty("slot", out var s) ? s.GetInt32() : 0,
                Index = all.Count,
                Type = type,
                Surface = surface,
                Rise = F("rise", 0),
                Width = F("width", 2),
                Depth = F("depth", 2),
                Height = F("height", 2),
                Legs = F("legs", 0),
                Footprint = e.TryGetProperty("footprint", out var fp) ? Enum.Parse<Footprint>(fp.GetString(), true) : Footprint.Rectangle,
                Profile = e.TryGetProperty("profile", out var pr) ? Enum.Parse<Profile>(pr.GetString(), true) : Profile.Slope,
                Solid = !e.TryGetProperty("solid", out var so) || so.GetBoolean(),
                WallMount = e.TryGetProperty("mount", out var mo) && mo.GetString() == "wall",
                Door = e.TryGetProperty("door", out var dr) && dr.GetBoolean(),
                Rest = e.TryGetProperty("rest", out var rs) ? rs.GetInt32() : 0,
                Warm = e.TryGetProperty("warm", out var wm) && wm.GetBoolean(),
                Light = e.TryGetProperty("light", out var li) ? new PieceLight(new Color(li.GetProperty("color").GetString()),
                    li.GetProperty("energy").GetSingle(), li.GetProperty("range").GetSingle(),
                    li.TryGetProperty("at", out var at) ? new V(at[0].GetSingle(), at[1].GetSingle(), at[2].GetSingle()) : V.Zero) : null,
                // Floors and beams sit just above the ground by default, everything else just into it.
                Lift = F("lift", type == PieceType.Beam || surface == Surface.Floor ? .19f : -.04f),
                GableOutline = e.TryGetProperty("outline", out var ol) && ol.GetString() == "gable",
                WedgeOutline = ol.ValueKind == JsonValueKind.String && ol.GetString() == "wedge",
                Opening = opening,
                Cost = e.GetProperty("cost").EnumerateObject().ToDictionary(c => c.Name, c => c.Value.GetInt32()),
                Builder = ReadShape(shape).Builder,
                Recipe = ReadShape(shape).Recipe,
                Materials = e.TryGetProperty("materials", out var mats) ? mats.EnumerateArray().Select(m => m.GetString()).ToArray() : [],
                MaterialCosts = e.TryGetProperty("materialCosts", out var mc)
                    ? mc.EnumerateObject().ToDictionary(m => m.Name, m => (IReadOnlyDictionary<string, int>)m.Value.EnumerateObject().ToDictionary(c => c.Name, c => c.Value.GetInt32()))
                    : new Dictionary<string, IReadOnlyDictionary<string, int>>(),
                MaterialShapes = e.TryGetProperty("materialShapes", out var ms)
                    ? ms.EnumerateObject().ToDictionary(m => m.Name, m => ReadShape(m.Value))
                    : new Dictionary<string, (string, IReadOnlyList<RecipeBox>)>(),
            };
            (part.Joints, part.EdgeYaw) = Main.Sockets(part);
            all.Add(part);
        }
        byId = all.ToDictionary(p => p.Id);
    }

    static (string Builder, IReadOnlyList<RecipeBox> Recipe) ReadShape(JsonElement shape) =>
        (shape.TryGetProperty("builder", out var b) ? b.GetString() : null,
         shape.TryGetProperty("recipe", out var r) ? r.EnumerateArray().Select(ReadBox).ToArray() : null);

    static RecipeBox ReadBox(JsonElement e)
    {
        V Vec(string name) => e.TryGetProperty(name, out var v) ? new V(v[0].GetSingle(), v[1].GetSingle(), v[2].GetSingle()) : V.Zero;
        float[] Tints() => e.TryGetProperty("tints", out var ti) ? ti.EnumerateArray().Select(x => x.GetSingle()).ToArray() : null;
        int Repeat() => e.TryGetProperty("repeat", out var rp) ? rp.GetInt32() : 1;
        if (e.TryGetProperty("polygon", out var poly))
            return new(V.Zero, V.Zero, e.GetProperty("color").GetString(), 0, 0, Repeat(), Vec("step"), Tints(),
                Polygon: poly.EnumerateArray().Select(p => new V(p[0].GetSingle(), p[1].GetSingle(), p[2].GetSingle())).ToArray(), Extrude: Vec("extrude"));
        var b = e.GetProperty("box").EnumerateArray().Select(v => v.GetSingle()).ToArray();
        return new(new V(b[0], b[1], b[2]), new V(b[3], b[4], b[5]), e.GetProperty("color").GetString(),
            e.TryGetProperty("tilt", out var t) ? t.GetSingle() : 0, e.TryGetProperty("roll", out var ro) ? ro.GetSingle() : 0,
            e.TryGetProperty("repeat", out var rp) ? rp.GetInt32() : 1, Vec("step"),
            Tints(), e.TryGetProperty("yaw", out var yw) ? yw.GetSingle() : 0);
    }

    // Saves store a part by its id; older saves stored a number (see "legacy" in pieces.json).
    sealed class PartJson : JsonConverter<Part>
    {
        public override Part Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options) =>
            reader.TokenType == JsonTokenType.Number ? FromLegacy(reader.GetInt32()) : Get(reader.GetString());
        public override void Write(Utf8JsonWriter writer, Part value, JsonSerializerOptions options) => writer.WriteStringValue(value.Id);
    }
}

public partial class Main
{
    // A part's mesh in a material: its hand-made builder, or its recipe of boxes and polygons, with
    // the material's own shape if it has one and its palette colours in place of the piece's.
    static Shape Build(Part part, string material = null)
    {
        material = part.Resolve(material);
        var (builder, recipe) = material != null && part.MaterialShapes.TryGetValue(material, out var own) ? own : (part.Builder, part.Recipe);
        return builder != null ? Hew(builder) : FromRecipe(recipe, material != null ? Part.MaterialsById[material].Palette : null);
    }
    static Shape FromRecipe(IReadOnlyList<RecipeBox> recipe, IReadOnlyDictionary<string, Color> overrides = null)
    {
        Shape m = new();
        foreach (var box in recipe)
            for (int i = 0; i < box.Repeat; i++)
            {
                var colour = overrides != null && overrides.TryGetValue(box.Color, out var swap) ? swap : Part.Palette[box.Color];
                if (box.Tints != null) colour = Shape.Tint(colour, box.Tints[i % box.Tints.Length]);
                if (box.Polygon != null) { Prism(m, box.Polygon.Select(p => p + box.Step * i).ToArray(), box.Extrude, colour); continue; }
                if (box.Yaw == 0) { m.Box(box.Centre + box.Step * i, box.Size, colour, box.Roll, box.Tilt); continue; }
                // A box turned about Y: built at the origin, turned, then moved into place.
                Shape turned = new();
                turned.Box(V.Zero, box.Size, colour, box.Roll, box.Tilt);
                for (int k = 0; k < turned.points.Count; k += 3)
                    m.Tri(turned.points[k].Rotated(V.Up, box.Yaw) + box.Centre + box.Step * i,
                          turned.points[k + 1].Rotated(V.Up, box.Yaw) + box.Centre + box.Step * i,
                          turned.points[k + 2].Rotated(V.Up, box.Yaw) + box.Centre + box.Step * i, turned.colors[k]);
            }
        return m;
    }
    // A convex polygon and its copy moved by extrude, joined by side quads; faces turned outward.
    static void Prism(Shape m, V[] cap, V extrude, Color colour)
    {
        V centre = cap.Aggregate(V.Zero, (a, b) => a + b) / cap.Length + extrude / 2;
        void Face(V a, V b, V c, Color col)
        {
            // Shape.Tri's normal is (c - a) x (b - a); swap so it points away from the prism's centre.
            if ((c - a).Cross(b - a).Dot((a + b + c) / 3 - centre) < 0) (b, c) = (c, b);
            m.Tri(a, b, c, col);
        }
        int n = cap.Length;
        for (int i = 1; i < n - 1; i++) { Face(cap[0], cap[i], cap[i + 1], colour); Face(cap[0] + extrude, cap[i] + extrude, cap[i + 1] + extrude, colour); }
        for (int i = 0; i < n; i++)
        {
            V a = cap[i], b = cap[(i + 1) % n];
            var side = Shape.Tint(colour, .9f);
            Face(a, b, b + extrude, side); Face(a, b + extrude, a + extrude, side);
        }
    }
}
