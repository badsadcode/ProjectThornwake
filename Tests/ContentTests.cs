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
        // A save written before content files: pieces stored as numbers.
        var old=JsonSerializer.Deserialize<Journey>("{\"Pieces\":[{\"Kind\":3,\"X\":1,\"Y\":2,\"Z\":3,\"Angle\":0},{\"Kind\":16,\"X\":4,\"Y\":2,\"Z\":3,\"Angle\":0}]}");
        Check(old.Pieces.Select(p=>p.Kind.Id).OrderBy(i=>i).SequenceEqual(new[]{"gable","wall"}),"old saves load their pieces");
        var again=JsonSerializer.Deserialize<Journey>(JsonSerializer.Serialize(old));
        Check(again.Pieces.SetEquals(old.Pieces),"pieces round-trip by id");
    }
}
