using System.Numerics;
using GBlitz.Features.Tracks.Veil;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Tests.Features.Tracks.Veil;

public sealed class VeilTests
{
    private const float Cell = 16;

    private static readonly Track Track = new(BlacklightVeil.Layout);

    [Fact]
    public void Scenery_StaysOffTheRoad()
    {
        var road = new Dictionary<(int, int, int), List<float>>();
        for (var distance = 0f; distance < Track.Length; distance += 2)
        {
            var at = CellOf(Track.FrameAt(distance).Position);
            for (var x = -1; x <= 1; x++)
            {
                for (var y = -1; y <= 1; y++)
                {
                    for (var z = -1; z <= 1; z++)
                    {
                        var key = (at.X + x, at.Y + y, at.Z + z);
                        if (!road.TryGetValue(key, out var near))
                        {
                            road[key] = near = [];
                        }

                        near.Add(distance);
                    }
                }
            }
        }

        var frames = Enumerable
            .Range(0, (int)MathF.Ceiling(Track.Length / 2))
            .Select(i => Track.FrameAt(i * 2))
            .ToArray();
        var failures = new SortedSet<string>();
        // the ribbons at the hall's way out are light, to fly through
        var solid = new VeilWorld(Track)
            .Build()
            .Where(mesh => mesh.Name is not ("Sky" or "Curtain"));
        foreach (var mesh in solid)
        {
            for (var i = 0; i < mesh.Indices.Length; i += 3)
            {
                var a = mesh.Vertices[mesh.Indices[i]].Position;
                var b = mesh.Vertices[mesh.Indices[i + 1]].Position;
                var c = mesh.Vertices[mesh.Indices[i + 2]].Position;
                if (!IsNearTheRoad(a, b, c))
                {
                    continue;
                }

                var steps = 1 + (int)(MathF.Max((b - a).Length(), (c - a).Length()) / 1.5f);
                for (var u = 0; u <= steps; u++)
                {
                    for (var v = 0; u + v <= steps; v++)
                    {
                        var place = a + (b - a) * u / steps + (c - a) * v / steps;
                        if (BlockedAt(place) is { } distance)
                        {
                            failures.Add(
                                $"{mesh.Name} at {MathF.Round(distance / 20) * 20:00000}, {a} {b} {c}"
                            );
                        }
                    }
                }
            }
        }

        Assert.True(failures.Count == 0, string.Join("\n", failures.Take(12)));

        bool IsNearTheRoad(Vector3 a, Vector3 b, Vector3 c)
        {
            var low = CellOf(Vector3.Min(a, Vector3.Min(b, c)));
            var high = CellOf(Vector3.Max(a, Vector3.Max(b, c)));
            for (var x = low.X; x <= high.X; x++)
            {
                for (var y = low.Y; y <= high.Y; y++)
                {
                    for (var z = low.Z; z <= high.Z; z++)
                    {
                        if (road.ContainsKey((x, y, z)))
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        float? BlockedAt(Vector3 place)
        {
            var at = CellOf(place);
            if (!road.TryGetValue((at.X, at.Y, at.Z), out var near))
            {
                return null;
            }

            foreach (var distance in near)
            {
                var frame = frames[(int)(distance / 2)];
                var way = place - frame.Position;
                var lateral = Vector3.Dot(way, frame.Right);
                var height = Vector3.Dot(way, frame.Up);
                if (
                    MathF.Abs(Vector3.Dot(way, frame.Forward)) <= 1
                    && MathF.Abs(lateral) < Track.Layout.HalfWidth
                    && height is > 0.3f and < 7
                    && !IsObstacle(distance, lateral)
                )
                {
                    return distance;
                }
            }

            return null;
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4.3f)]
    [InlineData(12.45f)]
    public void Katanas_AreWhereTheSimulationCuts(float time)
    {
        var statues = new Statues(Track);
        var pieces = Enum.GetValues<StatuesDesign.Piece>();
        var transforms = new Matrix4x4[pieces.Sum(StatuesDesign.CountOf)];
        var first = pieces
            .TakeWhile(piece => piece != StatuesDesign.Piece.Katana)
            .Sum(StatuesDesign.CountOf);

        statues.Advance(BlacklightVeil.DojoStart, 0.01f, time);
        statues.Write(transforms);

        for (var i = 0; i < Statues.Blades.Count; i++)
        {
            var blade = Statues.Blades[i];
            var frame = Track.FrameAt(blade.Distance);
            var (sin, cos) = MathF.SinCos(blade.AngleAt(time) * MathF.PI / 180);
            var tip =
                frame.Position
                + frame.Right * (blade.Pivot + sin * blade.Length)
                + frame.Up * (blade.Height + cos * blade.Length);
            // the model's blade reaches from 0 to 1 along +Y
            var drawn = Vector3.Transform(Vector3.UnitY, transforms[first + i]);
            Assert.True(Vector3.Distance(tip, drawn) < 0.05f, $"blade {i}: {tip} or {drawn}");
        }
    }

    [Fact]
    public void Katanas_EdgeLeadsTheStrike()
    {
        var statues = new Statues(Track);
        var pieces = Enum.GetValues<StatuesDesign.Piece>();
        var transforms = new Matrix4x4[pieces.Sum(StatuesDesign.CountOf)];
        var first = pieces
            .TakeWhile(piece => piece != StatuesDesign.Piece.Katana)
            .Sum(StatuesDesign.CountOf);

        statues.Advance(BlacklightVeil.DojoStart, 0.01f, 0);
        statues.Write(transforms);

        for (var i = 0; i < Statues.Blades.Count; i++)
        {
            var blade = Statues.Blades[i];
            var frame = Track.FrameAt(blade.Distance);
            var (sin, cos) = MathF.SinCos(blade.AngleAt(0) * MathF.PI / 180);
            // where the tip goes as the angle moves from rest to the end of the strike
            var sweep =
                (frame.Right * cos - frame.Up * sin) * MathF.Sign(blade.Lowered - blade.Raised);
            // the model's edge is on its +X side
            var edge = Vector3.TransformNormal(Vector3.UnitX, transforms[first + i]);
            Assert.True(Vector3.Dot(edge, sweep) > 0, $"blade {i} strikes with its back");
        }
    }

    private static (int X, int Y, int Z) CellOf(Vector3 place) =>
        (
            (int)MathF.Floor(place.X / Cell),
            (int)MathF.Floor(place.Y / Cell),
            (int)MathF.Floor(place.Z / Cell)
        );

    private static bool IsObstacle(float distance, float lateral) =>
        Track.Layout.Obstacles.Any(obstacle =>
            distance > obstacle.Distance - 4
            && distance < obstacle.Distance + obstacle.Length + 4
            && MathF.Abs(lateral - obstacle.Lateral) < obstacle.Width / 2 + 2
        );
}
