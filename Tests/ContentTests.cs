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
        Check(parts.All(p=>p.Cost.Keys.All(k=>k is "wood" or "stone")),"costs use items the pack can hold (wood, stone)");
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
        Check(Mathf.IsEqualApprox(Rise(steep,-.5f),2) && Mathf.IsEqualApprox(Rise(steep,.5f),0) && Mathf.IsEqualApprox(Rise(Part.Get("stairs"),-1),2),"stairs climb their rise across their depth");
        var low=Part.Get("low_gable");
        Check(Inside(low,new Godot.Vector3(0,.4f,0),0) && !Inside(low,new Godot.Vector3(.9f,.4f,0),0),"low gable follows its outline");
        Check(Part.Get("log_foundation").Feet.Length==4 && Part.Get("floor").Feet.Length==0,"foundations have feet, floors do not");

        // A save written before content files: pieces stored as numbers.
        var old=JsonSerializer.Deserialize<Journey>("{\"Pieces\":[{\"Kind\":3,\"X\":1,\"Y\":2,\"Z\":3,\"Angle\":0},{\"Kind\":16,\"X\":4,\"Y\":2,\"Z\":3,\"Angle\":0}]}");
        Check(old.Pieces.Select(p=>p.Kind.Id).OrderBy(i=>i).SequenceEqual(new[]{"gable","wall"}),"old saves load their pieces");
        var again=JsonSerializer.Deserialize<Journey>(JsonSerializer.Serialize(old));
        Check(again.Pieces.SetEquals(old.Pieces),"pieces round-trip by id");
    }
}
