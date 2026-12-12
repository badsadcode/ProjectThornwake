using Godot;
using System;

// What each workshop piece costs, decided with Tom on 12 Dec 2026: full refunds on dismantling.
// One felled tree gives 5 wood, a gathered stone 2. A small 2 x 2 m hut (floor, three walls, a
// doorway, a roof) costs about 15 wood: three trees.
// Only pieces paid for refund (Timber.Paid), so creative mode cannot be turned into free materials,
// and pieces from saves made while the workshop was free do not refund either.
public partial class Main
{
    static (int Wood, int Stone) Cost(Part k) => k switch
    {
        Part.Post or Part.Beam or Part.Rail => (1, 0),
        Part.Floor or Part.Slats or Part.HalfWall or Part.CrossFrame or Part.Portico or Part.Doorway
            or Part.Roof or Part.Thatch or Part.Gable => (2, 0),
        Part.Wall or Part.Window or Part.Stairs => (3, 0),
        Part.Shutter => (4, 0),
        Part.Slate => (1, 2),
        Part.Flagstone => (0, 3),
        Part.Masonry => (0, 4),
        _ => (2, 0)
    };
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
