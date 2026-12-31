using System.Numerics;
using GBlitz.CrossCutting.Models;

namespace GBlitz.Features.Tracks.Reach;

/// <summary>Level rectangles, for water and for the ground around tunnel mouths.</summary>
internal static class LevelFaces
{
    /// <summary>Adds a rectangle that faces up.</summary>
    /// <param name="mesh">Receives it.</param>
    /// <param name="low">Its corner with the lowest X and Z.</param>
    /// <param name="high">The opposite corner.</param>
    /// <param name="altitude">Its altitude.</param>
    /// <param name="uv">The texture coordinate of all its corners.</param>
    public static void Add(MeshBuilder mesh, Vector2 low, Vector2 high, float altitude, Vector2 uv)
    {
        if (high.X - low.X < 1e-3f || high.Y - low.Y < 1e-3f)
        {
            return;
        }

        AddQuad(
            mesh,
            new(low.X, altitude, low.Y),
            new(low.X, altitude, high.Y),
            new(high.X, altitude, high.Y),
            new(high.X, altitude, low.Y),
            uv
        );
    }

    /// <summary>Adds the part of a rectangle that is not in the one around a tunnel mouth.</summary>
    /// <param name="mesh">Receives it.</param>
    /// <param name="low">The rectangle's corner with the lowest X and Z.</param>
    /// <param name="high">The opposite corner.</param>
    /// <param name="mouth">What to leave out.</param>
    /// <param name="altitude">The altitude.</param>
    /// <param name="uv">The texture coordinate of all corners.</param>
    public static void AddAround(
        MeshBuilder mesh,
        Vector2 low,
        Vector2 high,
        TunnelMouth mouth,
        float altitude,
        Vector2 uv
    )
    {
        var (from, to) = (
            Vector2.Clamp(mouth.Low, low, high),
            Vector2.Clamp(mouth.High, low, high)
        );
        Add(mesh, low, new Vector2(high.X, from.Y), altitude, uv);
        Add(mesh, new Vector2(low.X, to.Y), high, altitude, uv);
        Add(mesh, new Vector2(low.X, from.Y), new Vector2(from.X, to.Y), altitude, uv);
        Add(mesh, new Vector2(to.X, from.Y), new Vector2(high.X, to.Y), altitude, uv);
    }

    /// <summary>Adds a level face with any four corners, in the order from +Z towards +X.</summary>
    /// <param name="mesh">Receives it.</param>
    /// <param name="a">First corner.</param>
    /// <param name="b">Second corner.</param>
    /// <param name="c">Third corner.</param>
    /// <param name="d">Fourth corner.</param>
    /// <param name="uv">The texture coordinate of all corners.</param>
    public static void AddQuad(
        MeshBuilder mesh,
        Vector3 a,
        Vector3 b,
        Vector3 c,
        Vector3 d,
        Vector2 uv
    )
    {
        var first = mesh.Add(At(a));
        mesh.Add(At(b));
        mesh.Add(At(c));
        mesh.Add(At(d));
        mesh.Triangle(first, first + 1, first + 2);
        mesh.Triangle(first, first + 2, first + 3);

        Vertex At(Vector3 place) => new(place, Vector3.UnitY, new Vector4(1, 0, 0, 1), uv);
    }
}
