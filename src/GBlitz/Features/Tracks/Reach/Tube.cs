using System.Numerics;
using GBlitz.CrossCutting.Models;

namespace GBlitz.Features.Tracks.Reach;

/// <summary>Round bodies along a curve: windings, masts, and claws.</summary>
internal static class Tube
{
    /// <summary>Adds one. Its ends are open, so they should be thin, or in something else.</summary>
    /// <param name="mesh">Receives it.</param>
    /// <param name="joints">How many straight pieces it has.</param>
    /// <param name="sides">How many faces there are around it.</param>
    /// <param name="middle">Its curve: a place for every share from 0 to 1.</param>
    /// <param name="radius">Its radius there.</param>
    public static void Add(
        MeshBuilder mesh,
        int joints,
        int sides,
        Func<float, Vector3> middle,
        Func<float, float> radius
    )
    {
        const float tile = 6; // metres that the image covers
        var places = Enumerable
            .Range(0, joints + 1)
            .Select(i => middle((float)i / joints))
            .ToArray();
        var beside = Vector3.Normalize(Perpendicular(places[1] - places[0]));
        var before = new uint[sides + 1];
        var way = 0f;
        for (var i = 0; i <= joints; i++)
        {
            var along = Vector3.Normalize(
                places[Math.Min(i + 1, joints)] - places[Math.Max(i - 1, 0)]
            );
            // carried along, so that it never twists
            beside = Vector3.Normalize(beside - along * Vector3.Dot(beside, along));
            var other = Vector3.Cross(along, beside);
            var size = radius((float)i / joints);
            way += i > 0 ? Vector3.Distance(places[i], places[i - 1]) : 0;
            var ring = new uint[sides + 1];
            for (var side = 0; side <= sides; side++)
            {
                var (sin, cos) = MathF.SinCos(side % sides * MathF.Tau / sides);
                var normal = beside * cos + other * sin;
                ring[side] = mesh.Add(
                    new Vertex(
                        places[i] + normal * size,
                        normal,
                        new Vector4(other * cos - beside * sin, 1),
                        new Vector2((float)side / sides, way / tile)
                    )
                );
            }

            for (var side = 0; i > 0 && side < sides; side++)
            {
                mesh.Triangle(before[side], before[side + 1], ring[side + 1]);
                mesh.Triangle(before[side], ring[side + 1], ring[side]);
            }

            before = ring;
        }
    }

    private static Vector3 Perpendicular(Vector3 way) =>
        MathF.Abs(way.Y) < 0.9f * way.Length()
            ? Vector3.Cross(way, Vector3.UnitY)
            : Vector3.Cross(way, Vector3.UnitX);
}
