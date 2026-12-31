using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Ascent;

/// <summary>
/// The rainbow after it has left the ramp: a beam for each of its colours, which wind around the way through all booster
/// rings. On top of every ring sits a swan.
/// </summary>
/// <param name="track">The track.</param>
internal sealed class Bifrost(Track track)
{
    private const float Orbit = 9.2f; // inside of the rings, but around whoever flies through their middle
    private const float BeamRadius = 0.24f;
    private const int StepsPerLeg = 40;
    private const float TurnsPerLeg = 0.45f;
    private const float FadeLength = 260; // behind the last ring
    private const float FadeDrop = 70;

    // from left to right on the road, as in track.frag
    private static readonly Vector3[] Colors =
    [
        new(3.6f, 0.28f, 0.24f),
        new(4.0f, 1.2f, 0.20f),
        new(3.8f, 2.7f, 0.48f),
        new(0.8f, 2.7f, 0.88f),
        new(0.32f, 2.2f, 3.2f),
        new(0.56f, 0.8f, 3.5f),
        new(2.1f, 0.48f, 3.2f),
    ];

    /// <summary>Builds the beams and the swans.</summary>
    /// <returns>Their parts.</returns>
    public IEnumerable<MeshData> Build()
    {
        var way = PlanWay();
        for (var i = 0; i < Colors.Length; i++)
        {
            yield return BuildBeam(way, i);
        }

        foreach (var part in AscentMaterials.PlaceStatues("swan", AscentMaterials.Swan, Swans()))
        {
            yield return part;
        }
    }

    private List<Matrix4x4> Swans()
    {
        const float band = 1.3f; // of the ring, which it stands on
        const float scale = 0.8f;
        var places = new List<Matrix4x4>();
        foreach (var ring in track.Rings)
        {
            // it looks at whoever comes
            places.Add(
                Matrix4x4.CreateScale(scale)
                    * Matrix4x4.CreateWorld(
                        ring.Center + ring.Up * (ring.Radius + band),
                        ring.Forward,
                        ring.Up
                    )
            );
        }

        return places;
    }

    /// <summary>The places that the beams wind around: the end of the ramp, every ring, and where they end.</summary>
    private List<Stop> PlanWay()
    {
        var edge = track.FrameAt(GlorysAscent.RampEdge - 1);
        var way = new List<Stop> { new(edge.Position, edge.Right, edge.Up) };
        foreach (var ring in track.Rings)
        {
            way.Add(new(ring.Center, Vector3.Cross(ring.Forward, ring.Up), ring.Up));
        }

        var last = track.Rings[^1];
        var end = last.Center + last.Forward * FadeLength - Vector3.UnitY * FadeDrop;
        way.Add(way[^1] with { Place = end });
        return way;
    }

    private MeshData BuildBeam(List<Stop> way, int index)
    {
        const int sides = 8;
        var mesh = new MeshBuilder();
        var steps = (way.Count - 1) * StepsPerLeg;
        for (var i = 0; i <= steps; i++)
        {
            var at = (float)i / StepsPerLeg;
            var forward = Vector3.Normalize(
                Place(way, index, at + 0.01f) - Place(way, index, at - 0.01f)
            );
            var side = Vector3.Normalize(Vector3.Cross(forward, Vector3.UnitY));
            var up = Vector3.Cross(side, forward);
            var middle = Place(way, index, at);
            // out of the road, where the rainbow already shines, and into nothing at the other end
            var fade = MathF.Max(0, at - (way.Count - 2));
            for (var j = 0; j <= sides; j++)
            {
                var (sin, cos) = MathF.SinCos(j * MathF.Tau / sides);
                var normal = side * cos + up * sin;
                var vertex = mesh.Add(
                    new Vertex(
                        middle + normal * BeamRadius,
                        normal,
                        new Vector4(forward, 1),
                        new Vector2(0, fade)
                    )
                );
                if (i < steps && j < sides)
                {
                    var ahead = vertex + sides + 1;
                    mesh.Triangle(vertex, ahead + 1, vertex + 1);
                    mesh.Triangle(vertex, ahead, ahead + 1);
                }
            }
        }

        return mesh.Build(
            "Rainbow beam",
            new MaterialData
            {
                Surface = SurfaceKind.Glow,
                BaseColor = new Vector4(Colors[index], 0.85f), // covers the sky, or its colour would drown in it
            }
        );
    }

    /// <summary>The middle of a beam.</summary>
    /// <param name="way">What it winds around.</param>
    /// <param name="index">Which beam.</param>
    /// <param name="at">How many stops it has passed.</param>
    private static Vector3 Place(List<Stop> way, int index, float at)
    {
        var leg = Math.Clamp((int)MathF.Floor(at), 0, way.Count - 2);
        var share = at - leg;
        var (a, b) = (way[leg], way[leg + 1]);
        var (before, after) = (way[Math.Max(leg - 1, 0)], way[Math.Min(leg + 2, way.Count - 1)]);
        var middle = Curve(before.Place, a.Place, b.Place, after.Place, share);
        var right = Vector3.Normalize(Vector3.Lerp(a.Right, b.Right, share));
        var up = Vector3.Normalize(Vector3.Lerp(a.Up, b.Up, share));

        // side by side on the road, and around the middle from the first ring on
        const float laneWidth = 26f / 7;
        const int middleLane = 3;
        var lane = right * ((index - middleLane) * laneWidth) + up * 0.2f;
        var angle = (index / 7f + at * TurnsPerLeg) * MathF.Tau;
        var (sin, cos) = MathF.SinCos(angle);
        var around = (right * sin + up * cos) * Orbit;
        var gathered = Math.Clamp(at, 0, 1);
        gathered = gathered * gathered * (3 - 2 * gathered);
        return middle + Vector3.Lerp(lane, around, gathered);
    }

    /// <summary>A smooth curve through all places (Catmull-Rom).</summary>
    private static Vector3 Curve(
        Vector3 before,
        Vector3 a,
        Vector3 b,
        Vector3 after,
        float share
    ) =>
        a
        + 0.5f
            * share
            * (
                b
                - before
                + share
                    * (2 * before - 5 * a + 4 * b - after + share * (3 * (a - b) + after - before))
            );

    private readonly record struct Stop(Vector3 Place, Vector3 Right, Vector3 Up);
}
