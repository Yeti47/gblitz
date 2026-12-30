using System.Numerics;
using GBlitz.CrossCutting.Models;

namespace GBlitz.Features.Tracks;

/// <summary>Columns of smoke, ash, or mist, which widen as they rise.</summary>
internal sealed class SmokeMesh
{
    private const int Around = 28;
    private const int Rows = 22;
    private const float RiseSpeed = 24; // m/s

    private readonly MeshBuilder _mesh = new();

    /// <summary>Adds a column.</summary>
    /// <param name="foot">Where it rises from.</param>
    /// <param name="height">How high it goes.</param>
    /// <param name="bottom">Its radius at the foot.</param>
    /// <param name="top">Its radius at the top.</param>
    /// <param name="drift">How far the wind carries its top.</param>
    public void Add(Vector3 foot, float height, float bottom, float top, Vector3 drift)
    {
        // two shells inside each other, so that it has some depth
        AddShell(foot, height, bottom, top, drift, 1);
        AddShell(foot, height, bottom * 0.6f, top * 0.6f, drift, 1.6f);
    }

    /// <summary>Finishes the mesh.</summary>
    /// <param name="color">Its colour, and how dense it is.</param>
    /// <param name="fire">Light from a fire at its foot; zero without one.</param>
    /// <returns>The mesh.</returns>
    public MeshData Build(Vector4 color, Vector3 fire) =>
        _mesh.Build(
            "Smoke",
            new MaterialData
            {
                Surface = SurfaceKind.Smoke,
                BaseColor = color,
                Emissive = fire,
                IsTransparent = true,
            }
        );

    private void AddShell(
        Vector3 foot,
        float height,
        float bottom,
        float top,
        Vector3 drift,
        float pace
    )
    {
        var first = new uint[Around + 1];
        var previous = new uint[Around + 1];
        for (var row = 0; row <= Rows; row++)
        {
            var share = (float)row / Rows;
            var radius = float.Lerp(bottom, top, share * share);
            var middle = foot + Vector3.UnitY * (height * share) + drift * (share * share);
            var tangent = new Vector4(
                RiseSpeed * pace / height,
                1.8f * pace,
                MathF.Max(3, height / (bottom + top) * 3),
                1
            );
            for (var i = 0; i <= Around; i++)
            {
                var (sin, cos) = MathF.SinCos(i * MathF.Tau / Around);
                var out3 = new Vector3(sin, 0, cos);
                first[i] = _mesh.Add(
                    new Vertex(
                        middle + out3 * radius,
                        out3,
                        tangent,
                        new Vector2((float)i / Around, share)
                    )
                );
            }

            if (row > 0)
            {
                for (var i = 0; i < Around; i++)
                {
                    _mesh.Triangle(previous[i], previous[i + 1], first[i + 1]);
                    _mesh.Triangle(previous[i], first[i + 1], first[i]);
                }
            }

            (previous, first) = (first, previous);
        }
    }
}
