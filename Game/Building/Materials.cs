using Godot;
using System;
using System.Collections.Generic;

// What workshop pieces cost (Content/pieces.json). Tom, 12 Dec 2026: full refunds on dismantling.
// One felled tree gives 5 wood, a gathered stone 2. A small 2 x 2 m hut (floor, three walls, a
// doorway, a roof) costs about 15 wood: three trees.
// Only pieces paid for refund (Timber.Paid), so creative mode cannot be turned into free materials,
// and pieces from saves made while the workshop was free do not refund either.
public partial class Main
{
    // Costs come from Content/pieces.json. The pack holds wood and stone so far.
    static (int Wood, int Stone) Cost(Part k, string material = null)
    {
        var cost = k.CostFor(material);
        return (cost.GetValueOrDefault("wood"), cost.GetValueOrDefault("stone"));
    }
    static string CostText(Part k, string material = null)
    {
        var (w, s) = Cost(k, material);
        return w > 0 && s > 0 ? $"{w} wood · {s} stone" : w > 0 ? $"{w} wood" : $"{s} stone";
    }
    bool Affordable(Part k, string material = null) => creative || data.Wood >= Cost(k, material).Wood && data.Stone >= Cost(k, material).Stone;
    string Shortfall(Part k, string material = null)
    {
        var (w, s) = Cost(k, material);
        string need = w > data.Wood && s > data.Stone ? $"{w - data.Wood} more wood and {s - data.Stone} more stone"
            : w > data.Wood ? $"{w - data.Wood} more wood" : $"{s - data.Stone} more stone";
        return $"Needs {need}";
    }
    void Spend(Part k, string material = null) { var (w, s) = Cost(k, material); data.Wood -= w; data.Stone -= s; }
    void Refund(Timber p)
    {
        if (!p.Paid) return;
        var (w, s) = Cost(p.Kind, p.Material); data.Wood += w; data.Stone += s;
        Tell(w > 0 && s > 0 ? $"+{w} wood   +{s} stone" : w > 0 ? $"+{w} wood" : $"+{s} stone");
    }
}
