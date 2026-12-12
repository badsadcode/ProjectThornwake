using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.Math;
using V = Godot.Vector3;

// Structural support, the "simple chain" rule agreed with Tom on 12 Dec 2026:
// a piece stands if one of its joint points touches the ground, or if it touches a piece that
// stands (joints meeting, or a joint resting inside the other piece). No spans, no stresses.
// Placement is refused without support; dismantling is refused if it would leave pieces hanging.
// Creative mode (F7) ignores both. Pieces from older saves stay even if they float.
public partial class Main
{
    const float GroundReach = .35f;   // a joint this close above the ground (or below it) touches it
    const float JointMeet = .1f;      // joint points closer than this are joined
    const float RestMargin = .1f;     // a joint this close to another piece's volume rests on it

    HashSet<Timber> supportCache;
    (HashSet<Timber> Set, int Count) supportKey;

    // Every piece that stands, recomputed when the set of pieces changes.
    HashSet<Timber> Standing
    {
        get
        {
            if (supportCache == null || !ReferenceEquals(supportKey.Set, data.Pieces) || supportKey.Count != data.Pieces.Count)
            {
                supportCache = StandingWithout(null);
                supportKey = (data.Pieces, data.Pieces.Count);
            }
            return supportCache;
        }
    }

    // Joint points in absolute world coordinates (doubles: pieces can be kilometres from the origin).
    static (double X, double Y, double Z)[] WorldJoints(Timber p)
    {
        var local = p.Kind.Joints;
        var world = new (double, double, double)[local.Length];
        for (int i = 0; i < local.Length; i++)
        {
            V q = Turn(local[i], p.Angle);
            world[i] = (p.X + q.X, p.Y + q.Y, p.Z + q.Z);
        }
        return world;
    }

    // Ground contact per piece, cached: the terrain under a piece does not change (until terraforming,
    // which must clear this). Reset when the world changes.
    readonly Dictionary<Timber, bool> groundContact = new();
    Land groundedLand;
    static IEnumerable<(double X, double Y, double Z)> WorldFeet(Timber p) =>
        p.Kind.Feet.Select(f => { V q = Turn(f, p.Angle); return (p.X + q.X, p.Y + (double)q.Y, p.Z + q.Z); });
    bool OnGround(Timber p)
    {
        if (groundedLand != land) { groundContact.Clear(); groundedLand = land; }
        if (groundContact.TryGetValue(p, out bool known)) return known;
        bool touching = WorldJoints(p).Concat(WorldFeet(p)).Any(j => land.Height(j.X, j.Z) >= j.Y - GroundReach);
        if (data.Pieces.Contains(p)) groundContact[p] = touching;   // only cache real pieces, not the moving ghost
        return touching;
    }

    // Do two pieces touch: a shared joint, or a joint of one resting inside the other.
    static bool Touch(Timber a, Timber b)
    {
        if (Abs(a.X - b.X) > 4.5 || Abs(a.Z - b.Z) > 4.5 || Abs(a.Y - b.Y) > 4.5) return false;
        var ja = WorldJoints(a); var jb = WorldJoints(b);
        foreach (var p in ja)
            foreach (var q in jb)
                if (Abs(p.X - q.X) < JointMeet && Abs(p.Y - q.Y) < JointMeet && Abs(p.Z - q.Z) < JointMeet) return true;
        return Rests(ja, b) || Rests(jb, a);
    }
    static bool Rests((double X, double Y, double Z)[] points, Timber host)
    {
        foreach (var p in points)
        {
            V q = Turn(new V((float)(p.X - host.X), (float)(p.Y - host.Y), (float)(p.Z - host.Z)), -host.Angle);
            if (Inside(host.Kind, q, RestMargin)) return true;
        }
        return false;
    }

    // The chain outward from every grounded piece, optionally pretending one piece is gone.
    HashSet<Timber> StandingWithout(Timber gone)
    {
        var pieces = data.Pieces.Where(p => p != gone).ToList();
        // Neighbours via 4 m buckets, so the chain is not quadratic in the number of pieces.
        var buckets = new Dictionary<(long, long), List<Timber>>();
        foreach (var p in pieces) (buckets.TryGetValue(Cell4(p), out var l) ? l : buckets[Cell4(p)] = new()).Add(p);
        var standing = new HashSet<Timber>();
        var frontier = new Queue<Timber>();
        foreach (var p in pieces)
            if (OnGround(p)) { standing.Add(p); frontier.Enqueue(p); }
        while (frontier.TryDequeue(out var p))
        {
            var (cx, cz) = Cell4(p);
            for (long i = cx - 1; i <= cx + 1; i++) for (long j = cz - 1; j <= cz + 1; j++)
            {
                if (!buckets.TryGetValue((i, j), out var near)) continue;
                foreach (var n in near)
                    if (!standing.Contains(n) && Touch(p, n)) { standing.Add(n); frontier.Enqueue(n); }
            }
        }
        return standing;
    }
    static (long, long) Cell4(Timber p) => ((long)Floor(p.X / 4), (long)Floor(p.Z / 4));

    // Would a new piece stand where the ghost is?
    bool WouldStand(Timber candidate) =>
        OnGround(candidate) || Standing.Any(p => Touch(candidate, p));

    // How many standing pieces would be left hanging if this one were taken down.
    int LeftHanging(Timber piece)
    {
        if (!Standing.Contains(piece)) return 0;
        var after = StandingWithout(piece);
        return Standing.Count(p => p != piece && !after.Contains(p));
    }
}
