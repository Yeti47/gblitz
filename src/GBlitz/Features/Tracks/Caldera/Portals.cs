using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Caldera;

/// <summary>Claws around the tube where it has closed, and where it opens again. Modelled by <c>portal.py</c>.</summary>
internal static class Portals
{
    private const float Inside = 18; // from where the tube is closed, towards its middle

    /// <summary>Puts one at each end of every tube.</summary>
    /// <param name="track">The track.</param>
    /// <returns>Their parts, in world space.</returns>
    public static IEnumerable<MeshData> Build(Track track)
    {
        var portal = new GlbModelLoader().Load("tracks/ember_caldera/portal.glb");
        var metal = MaterialData.Load("metal");
        var places = track
            .Layout.Tubes.SelectMany(tube =>
                new[]
                {
                    Place(tube.Start + Tube.CurlLength + Inside, tube.Radius),
                    Place(tube.Start + tube.Length - Tube.CurlLength - Inside, tube.Radius),
                }
            )
            .ToArray();
        return portal.Meshes.Select(mesh =>
            Copies(mesh, places) with
            {
                Material = mesh.Name switch
                {
                    "steel" => metal with
                    {
                        BaseColor = new Vector4(0.3f, 0.24f, 0.24f, 1),
                        Roughness = 0.55f,
                    },
                    "gold" => metal with
                    {
                        BaseColor = new Vector4(3.6f, 2.2f, 0.55f, 1),
                        Roughness = 0.6f,
                    },
                    _ => new MaterialData
                    {
                        BaseColor = new Vector4(0.02f, 0.02f, 0.02f, 1),
                        Emissive = new Vector3(7, 1.9f, 0.18f),
                        Metallic = 0,
                    },
                },
            }
        );

        Matrix4x4 Place(float distance, float radius)
        {
            var frame = track.FrameAt(distance);
            return Matrix4x4.CreateWorld(
                frame.Position + frame.Up * radius,
                -frame.Forward,
                frame.Up
            );
        }
    }

    private static MeshData Copies(MeshData mesh, Matrix4x4[] places)
    {
        var vertices = places.SelectMany(place =>
            mesh.Vertices.Select(vertex => new Vertex(
                Vector3.Transform(vertex.Position, place),
                Vector3.TransformNormal(vertex.Normal, place),
                new Vector4(
                    Vector3.TransformNormal(
                        new Vector3(vertex.Tangent.X, vertex.Tangent.Y, vertex.Tangent.Z),
                        place
                    ),
                    vertex.Tangent.W
                ),
                vertex.Uv
            ))
        );
        var indices = places.SelectMany(
            (_, copy) => mesh.Indices.Select(index => index + (uint)(copy * mesh.Vertices.Length))
        );
        return mesh with { Vertices = [.. vertices], Indices = [.. indices] };
    }
}
