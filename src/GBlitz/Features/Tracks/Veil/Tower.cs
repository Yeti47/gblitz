using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Veil;

/// <summary>
/// The city's broadcasting tower: a tall, ribbed shaft that the road spirals up, a disc of lit windows on top, and a mast
/// far above it.
/// </summary>
internal static class Tower
{
    private const int Sides = 48;
    private const float Gap = 4; // between the shaft and the road that runs on its wall
    private const float FootRadius = 82; // below the road, clear of the streets around
    private const float RingSpacing = 26; // the bands of light that rush past on the way up
    private const float PodRise = 150; // above where the road leaves: it climbs on for a while
    private const float PodRadius = 165;
    private const float Mast = 260;
    private const int Ribs = 24;

    /// <summary>How far from the axis anything on the ground must stay.</summary>
    public const float Footprint = FootRadius + 14;

    public static void Build(TowerAxis axis, VeilMeshes meshes)
    {
        const float wall = BlacklightVeil.SpiralRadius - Gap;
        var (foot, head) = (axis.RoadFoot - 45, axis.RoadHead + 45);
        var pod = axis.RoadHead + PodRise;

        // the foot, the waist below the road, the shaft that carries it, and the neck below the disc
        Ring(meshes.Highrise, axis, 0, 20, FootRadius + 6, FootRadius);
        Ring(meshes.Highrise, axis, 20, foot, FootRadius, 66);
        Ring(meshes.Concrete, axis, foot, axis.RoadFoot - 25, 66, wall);
        Ring(meshes.Highrise, axis, axis.RoadFoot - 25, head, wall, wall);
        Ring(meshes.Concrete, axis, head, head + 30, wall, 60);
        Ring(meshes.Highrise, axis, head + 30, pod, 60, 60);

        for (var y = 30f; y < head; y += RingSpacing)
        {
            var radius = y < foot ? float.Lerp(FootRadius, 66, (y - 20) / (foot - 20)) : wall;
            if (y > foot && y < axis.RoadFoot - 25)
            {
                continue;
            }

            var light = (int)(y / RingSpacing) % 2 == 0 ? meshes.Pink : meshes.Cyan;
            Ring(light, axis, y, y + 0.9f, radius + 0.5f, radius + 0.5f);
        }

        // upright ribs below the road, which make its height readable from afar
        for (var i = 0; i < Ribs; i++)
        {
            var (sin, cos) = MathF.SinCos(i * MathF.Tau / Ribs);
            var out2 = new Vector3(cos, 0, sin);
            Strut(
                meshes.Concrete,
                axis.At(-2) + out2 * (FootRadius + 7),
                axis.At(foot) + out2 * 67,
                2.4f
            );
            Strut(
                i % 2 == 0 ? meshes.Violet : meshes.Pink,
                axis.At(20) + out2 * (FootRadius + 4),
                axis.At(foot) + out2 * 70,
                0.5f
            );
        }

        // the disc: what the whole city looks up to
        Ring(meshes.Concrete, axis, pod, pod + 26, 60, PodRadius);
        Ring(meshes.Cyan, axis, pod + 26, pod + 29, PodRadius + 0.6f, PodRadius + 0.6f);
        Ring(meshes.WarmFronts, axis, pod + 29, pod + 55, PodRadius, PodRadius);
        Ring(meshes.Pink, axis, pod + 55, pod + 59, PodRadius + 0.6f, PodRadius + 0.6f);
        Ring(meshes.Concrete, axis, pod + 59, pod + 100, PodRadius, 30);
        Ring(meshes.CoolFronts, axis, pod + 100, pod + 130, 30, 30);
        Ring(meshes.Cyan, axis, pod + 130, pod + 134, 34, 34);
        Ring(meshes.Concrete, axis, pod + 130, pod + 130 + Mast, 11, 1);
        for (var y = pod + 160; y < pod + 120 + Mast; y += 30)
        {
            var radius = 12 * (1 - (y - pod - 130) / Mast) + 1.5f;
            Ring(meshes.Pink, axis, y, y + 2.5f, radius, radius);
        }
    }

    /// <summary>A round beam from one point to another.</summary>
    public static void Strut(MeshBuilder mesh, Vector3 from, Vector3 to, float radius) =>
        Beam(mesh, from, to, radius, radius, 8);

    /// <summary>A round beam that may be thinner at one end.</summary>
    public static void Beam(
        MeshBuilder mesh,
        Vector3 from,
        Vector3 to,
        float fromRadius,
        float toRadius,
        int sides
    )
    {
        var direction = to - from;
        var length = direction.Length();
        direction /= length;
        var helper = MathF.Abs(direction.Y) < 0.9f ? Vector3.UnitY : Vector3.UnitX;
        var x = Vector3.Normalize(Vector3.Cross(direction, helper));
        var y = Vector3.Cross(x, direction);
        for (var i = 0; i < sides; i++)
        {
            var (a, b) = (Around(i), Around(i + 1));
            mesh.Strip(
                from + a * fromRadius,
                from + b * fromRadius,
                to + b * toRadius,
                to + a * toRadius,
                a + b,
                0,
                length
            );
        }

        Vector3 Around(int i)
        {
            var (sin, cos) = MathF.SinCos(i * MathF.Tau / sides);
            return x * cos + y * sin;
        }
    }

    private static void Ring(
        MeshBuilder mesh,
        TowerAxis axis,
        float from,
        float to,
        float fromRadius,
        float toRadius
    ) => Beam(mesh, axis.At(from), axis.At(to), fromRadius, toRadius, Sides);
}
