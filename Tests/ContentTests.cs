using Godot;
using System;
using System.Linq;
using System.Text.Json;

// Content files (Content/pieces.json, Content/items.json) must be consistent, recipes must build
// the same meshes as the hand-made builders they replace, and old saves must still load.
public partial class Main
{
    void TestContent()
    {
        var parts=Part.All;
        Check(parts.Select(p=>p.Id).Distinct().Count()==parts.Count,"piece ids are unique");
        Check(Part.Categories.All(c=>parts.Any(p=>p.Category==c)) && parts.All(p=>Part.Categories.Contains(p.Category)),"every category has pieces and every piece a category");
        Check(parts.All(p=>p.Cost.Keys.All(Part.Items.ContainsKey)),"costs name known items");
        Check(parts.All(p=>p.MaterialCosts.Values.SelectMany(c=>c.Keys).All(Part.Items.ContainsKey)),"material costs name known items");
        Check(Part.Gather.Values.SelectMany(g=>g.Keys).All(Part.Items.ContainsKey),"gathering yields known items");
        // Recipes: known items, real stations, and every station has something to make.
        var recipes=Part.Recipes;
        Check(recipes.Select(r=>r.Id).Distinct().Count()==recipes.Count,"recipe ids are unique");
        Check(recipes.All(r=>r.Inputs.Keys.Concat(r.Outputs.Keys).All(Part.Items.ContainsKey)),"recipes name known items");
        Check(recipes.All(r=>r.Station=="hand" || Part.All.Any(p=>p.Id==r.Station && p.Type==PieceType.Fixture)),"recipes are made at real stations");
        Check(parts.Where(p=>p.Category=="Camp" && p.Rest==0).All(p=>Part.RecipesAt(p.Id).Any()),"every camp station has recipes");
        // Wedge walls close the side of a single-pitch roof: solid at the tall end, open at the low end.
        var wedge=Part.Get("steep_wedge_wall");
        Check(wedge.WedgeOutline && Sockets(wedge).Points.Length==4 && Inside(wedge,new Vector3(-.8f,1.6f,0),0) && !Inside(wedge,new Vector3(.8f,1.6f,0),0),"a wedge wall is solid at its tall end and open at its low end");
        // The Isles (v2's terrain, Isles.cs): a landing on dry ground near water, a real river at the river lookout,
        // heights in v3's range, the same land from the same seed, and tiles that build with plants and grass.
        var isles=new Land(911,false,true,true,true,true,true); isles.UseIsles();
        var landing=isles.Landing; var landWater=isles.Water(landing.X,landing.Z);
        Check(landWater.Bank>=14 && landWater.Bank<=83 && isles.Height(landing.X,landing.Z)>landWater.Level,"the Isles land you on dry ground near water");
        var riverView=isles.Viewpoint(0); var riverWater=isles.Water(riverView.X,riverView.Z,true);
        Check(riverWater.Bank<0 && riverWater.Flow.LengthSquared()>.5f,"the Isles' river lookout is on a flowing river");
        float lowest=float.MaxValue, highest=float.MinValue;
        for(int k=0;k<400;k++) { float y=isles.Height((k%20-10)*1300.0,(k/20-10)*1300.0); lowest=Mathf.Min(lowest,y); highest=Mathf.Max(highest,y); }
        Check(highest>120 && highest<420 && lowest<0,$"the Isles rise from the sea to hills and peaks ({lowest:0} to {highest:0} m)");
        var islesAgain=new Land(911,false,true,true,true,true,true); islesAgain.UseIsles();
        Check(islesAgain.Height(1234.5,-987.25)==isles.Height(1234.5,-987.25) && islesAgain.Landing==isles.Landing,"the same seed gives the same Isles");
        var tile=isles.Make(new((int)Mathf.Floor(landing.X/64f),(int)Mathf.Floor(landing.Z/64f),0));
        Check(tile.Things.Count>50 && tile.TuftAt.Count>20,$"an Isles tile builds with plants ({tile.Things.Count}) and grass ({tile.TuftAt.Count})");
        // No dead ends: everything a piece costs can be gathered (or hunted), or crafted from things that can.
        var reachable=Part.Gather.Values.SelectMany(g=>g.Keys).Append("raw_meat").ToHashSet();
        for(bool grew=true;grew;)
        {
            grew=false;
            foreach(var r in recipes) if(r.Inputs.Keys.All(reachable.Contains)) foreach(var o in r.Outputs.Keys) grew|=reachable.Add(o);
        }
        var needed=parts.SelectMany(p=>p.Cost.Keys.Concat(p.MaterialCosts.Values.SelectMany(c=>c.Keys))).Distinct().ToList();
        Check(needed.All(reachable.Contains),"everything a piece costs can be gathered or crafted"+string.Concat(needed.Where(i=>!reachable.Contains(i)).Select(i=>" (missing "+i+")")));
        Check(new[]{"plank","shingle","nail","lime","charcoal","rope"}.All(needed.Contains),"crafted goods are used in building costs");
        Check(Part.ItemOrder.All(i=>Part.Origin(i.Id)!=null),"every item says where it comes from");
        Check(Part.Origin("lime")=="made at a kiln" && Part.Origin("stone").StartsWith("from rocks") && Part.Origin("raw_meat")=="from hunting hares","lime is made at a kiln, stone comes from rocks, raw meat from hunting");
        // Thatch is the default roof, so a first roof needs no shingles; roofs saved before materials existed stay tile.
        var roofKind=Part.Get("roof");
        Check(roofKind.DefaultMaterial=="thatch" && !roofKind.CostFor(null).ContainsKey("shingle") && roofKind.CostFor("tile").ContainsKey("shingle"),"a new roof is thatch by default and needs no shingles");
        var oldRoof=JsonSerializer.Deserialize<Timber>("{\"Kind\":\"roof\",\"X\":1,\"Y\":0,\"Z\":1,\"Angle\":0}",new JsonSerializerOptions{Converters={new TimberJson()}});
        Check(oldRoof.Material=="tile","an old roof saved without a material still loads as tile");
        // The pack: saves from before it stored wood, stone, meals and raw meat as fields.
        var oldPack=JsonSerializer.Deserialize<Journey>("{\"Wood\":7,\"Stone\":3,\"Food\":1,\"Raw\":2}");
        Check(oldPack.Count("wood")==7 && oldPack.Count("stone")==3 && oldPack.Count("meal")==1 && oldPack.Count("raw_meat")==2,"old saves' wood, stone, meals and raw meat move into the pack");
        string written=JsonSerializer.Serialize(oldPack);
        Check(!written.Contains("\"Wood\"") && JsonSerializer.Deserialize<Journey>(written).Items.Count==4,"the pack is saved as items only");
        Check(new Journey().Count("meal")==2,"a new traveller sets out with two meals");
        Check(parts.All(p=>p.Materials.All(Part.MaterialsById.ContainsKey) && p.MaterialCosts.Keys.Concat(p.MaterialShapes.Keys).All(p.Materials.Contains)),"materials are defined and belong to their pieces");
        Check(parts.All(p=>p.Materials.All(m=>Build(p,m).points.Count>0)),"every piece builds in every material");
        // Folded roofs: the recipes reproduce the original hand-made roof, slate and thatch exactly.
        bool Same(Shape a,Shape b) => a.points.Count==b.points.Count &&
            a.points.Select(v=>v.Snapped(Vector3.One*.0001f).ToString()).OrderBy(x=>x).SequenceEqual(b.points.Select(v=>v.Snapped(Vector3.One*.0001f).ToString()).OrderBy(x=>x)) &&
            a.colors.Select(c=>c.ToHtml()).OrderBy(x=>x).SequenceEqual(b.colors.Select(c=>c.ToHtml()).OrderBy(x=>x));
        var roofPart=Part.Get("roof");
        Check(Same(Build(roofPart,"tile"),Hew("Roof")) && Same(Build(roofPart,"slate"),Hew("Slate")) && Same(Build(roofPart,"thatch"),Hew("Thatch")),"roof in tile, slate and thatch match the original pieces");
        var slots=parts.Where(p=>p.Slot>0).Select(p=>p.Slot).ToArray();
        Check(slots.Distinct().Count()==slots.Length && slots.All(s=>s is >=1 and <=8),"quick keys are unique and 1-8");
        Check(parts.All(p=>Build(p).points.Count>0),"every piece builds a mesh");
        foreach(var id in new[]{"post","beam"})
        {
            var recipe=FromRecipe(Part.Get(id).Recipe).points;
            var original=Hew(id=="post"?"Post":"Beam").points;
            Check(recipe.Count==original.Count && recipe.Zip(original).All(z=>z.First.IsEqualApprox(z.Second)),$"{id} recipe matches its original mesh");
        }
        // Sizes from the data drive joints, collision and rise.
        var half=Part.Get("half_floor");
        Check(half.Joints[0].IsEqualApprox(new Godot.Vector3(0,0,.5f)) && Inside(half,new Godot.Vector3(.9f,-.05f,.45f),0) && !Inside(half,new Godot.Vector3(0,-.05f,.7f),0),"half floor is 2 x 1 m");
        var narrow=Part.Get("narrow_wall");
        Check(Inside(narrow,new Godot.Vector3(.45f,1,0),0) && !Inside(narrow,new Godot.Vector3(.7f,1,0),0) && narrow.Joints[2].IsEqualApprox(new Godot.Vector3(.5f,0,0)),"narrow wall is 1 m wide");
        var steep=Part.Get("steep_stairs");
        Check(Mathf.IsEqualApprox(Top(steep,0,-.5f),2) && Mathf.IsEqualApprox(Top(steep,0,.5f),0) && Mathf.IsEqualApprox(Top(Part.Get("stairs"),0,-1),2),"stairs climb their rise across their depth");
        var low=Part.Get("low_gable");
        Check(Inside(low,new Godot.Vector3(0,.4f,0),0) && !Inside(low,new Godot.Vector3(.9f,.4f,0),0),"low gable follows its outline");
        Check(Part.Get("log_foundation").Feet.Length==4 && Part.Get("floor").Feet.Length==0,"foundations have feet, floors do not");

        // Snapping follows each deck edge's direction, at any angle.
        Godot.Vector3 Snap(string host,string piece,Godot.Vector3 aim,out float turned)
        {
            ox=0; oz=0; selected=Part.Get(piece); socket=-1; anchorOffset=0; twist=0;
            var t=Connect(new Timber(Part.Get(host),0,0,0,0),aim); turned=Mathf.PosMod(angle,Mathf.Tau); return t;
        }
        Check(Snap("floor","floor",new Godot.Vector3(0,0,-.98f),out _).IsEqualApprox(new Godot.Vector3(0,0,-2)),"a floor extends forward from a floor edge");
        Check(Snap("floor","floor",new Godot.Vector3(.98f,0,0),out _).IsEqualApprox(new Godot.Vector3(2,0,0)) &&
              Snap("floor","floor",new Godot.Vector3(-.98f,0,0),out _).IsEqualApprox(new Godot.Vector3(-2,0,0)),"a floor extends sideways from a floor edge (was placed on top)");
        Check(Snap("floor","stairs",new Godot.Vector3(.98f,0,0),out _).IsEqualApprox(new Godot.Vector3(2,-2,0)),"stairs hang from a floor's side edge by their top");
        var across=Snap("triangle_floor","triangle_floor",new Godot.Vector3(.05f,0,-.05f),out float a1);
        Check(across.DistanceTo(new Godot.Vector3(.7071f,0,-.7071f))<.01f,"a triangle extends outward across a triangle's long edge");
        Snap("triangle_floor","diagonal_wall",new Godot.Vector3(.05f,0,-.05f),out float a2);
        Check(Mathf.IsEqualApprox(Mathf.PosMod(a2,Mathf.Pi),Mathf.Pi*.75f),"a diagonal wall runs along a triangle's long edge");
        // Roof profiles: heights at any point, and roofs that continue sideways keep their orientation.
        bool Near(float a,float b) => Mathf.Abs(a-b)<.001f;
        Check(Near(Top(Part.Get("ridge"),0,0),.5f) && Near(Top(Part.Get("ridge"),0,1),0) && Near(Top(Part.Get("ridge"),0,-1),0),"a ridge peaks along its middle");
        var hip=Part.Get("steep_outer_corner");
        Check(Near(Top(hip,-1,-1),2) && Near(Top(hip,1,1),0) && Near(Top(hip,1,-1),0) && Near(Top(hip,-1,1),0),"an outer corner rises to its inner corner");
        var valley=Part.Get("inner_corner");
        Check(Near(Top(valley,1,1),0) && Near(Top(valley,-1,1),1) && Near(Top(valley,1,-1),1),"an inner corner falls to its valley");
        Check(Near(Top(Part.Get("roof_peak"),0,0),.5f) && Near(Top(Part.Get("roof_peak"),1,0),0),"a roof peak is a pyramid");
        var sideways=Snap("ridge","ridge",new Godot.Vector3(.98f,0,0),out float ridgeAngle);
        Check(sideways.IsEqualApprox(new Godot.Vector3(2,0,0)) && Near(Mathf.PosMod(ridgeAngle,Mathf.Tau),0),"a ridge continues sideways along its line");
        var slope=Snap("roof","roof",new Godot.Vector3(.98f,.5f,0),out float slopeAngle);
        Check(slope.IsEqualApprox(new Godot.Vector3(2,0,0)) && Near(Mathf.PosMod(slopeAngle,Mathf.Tau),0),"a roof continues its slope sideways");
        var downhill=Snap("roof","roof",new Godot.Vector3(0,0,.98f),out float downAngle);
        Check(downhill.IsEqualApprox(new Godot.Vector3(0,-1,2)) && Near(Mathf.PosMod(downAngle,Mathf.Tau),0),"a roof continues downhill from its eave");
        Snap("floor","floor",new Godot.Vector3(.98f,0,0),out float floorAngle);
        Check(Near(Mathf.PosMod(floorAngle,Mathf.Tau),0),"a floor beside a floor keeps its planks' direction");

        var tri=Part.Get("triangle_floor");
        Check(tri.Covers(-.5f,.5f,0) && !tri.Covers(.5f,-.5f,0) && tri.Feet.Length==0 && Part.Get("triangle_foundation").Feet.Length==3,"triangles cover their half of the square");

        // A save written before content files: pieces stored as numbers.
        var old=JsonSerializer.Deserialize<Journey>("{\"Pieces\":[{\"Kind\":3,\"X\":1,\"Y\":2,\"Z\":3,\"Angle\":0},{\"Kind\":16,\"X\":4,\"Y\":2,\"Z\":3,\"Angle\":0}]}");
        Check(old.Pieces.Select(p=>p.Kind.Id).OrderBy(i=>i).SequenceEqual(new[]{"gable","wall"}),"old saves load their pieces");
        var again=JsonSerializer.Deserialize<Journey>(JsonSerializer.Serialize(old));
        Check(again.Pieces.SetEquals(old.Pieces),"pieces round-trip by id");
        // Retired ids load as a piece in a material, by name or by the oldest numbers (17 was thatch).
        var retired=JsonSerializer.Deserialize<Journey>("{\"Pieces\":[{\"Kind\":\"steep_slate\",\"X\":1,\"Y\":2,\"Z\":3,\"Angle\":0},{\"Kind\":17,\"X\":4,\"Y\":2,\"Z\":3,\"Angle\":0}]}");
        Check(retired.Pieces.Any(p=>p.Kind.Id=="steep_roof" && p.Material=="slate") && retired.Pieces.Any(p=>p.Kind.Id=="roof" && p.Material=="thatch"),"retired roof pieces load as roofs in their material");
        var kept=JsonSerializer.Deserialize<Journey>(JsonSerializer.Serialize(retired));
        Check(kept.Pieces.SetEquals(retired.Pieces),"materials survive a save");
    }
}
