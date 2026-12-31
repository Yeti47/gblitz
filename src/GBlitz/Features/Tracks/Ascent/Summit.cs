using System.Numerics;
using GBlitz.CrossCutting.Models;

namespace GBlitz.Features.Tracks.Ascent;

/// <summary>
/// The part of the mountain that stands above the clouds, made by <c>assets/tracks/glorys_ascent/mountain.py</c>, with firs
/// on its ledges. It takes the place of the coarse land there; the clouds hide where one becomes the other.
/// </summary>
internal sealed class Summit
{
    /// <summary>Altitude above which there is no land, only the summit. Inside of the clouds.</summary>
    public const float LandEnd = 1235;

    private const float TreeLine = 1580;
    private const float MistLow = 1350; // the mist around its foot: thick here
    private const float MistHigh = 1530; // and gone here
    private const float SnowLine = 1330; // none below, and all there is where it gets steeper
    private const float FullSnow = 1800;

    // how much steeper the rock may be than usual and still hold snow
    private const float LeastSnow = 0.02f;
    private const float MostSnow = 0.34f;

    /// <summary>Loads it, and plants the firs.</summary>
    /// <returns>The parts, in world space.</returns>
    public IEnumerable<MeshData> Build()
    {
        var foot = new Vector3(LandField.Peak.X, 0, LandField.Peak.Y);
        var rock = new GlbModelLoader()
            .Load("tracks/glorys_ascent/peak.glb")
            .Meshes.Select(mesh =>
                mesh with
                {
                    Vertices =
                    [
                        .. mesh.Vertices.Select(vertex =>
                            vertex with
                            {
                                Position = vertex.Position + foot,
                                Tangent = new Vector4(
                                    (MistHigh - vertex.Position.Y) / (MistHigh - MistLow),
                                    SnowAt(vertex.Position.Y),
                                    1, // tilted layers
                                    1
                                ),
                            }
                        ),
                    ],
                    Material = mesh.Material with
                    {
                        Surface = SurfaceKind.Mountain,
                        BaseColorImage = MaterialData.Load("rock").BaseColorImage,
                        BaseColor = new Vector4(1.15f, 0.88f, 0.70f, 1),
                    },
                }
            )
            .ToArray();
        return [.. rock, .. PlantFirs(rock)];
    }

    private static float SnowAt(float altitude) =>
        float.Lerp(
            LeastSnow,
            MostSnow,
            Math.Clamp((altitude - SnowLine) / (FullSnow - SnowLine), 0, 1)
        );

    /// <summary>Small ones, on ledges that aren't too steep. Next to them, one sees how large the mountain is.</summary>
    private static IEnumerable<MeshData> PlantFirs(IEnumerable<MeshData> rock)
    {
        const float mostSteep = 0.50f; // the normal's Y
        const int perVertex = 2;
        const float spread = 9;
        var random = new Random(61);
        var firs = new MeshBuilder();
        foreach (var vertex in rock.SelectMany(mesh => mesh.Vertices))
        {
            var height = vertex.Position.Y;
            var room = (TreeLine - height) / (TreeLine - LandEnd);
            if (height < CloudSea.Layer.Top - 20 || vertex.Normal.Y < mostSteep)
            {
                continue;
            }

            for (var i = 0; i < perVertex; i++)
            {
                if (random.NextSingle() > room)
                {
                    continue;
                }

                var aside =
                    new Vector2(random.NextSingle() - 0.5f, random.NextSingle() - 0.5f) * spread;
                var slope = new Vector2(vertex.Normal.X, vertex.Normal.Z) / vertex.Normal.Y;
                var lift = -Vector2.Dot(slope, aside) - 1.5f;
                Woods.AddSimple(
                    firs,
                    vertex.Position + new Vector3(aside.X, lift, aside.Y),
                    0.7f + 0.6f * random.NextSingle(),
                    random.NextSingle()
                );
            }
        }

        return Blocks.Split(
            firs.Build(
                "Peak firs",
                new MaterialData
                {
                    BaseColor = new Vector4(0.040f, 0.062f, 0.034f, 1),
                    Metallic = 0,
                    Roughness = 0.95f,
                }
            )
        );
    }
}
