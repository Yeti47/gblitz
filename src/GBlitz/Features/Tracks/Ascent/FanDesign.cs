using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Ascent;

/// <summary>
/// The fan in the mouth of the tube, three golden swan wings around a shield, modelled by
/// <c>assets/tracks/glorys_ascent/fan.py</c>.
/// </summary>
internal sealed class FanDesign : ICreatureDesign
{
    /// <inheritdoc />
    public IReadOnlyList<CreaturePart> LoadParts()
    {
        var metal = MaterialData.Load("metal");
        var materials = new Dictionary<string, MaterialData>
        {
            // a little of its own light: it hangs in the shade, and has to be seen from far above
            ["gold"] = metal with
            {
                BaseColor = new Vector4(3.6f, 2.3f, 0.7f, 1),
                Roughness = 0.5f,
                EmissiveImage = metal.BaseColorImage,
                Emissive = new Vector3(4.2f, 2.1f, 0.32f),
            },
            ["steel"] = metal with { BaseColor = new Vector4(1.1f, 0.8f, 0.5f, 1) },
            ["enamel"] = metal with
            {
                BaseColor = new Vector4(0.9f, 0.06f, 0.08f, 1),
                Roughness = 0.4f,
                EmissiveImage = metal.BaseColorImage,
                Emissive = new Vector3(0.5f, 0.02f, 0.03f),
            },
            ["glow"] = new()
            {
                BaseColor = new Vector4(0.02f, 0.02f, 0.02f, 1),
                Emissive = new Vector3(4.5f, 3.1f, 1.2f),
                Metallic = 0,
            },
        };
        var model = new GlbModelLoader().Load("tracks/glorys_ascent/fan.glb");
        return
        [
            new(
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
                GlorysAscent.Layout.Fans.Count
            ),
        ];
    }

    /// <inheritdoc />
    public ICreature Create(Track track) => new TurningFans(track);
}
