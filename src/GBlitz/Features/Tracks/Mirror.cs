using System.Numerics;
using GBlitz.CrossCutting.Models;

namespace GBlitz.Features.Tracks;

/// <summary>
/// Calm water that mirrors what is around it. The reflection is a second copy of everything, upside down below the water:
/// that costs some more triangles, but no second picture of the scene.
/// </summary>
/// <param name="Level">The water's altitude.</param>
/// <param name="Low">The corner with the lowest X and Z of what is close enough to be mirrored.</param>
/// <param name="High">The opposite corner.</param>
public sealed record Mirror(float Level, Vector2 Low, Vector2 High)
{
    /// <summary>What the names of mirrored meshes end with.</summary>
    public const string Suffix = ", mirrored";

    private const float Sunk = 0.02f; // below the water, or the two would flicker where they touch

    /// <summary>Turns a mesh upside down.</summary>
    /// <param name="mesh">The mesh, in world space.</param>
    /// <returns>What of it is mirrored. Without any triangles if there is nothing, or if it is no solid surface.</returns>
    public MeshData Reflect(MeshData mesh)
    {
        var isSolid =
            mesh.Material is { Surface: SurfaceKind.Standard, IsTransparent: false }
            || mesh.Material.Surface == SurfaceKind.Prairie;
        var result = new MeshBuilder();
        var moved = new Dictionary<uint, uint>();
        for (var i = 0; isSolid && i < mesh.Indices.Length; i += 3)
        {
            var (a, b, c) = (mesh.Indices[i], mesh.Indices[i + 1], mesh.Indices[i + 2]);
            if (IsMirrored(a) || IsMirrored(b) || IsMirrored(c))
            {
                // the other way around, because left and right are swapped
                result.Triangle(Move(a), Move(c), Move(b));
            }
        }

        return result.Build(mesh.Name + Suffix, mesh.Material);

        bool IsMirrored(uint index)
        {
            var place = mesh.Vertices[index].Position;
            return place.Y > Level
                && place.X > Low.X
                && place.X < High.X
                && place.Z > Low.Y
                && place.Z < High.Y;
        }

        uint Move(uint index)
        {
            if (!moved.TryGetValue(index, out var to))
            {
                var vertex = mesh.Vertices[index];
                var height = MathF.Min(2 * Level - vertex.Position.Y, Level) - Sunk;
                // the normal stays: what is mirrored is lit like the original
                moved[index] = to = result.Add(
                    vertex with
                    {
                        Position = vertex.Position with { Y = height },
                    }
                );
            }

            return to;
        }
    }
}
