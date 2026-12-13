using System.Linq;

// Camp pieces from the workshop (Content/pieces.json): a piece with "warm" (the campfire) restores
// vitality nearby, and one with "rest" (the lean-to) is somewhere to sleep and counts as home.
// Cooking at a campfire is an ordinary recipe at the "campfire" station (Content/recipes.json).
// The older quick camps (keys 1/2, upgraded with U) keep working alongside these.
public partial class Main
{
    const float ShelterReach = 3.2f, WarmthReach = 4.5f;

    Timber NearShelter() => rendered.Keys.Where(p => p.Kind.Rest > 0 && Dist(p.X, p.Z) < ShelterReach)
        .OrderBy(p => Dist(p.X, p.Z)).FirstOrDefault();

    bool NearWarmth() => rendered.Keys.Any(p => p.Kind.Warm && Dist(p.X, p.Z) < WarmthReach);

    // How much a night's sleep here restores: the better of a quick camp and a built shelter; 0 = nowhere to sleep.
    int RestHere() => System.Math.Max(close?.Tier > 0 ? close.Tier * 9 : 0, NearShelter()?.Kind.Rest ?? 0);

    // Where you wake when exhausted: your newest quick camp, else the built shelter nearest you, else the landing.
    (double X, double Z)? Home()
    {
        var camp = data.Camp.LastOrDefault(b => b.Tier > 0);
        if (camp != null) return (camp.X, camp.Z);
        double x = data.X, z = data.Z;
        var shelter = data.Pieces.Where(p => p.Kind.Rest > 0)
            .OrderBy(p => (p.X - x) * (p.X - x) + (p.Z - z) * (p.Z - z)).FirstOrDefault();
        return shelter == null ? null : (shelter.X, shelter.Z);
    }
}
