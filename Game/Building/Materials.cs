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
    static (int Wood, int Stone) Cost(Part k) => (k.Cost.GetValueOrDefault("wood"), k.Cost.GetValueOrDefault("stone"));
    static string CostText(Part k)
    {
        var (w, s) = Cost(k);
        return w > 0 && s > 0 ? $"{w} wood · {s} stone" : w > 0 ? $"{w} wood" : $"{s} stone";
    }
    bool Affordable(Part k) => creative || data.Wood >= Cost(k).Wood && data.Stone >= Cost(k).Stone;
    string Shortfall(Part k)
    {
        var (w, s) = Cost(k);
        string need = w > data.Wood && s > data.Stone ? $"{w - data.Wood} more wood and {s - data.Stone} more stone"
            : w > data.Wood ? $"{w - data.Wood} more wood" : $"{s - data.Stone} more stone";
        return $"Needs {need}";
    }
    void Spend(Part k) { var (w, s) = Cost(k); data.Wood -= w; data.Stone -= s; }
    void Refund(Timber p)
    {
        if (!p.Paid) return;
        var (w, s) = Cost(p.Kind); data.Wood += w; data.Stone += s;
        Tell(w > 0 && s > 0 ? $"+{w} wood   +{s} stone" : w > 0 ? $"+{w} wood" : $"+{s} stone");
    }
}
