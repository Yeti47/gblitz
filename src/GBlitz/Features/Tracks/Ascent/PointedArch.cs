using System.Numerics;
using GBlitz.CrossCutting.Models;

namespace GBlitz.Features.Tracks.Ascent;

/// <summary>A pointed arch: two arcs that meet above the middle.</summary>
/// <param name="HalfSpan">From the middle to either side.</param>
/// <param name="Spring">Height where the arcs begin. The sides are upright below it.</param>
/// <param name="Bow">Radius of the arcs, at least <paramref name="HalfSpan"/>. Larger ones are more pointed.</param>
internal readonly record struct PointedArch(float HalfSpan, float Spring, float Bow)
{
    private const int StepsPerSide = 9;

    /// <summary>Height of its tip.</summary>
    public float Top => HeightAt(0);

    /// <summary>How high it is open.</summary>
    /// <param name="across">Distance from the middle, to either side.</param>
    public float HeightAt(float across)
    {
        var way = MathF.Min(MathF.Abs(across), HalfSpan) + Bow - HalfSpan;
        return Spring + MathF.Sqrt(MathF.Max(Bow * Bow - way * way, 0));
    }

    /// <summary>Its outline from the left foot to the right one, in equal steps along the arcs.</summary>
    public Vector2[] Outline()
    {
        var points = new Vector2[2 * StepsPerSide + 3];
        points[0] = new Vector2(-HalfSpan, 0);
        points[^1] = new Vector2(HalfSpan, 0);
        var end = MathF.Acos((Bow - HalfSpan) / Bow); // of an arc, at the tip
        for (var i = 0; i <= StepsPerSide; i++)
        {
            var (sin, cos) = MathF.SinCos(end * i / StepsPerSide);
            var across = Bow * cos - Bow + HalfSpan;
            points[1 + i] = new Vector2(-across, Spring + Bow * sin);
            points[^(2 + i)] = new Vector2(across, Spring + Bow * sin);
        }

        return points;
    }

    /// <summary>Adds a fine line of light along the inner edge of such a bar, on its front and on its back.</summary>
    /// <param name="mesh">Receives it.</param>
    /// <param name="place">Where the bar stands.</param>
    /// <param name="depth">How far the bar reaches to the front and to the back.</param>
    /// <param name="width">How wide the line is.</param>
    /// <param name="foot">Height at which it begins.</param>
    public void AddLight(
        MeshBuilder mesh,
        in Matrix4x4 place,
        float depth,
        float width,
        float foot = 0
    )
    {
        const float thin = 0.06f;
        foreach (var side in (ReadOnlySpan<float>)[-1, 1])
        {
            AddBar(
                mesh,
                Matrix4x4.CreateTranslation(0, 0, side * depth) * place,
                width,
                thin,
                foot
            );
        }
    }

    /// <summary>Adds it as a bar that follows the outline.</summary>
    /// <param name="mesh">Receives it.</param>
    /// <param name="place">Where it stands, facing along Z.</param>
    /// <param name="width">How far it reaches outward from the outline.</param>
    /// <param name="depth">How far it reaches to the front and to the back.</param>
    /// <param name="foot">Height at which it begins.</param>
    public void AddBar(
        MeshBuilder mesh,
        in Matrix4x4 place,
        float width,
        float depth,
        float foot = 0
    )
    {
        var inner = Outline();
        inner[0].Y = inner[^1].Y = foot;
        var transform = place;
        var way = 0f;
        for (var i = 0; i + 1 < inner.Length; i++)
        {
            var (a, b) = (inner[i], inner[i + 1]);
            var (c, d) = (Outer(i), Outer(i + 1));
            var next = way + Vector2.Distance(a, b);
            var inward = new Vector3((b - a).Y, -(b - a).X, 0);
            Face(At(a, -depth), At(a, depth), At(b, depth), At(b, -depth), inward);
            Face(At(c, -depth), At(c, depth), At(d, depth), At(d, -depth), -inward);
            Face(At(a, depth), At(c, depth), At(d, depth), At(b, depth), Vector3.UnitZ);
            Face(At(a, -depth), At(c, -depth), At(d, -depth), At(b, -depth), -Vector3.UnitZ);
            way = next;

            void Face(Vector3 p, Vector3 q, Vector3 r, Vector3 s, Vector3 outward) =>
                mesh.Strip(p, q, r, s, Vector3.TransformNormal(outward, transform), way, next);
        }

        Vector3 At(Vector2 point, float z) => Vector3.Transform(new Vector3(point, z), transform);

        Vector2 Outer(int i)
        {
            if (i == 0 || i == inner.Length - 1)
            {
                return inner[i] + new Vector2(MathF.CopySign(width, inner[i].X), 0);
            }

            var along = Vector2.Normalize(inner[i + 1] - inner[i - 1]);
            // sharp at the tip
            var stretch = i == inner.Length / 2 ? 1.25f : 1;
            return inner[i] + new Vector2(-along.Y, along.X) * width * stretch;
        }
    }
}
