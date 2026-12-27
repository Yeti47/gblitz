using System.Numerics;
using GBlitz.CrossCutting.Models;

namespace GBlitz.Features.Factions.Talons;

/// <summary>
/// Generates the Talon Federation's home: a round platform above the clouds, held by giant talons, one for each element,
/// and with mountains around it.
/// </summary>
internal sealed class TalonAerie
{
    /// <summary>The middle of the platform's floor.</summary>
    public static readonly Vector3 Middle = new(0, Backdrop.FloorHeight, -Backdrop.CarouselRadius);

    private const float CrestGlow = 2.6f;
    private const float MistBottom = -16; // the clouds
    private const float MistTop = -5;

    // Frost, night, fire, thunder, spirit, and light. All of them are in the back, where the camera sees them.
    private static readonly (float Angle, Vector3 Color)[] Talons =
    [
        (-112, new(0.35f, 1.5f, 3.6f)),
        (-139, new(0.2f, 2.5f, 1.9f)),
        (-166, new(3.6f, 1.0f, 0.15f)),
        (166, new(3.3f, 2.6f, 0.3f)),
        (139, new(1.9f, 0.9f, 3.8f)),
        (112, new(3.0f, 2.6f, 1.8f)),
    ];

    /// <summary>Builds the platform and everything around it.</summary>
    /// <param name="crest">The sign in the floor.</param>
    /// <returns>The model.</returns>
    public static ModelData Build(Crest crest) =>
        new(
            [
                .. new TalonPlatform().Build(),
                .. Sink(crest.LoadRelief()),
                .. LoadTalons(),
                .. LoadMountains(),
            ],
            new Dictionary<string, Matrix4x4>()
        );

    /// <summary>The talons, made by <c>assets/factions/talons.py</c>. They only differ in the colour of their light.</summary>
    private static IEnumerable<MeshData> LoadTalons()
    {
        var talon = new GlbModelLoader().Load("factions/talon_federation/talon.glb");
        return Talons.SelectMany(place =>
        {
            var turn = Matrix4x4.CreateRotationY(place.Angle * MathF.PI / 180);
            return talon.Meshes.Select(mesh =>
                mesh with
                {
                    Vertices =
                    [
                        .. mesh.Vertices.Select(vertex => new Vertex(
                            Vector3.Transform(vertex.Position, turn) + Middle,
                            Vector3.TransformNormal(vertex.Normal, turn),
                            Vector4.Transform(vertex.Tangent, turn),
                            vertex.Uv
                        )),
                    ],
                    Material = mesh.Material with { Emissive = place.Color },
                }
            );
        });
    }

    /// <summary>Lays the crest onto the bottom of the pit.</summary>
    private static IEnumerable<MeshData> Sink(ModelData relief) =>
        relief.Meshes.Select(mesh =>
            mesh with
            {
                Vertices =
                [
                    .. mesh.Vertices.Select(vertex =>
                        vertex with
                        {
                            Position =
                                vertex.Position + Middle - Vector3.UnitY * TalonPlatform.CrestDepth,
                        }
                    ),
                ],
                Material = mesh.Material with { Emissive = mesh.Material.Emissive * CrestGlow },
            }
        );

    /// <summary>The mountains, made by <c>assets/factions/mountains.py</c>. The mist is deeper farther down.</summary>
    private static IEnumerable<MeshData> LoadMountains() =>
        new GlbModelLoader()
            .Load("factions/talon_federation/mountains.glb")
            .Meshes.Select(mesh =>
                mesh with
                {
                    Vertices =
                    [
                        .. mesh.Vertices.Select(vertex =>
                            vertex with
                            {
                                Tangent = new Vector4(
                                    (MistTop - vertex.Position.Y) / (MistTop - MistBottom),
                                    0,
                                    0,
                                    1
                                ),
                            }
                        ),
                    ],
                    Material = mesh.Material with
                    {
                        Surface = SurfaceKind.Mountain,
                        BaseColorImage = MaterialData.Load("rock").BaseColorImage,
                        BaseColor = new Vector4(0.62f, 0.70f, 0.95f, 1), // against the warm light
                    },
                }
            );
}
