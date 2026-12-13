using Godot;
using System;
using System.Linq;
using System.Collections.Generic;

// What workshop pieces cost (Content/pieces.json). Tom, 12 Dec 2026: full refunds on dismantling.
// Costs may name any item in Content/items.json. One felled tree gives 5 wood, a gathered stone 2. A small 2 x 2 m hut (floor, three walls, a
// doorway, a roof) costs about 15 wood: three trees.
// Only pieces paid for refund (Timber.Paid), so creative mode cannot be turned into free materials,
// and pieces from saves made while the workshop was free do not refund either.
public partial class Main
{
    // Costs come from Content/pieces.json. The pack holds wood and stone so far.
    static IReadOnlyDictionary<string, int> Cost(Part k, string material = null) => k.CostFor(material);
    // "1 branch", "3 branches", "2 wood": the item's own words from Content/items.json.
    static string ItemWord(string item, int n) =>
        Part.Items.TryGetValue(item, out var it) ? (n == 1 ? it.Name.ToLowerInvariant() : it.Plural) : item;
    static string CostText(Part k, string material = null) =>
        string.Join(" · ", Cost(k, material).Select(c => $"{c.Value} {ItemWord(c.Key, c.Value)}"));
    bool Affordable(Part k, string material = null) => creative || Cost(k, material).All(c => data.Count(c.Key) >= c.Value);
    string Shortfall(Part k, string material = null) => Needs(Cost(k, material));
    // "Needs 2 more lime (made at a kiln) and 1 more nail (made at a forge)": what is missing, and where it comes from.
    string Needs(IReadOnlyDictionary<string, int> cost) =>
        "Needs " + string.Join(" and ", cost.Where(c => data.Count(c.Key) < c.Value)
            .Select(c => $"{c.Value - data.Count(c.Key)} more {ItemWord(c.Key, c.Value - data.Count(c.Key))}"
                + (Part.Origin(c.Key) is { } from ? $" ({from})" : "")));
    void Spend(Part k, string material = null) { foreach (var (item, n) in Cost(k, material)) data.Add(item, -n); }
    void Refund(Timber p)
    {
        if (!p.Paid) return;
        var cost = Cost(p.Kind, p.Material);
        foreach (var (item, n) in cost) data.Add(item, n);
        Tell(string.Join("   ", cost.Select(c => $"+{c.Value} {ItemWord(c.Key, c.Value)}")));
    }
}
