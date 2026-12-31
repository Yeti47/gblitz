using System.Numerics;
using GBlitz.CrossCutting.Models;

namespace GBlitz.Features.Tracks.Reach;

/// <summary>
/// Surfaces that several things on Stormglass Reach share. Every one is loaded once, because meshes only share images that
/// are the same.
/// </summary>
internal sealed class ReachMaterials
{
    /// <summary>The light of everything magnetic, like the strips on the road.</summary>
    public static readonly Vector3 Magnetism = new(2.6f, 0.18f, 2.3f);

    /// <summary>The light of everything that is charged, like the prongs' tips. It warns: whatever has it may hurt.</summary>
    public static readonly Vector3 Charge = new(3.2f, 3.8f, 7);

    private readonly MaterialData _metal = MaterialData.Load("metal");
    private readonly MaterialData _crystal = MaterialData.Load("crystal");

    /// <summary>Dark metal, of claws, talons, and rods.</summary>
    public MaterialData Metal => _metal with { BaseColor = new Vector4(0.80f, 0.76f, 0.95f, 1) };

    /// <summary>Copper, of windings.</summary>
    public MaterialData Copper =>
        _metal with
        {
            BaseColor = new Vector4(4.2f, 1.75f, 0.85f, 1),
            Roughness = 0.8f,
        };

    /// <summary>Glass that lightning has melted out of the ground.</summary>
    public MaterialData Glass =>
        _crystal with
        {
            BaseColor = new Vector4(0.42f, 0.55f, 0.80f, 1),
            Emissive = new Vector3(0.05f, 0.08f, 0.22f), // light that gets lost inside
        };

    /// <summary>Dark, magnetic rock.</summary>
    public MaterialData Lodestone =>
        _crystal with
        {
            BaseColor = new Vector4(0.11f, 0.09f, 0.14f, 1),
        };

    /// <summary>A surface that glows by itself.</summary>
    /// <param name="light">Its light, in linear HDR.</param>
    /// <returns>The material.</returns>
    public static MaterialData Glowing(Vector3 light) =>
        new()
        {
            BaseColor = new Vector4(0.02f, 0.02f, 0.02f, 1),
            Emissive = light,
            Metallic = 0,
        };
}
