using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.IO;
using static System.Math;
using V = Godot.Vector3;

public class Journey
{
	public HashSet<Timber> Pieces { get; set; } = new();
	public float? Footing { get; set; }
	public Journey ScoutCopy() => (Journey)MemberwiseClone();
	public int? SummitX { get; set; }
	public int? SummitZ { get; set; }
	public bool WayfarerMark { get; set; }
	public int Seed { get; set; } = 1729;
	public int Size { get; set; } = 32;
	public double X { get; set; } = -36;
	public double Z { get; set; } = 6;
	public float Hour { get; set; } = 17.36f;
	public int Day { get; set; } = 1;
	public float Yaw { get; set; } = .39f;
	public float Vitality { get; set; } = 90;
	// The pack: item id (Content/items.json) -> count. A new traveller sets out with two meals.
	public Dictionary<string, int> Items { get; set; } = new() { ["meal"] = 2 };
	public int Count(string item) => Items.TryGetValue(item, out int n) ? n : 0;
	public void Add(string item, int n) => SetCount(item, Count(item) + n);
	public void SetCount(string item, int n) { if (n > 0) Items[item] = n; else Items.Remove(item); }
	// Shortcuts for the items the survival code uses by name.
	[System.Text.Json.Serialization.JsonIgnore] public int Wood { get => Count("wood"); set => SetCount("wood", value); }
	[System.Text.Json.Serialization.JsonIgnore] public int Stone { get => Count("stone"); set => SetCount("stone", value); }
	[System.Text.Json.Serialization.JsonIgnore] public int Food { get => Count("meal"); set => SetCount("meal", value); }
	[System.Text.Json.Serialization.JsonIgnore] public int Raw { get => Count("raw_meat"); set => SetCount("raw_meat", value); }
	// Saves from before the pack stored these four as fields: read them into Items, never write them.
	const System.Text.Json.Serialization.JsonIgnoreCondition Unwritten = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
	[System.Text.Json.Serialization.JsonPropertyName("Wood"), System.Text.Json.Serialization.JsonIgnore(Condition = Unwritten)] public int? OldWood { get => null; set { if (value is int n) Wood = n; } }
	[System.Text.Json.Serialization.JsonPropertyName("Stone"), System.Text.Json.Serialization.JsonIgnore(Condition = Unwritten)] public int? OldStone { get => null; set { if (value is int n) Stone = n; } }
	[System.Text.Json.Serialization.JsonPropertyName("Food"), System.Text.Json.Serialization.JsonIgnore(Condition = Unwritten)] public int? OldFood { get => null; set { if (value is int n) Food = n; } }
	[System.Text.Json.Serialization.JsonPropertyName("Raw"), System.Text.Json.Serialization.JsonIgnore(Condition = Unwritten)] public int? OldRaw { get => null; set { if (value is int n) Raw = n; } }
	public HashSet<string> Taken { get; set; } = new();
	public HashSet<string> OpenDoors { get; set; } = new();   // doors left open (Main.DoorKey)
	public List<Build> Camp { get; set; } = new();
}
public partial class Main : Node3D
{
	Journey data = new();
	string path, mode = "title", notice = "", prompt = "", act = "";
	int size = 32, seed = 1729;
	float pitch = .20f, zoom = 5.1f, storm, action, flash, saveTimer, velocity, lift, time;
	bool quality = true, loading = true, map, watch, testing, gcStress;
	Node3D hero, keeper;
	AnimationPlayer anim, keeperAnim;
	Hud ui;
	MeshInstance3D ghost;
	GpuParticles3D rain;
	Spot focus;
	Build close;
	V target;
	bool valid;
	int plan = -1;
	static readonly string[] names = ["Campfire", "Lean-to", "Cabin", "Homestead"];
	static readonly int[] timber = [2, 5, 9, 12], stone = [2, 0, 4, 6];
	double Dist(double x, double z) => Sqrt((data.X - x) * (data.X - x) + (data.Z - z) * (data.Z - z));
	V Forward => new(Mathf.Sin(data.Yaw), 0, -Mathf.Cos(data.Yaw));
	static T Find<T>(Node n) where T : Node
	{
		if (n is T val) return val;
		foreach (var c in n.GetChildren()) if (Find<T>(c) is T t) return t;
		return null;
	}
	Node3D Actor(string name, out AnimationPlayer ap)
	{
		var n = Add(this, GD.Load<PackedScene>("res://Assets/Characters/" + name + ".glb").Instantiate<Node3D>());
		ap = Find<AnimationPlayer>(n);
		foreach (var a in ap.GetAnimationList()) ap.GetAnimation(a).LoopMode = Animation.LoopModeEnum.Linear;
		ap.Play("Idle"); return n;
	}
	public override void _Ready()
	{
		GetWindow().Title = "Wayfarer’s Wake";
		testing = OS.GetCmdlineUserArgs().Contains("test");
		gcStress = testing && OS.GetCmdlineUserArgs().Contains("gcstress");
		path = ProjectSettings.GlobalizePath("user://");
		Setup(); SetupLife();
		foreach (var part in Part.All) // pieces from Content/pieces.json, in each of their materials
			foreach (var material in part.Materials.Count > 0 ? part.Materials : [null]) kit[(part, material)] = Build(part, material).Bake(solid);
		MakeIcons(); Sound();
		hero = Actor("Alden", out anim); keeper = Actor("Keeper", out keeperAnim);
		ghost = Model(this, homes[0]); ghost.Visible = false;
		ghost.MaterialOverride = new StandardMaterial3D { Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
		ui = Add(Add(this, new CanvasLayer()), new Hud { game = this }); ui.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
		if (testing) { path += "verification/"; Directory.CreateDirectory(path); }
		if (File.Exists(path + "last.txt"))
		{
			var slot = File.ReadAllText(path + "last.txt").Trim();
			if (System.Text.RegularExpressions.Regex.IsMatch(slot, @"^(valley|wild|reach|atlas|divide|headwaters|wake|isles)-\d+-\d+\.json$")) last = slot;
		}
		Reset(new()); GetTree().AutoAcceptQuit = false;
	}

	string last = "";
	string generation = "wake";
	void SelectSave()
	{
		var files = Directory.GetFiles(path, "valley-*.json").Concat(Directory.GetFiles(path, "wild-*.json")).Concat(Directory.GetFiles(path, "reach-*.json")).Concat(Directory.GetFiles(path,"atlas-*.json")).Concat(Directory.GetFiles(path,"divide-*.json")).Concat(Directory.GetFiles(path,"headwaters-*.json")).Concat(Directory.GetFiles(path,"wake-*.json")).OrderByDescending(File.GetLastWriteTimeUtc).Select(f => Path.GetFileName(f)).ToArray();
		if (files.Length == 0) { Tell("No saved worlds yet"); return; }
		string file = files[(Array.IndexOf(files, Slot) + 1) % files.Length];
		var parts = Path.GetFileNameWithoutExtension(file).Split('-');
		if (parts.Length == 3 && int.TryParse(parts[1], out var s) && int.TryParse(parts[2], out var n)) { size = n; seed = s; generation = parts[0]; }
	}
	string Slot => $"{generation}-{seed}-{size}.json";
	bool Exists(string s) => s != "" && File.Exists(path + s);
	void Reset(Journey d, bool classic = false, bool highlands = true, bool atlas = false, bool fresh = false, bool divide = false, bool headwaters = false, bool wake = false, bool isles = false)
	{
		grounded = null; data = d; hero.Rotation = V.Zero; anim.Play("Idle"); close = null; focus = default; land = new(d.Seed, classic, highlands,atlas,divide,headwaters,wake);
		if (isles) { land.UseIsles(); d.Size = 32; }   // v2's terrain (Isles.cs), always a 32 km world
		if(atlas) { land.FindLanding(); if(fresh) (d.X,d.Z,d.Yaw)=land.Landing; }
		ox = (int)d.X; oz = (int)d.Z; cx = int.MinValue;
		readingPlaque = creative = false; StopBuilding(); land.ChooseSummit(d);
		foreach (var t in loaded.Values) t.node.QueueFree();
		loaded.Clear(); pending.Clear(); loading = true; Rebuild(); ResetLife();
		action = flash = saveTimer = storm = velocity = lift = 0; pitch = .21f; zoom = 5.1f; map = false; plan = -1;
		Stream(); Light(0); Camera(0);
	}
	void Begin(string file)
	{
		try
		{
			var d = Exists(file) ? JsonSerializer.Deserialize<Journey>(File.ReadAllText(path + file)) : new Journey { Seed = seed, Size = size };
			bool isles=file.StartsWith("isles-");
			bool wake=isles || file.StartsWith("wake-");
			bool headwaters=wake || file.StartsWith("headwaters-");
			bool divide=headwaters || file.StartsWith("divide-");
			bool atlas=divide || file.StartsWith("atlas-");
			Reset(d, file.StartsWith("valley-"), atlas || file.StartsWith("reach-"),atlas,!Exists(file),divide,headwaters,wake,isles); last = file; Mode("play"); hero.Rotation = new(0, Mathf.Pi - data.Yaw, 0); Save();
		}
		catch (Exception e) { GD.PrintErr(e); Tell("Could not open this world."); }
	}
	void Save()
	{
		if (mode == "title" || last == "") return;
		try
		{
			File.WriteAllText(path + last + ".tmp", JsonSerializer.Serialize(grounded ?? data));
			File.Move(path + last + ".tmp", path + last, true);
			File.WriteAllText(path + "last.txt", last); saveTimer = 0;
		}
		catch (Exception e) { GD.PrintErr(e); Tell("Save failed. Check disk access."); }
	}
	public override void _Notification(int what)
	{
		if (what == NotificationWMCloseRequest) { Save(); GetTree().Quit(); }
		if (what == NotificationApplicationFocusOut && mode == "play" && !testing) Mode("pause");
	}
	void Mode(string m)
	{
		mode = m; Input.MouseMode = m == "play" && !testing ? Input.MouseModeEnum.Captured : Input.MouseModeEnum.Visible;
		if (m != "play") { StopBuilding(); close = null; plan = -1; ghost.Visible = false; map = false; }
		if (m == "pause") Save();
	}
	void Tell(string s) { notice = s; flash = 3.4f; }
	void Do(string s, float length = .85f) { act = s; action = length; work.Play(); }
	public override void _Input(InputEvent e)
	{
		if (choosing && mode == "play")
		{
			if (e is InputEventMouseButton { Pressed: true } pick)
			{
				if (pick.ButtonIndex == MouseButton.Left) ui.Choose(pick.Position);
				else if (pick.ButtonIndex == MouseButton.Right) Picker(false);
			}
			if (e is InputEventKey { Pressed: true, Echo: false } menuKey)
			{
				if (menuKey.Keycode is Key.Tab or Key.Escape or Key.B) Picker(false);
				else if (menuKey.Keycode>=Key.Key0 && menuKey.Keycode<=Key.Key9)
				{
					int tab=menuKey.Keycode==Key.Key0?9:(int)menuKey.Keycode-(int)Key.Key1;   // 1-9, then 0 for the tenth
					if(tab<groups.Length) category=tab;
				}
			}
			return;
		}
		if (readingPlaque && mode == "play")
		{
			if (e is InputEventMouseMotion) return;
			if (e is InputEventKey { Pressed: true, Echo: false } keyPress)
			{
				readingPlaque = false;
				if (keyPress.Keycode == Key.E || keyPress.Keycode == Key.Escape) return;
			}
			if (e is InputEventMouseButton { Pressed: true }) { readingPlaque = false; return; }
		}
		if (e is InputEventMouseMotion motion && mode == "play")
		{
			data.Yaw += motion.Relative.X * .0028f; pitch = Clamp(pitch + motion.Relative.Y * .0028f, -1.5699f, 1.5699f);
		}
		if (e is InputEventMouseButton mb && mb.Pressed)
		{
			if (mode != "play") { if (mb.ButtonIndex == MouseButton.Left) ui.Click(mb.Position); return; }
			if (Flying || loading) return;
			if (workshop && !(mb.CtrlPressed && mb.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)) { WorkshopMouse(mb); return; }
			if (mb.ButtonIndex == MouseButton.WheelUp) ZoomBy(-1);
			if (mb.ButtonIndex == MouseButton.WheelDown) ZoomBy(1);
			if (mb.ButtonIndex == MouseButton.Left && plan >= 0) Place();
			if (mb.ButtonIndex == MouseButton.Right) plan = -1;
		}
		if (e is not InputEventKey k || !k.Pressed || k.Echo) return;
		var key = k.Keycode;
		if (mode == "title") { if (key == Key.Enter) Begin(Exists(last) ? last : Slot); return; }
		if (mode == "play" && !Flying && CraftingKey(key)) return;
		if (key == Key.Escape)
		{
			if (workshop || plan >= 0) { StopBuilding(); return; }
			if (map) { map = false; return; }
			Mode(mode == "play" ? "pause" : "play"); return;
		}
		if (mode != "play") return;
		if (key == Key.F6) { StopBuilding(); ToggleFlight(); return; }
		if (Flying && key == Key.J) { SurveyRiver(); return; }
		if (Flying && key == Key.K) { SurveyAlden(); return; }
		// T steps the time of day (morning, noon, golden hour, night), on foot and in flight.
		if (key == Key.T && !workshop && craftingAt == null)
		{
			data.Hour = data.Hour < 9 ? 12 : data.Hour < 16 ? 17.45f : data.Hour < 19 ? 22 : 7;
			if (grounded != null) grounded.Hour = data.Hour;   // flying moves a copy; keep the real clock in step
			Tell($"Time   {(int)data.Hour:00}:{(int)(data.Hour % 1 * 60):00}"); return;
		}
		if (loading || Flying && key != Key.M && key != Key.H && key != Key.F3 && key != Key.F8) return;
		if (!Flying && key is Key.Pageup or Key.Pagedown) { ZoomBy(key==Key.Pageup?-1:1); return; }
		if (!Flying && WorkshopKey(k)) return;
		switch (key)
		{
			case Key.F8: CycleLookDebug(); break;
			case Key.F3: quality = !quality; env.SsaoEnabled = env.SsilEnabled = quality; sun.DirectionalShadowMaxDistance = quality ? 108 : 56; GetViewport().Msaa3D = quality ? Viewport.Msaa.Msaa2X : Viewport.Msaa.Disabled; Tell(quality ? "High detail" : "Performance mode"); break;
			case Key.M: map = !map; break;
			case Key.F5: Save(); if (saveTimer == 0) Tell("World saved"); break;
			case Key.E: if (plan >= 0) Place(); else Use(); break;
			case Key.C: if (!workshop) craftingAt = "hand"; break;

			case Key.Key1: plan = 0; break;
			case Key.Key2: plan = 1; break;
			case Key.G:
				if (close?.Tier == 3 && close.Harvest < data.Day)
				{
					data.Food += 3; data.Camp[data.Camp.IndexOf(close)] = close with { Harvest = data.Day };
					close = null; Rebuild(); Tell("Porch harvest   /   +3 meals"); Save();
				}
				break;
			case Key.U: Upgrade(); break;
			case Key.R: if (RestHere() > 0) Rest(); else Tell("Rest beside your shelter."); break;
			case Key.F: if (data.Food > 0 && data.Vitality < 100) { data.Food--; data.Vitality = Min(100, data.Vitality + 37); Do("Eat"); Tell("A good meal"); } else Tell(data.Food == 0 ? "Forage berry bushes or cook a catch." : "Already full"); break;
			case Key.Space: if (lift == 0 && WaterAtFeet() < 1.05f) velocity = 5.2f; break;
			case Key.H: watch = !watch; break;
		}
	}
	bool AtFire() => close != null && close.Tier != 1 && (data.Raw > 0 || close.Tier == 0 && focus.Id == null && prey == null);
	void Use()
	{
		if (action > 0) return;
		if (AtPlaque) { ReadPlaque(); return; }
		if (NearStation() is { } station) { craftingAt = station.Kind.Id; return; }
		if (NearDoor() is { } door) { ToggleDoor(door); return; }
		if (keeper.Visible && hero.Position.DistanceTo(keeper.Position) < 3.4f)
		{
			if (data.Food >= 2) { data.Food -= 2; data.Stone += 3; data.Wood += 4; Tell("Mara   /   Two meals for four logs and three stones."); keeperAnim.Play("Wave"); }
			else Tell("Mara   /   Bring two meals and I’ll share my supplies."); return;
		}
		if (AtFire())
		{
			if (data.Raw > 0) { data.Food += data.Raw * 2; data.Raw = 0; Do("Craft"); Tell("Cooked the catch"); }
			else Tell("The fire is warm. Bring a catch to cook."); return;
		}
		if (Hunt()) return;
		if (focus.Id == null) { if (RestHere() > 0) Rest(); return; }
		data.Taken.Add(focus.Id);
		// What each thing in the world yields comes from "gather" in Content/items.json.
		string source = focus.Kind switch { 3 when focus.Skin == 25 => "iron_rock", 3 => "rock", 4 => "berry_bush", 8 => "fallen_log", _ => "tree" };
		var yield = Part.Gather.TryGetValue(source, out var y) ? y : new Dictionary<string, int>();
		foreach (var (item, n) in yield) data.Add(item, n);
		Tell(string.Join("   ", yield.Select(g => $"+{g.Value} {ItemWord(g.Key, g.Value)}")));
		Do(focus.Kind < 3 ? "Craft" : "SearchLow");
		var tile = loaded[((int)Floor(focus.X / 64), (int)Floor(focus.Z / 64))]; Mount(tile.key, tile.tile);
		focus = default;
	}
	bool Pay(int t)
	{
		if (creative) return true;
		if (data.Wood < timber[t] || data.Stone < stone[t]) { Tell($"Need {timber[t]} wood and {stone[t]} stone"); return false; }
		data.Wood -= timber[t]; data.Stone -= stone[t]; return true;
	}
	void Place()
	{
		Interact(); if (!valid || !ghost.Visible) { Tell("Find clear, dry, level ground."); return; }
		if (!Pay(plan)) return;
		data.Camp.Add(new(ox + (double)target.X, oz + (double)target.Z, plan));
		if (plan > 0)
		{
			var b = data.Camp.Last();
			foreach (var s in Nearby(b.X, b.Z, 5)) if (s.Kind != 10 && Abs(b.X - s.X) < 3.05 && s.Z - b.Z > -2.95 && s.Z - b.Z < 4.1) data.Taken.Add(s.Id);
			foreach (var tile in loaded.Values.Where(v => Abs(v.key.X * 64 + 32 - b.X) < 40 && Abs(v.key.Z * 64 + 32 - b.Z) < 40).ToArray()) Mount(tile.key, tile.tile);
		}
		Tell(names[plan] + " built");
		plan = -1; Rebuild(); Do("Craft"); Save();
	}
	void Upgrade()
	{
		if (close == null || close.Tier is 0 or 3) { Tell("Stand beside your lean-to or cabin."); return; }
		if (!Pay(close.Tier + 1)) return;
		data.Camp[data.Camp.IndexOf(close)] = close with { Tier = close.Tier + 1 };
		data.X = close.X; data.Z = close.Z + 1; Rebuild(); Do("Craft"); Save(); Tell("Welcome home");
	}
	void Rest()
	{
		data.Day += (data.Hour > 6 ? 1 : 0); data.Hour = 6.2f; data.Vitality = Min(100, data.Vitality + RestHere());
		Tell("Dawn   /   Day " + data.Day); Save();
	}
	void Interact()
	{
		close = null; double best = 4.8;
		foreach (var b in data.Camp) if (Dist(b.X, b.Z) < best) { close = b; best = Dist(b.X, b.Z); }
		focus = default; best = 3.45;
		foreach (var s in Nearby(data.X, data.Z, 4))
		{
			if (s.Kind >= 10) continue;
			double d = Dist(s.X, s.Z) - .45 * Forward.Dot((Local(s) - hero.Position).Normalized());
			if (d < best) { best = d; focus = s; }
		}
		prompt = focus.Id == null ? "" : focus.Kind switch { 3 when focus.Skin == 25 => "E   Mine iron ore", 3 => "E   Gather stone", 4 => "E   Pick berries", 8 => "E   Gather log", _ => "E   Fell tree" };
		if (close?.Tier > 0)
		{
			int n = close.Tier + 1;
			if (focus.Id == null) prompt = "R   Sleep until dawn";
			if (n <= 3) prompt += $"     U   {names[n]}   ·   {timber[n]} wood   {stone[n]} stone";
		}
		else if (focus.Id == null && NearShelter() != null) prompt = "R   Sleep until dawn";
		if (prey != null) prompt = "E   Hunt hare";
		if (AtFire()) prompt = data.Raw > 0 ? "E   Cook catch" : "Campfire   ·   Warm";
		if (keeper.Visible && hero.Position.DistanceTo(keeper.Position) < 3.4f) prompt = "E   Trade 2 meals with Mara";
		if (NearDoor() is { } door) prompt = IsOpen(door) ? "E   Close the door" : "E   Open the door";
		var station = NearStation();
		if (station != null) prompt = $"E   {station.Kind.Name}   ·   Craft";
		if (craftingAt != null && craftingAt != "hand" && station == null) craftingAt = null;   // walked away
		if (workshop) { prompt = ""; craftingAt = null; Preview(); return; }
		ghost.Visible = plan >= 0;
		if (AtPlaque) prompt = "E   Read Alden’s inscription";
		if (plan < 0) { if (close?.Tier == 3 && close.Harvest < data.Day) prompt += "     G   Harvest porch berries"; return; }
		target = hero.Position + Forward * (plan == 0 ? 2.4f : 4.7f);
		double x = ox + (double)target.X, z = oz + (double)target.Z;
		target.Y = land.Height(x, z);
		valid = target.Y > land.Level(x, z) + .36 && Abs(x) < data.Size * 500 - 4 && Abs(z) < data.Size * 500 - 4;
		float r = plan == 0 ? .85f : 3;
		if (land.AtSummit(x,z,r+4) || rendered.Keys.Any(p=>Max(Abs(x-p.X),Abs(z-p.Z))<r+1.4)) valid = false;
		foreach (var s in Nearby(x, z, 16)) if (s.Kind == 10 || s.Kind < 4 && Abs(s.X - x) < r + .4 && s.Z - z > -r - .4 && s.Z - z < r + (plan == 0 ? .4 : 1.15)) valid = false;
		foreach (var b in data.Camp) if (Abs(b.X - x) < r + (b.Tier == 0 ? 1 : 3) && Abs(b.Z - z) < r + (b.Tier == 0 ? 1 : 3)) valid = false;
		for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) if (land.Depth(x + i * r, z + j * r) >= 0 || Abs(land.Height(x + i * r, z + j * r) - target.Y) > 1.24) valid = false;
		ghost.Mesh = homes[plan]; ghost.Position = target;
		((StandardMaterial3D)ghost.MaterialOverride).AlbedoColor = valid ? new(.47f, 1, .77f, .54f) : new(1, .24f, .08f, .55f);
		prompt = $"1   Fire     2   Lean-to      /      {names[plan]}   ·   {timber[plan]} wood   {stone[plan]} stone      /      Left click   Build     RMB   Cancel";
	}
	V testWalk;
	void Move(float dt)
	{
		int Held(Key k) => Input.IsPhysicalKeyPressed(k) ? 1 : 0;
		V dir = (Forward * (Held(Key.W) - Held(Key.S)) + Forward.Cross(V.Up) * (Held(Key.D) - Held(Key.A))).Normalized();
		if (choosing) dir=V.Zero;
		if (testWalk != V.Zero) dir = testWalk;   // tests walk without a keyboard
		bool run = !workshop && Held(Key.Shift) > 0, swim = WaterAtFeet() > 1.05f;
		float speed = swim ? 2.7f : run ? 7.4f : 3.85f;
		if (data.Vitality < 20) speed *= .74f;
		if (Held(Key.Ctrl) > 0) speed *= .47f;
		var flow = swim ? land.Water(data.X, data.Z, true) : default;
		V drift = new V(flow.Flow.X, 0, flow.Flow.Y) * (.46f + 1.26f * flow.Rapids);
		if (dir != V.Zero || drift != V.Zero)
		{
			float edge = data.Size * 500 - 1;
			double x = Clamp(data.X + (dir.X * speed + drift.X) * dt, -edge, edge), z = Clamp(data.Z + (dir.Z * speed + drift.Z) * dt, -edge, edge);
			bool stuck = Blocked(data.X, data.Z);   // already inside something (built over you): free to walk out
			if (stuck || !Blocked(x, data.Z)) data.X = x;
			if (stuck || !Blocked(data.X, z)) data.Z = z;
			if (dir != V.Zero) hero.Rotation = new(0, Mathf.LerpAngle(hero.Rotation.Y, Mathf.Atan2(dir.X, dir.Z), dt * 14), 0);
		}
		velocity -= dt * 14; lift = Max(0, lift + dt * velocity); if (lift == 0) velocity = 0;
		action -= dt;
		string clip = swim ? "Swim" : lift > 0 ? "Jump" : dir == V.Zero ? action > 0 ? act : "Idle" : run ? "Run" : "Walk";
		if (anim.CurrentAnimation != clip) anim.Play(clip, .17);
		data.Vitality -= dt * (.055f + storm * .07f + (run && dir != V.Zero ? .055f : 0));
		if (close != null || NearWarmth()) data.Vitality = Min(100, data.Vitality + dt * .16f);
		if (data.Vitality <= 0)
		{
			var home = Home(); data.X = home?.X ?? (land.Atlas?land.Landing.X:-36); data.Z = home?.Z ?? (land.Atlas?land.Landing.Z:6); data.Vitality = 50; data.Day++; data.Hour = 7; Tell("Exhausted   /   You wake at dawn");
		}
	}
	List<Spot> blockers = new();
	bool CameraBlocked(double x, double z, float y)
	{
		if (TimberBlocks(x,z,y,true)) return true;
		if (land.AtSummit(x,z,1.7) && y < monument.Position.Y + 5.85f) return true;
		foreach (var s in blockers)
		{
			if (s.Kind == 10)
			{
				foreach (var (a, b) in houses) if (Wall(x, z, s.X + a, s.Z + b, 2)) return true;
			}
			else if (s.Kind <= 3 && Math.Abs(x - s.X) < 1.9 && Math.Abs(z - s.Z) < 1.9)
			{
				double r = s.Kind == 3 ? s.Size * .92 : .23 + s.Size * .25;
				if ((x - s.X) * (x - s.X) + (z - s.Z) * (z - s.Z) < r * r && (s.Kind != 3 || y < land.Height(s.X, s.Z) + s.Size * .8)) return true;
			}
		}
		foreach (var b in data.Camp) if (Wall(x, z, b.X, b.Z, b.Tier)) return true;
		return false;
	}
	void ZoomBy(int direction)
	{
		zoom = direction<0 ? (zoom<=1.71f?0:Max(1.7f,zoom-.55f)) : (zoom==0?1.7f:Min(10,zoom+.55f));
	}
	void Camera(float dt)
	{
		V p = Pos(data.X, data.Z);
		float surface = FloorY(data.X, data.Z);
		data.Footing = surface;
		p.Y = Max(land.Level(data.X, data.Z) - .97f, surface) + lift;
		hero.Position = p;
		if (readingPlaque)
		{
			if (AtPlaque && !Flying) { InspectPlaque(); return; }
			readingPlaque = false;
		}
		if (zoom==0 && mode!="title")
		{
			hero.Visible=false;
			cam.Position=p+V.Up*1.56f;
			cam.Rotation=new(-pitch,-data.Yaw,0);
			return;
		}
		V look = p + V.Up * 1.38f;
		if (workshop) look += Forward.Cross(V.Up)*.87f;
		V ray = -Forward * Mathf.Cos(pitch) + V.Up * Mathf.Sin(pitch);
		float len = mode == "title" ? 8 : zoom;
		blockers.Clear(); foreach (var s in Nearby(data.X, data.Z, 21)) if (s.Kind <= 3 || s.Kind == 10) blockers.Add(s);
		for (float d = .45f; d < len; d += .22f)
		{
			V q = look + ray * d; double x = ox + (double)q.X, z = oz + (double)q.Z;
			if (q.Y < Max(land.Level(x, z) + .15, land.Height(x, z) + .23f) || q.Y < p.Y + 4 && CameraBlocked(x, z, q.Y)) { len = d; break; }
		}
		cam.Position = look + ray * len; cam.LookAt(look); hero.Visible = len > 1.08f;
	}
	public override void _Process(double delta)
	{
		float dt = Min(.05f, (float)delta); time += dt; flash -= dt;
		if (mode == "play" && Flying) Fly(dt);
		else if (mode == "play" && !loading)
		{
			Move(dt); data.Hour += dt / 60;
			if (data.Hour >= 24) { data.Hour -= 24; data.Day++; }
			saveTimer += dt; if (saveTimer > 28) Save();
		}
		Stream();
		if (mode != "pause")
		{
			if (Flying) FlightCamera(); else Camera(dt); Life(dt); Light(dt); Listen(dt);
			foreach (Node3D fire in GetTree().GetNodesInGroup("flames")) fire.Scale = new(1, .95f + .17f * Mathf.Sin(time * 14 + fire.Position.X) + .09f * Mathf.Cos(time * 22), 1);
			if (mode == "play" && !Flying) Interact();
		}
		ui.QueueRedraw();
		if (testing) Test();
		// `-- test ... gcstress`: a full collection every frame flushes out objects the engine still
		// uses after C# let go of them (rare races otherwise seen once in many runs).
		if (gcStress) { GC.Collect(); GC.WaitForPendingFinalizers(); }
	}
}
