using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Peak;

/// <summary>
/// The sabre-toothed spirit of ice that watches over Blizzard Peak, modelled by
/// <c>assets/tracks/blizzard_peak/spirit.py</c>, and the splinters that circle it.
/// </summary>
internal sealed class SpiritDesign : ICreatureDesign
{
    private const float IceTile = 3.2f; // metres of the model, which is far smaller than what stands in the world

    /// <inheritdoc />
    public IReadOnlyList<CreaturePart> LoadParts()
    {
        var loader = new GlbModelLoader();
        var ice = MaterialData.Load("glacier") with
        {
            Surface = SurfaceKind.Spirit,
            BaseColor = new Vector4(0.34f, 0.55f, 0.78f, 1 / IceTile),
            Emissive = new Vector3(0.08f, 0.85f, 1.3f),
        };
        var materials = new Dictionary<string, MaterialData>
        {
            ["ice"] = ice,
            ["shards"] = ice with { BaseColor = new Vector4(0.6f, 0.85f, 1.05f, 1 / IceTile) },
            ["fangs"] = ice with
            {
                BaseColor = new Vector4(2.2f, 2.1f, 1.9f, 1 / IceTile),
                Emissive = new Vector3(0.35f, 0.75f, 0.95f),
            },
            // most of it gets lost in the haze
            ["eyes"] = PeakMaterials.Glowing(new Vector3(8, 52, 74)),
        };
        return
        [
            Part("body"),
            Part("head"),
            new(
                BuildSplinter(ice with { Emissive = new Vector3(0.4f, 1.9f, 2.7f) }),
                Spirit.Splinters
            ),
        ];

        CreaturePart Part(string name)
        {
            var model = loader.Load($"tracks/blizzard_peak/spirit_{name}.glb");
            return new(
                model with
                {
                    Meshes =
                    [
                        .. model.Meshes.Select(mesh =>
                            mesh with
                            {
                                Material = materials[mesh.Name],
                            }
                        ),
                    ],
                },
                1
            );
        }
    }

    /// <inheritdoc />
    public ICreature Create(Track track) => new Spirit(track);

    /// <summary>A crystal with two points, 1 m from its middle to either of them.</summary>
    private static ModelData BuildSplinter(MaterialData material)
    {
        const int sides = 4;
        const float width = 0.28f;
        var mesh = new MeshBuilder();
        for (var i = 0; i < sides; i++)
        {
            var (a, b) = (Around(i), Around(i + 1));
            foreach (var tip in (ReadOnlySpan<Vector3>)[Vector3.UnitY, -Vector3.UnitY])
            {
                var edge = (a - b) * 0.001f; // two corners share the tip
                mesh.Quad(a, b, tip, tip + edge, a + b + tip * width);
            }
        }

        return new ModelData(
            [mesh.Build("Splinter", material)],
            new Dictionary<string, Matrix4x4>()
        );

        static Vector3 Around(int i)
        {
            var (sin, cos) = MathF.SinCos(i * MathF.Tau / sides);
            return new Vector3(sin, 0, cos) * width;
        }
    }
}
