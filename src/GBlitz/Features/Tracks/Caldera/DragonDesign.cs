using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Caldera;

/// <summary>A metal dragon, modelled by <c>assets/tracks/ember_caldera/dragon.py</c>, and its way through the caldera.</summary>
internal sealed class DragonDesign : ICreatureDesign
{
    /// <summary>
    /// Where it is when the player is at a distance on the lap: seen ahead, beside the track, or above it, but never in the
    /// way.
    /// </summary>
    public static IReadOnlyList<(float Distance, Vector3 Place)> Route { get; } =
    [
        (0, new(-55, 205, 240)), // across the start straight
        (450, new(60, 182, 780)),
        (900, new(-55, 188, 1330)),
        (1300, new(0, 205, 1665)),
        (1800, new(-430, 175, 1560)), // down into the crater with the player
        (2300, new(-900, 125, 1670)),
        (2800, new(-1400, 112, 1555)),
        (3300, new(-1850, 85, 1575)),
        (3700, new(-1945, 34, 1100)), // skimming the lava beside the S-bends
        (4100, new(-1795, 42, 720)),
        (4500, new(-1950, 48, 390)),
        (4900, new(-1730, 115, 140)), // up the flank of the volcano
        (5250, new(-1430, 230, 110)),
        (5600, new(-1150, 235, -235)), // beside the player as they burst out
        (6000, new(-800, 232, -345)), // over the crater, level with whoever leaps across
        (6400, new(-450, 165, -300)),
        (6850, new(-190, 232, -200)),
        (7300, new(95, 205, -55)),
        (7700, new(480, 140, -425)), // around the spiral
        (8050, new(170, 195, -570)),
        (8250, new(-125, 222, -160)),
    ];

    /// <inheritdoc />
    public IReadOnlyList<CreaturePart> LoadParts()
    {
        var loader = new GlbModelLoader();
        var scales = MaterialData.Load("dragon_scales");
        var metal = MaterialData.Load("metal");
        var materials = new Dictionary<string, MaterialData>
        {
            // a little of their own light, or it would be lost against the dark rock
            ["scales"] = scales with
            {
                BaseColor = new Vector4(1.5f, 1.35f, 1.3f, 1),
                EmissiveImage = scales.BaseColorImage,
                Emissive = new Vector3(0.55f, 0.2f, 0.12f),
            },
            ["gold"] = metal with
            {
                BaseColor = new Vector4(3.6f, 2.2f, 0.55f, 1),
                Roughness = 0.6f,
                EmissiveImage = metal.BaseColorImage,
                Emissive = new Vector3(0.9f, 0.45f, 0.06f),
            },
            ["steel"] = metal with { BaseColor = new Vector4(0.45f, 0.42f, 0.45f, 1) },
            ["glow"] = new()
            {
                BaseColor = new Vector4(0.02f, 0.02f, 0.02f, 1),
                Emissive = new Vector3(16, 5, 0.5f),
                Metallic = 0,
            },
        };
        return
        [
            Part("head", 1),
            Part("body", Dragon.BodyCount),
            Part("legs", Dragon.LegsCount),
            Part("tail", 1),
        ];

        CreaturePart Part(string name, int copies)
        {
            var model = loader.Load($"tracks/ember_caldera/dragon_{name}.glb");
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
                copies
            );
        }
    }

    /// <inheritdoc />
    public ICreature Create(Track track) => new Dragon(new FlightPath([.. Route], track.Length));
}
