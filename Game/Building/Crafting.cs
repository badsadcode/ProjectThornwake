using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// Crafting from Content/recipes.json: E at a station opens its recipes, C opens hand crafting
// anywhere. Number keys craft, Esc / E / C close, and walking away from a station closes it.
public partial class Main
{
    string craftingAt;   // a station piece id, "hand", or null when closed
    const float StationReach = 2.6f;

    List<Recipe> CraftList => craftingAt == null ? [] : Part.RecipesAt(craftingAt).ToList();

    // The nearest built station that has recipes, within reach.
    Timber NearStation() => rendered.Keys
        .Where(p => p.Kind.Type == PieceType.Fixture && Dist(p.X, p.Z) < StationReach && Part.RecipesAt(p.Kind.Id).Any())
        .OrderBy(p => Dist(p.X, p.Z)).FirstOrDefault();

    bool CanCraft(Recipe r) => r.Inputs.All(i => data.Count(i.Key) >= i.Value);
    static string Amounts(IReadOnlyDictionary<string, int> items) => string.Join("  ", items.Select(i => $"{i.Value} {ItemWord(i.Key, i.Value)}"));

    void Craft(Recipe r)
    {
        if (!CanCraft(r))
        {
            Tell("Needs " + string.Join(" and ", r.Inputs.Where(i => data.Count(i.Key) < i.Value)
                .Select(i => $"{i.Value - data.Count(i.Key)} more {ItemWord(i.Key, i.Value - data.Count(i.Key))}")));
            return;
        }
        foreach (var (item, n) in r.Inputs) data.Add(item, -n);
        foreach (var (item, n) in r.Outputs) data.Add(item, n);
        Do("Craft");
        Tell(string.Join("   ", r.Outputs.Select(o => $"+{o.Value} {ItemWord(o.Key, o.Value)}")));
    }

    // Keys while a crafting list is open. Returns true when the key was used.
    bool CraftingKey(Key key)
    {
        if (craftingAt == null) return false;
        if (key is Key.Escape or Key.E or Key.C or Key.Tab) { craftingAt = null; return true; }
        if (key >= Key.Key1 && key <= Key.Key9)
        {
            var list = CraftList;
            int i = (int)key - (int)Key.Key1;
            if (i < list.Count) Craft(list[i]);
            return true;
        }
        return false;   // movement and everything else carry on
    }

    partial class Hud
    {
        void CraftingPanel()
        {
            Main g = game;
            var list = g.CraftList;
            string title = g.craftingAt == "hand" ? "Craft by hand" : Part.Get(g.craftingAt).Name;
            float h = 112 + 46 * Math.Max(1, list.Count);
            Panel(400, 230, 800, h, .9f);
            Text(title, 430, 274, 27, gold, true);
            if (list.Count == 0) Text("Nothing to make here yet", 430, 330, 21, paper);
            for (int i = 0; i < list.Count; i++)
            {
                var r = list[i];
                bool can = g.CanCraft(r);
                float y = 326 + 46 * i;
                Text($"{i + 1}   {r.Name}", 430, y, 22, can ? paper : new Color(paper, .5f), true);
                Text($"{Amounts(r.Inputs)}   →   {Amounts(r.Outputs)}", 700, y, 19, can ? paper : new Color("ff997c"));
            }
            Text("1–9   Craft      Esc   Close", 800, 230 + h - 24, 18, new Color(paper, .7f), false, true);
        }
    }
}
