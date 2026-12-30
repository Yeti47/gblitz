using System.Numerics;
using GBlitz.CrossCutting.Models;

namespace GBlitz.Features.Tracks.Veil;

/// <summary>Everything the scenery of Blacklight Veil is built into, one mesh for every surface.</summary>
internal sealed class VeilMeshes
{
    private const float FacadeTile = 48; // a window of the images is then 6 m wide, and a floor 3 m high

    public MeshBuilder WarmFronts { get; } = new(FacadeTile);
    public MeshBuilder CoolFronts { get; } = new(FacadeTile);
    public MeshBuilder Highrise { get; } = new(44); // fourteen floors of the image, 3 m each
    public MeshBuilder Shops { get; } = new();
    public MeshBuilder Hologram { get; } = new();
    public MeshBuilder Concrete { get; } = new(8);
    public MeshBuilder Wood { get; } = new(6);
    public MeshBuilder RoofTiles { get; } = new(5);
    public MeshBuilder Lacquer { get; } = new(4);
    public MeshBuilder Stone { get; } = new(3);
    public MeshBuilder Cloth { get; } = new(4);
    public MeshBuilder Pink { get; } = new();
    public MeshBuilder Cyan { get; } = new();
    public MeshBuilder Violet { get; } = new();
    public MeshBuilder Backlight { get; } = new();
    public MeshBuilder Paper { get; } = new();
    public MeshBuilder Windows { get; } = new();
    public MeshBuilder Streets { get; } = new();
    public MeshBuilder Blossoms { get; } = new(3);
    public MeshBuilder Curtain { get; } = new();
    public Boards Boards { get; } = new();

    public IEnumerable<MeshData> Build()
    {
        var metal = MaterialData.Load("metal");
        var wood = MaterialData.Load("dojo_wood");
        return
        [
            WarmFronts.Build("WarmFronts", VeilMaterials.Facade("facade_warm")),
            CoolFronts.Build("CoolFronts", VeilMaterials.Facade("facade_cool")),
            Highrise.Build("Highrise", VeilMaterials.Facade("highrise")),
            Shops.Build("Shops", VeilMaterials.Shops()),
            Hologram.Build(
                "Hologram",
                new MaterialData
                {
                    Surface = SurfaceKind.Glow,
                    BaseColor = new Vector4(0.45f, 0.18f, 1.1f, 0),
                    Metallic = 0,
                }
            ),
            Concrete.Build(
                "Concrete",
                metal with
                {
                    BaseColor = new Vector4(0.5f, 0.48f, 0.62f, 1),
                }
            ),
            Wood.Build("Wood", wood),
            RoofTiles.Build(
                "RoofTiles",
                MaterialData.Load("roof_tiles") with
                {
                    BaseColor = new Vector4(0.8f, 0.8f, 1.1f, 1),
                }
            ),
            Lacquer.Build(
                "Lacquer",
                wood with
                {
                    BaseColor = new Vector4(3.2f, 0.35f, 0.35f, 1),
                    Emissive = new Vector3(0.05f, 0.004f, 0.012f),
                }
            ),
            Stone.Build(
                "Stone",
                MaterialData.Load("stone") with
                {
                    BaseColor = new Vector4(0.8f, 0.78f, 0.95f, 1),
                }
            ),
            Cloth.Build(
                "Cloth",
                new MaterialData
                {
                    BaseColor = new Vector4(0.09f, 0.01f, 0.06f, 1),
                    Emissive = new Vector3(0.025f, 0.004f, 0.03f),
                    Metallic = 0,
                }
            ),
            Pink.Build("Pink", VeilMaterials.Glowing(new Vector3(3.6f, 0.25f, 1.7f))),
            Cyan.Build("Cyan", VeilMaterials.Glowing(new Vector3(0.15f, 2.2f, 3.2f))),
            Violet.Build("Violet", VeilMaterials.Glowing(VeilMaterials.Ultraviolet)),
            Backlight.Build("Backlight", VeilMaterials.Glowing(VeilMaterials.Ultraviolet * 0.12f)),
            Paper.Build("Paper", VeilMaterials.Glowing(new Vector3(2.6f, 0.45f, 0.12f))),
            Windows.Build("Windows", VeilMaterials.Glowing(new Vector3(1.5f, 0.95f, 0.45f))),
            Streets.Build("Streets", VeilMaterials.Glowing(new Vector3(0.55f, 0.28f, 0.5f))),
            Blossoms.Build(
                "Blossoms",
                new MaterialData
                {
                    BaseColor = new Vector4(0.9f, 0.3f, 0.55f, 1),
                    Emissive = new Vector3(0.55f, 0.08f, 0.28f),
                    Metallic = 0,
                    Roughness = 0.8f,
                }
            ),
            Curtain.Build(
                "Curtain",
                new MaterialData
                {
                    Surface = SurfaceKind.Glow,
                    BaseColor = new Vector4(1.6f, 0.2f, 0.85f, 0),
                    Metallic = 0,
                }
            ),
            .. Boards.Build(),
        ];
    }
}
