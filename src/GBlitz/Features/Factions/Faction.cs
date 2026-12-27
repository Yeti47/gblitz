using System.Numerics;

namespace GBlitz.Features.Factions;

/// <summary>A group of gliders that share a theme, a history, and a home.</summary>
public sealed record Faction
{
    /// <summary>What it is called.</summary>
    public required string Name { get; init; }

    /// <summary>What it lives by, in a few words.</summary>
    public required string Motto { get; init; }

    /// <summary>Its story, line by line.</summary>
    public required IReadOnlyList<string> Lore { get; init; }

    /// <summary>Its sign.</summary>
    public required Crest Crest { get; init; }

    /// <summary>Its colour in menus, as shown on screen (sRGB).</summary>
    public required Vector3 Accent { get; init; }

    /// <summary>Its home, where its gliders are presented.</summary>
    public required Backdrop Backdrop { get; init; }
}
