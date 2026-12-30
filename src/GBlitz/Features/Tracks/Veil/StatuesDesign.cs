using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Veil;

/// <summary>
/// The mechanical swordsmen of the hall, modelled by <c>assets/tracks/blacklight_veil/statues.py</c>, and the spirit cranes
/// of the city.
/// </summary>
internal sealed class StatuesDesign : ICreatureDesign
{
    /// <summary>The copies of every piece, in the order of the pieces.</summary>
    public static int CountOf(Piece piece) =>
        piece switch
        {
            Piece.Statue => Statues.Sides.Count,
            Piece.HighStatue => Statues.High.Count,
            Piece.Master => 1,
            Piece.Hilt or Piece.Katana or Piece.CutLine => Statues.Blades.Count,
            Piece.Eyes => Statues.Sides.Count + Statues.High.Count + 1,
            _ => Statues.Cranes,
        };

    /// <inheritdoc />
    public IReadOnlyList<CreaturePart> LoadParts()
    {
        var loader = new GlbModelLoader();
        var metal = MaterialData.Load("metal");
        var materials = new Dictionary<string, MaterialData>
        {
            // a little of their own light, or they would be lost in the dark hall
            ["lacquer"] = metal with
            {
                BaseColor = new Vector4(1.1f, 0.16f, 0.22f, 1),
                Roughness = 0.55f,
                EmissiveImage = metal.BaseColorImage,
                Emissive = new Vector3(0.75f, 0.07f, 0.55f),
            },
            ["steel"] = metal with
            {
                BaseColor = new Vector4(1.5f, 1.45f, 1.75f, 1),
                Roughness = 0.7f,
                EmissiveImage = metal.BaseColorImage,
                Emissive = new Vector3(0.45f, 0.36f, 1.05f),
            },
            ["gold"] = metal with
            {
                BaseColor = new Vector4(3.4f, 2.1f, 0.6f, 1),
                Roughness = 0.6f,
                EmissiveImage = metal.BaseColorImage,
                Emissive = new Vector3(1.7f, 0.95f, 0.18f),
            },
            ["cloth"] = new()
            {
                BaseColor = new Vector4(0.16f, 0.015f, 0.07f, 1),
                Emissive = new Vector3(0.06f, 0.004f, 0.03f),
                Metallic = 0,
                Roughness = 0.85f,
            },
            ["glow"] = VeilMaterials.Glowing(VeilMaterials.Ultraviolet * 2.4f),
        };
        var crane = new Dictionary<string, MaterialData>(materials)
        {
            ["glow"] = VeilMaterials.Glowing(new Vector3(1.9f, 1.3f, 2.7f)),
        };
        var line = new MeshBuilder();
        line.Box(new(-0.5f, 0, -0.22f), new(0.5f, 0.05f, 0.22f), Matrix4x4.Identity);
        var cutLine = new ModelData(
            [line.Build("CutLine", materials["glow"])],
            new Dictionary<string, Matrix4x4>()
        );
        return
        [
            Part("statue", Piece.Statue, materials),
            Part("statue_high", Piece.HighStatue, materials),
            Part("master", Piece.Master, materials),
            Part("hilt", Piece.Hilt, materials),
            Part("katana", Piece.Katana, materials),
            Part("eyes", Piece.Eyes, materials),
            new(cutLine, CountOf(Piece.CutLine)),
            Part("crane_body", Piece.CraneBody, crane),
            Part("crane_left", Piece.CraneLeft, crane),
            Part("crane_right", Piece.CraneRight, crane),
        ];

        CreaturePart Part(string name, Piece piece, Dictionary<string, MaterialData> palette)
        {
            var model = loader.Load($"tracks/blacklight_veil/{name}.glb");
            return new(
                model with
                {
                    Meshes =
                    [
                        .. model.Meshes.Select(mesh => mesh with { Material = palette[mesh.Name] }),
                    ],
                },
                CountOf(piece)
            );
        }
    }

    /// <inheritdoc />
    public ICreature Create(Track track) => new Statues(track);

    /// <summary>The pieces, in the order they are loaded and placed.</summary>
    internal enum Piece
    {
        Statue,
        HighStatue,
        Master,
        Hilt,
        Katana,
        Eyes,
        CutLine,
        CraneBody,
        CraneLeft,
        CraneRight,
    }
}
