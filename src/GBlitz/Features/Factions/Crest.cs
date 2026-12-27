using System.Numerics;
using GBlitz.CrossCutting.Models;

namespace GBlitz.Features.Factions;

/// <summary>A faction's emblem.</summary>
/// <param name="Name">Name of its folder in <c>assets/factions</c>.</param>
/// <param name="Shade">Its dark tone in menus, as shown on screen (sRGB). The light one is the faction's accent.</param>
public sealed record Crest(string Name, Vector3 Shade)
{
    /// <summary>Loads it as a carved slab, made by <c>assets/factions/build.py</c>.</summary>
    /// <returns>The slab around the origin. Its top points to -Z.</returns>
    public ModelData LoadRelief() => new GlbModelLoader().Load($"factions/{Name}/relief.glb");

    /// <summary>Lays the slab into a floor.</summary>
    /// <param name="place">Where the middle of its surface goes.</param>
    /// <param name="glow">How much brighter its light gets.</param>
    /// <returns>Its parts.</returns>
    public IEnumerable<MeshData> Inlay(Vector3 place, float glow) =>
        LoadRelief()
            .Meshes.Select(mesh =>
                mesh with
                {
                    Vertices =
                    [
                        .. mesh.Vertices.Select(vertex =>
                            vertex with
                            {
                                Position = vertex.Position + place,
                            }
                        ),
                    ],
                    Material = mesh.Material with { Emissive = mesh.Material.Emissive * glow },
                }
            );
}
