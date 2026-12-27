using GBlitz.CrossCutting.Models;
using GBlitz.CrossCutting.Rendering;

namespace GBlitz.Features.Factions;

/// <summary>
/// A place where gliders are presented. The gliders stand on a carousel, seen from +Z: the selected one is at the origin,
/// and the others are around <see cref="CarouselRadius"/> behind it.
/// </summary>
public sealed record Backdrop
{
    /// <summary>Distance of the gliders from the middle of the carousel, which is on the Z axis behind the origin.</summary>
    public const float CarouselRadius = 9;

    /// <summary>Height of the floor below the gliders.</summary>
    public const float FloorHeight = -0.9f;

    /// <summary>Its light and colours.</summary>
    public required Atmosphere Atmosphere { get; init; }

    /// <summary>How quickly things fade into the distance, per metre.</summary>
    public required float HazeDensity { get; init; }

    /// <summary>Height of the endless ground plane, which can be far below the floor.</summary>
    public required float GroundHeight { get; init; }

    /// <summary>Everything that stands still.</summary>
    public required ModelData Scenery { get; init; }

    /// <summary>Something that flies around: heading along +Z, and with wings that beat along Y.</summary>
    public required ModelData Flyer { get; init; }

    /// <summary>How many of them there are.</summary>
    public required int Flyers { get; init; }
}
