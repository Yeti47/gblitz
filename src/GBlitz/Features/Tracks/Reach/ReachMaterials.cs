using System.Numerics;
using GBlitz.CrossCutting.Models;

namespace GBlitz.Features.Tracks.Reach;

/// <summary>Colours that several things on Stormglass Reach share.</summary>
internal static class ReachMaterials
{
    /// <summary>The light of everything magnetic, like the strips on the road.</summary>
    public static readonly Vector3 Magnetism = new(2.6f, 0.18f, 2.3f);

    /// <summary>The light of everything that is charged, like the prongs' tips.</summary>
    public static readonly Vector3 Charge = new(3.2f, 3.8f, 7);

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
