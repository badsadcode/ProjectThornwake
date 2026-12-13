using Godot;
using System.Collections.Generic;
using System.Linq;
using static System.Math;
using V = Godot.Vector3;

// Grass like v2's (Tom, 13 Dec 2026: "grass like in the original Thornwake, for distribution and density"):
// about 1.3 short tufts per m² on open ground, a third of that under forest, none on steep, wet, sandy or
// snowy ground. Built with each near (LOD 0) tile, off the main thread, from the tile's own 2 m mesh grid:
// heights follow the drawn triangles (same diagonal as Shape.Quad), colours the ground beneath, a little
// lighter and greener so a meadow reads as grass. World.Mount draws them, skipping ground under floors.
partial class Land
{
    const float TuftCell = .88f;   // one chance per cell: ~1.3 per m² where nothing thins them

    // grid: (Span/2+1)² vertex heights; colour and shore (metres above water) per 2 m square.
    void Tufts(Tile t, int x0, int z0, float[] grid, Color[] colour, float[] shore)
    {
        const int side = Span / 2 + 1, squares = Span / 2;
        var cover = new float[squares * squares];
        for (int q = 0; q < cover.Length; q++)
        {
            int qx = q % squares, qz = q / squares;
            float a = grid[qz * side + qx], b = grid[qz * side + qx + 1], c = grid[(qz + 1) * side + qx + 1], d = grid[(qz + 1) * side + qx];
            // The hillside's lean over 8 m, so v3's fine 2 m bumps do not count as steep ground.
            int l = Max(qx - 1, 0), r = Min(qx + 3, side - 1), n = Max(qz - 1, 0), f = Min(qz + 3, side - 1);
            float sx = (grid[qz * side + r] - grid[qz * side + l]) / ((r - l) * 2f), sz = (grid[f * side + qx] - grid[n * side + qx]) / ((f - n) * 2f);
            float slope = Mathf.Sqrt(sx * sx + sz * sz);   // rise per metre
            var col = colour[q];
            float light = .3f * col.R + .59f * col.G + .11f * col.B, warm = col.R - col.G;
            double forest = S((Noise(x0 + qx * 2 + 1 + 343, z0 + qz * 2 + 1, 75) - .29) * 2.8);
            cover[q] = (float)(S((1 - slope) / .3)             // thinning from ~35°, none past ~45° (v3's hills are steeper than v2's)
                * S((shore[q] - 1.3) / .5)                     // none in water or on the beach
                * (1 - .65 * forest)                           // thin under trees
                * S((.74 - light) / .06)                       // none on snow or pale sand
                * (1 - .75 * S((warm - .05) / .05)));          // sparse on red rock and dry ground
        }
        int cells = (int)(Span / TuftCell);
        for (int j = 0; j < cells; j++)
            for (int i = 0; i < cells; i++)
            {
                uint h = Hash((int)Round(x0 / TuftCell) + i, (int)Round(z0 / TuftCell) + j), g = Hash((int)(h & 0xffffff), 977);
                float x = (i + (h & 1023) / 1024f) * TuftCell, z = (j + (h >> 10 & 1023) / 1024f) * TuftCell;
                if (x >= Span || z >= Span) continue;
                int qx = (int)(x / 2), qz = (int)(z / 2), sq = qz * squares + qx;
                if ((g & 1023) / 1024f > cover[sq] * .9f) continue;
                float u = x / 2 - qx, v = z / 2 - qz;
                float a = grid[qz * side + qx], b = grid[qz * side + qx + 1], c = grid[(qz + 1) * side + qx + 1], d = grid[(qz + 1) * side + qx];
                float y = u >= v ? a + u * (b - a) + v * (c - b) : a + u * (c - d) + v * (d - a);
                float scale = .9f + .9f * (g >> 10 & 1023) / 1024f, spin = (g >> 20 & 1023) / 1024f * Mathf.Tau;
                t.TuftAt.Add(new(new Basis(V.Up, spin).Scaled(V.One * scale), new V(x, y - .02f, z)));
                // Halfway between the ground beneath and v2's grass green, so tufts read against the soil.
                var ground = colour[sq];
                t.TuftColor.Add(ground.Lerp(new Color("7f9a4c"), .5f));
            }
    }
}

public partial class Main
{
    // The tile's grass as one multimesh, near tiles only (fades out past 75 m like the other small plants),
    // leaving out tufts under floors, foundations and stairs so grass never pokes through a floor.
    void Tufts(Node3D node, Tile tile, int cellX, int cellZ)
    {
        if (tile.TuftAt.Count == 0) return;
        double wx = cellX * 64, wz = cellZ * 64;
        var decks = data.Pieces.Where(p => p.Kind.Deck && p.X > wx - 4 && p.X < wx + 68 && p.Z > wz - 4 && p.Z < wz + 68).ToList();
        var keep = new List<int>(tile.TuftAt.Count);
        for (int i = 0; i < tile.TuftAt.Count; i++)
        {
            var at = tile.TuftAt[i].Origin;
            if (decks.Count > 0 && decks.Any(p =>
            {
                var q = Turn(new V((float)(wx + at.X - p.X), 0, (float)(wz + at.Z - p.Z)), -p.Angle);
                return p.Kind.Covers(q.X, q.Z, .25f);
            })) continue;
            keep.Add(i);
        }
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = tuft, InstanceCount = keep.Count };
        for (int n = 0; n < keep.Count; n++) { mm.SetInstanceTransform(n, tile.TuftAt[keep[n]]); mm.SetInstanceColor(n, tile.TuftColor[keep[n]]); }
        var batch = Add(node, new MultiMeshInstance3D { Multimesh = mm, Name = "Tufts" });
        batch.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        batch.VisibilityRangeEnd = 75;
    }

    // Building or dismantling a deck re-mounts its tile, so the grass under it comes and goes.
    void RegrowTufts(double x, double z)
    {
        if (loaded.TryGetValue(((int)Floor(x / 64), (int)Floor(z / 64)), out var tile)) Mount(tile.key, tile.tile);
    }
}
