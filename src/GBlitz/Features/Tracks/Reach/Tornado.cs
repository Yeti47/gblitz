using System.Numerics;
using GBlitz.CrossCutting.Models;

namespace GBlitz.Features.Tracks.Reach;

/// <summary>A tornado in the distance, ahead of the gates of lightning. It hangs from the clouds, and never comes closer.</summary>
internal static class Tornado
{
    private const int Around = 30;
    private const int Rows = 34;
    private const float Height = 1250;

    private static readonly Vector3 Foot = new(-2500, -10, -5350);
    private static readonly Vector3 Lean = new(420, 0, 160);

    /// <summary>Generates it.</summary>
    /// <returns>The mesh, in world space.</returns>
    public static MeshData Build()
    {
        var mesh = new MeshBuilder();
        AddShell(mesh, 1, 1);
        AddShell(mesh, 0.6f, 1.5f); // inside, so that it has some depth
        AddShell(mesh, 3.4f, 0.5f, highest: 0.13f); // the dust around its foot
        return mesh.Build(
            "Tornado",
            new MaterialData
            {
                Surface = SurfaceKind.Smoke,
                BaseColor = new Vector4(0.040f, 0.043f, 0.058f, 0.96f),
                IsTransparent = true,
            }
        );
    }

    private static void AddShell(MeshBuilder mesh, float width, float pace, float highest = 1)
    {
        const float speed = 60; // m/s, along the funnel
        const float turns = 2.4f; // of the billows around it, which makes them wind upwards
        var indices = new uint[Rows + 1, Around + 1];
        for (var row = 0; row <= Rows; row++)
        {
            var share = (float)row / Rows;
            var up = share * highest;
            var radius = (32 + 60 * up + 330 * MathF.Pow(up, 4)) * width;
            // it snakes
            var middle =
                Foot
                + Vector3.UnitY * (Height * up)
                + Lean * (up * up)
                + new Vector3(MathF.Sin(up * 7), 0, MathF.Cos(up * 5)) * 38;
            var shape = new Vector4(speed * pace / Height, 1.5f * pace, 7 * highest, 1);
            for (var i = 0; i <= Around; i++)
            {
                var (sin, cos) = MathF.SinCos(i * MathF.Tau / Around);
                var outward = new Vector3(sin, 0, cos);
                indices[row, i] = mesh.Add(
                    new Vertex(
                        middle + outward * radius,
                        outward,
                        shape,
                        new Vector2((float)i / Around + up * turns, share)
                    )
                );
            }
        }

        for (var row = 0; row < Rows; row++)
        {
            for (var i = 0; i < Around; i++)
            {
                mesh.Triangle(indices[row, i], indices[row, i + 1], indices[row + 1, i + 1]);
                mesh.Triangle(indices[row, i], indices[row + 1, i + 1], indices[row + 1, i]);
            }
        }
    }
}
