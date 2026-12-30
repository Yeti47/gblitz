using System.Numerics;

namespace GBlitz.CrossCutting.Models;

/// <summary>Shapes made of nothing but light. Their size and direction come from the transform they are drawn with.</summary>
internal static class LightShapes
{
    /// <summary>Light in the shape of a cone, 1 m long along +Z and 1 m in radius.</summary>
    /// <param name="color">Colour, in linear HDR.</param>
    /// <returns>The model.</returns>
    public static ModelData Cone(Vector3 color)
    {
        const int sides = 24;
        const float tip = 0.12f;
        var mesh = new MeshBuilder();
        for (var i = 0; i <= sides; i++)
        {
            var (sin, cos) = MathF.SinCos(i * MathF.Tau / sides);
            var side = new Vector3(sin, cos, 0);
            var start = mesh.Add(new Vertex(side, side, Vector4.UnitW, Vector2.Zero));
            var end = mesh.Add(
                new Vertex(side * tip + Vector3.UnitZ, side, Vector4.UnitW, Vector2.UnitY)
            );
            if (i < sides)
            {
                mesh.Triangle(start, end, end + 2);
                mesh.Triangle(start, end + 2, start + 2);
            }
        }

        return Light(mesh, color);
    }

    /// <summary>A round glow, 1 m in radius and facing +Z, brightest in its middle. Covers what is behind it, like fire.</summary>
    /// <param name="color">Colour, in linear HDR.</param>
    /// <returns>The model.</returns>
    public static ModelData Disc(Vector3 color)
    {
        const int sides = 32;
        var mesh = new MeshBuilder();
        var middle = mesh.Add(
            new Vertex(Vector3.Zero, Vector3.UnitZ, Vector4.UnitW, Vector2.UnitX)
        );
        for (var i = 0; i <= sides; i++)
        {
            var (sin, cos) = MathF.SinCos(i * MathF.Tau / sides);
            var edge = mesh.Add(
                new Vertex(new Vector3(cos, sin, 0), Vector3.UnitZ, Vector4.UnitW, Vector2.One)
            );
            if (i < sides)
            {
                mesh.Triangle(middle, edge, edge + 1);
            }
        }

        return Light(mesh, color, opacity: 0.8f);
    }

    /// <summary>
    /// A cherry blossom's petal, 2 m long along Z and facing +Y, with the notch at its tip. It covers what is behind it.
    /// </summary>
    /// <param name="color">Colour, in linear HDR.</param>
    /// <returns>The model.</returns>
    public static ModelData Petal(Vector3 color)
    {
        ReadOnlySpan<Vector2> outline =
        [
            new(0, -1),
            new(0.55f, -0.35f),
            new(0.72f, 0.35f),
            new(0.38f, 0.95f),
            new(0, 0.62f),
            new(-0.38f, 0.95f),
            new(-0.72f, 0.35f),
            new(-0.55f, -0.35f),
        ];
        var mesh = new MeshBuilder();
        var middle = mesh.Add(
            new Vertex(Vector3.Zero, Vector3.UnitY, Vector4.UnitW, Vector2.UnitX)
        );
        foreach (var corner in outline)
        {
            var place = new Vector3(corner.X, 0, corner.Y);
            mesh.Add(new Vertex(place, Vector3.UnitY, Vector4.UnitW, Vector2.UnitX));
        }

        for (var i = 0u; i < outline.Length; i++)
        {
            mesh.Triangle(middle, middle + 1 + i, middle + 1 + (i + 1) % (uint)outline.Length);
        }

        return Light(mesh, color, opacity: 0.9f);
    }

    /// <summary>A square of even brightness, 2 m wide and facing +Z.</summary>
    /// <param name="color">Colour, in linear HDR.</param>
    /// <returns>The model.</returns>
    public static ModelData Square(Vector3 color)
    {
        var mesh = new MeshBuilder();
        var first = Add(-1, -1);
        Add(1, -1);
        Add(1, 1);
        Add(-1, 1);
        mesh.Triangle(first, first + 1, first + 2);
        mesh.Triangle(first, first + 2, first + 3);
        return Light(mesh, color);

        uint Add(float x, float y) =>
            mesh.Add(new Vertex(new Vector3(x, y, 0), Vector3.UnitZ, Vector4.UnitW, Vector2.UnitX));
    }

    /// <summary>A flat ring of light around the origin, facing +Y.</summary>
    /// <param name="color">Colour, in linear HDR.</param>
    /// <param name="inner">Inner radius.</param>
    /// <param name="outer">Outer radius.</param>
    /// <returns>The model.</returns>
    public static ModelData Ring(Vector3 color, float inner, float outer)
    {
        const int sides = 48;
        var mesh = new MeshBuilder();
        for (var i = 0; i <= sides; i++)
        {
            var (sin, cos) = MathF.SinCos(i * MathF.Tau / sides);
            var side = new Vector3(sin, 0, cos);
            var a = mesh.Add(new Vertex(side * inner, Vector3.UnitY, Vector4.UnitW, Vector2.UnitX));
            mesh.Add(new Vertex(side * outer, Vector3.UnitY, Vector4.UnitW, Vector2.UnitX));
            if (i < sides)
            {
                mesh.Triangle(a, a + 1, a + 3);
                mesh.Triangle(a, a + 3, a + 2);
            }
        }

        return Light(mesh, color);
    }

    /// <summary>A thin streak along Z, 2 m long and 2 m wide, fading towards its ends.</summary>
    /// <param name="color">Colour, in linear HDR.</param>
    /// <returns>The model.</returns>
    public static ModelData Streak(Vector3 color)
    {
        var mesh = new MeshBuilder();
        // two crossed strips, so it is visible from every side
        foreach (var side in (ReadOnlySpan<Vector3>)[Vector3.UnitX, Vector3.UnitY])
        {
            var first = Add(side, -1);
            Add(side, 0);
            Add(side, 1);
            for (var i = 0u; i < 4; i += 2)
            {
                mesh.Triangle(first + i, first + i + 1, first + i + 3);
                mesh.Triangle(first + i, first + i + 3, first + i + 2);
            }
        }

        return Light(mesh, color);

        uint Add(Vector3 side, int end)
        {
            var uv = new Vector2(1, Math.Abs(end));
            var index = mesh.Add(
                new Vertex(Vector3.UnitZ * end - side, Vector3.UnitY, Vector4.UnitW, uv)
            );
            mesh.Add(new Vertex(Vector3.UnitZ * end + side, Vector3.UnitY, Vector4.UnitW, uv));
            return index;
        }
    }

    /// <summary>Places a <see cref="Streak"/>.</summary>
    /// <param name="center">Its middle.</param>
    /// <param name="direction">Along it; of length 1.</param>
    /// <param name="length">Its length.</param>
    /// <param name="width">Its width.</param>
    /// <returns>The transform.</returns>
    public static Matrix4x4 PlaceStreak(
        Vector3 center,
        Vector3 direction,
        float length,
        float width
    )
    {
        var helper = MathF.Abs(direction.Y) < 0.9f ? Vector3.UnitY : Vector3.UnitX;
        return Matrix4x4.CreateScale(width / 2, width / 2, length / 2)
            * Matrix4x4.CreateWorld(center, -direction, helper);
    }

    private static ModelData Light(MeshBuilder mesh, Vector3 color, float opacity = 0) =>
        new(
            [
                mesh.Build(
                    "Light",
                    new MaterialData
                    {
                        Surface = SurfaceKind.Glow,
                        BaseColor = new Vector4(color, opacity),
                    }
                ),
            ],
            new Dictionary<string, Matrix4x4>()
        );
}
