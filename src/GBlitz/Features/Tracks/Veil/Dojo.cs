using System.Numerics;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Veil;

/// <summary>
/// The hall of the mechanical swordsmen: long and dark, on a stone base above the city, lit by UV paint and violet
/// lanterns, with tall red pillars, cloth banners, and a torn veil of blossoms at its far end.
/// </summary>
internal static class Dojo
{
    /// <summary>The floor's distance below the road; the statues' plinths stand on it.</summary>
    public const float FloorDepth = 0.9f;

    private const float Half = 32; // from the middle of the road to the walls
    private const float Overhang = 40; // of the hall beyond the blades' stretch, at both ends
    private const float Ceiling = 46; // above the road: the master's helmet reaches up to 40
    private const float Bay = 40; // between two pillars

    public static void Build(Track track, VeilMeshes meshes)
    {
        var frame = track.FrameAt(BlacklightVeil.DojoStart);
        var length = BlacklightVeil.DojoEnd - BlacklightVeil.DojoStart;
        // the stretch is straight and level: along +Z from its start, X across
        var place = Matrix4x4.CreateWorld(frame.Position, -frame.Forward, Vector3.UnitY);
        var (from, to) = (-Overhang, length + Overhang);
        var ground = -frame.Position.Y;
        var half = track.Layout.HalfWidth;

        // the floor beside the road, and the base it stands on
        foreach (var side in (ReadOnlySpan<float>)[-1, 1])
        {
            var (near, far) = (side * (half + 1), side * Half);
            meshes.Wood.Box(
                new(MathF.Min(near, far), -FloorDepth - 0.6f, from),
                new(MathF.Max(near, far), -FloorDepth, to),
                place
            );
            meshes.Stone.Box(
                new(side * Half - 1, ground, from),
                new(side * Half + 1, -FloorDepth, to),
                place
            );
        }

        meshes.Wood.Box(new(-half - 1, -4, from), new(half + 1, -3.4f, to), place);

        for (var z = from; z <= to + 1; z += Bay)
        {
            foreach (var side in (ReadOnlySpan<float>)[-1, 1])
            {
                var x = side * (Half - 2);
                meshes.Lacquer.Box(
                    new(x - 1.2f, -1, z - 1.2f),
                    new(x + 1.2f, Ceiling, z + 1.2f),
                    place
                );
                meshes.Violet.Box(
                    new(x - 1.3f, 5, z - 1.3f),
                    new(x + 1.3f, 5.35f, z + 1.3f),
                    place
                );
                var lantern = Vector3.Transform(
                    new Vector3(side * (Half - 5), -FloorDepth, z + Bay / 2),
                    place
                );
                Props.StoneLantern(meshes, lantern);
            }

            // beams across, high above, with a paper lantern under some
            meshes.Lacquer.Box(
                new(-Half, Ceiling - 2, z - 0.8f),
                new(Half, Ceiling, z + 0.8f),
                place
            );
        }

        AddAlcoves(track, meshes, place);
        AddWalls(meshes, place, from, to);
        AddRoof(meshes, place, from, to);
        AddGate(meshes, place, from, half);
        AddGate(meshes, place, to, half);
        AddVeil(meshes, place, to - 2, half);
    }

    /// <summary>A frame of UV light behind every statue beside the road, so that its shape stands out.</summary>
    private static void AddAlcoves(Track track, VeilMeshes meshes, in Matrix4x4 place)
    {
        foreach (var blade in Statues.Sides.Concat(Statues.High))
        {
            var z = blade.Distance - BlacklightVeil.DojoStart;
            // the hall's own X points to the left of the road
            var side = -MathF.Sign(blade.Pivot);
            var x = side * (track.Layout.HalfWidth + 11);
            foreach (var edge in (ReadOnlySpan<float>)[-6.2f, 5.7f])
            {
                meshes.Violet.Box(
                    new(x - 0.1f, -FloorDepth, z + edge),
                    new(x + 0.1f, 15, z + edge + 0.5f),
                    place
                );
            }

            meshes.Violet.Box(new(x - 0.1f, 14.5f, z - 6.2f), new(x + 0.1f, 15, z + 6.2f), place);
            // lit from behind, so that the armour stands out against it
            var back = x + side * 0.3f;
            meshes.Backlight.Box(
                new(back - 0.1f, -FloorDepth, z - 5.7f),
                new(back + 0.1f, 14.5f, z + 5.7f),
                place
            );
            meshes.Violet.Box(
                new(side * (track.Layout.HalfWidth + 1.2f) - 0.15f, -FloorDepth, z - 3),
                new(side * (track.Layout.HalfWidth + 1.2f) + 0.15f, -FloorDepth + 0.1f, z + 3),
                place
            );
        }
    }

    /// <summary>Dark wood with windows of lattice; between them banners, and the crane in paint that only UV light shows.</summary>
    private static void AddWalls(VeilMeshes meshes, in Matrix4x4 place, float from, float to)
    {
        var bays = (int)((to - from) / Bay);
        foreach (var side in (ReadOnlySpan<float>)[-1, 1])
        {
            var x = side * Half;
            var inward = Vector3.TransformNormal(new Vector3(-side, 0, 0), place);
            meshes.Wood.Box(new(x - 0.3f, -FloorDepth, from), new(x + 0.3f, 13, to), place);
            meshes.Wood.Box(new(x - 0.3f, 30, from), new(x + 0.3f, Ceiling, to), place);
            meshes.Violet.Box(
                new(x - side * 0.35f - 0.05f, 12.6f, from),
                new(x - side * 0.35f + 0.05f, 12.9f, to),
                place
            );
            for (var z = from; z < to; z += 4)
            {
                // lattice: the city shows between
                meshes.Wood.Box(new(x - 0.15f, 13, z), new(x + 0.15f, 30, z + 0.4f), place);
            }

            for (var bay = 0; bay < bays; bay++)
            {
                var z = from + (bay + 0.5f) * Bay;
                if ((bay + (side > 0 ? 1 : 0)) % 2 == 0)
                {
                    var at = Vector3.Transform(new Vector3(x - side * 0.6f, 12, z), place);
                    meshes.Boards.AddMural(at, inward, 20);
                }
                else
                {
                    var at = x - side * 2.5f;
                    meshes.Cloth.Box(
                        new(at - 0.1f, 9, z - 3.5f),
                        new(at + 0.1f, 36, z + 3.5f),
                        place
                    );
                    meshes.Violet.Box(
                        new(at - 0.15f, 9, z - 3.5f),
                        new(at + 0.15f, 9.3f, z + 3.5f),
                        place
                    );
                }
            }
        }
    }

    private static void AddRoof(VeilMeshes meshes, in Matrix4x4 place, float from, float to)
    {
        const float eaves = Half + 8;
        const float ridge = 16;
        foreach (var side in (ReadOnlySpan<float>)[-1, 1])
        {
            var a = Vector3.Transform(new Vector3(side * eaves, Ceiling - 1, from - 6), place);
            var b = Vector3.Transform(new Vector3(side * eaves, Ceiling - 1, to + 6), place);
            var c = Vector3.Transform(new Vector3(0, Ceiling + ridge, to + 6), place);
            var d = Vector3.Transform(new Vector3(0, Ceiling + ridge, from - 6), place);
            meshes.RoofTiles.Quad(a, b, c, d, Vector3.UnitY);
            meshes.Wood.Quad(a, b, c, d, -Vector3.UnitY);
            meshes.Violet.Box(
                new(side * eaves - 0.2f, Ceiling - 1.4f, from - 6),
                new(side * eaves + 0.2f, Ceiling - 1, to + 6),
                place
            );
        }

        // gables, closed above the gates
        foreach (var z in (ReadOnlySpan<float>)[from, to])
        {
            var left = Vector3.Transform(new Vector3(-Half, Ceiling, z), place);
            var right = Vector3.Transform(new Vector3(Half, Ceiling, z), place);
            var top = Vector3.Transform(new Vector3(0, Ceiling + ridge - 3, z), place);
            var outward = Vector3.TransformNormal(new Vector3(0, 0, z == from ? -1 : 1), place);
            meshes.Wood.Quad(left, right, top, top, outward);
            meshes.Wood.Quad(left, right, top, top, -outward);
        }
    }

    /// <summary>The wall around the way in or out, with the crane above it.</summary>
    private static void AddGate(VeilMeshes meshes, in Matrix4x4 place, float z, float half)
    {
        var opening = half + 4;
        foreach (var side in (ReadOnlySpan<float>)[-1, 1])
        {
            var (near, far) = (side * opening, side * Half);
            meshes.Wood.Box(
                new(MathF.Min(near, far), -FloorDepth, z - 0.5f),
                new(MathF.Max(near, far), Ceiling, z + 0.5f),
                place
            );
            var x = side * (opening + 0.6f);
            meshes.Lacquer.Box(new(x - 1, -1, z - 1), new(x + 1, 24, z + 1), place);
        }

        meshes.Wood.Box(new(-opening, 24, z - 0.5f), new(opening, Ceiling, z + 0.5f), place);
        meshes.Lacquer.Box(
            new(-opening - 2, 22, z - 1.2f),
            new(opening + 2, 24.5f, z + 1.2f),
            place
        );
        meshes.Violet.Box(new(-opening, 21.6f, z - 1.25f), new(opening, 22, z + 1.25f), place);
        foreach (var front in (ReadOnlySpan<float>)[-1, 1])
        {
            var at = Vector3.Transform(new Vector3(0, 35, z + front * 0.8f), place);
            meshes.Boards.AddMural(
                at,
                Vector3.TransformNormal(new Vector3(0, 0, front), place),
                19
            );
        }
    }

    /// <summary>Ribbons of blossom pink that hang down at the way out, torn: nothing to hit, only to fly through.</summary>
    private static void AddVeil(VeilMeshes meshes, in Matrix4x4 place, float z, float half)
    {
        var random = new Random(12);
        for (var x = -half - 2; x <= half + 2; x += 1.3f)
        {
            // torn open in the middle, where gliders pass
            var lowest = MathF.Abs(x) < 7 ? 12 : 3;
            var bottom = lowest + 7 * random.NextSingle();
            var front = z + 1.5f * (random.NextSingle() - 0.5f);
            var a = Vector3.Transform(new Vector3(x, 22, front), place);
            var b = Vector3.Transform(new Vector3(x + 0.7f, 22, front), place);
            var c = Vector3.Transform(new Vector3(x + 0.45f, bottom, front), place);
            var d = Vector3.Transform(new Vector3(x + 0.25f, bottom + 0.8f, front), place);
            meshes.Curtain.Quad(a, b, c, d, Vector3.TransformNormal(-Vector3.UnitZ, place));
        }
    }
}
