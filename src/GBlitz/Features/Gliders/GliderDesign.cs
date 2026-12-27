using System.Numerics;
using GBlitz.Features.Factions;
using GBlitz.Simulation.Gliders;

namespace GBlitz.Features.Gliders;

/// <summary>A glider the player can choose.</summary>
public sealed record GliderDesign
{
    /// <summary>What it is called.</summary>
    public required string Name { get; init; }

    /// <summary>Whom it races for.</summary>
    public required Faction Faction { get; init; }

    /// <summary>Its character, in a word or two.</summary>
    public required string Character { get; init; }

    /// <summary>What it is like to race with it, in one sentence.</summary>
    public required string Description { get; init; }

    /// <summary>Its model, below the asset folder.</summary>
    public required string Model { get; init; }

    /// <summary>Its name, said by the announcer. Below the asset folder.</summary>
    public required string Callout { get; init; }

    /// <summary>What it is good at, before any tuning.</summary>
    public required GliderStats Stats { get; init; }

    /// <summary>Colour of the flames behind its jets. Above 1 it glows.</summary>
    public required Vector3 JetColor { get; init; }

    /// <summary>Its colour in menus, as shown on screen (sRGB).</summary>
    public required Vector3 Accent { get; init; }
}
