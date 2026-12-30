using System.Numerics;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Veil;

/// <summary>
/// The small things along the road: cherry trees in bloom, lanterns that float or hang on strings, shrine gates of neon
/// and of red wood, and the old quarter's poles and wires.
/// </summary>
internal static class Roadside
{
    private const float TreeSpacing = 16;
    private const float LanternSpacing = 34; // between two strings across the alleys
    private const float StringHeight = 10.5f;
    private const float PoleSpacing = 28;
    private const float FinSpacing = 22; // along the climb
    private const int FinsPerArch = 8;
    private const float ArchFooting = 5; // below the road, inside the tower's wall

    public static void Build(Track track, Lots lots, VeilMeshes meshes)
    {
        var half = track.Layout.HalfWidth;
        var random = new Random(3);
        AddTrees(track, lots, meshes, random);
        AddFloatingLanterns(track, lots, meshes, random);
        AddStrings(track, lots, meshes);
        AddPoles(track, lots, meshes);
        AddClimb(track, meshes);

        foreach (
            var distance in (ReadOnlySpan<float>)[1900, 2750, 3650, 5900, 6750, 8900, 9700, 15500]
        )
        {
            var frame = track.FrameAt(distance);
            var across = frame.Right * (half + 3.5f);
            if (lots.IsFree(frame.Position - across, 2) && lots.IsFree(frame.Position + across, 2))
            {
                NeonGate(meshes, frame, half + 3.5f, frame.Position.Y);
            }
        }

        // the way up to the hall of statues
        for (var i = 1; i <= 4; i++)
        {
            AddGate(track, meshes, BlacklightVeil.DojoStart - 45 - i * 55);
        }

        for (
            var distance = BlacklightVeil.DojoStart - 280;
            distance < BlacklightVeil.DojoStart - 40;
            distance += 18
        )
        {
            var frame = track.FrameAt(distance);
            foreach (var side in (ReadOnlySpan<float>)[-1, 1])
            {
                var foot = frame.Position + frame.Right * (side * (half + 3.5f));
                meshes.Stone.Box(
                    new(-1.3f, -foot.Y, -1.3f),
                    new(1.3f, -0.8f, 1.3f),
                    Matrix4x4.CreateTranslation(foot)
                );
                Props.StoneLantern(meshes, foot - Vector3.UnitY * 0.8f);
                Props.Tree(meshes, foot + frame.Right * (side * 6) - Vector3.UnitY, random);
            }
        }

        AddGate(track, meshes, BlacklightVeil.QuarterStart - 8);
        AddGate(track, meshes, BlacklightVeil.QuarterEnd - 15);
    }

    /// <summary>Cherry trees on stone pillars up to the road.</summary>
    private static void AddTrees(Track track, Lots lots, VeilMeshes meshes, Random random)
    {
        foreach (
            var (start, end) in (ReadOnlySpan<(float, float)>)
                [(1660, 2700), (4100, 4420), (5700, 6300), (8650, 9400), (15000, 16150)]
        )
        {
            for (
                var distance = start;
                distance < MathF.Min(end, track.Length);
                distance += TreeSpacing
            )
            {
                var frame = track.FrameAt(distance);
                var out2 = track.Layout.HalfWidth + 4.5f + MathF.Abs(frame.Right.Y) * 12;
                foreach (var side in (ReadOnlySpan<float>)[-1, 1])
                {
                    var top = frame.Position + frame.Right * (side * out2);
                    if (!lots.IsFree(top, 3))
                    {
                        continue;
                    }

                    meshes.Stone.Revolve(
                        top with
                        {
                            Y = 0,
                        },
                        [
                            new(0.9f, 0),
                            new(0.8f, top.Y - 2),
                            new(1.7f, top.Y - 1),
                            new(0, top.Y - 0.9f),
                        ],
                        6
                    );
                    Props.Tree(meshes, top - Vector3.UnitY, random);
                }
            }
        }
    }

    /// <summary>Paper lanterns that drift over the streets, red and pink.</summary>
    private static void AddFloatingLanterns(
        Track track,
        Lots lots,
        VeilMeshes meshes,
        Random random
    )
    {
        for (var distance = 0f; distance < track.Length; distance += 11)
        {
            var frame = track.FrameAt(distance);
            var side = random.Next(2) == 0 ? -1 : 1;
            var out2 = track.Layout.HalfWidth + 2 + 16 * random.NextSingle();
            var lift = 9 + 22 * random.NextSingle();
            var size = 0.8f + 0.9f * random.NextSingle();
            var at = frame.Position + frame.Right * (side * out2) + Vector3.UnitY * lift;
            var isInTheHall =
                distance > BlacklightVeil.DojoStart - 60 && distance < BlacklightVeil.DojoEnd + 60;
            if (isInTheHall || frame.Position.Y > 60 || !lots.IsFree(at, 1))
            {
                continue;
            }

            Props.PaperLantern(meshes, at, size);
            if (random.NextSingle() < 0.4f)
            {
                meshes.Pink.Revolve(
                    at - Vector3.UnitY * (size * 1.9f),
                    [new(0, 0), new(size * 0.18f, size * 0.2f), new(0, size * 0.4f)],
                    6
                );
            }
        }
    }

    /// <summary>Strings of paper lanterns above the old quarter's alleys.</summary>
    private static void AddStrings(Track track, Lots lots, VeilMeshes meshes)
    {
        var half = track.Layout.HalfWidth;
        for (
            var distance = BlacklightVeil.QuarterStart + 20;
            distance < BlacklightVeil.QuarterEnd - 40;
            distance += LanternSpacing
        )
        {
            var frame = track.FrameAt(distance);
            // the hairpins are banked: the posts stand wider then, and the string hangs higher, to clear both edges
            var bank = MathF.Abs(frame.Right.Y);
            var height = StringHeight + bank * (half + 3);
            var level = frame.Position + Vector3.UnitY * height;
            var sideways = Vector3.Normalize(frame.Right with { Y = 0 });
            var across = sideways * (half + 3 + bank * 10);
            if (!lots.IsFree(level - across, 1) || !lots.IsFree(level + across, 1))
            {
                continue;
            }

            foreach (var side in (ReadOnlySpan<float>)[-1, 1])
            {
                var foot = frame.Position + across * side;
                meshes.Wood.Box(
                    new(-0.3f, -3 - bank * 20, -0.3f),
                    new(0.3f, height + 0.4f, 0.3f),
                    Matrix4x4.CreateTranslation(foot)
                );
            }

            Tower.Strut(meshes.Wood, level - across, level + across, 0.08f);
            for (var i = -3; i <= 3; i++)
            {
                Props.PaperLantern(meshes, level + across * (i / 4f), 0.8f);
            }
        }
    }

    /// <summary>Utility poles with sagging wires along the old quarter.</summary>
    private static void AddPoles(Track track, Lots lots, VeilMeshes meshes)
    {
        foreach (var side in (ReadOnlySpan<float>)[-1, 1])
        {
            Vector3? last = null;
            for (
                var distance = BlacklightVeil.QuarterStart;
                distance < BlacklightVeil.QuarterEnd;
                distance += PoleSpacing
            )
            {
                var frame = track.FrameAt(distance);
                var out2 = track.Layout.HalfWidth + 5 + MathF.Abs(frame.Right.Y) * 14;
                var foot = frame.Position + frame.Right * (side * out2);
                if (!lots.IsFree(foot, 2))
                {
                    last = null;
                    continue;
                }

                var top = foot + Vector3.UnitY * 13;
                Tower.Strut(meshes.Wood, foot with { Y = 0 }, top, 0.3f);
                var arm = Vector3.Normalize(frame.Right with { Y = 0 }) * 1.3f;
                Tower.Strut(meshes.Wood, top - arm, top + arm, 0.14f);
                if (last is { } before)
                {
                    foreach (var along in (ReadOnlySpan<float>)[-1, 1])
                    {
                        var (a, b) = (before + arm * along, top + arm * along);
                        var sag = (a + b) / 2 - Vector3.UnitY * 1.1f;
                        Tower.Strut(meshes.Concrete, a, sag, 0.05f);
                        Tower.Strut(meshes.Concrete, sag, b, 0.05f);
                    }
                }

                last = top;
            }
        }
    }

    /// <summary>
    /// On the tower, gates and fins of light stand out from the wall on both sides of the road: they rush past, and show
    /// how steeply the city is below.
    /// </summary>
    private static void AddClimb(Track track, VeilMeshes meshes)
    {
        var half = track.Layout.HalfWidth + 2.5f;
        var index = 0;
        for (
            var distance = BlacklightVeil.SpiralStart + 40;
            distance < BlacklightVeil.SpiralEnd - 30;
            distance += FinSpacing, index++
        )
        {
            var frame = track.FrameAt(distance);
            if (index % FinsPerArch == FinsPerArch / 2)
            {
                NeonGate(meshes, frame, half + 1, ArchFooting);
                continue;
            }

            foreach (var side in (ReadOnlySpan<float>)[-1, 1])
            {
                var foot = frame.Position + frame.Right * (side * half) - frame.Up * ArchFooting;
                var tip = foot + frame.Up * (ArchFooting + 6);
                Tower.Strut(meshes.Concrete, foot, tip, 0.45f);
                var light = side < 0 ? meshes.Pink : meshes.Cyan;
                Tower.Strut(light, tip - frame.Up * 2.5f, tip, 0.6f);
                if (index % 2 == 0)
                {
                    var at = tip + frame.Right * (side * 5) + frame.Up * 4;
                    Props.PaperLantern(meshes, at, 1.3f);
                }
            }
        }
    }

    /// <summary>A great shrine gate made of pink neon.</summary>
    /// <param name="meshes">Where it goes.</param>
    /// <param name="frame">The place on the road that it stands across.</param>
    /// <param name="half">From the middle to a post.</param>
    /// <param name="footing">How far below the road its posts reach.</param>
    private static void NeonGate(VeilMeshes meshes, in TrackFrame frame, float half, float footing)
    {
        var place = Matrix4x4.CreateWorld(frame.Position, -frame.Forward, frame.Up);
        foreach (var side in (ReadOnlySpan<float>)[-1, 1])
        {
            Tube(
                meshes,
                place,
                new(side * half, -footing, 0),
                new(side * (half - 0.8f), 15, 0),
                0.8f
            );
        }

        Tube(meshes, place, new(-half - 1, 11.5f, 0), new(half + 1, 11.5f, 0), 0.45f);
        // the top beam sags in the middle, and sweeps up at both ends
        const int parts = 8;
        for (var i = 0; i < parts; i++)
        {
            var (u0, u1) = (i * 2f / parts - 1, (i + 1) * 2f / parts - 1);
            var reach = half + 4;
            Tube(
                meshes,
                place,
                new(u0 * reach, 15 + 2.4f * u0 * u0, 0),
                new(u1 * reach, 15 + 2.4f * u1 * u1, 0),
                0.8f
            );
        }

        static void Tube(
            VeilMeshes meshes,
            in Matrix4x4 place,
            Vector3 from,
            Vector3 to,
            float radius
        ) =>
            Tower.Strut(
                meshes.Pink,
                Vector3.Transform(from, place),
                Vector3.Transform(to, place),
                radius
            );
    }

    private static void AddGate(Track track, VeilMeshes meshes, float distance)
    {
        var frame = track.FrameAt(distance);
        var place = Matrix4x4.CreateWorld(frame.Position, -frame.Forward, frame.Up);
        Props.ShrineGate(meshes, place, track.Layout.HalfWidth + 2.5f);
    }
}
