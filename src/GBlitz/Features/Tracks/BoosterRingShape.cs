using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks;

/// <summary>Booster rings: a golden band around a rim of light in the same colour as the booster pads.</summary>
internal static class BoosterRingShape
{
    private const int Sides = 48;
    private const float Band = 1.6f; // from the opening outwards
    private const float Depth = 1.4f;
    private const float Rim = 0.35f;

    /// <summary>Builds rings.</summary>
    /// <param name="rings">Where they are.</param>
    /// <param name="band">Receives the bands.</param>
    /// <param name="light">Receives the light around the openings.</param>
    public static void Add(ReadOnlySpan<RingPlace> rings, MeshBuilder band, MeshBuilder light)
    {
        foreach (var ring in rings)
        {
            var place = Matrix4x4.CreateWorld(ring.Center, -ring.Forward, ring.Up);
            var (inner, outer) = (ring.Radius, ring.Radius + Band);
            for (var i = 0; i < Sides; i++)
            {
                var (from, to) = (Direction(i), Direction(i + 1));
                var middle = Vector3.TransformNormal(Vector3.Normalize(from + to), place);
                foreach (var side in (ReadOnlySpan<float>)[-1, 1])
                {
                    var z = Vector3.UnitZ * (side * Depth / 2);
                    var facing = ring.Forward * side;
                    Face(light, inner, z, inner + Rim, z, facing);
                    Face(band, inner + Rim, z, outer, z, facing);
                }

                var (back, front) = (Vector3.UnitZ * -Depth / 2, Vector3.UnitZ * Depth / 2);
                Face(light, inner, back, inner, front, -middle);
                Face(band, outer, back, outer, front, middle);

                void Face(
                    MeshBuilder mesh,
                    float radius1,
                    Vector3 z1,
                    float radius2,
                    Vector3 z2,
                    Vector3 outward
                ) =>
                    mesh.Quad(
                        Vector3.Transform(from * radius1 + z1, place),
                        Vector3.Transform(to * radius1 + z1, place),
                        Vector3.Transform(to * radius2 + z2, place),
                        Vector3.Transform(from * radius2 + z2, place),
                        outward
                    );
            }
        }

        static Vector3 Direction(int side)
        {
            var (sin, cos) = MathF.SinCos(side * MathF.Tau / Sides);
            return new Vector3(sin, cos, 0);
        }
    }
}
