using System.Numerics;
using GBlitz.Simulation.Gliders;

namespace GBlitz.Features.Gliders;

/// <summary>All gliders in the game.</summary>
public static class GliderRoster
{
    /// <summary>The all-rounder, in the colours of ice.</summary>
    public static GliderDesign ArcticEagle { get; } =
        new(
            "Arctic Eagle",
            "gliders/glider_01.glb",
            GliderStats.Balanced,
            JetColor: new Vector3(0.5f, 1.9f, 5.5f)
        );

    /// <summary>The thief: nimble on the ground and in the air, but it can't take much and is slow on long straights.</summary>
    public static GliderDesign NightRaven { get; } =
        new(
            "Night Raven",
            "gliders/glider_02.glb",
            new GliderStats(
                Durability: 2,
                MaxSpeed: 2,
                Turbo: 6.5f,
                Aerodynamics: 7,
                Acceleration: 6,
                Grip: 6.5f
            ),
            JetColor: new Vector3(0.3f, 4.2f, 3.2f)
        );

    /// <summary>The sprinter: slow to get going and heavy to steer, but nothing is faster on a straight.</summary>
    public static GliderDesign RagingPhoenix { get; } =
        new(
            "Raging Phoenix",
            "gliders/glider_03.glb",
            new GliderStats(
                Durability: 5.5f,
                MaxSpeed: 8,
                Turbo: 6.5f,
                Aerodynamics: 3,
                Acceleration: 2.5f,
                Grip: 4.5f
            ),
            JetColor: new Vector3(5.5f, 1.7f, 0.25f)
        );

    /// <summary>Every glider, in the order in which they are offered.</summary>
    public static IReadOnlyList<GliderDesign> All { get; } =
    [ArcticEagle, NightRaven, RagingPhoenix];

    /// <summary>Finds a glider by its name or a part of it, like "raven".</summary>
    /// <param name="name">The name, in upper or lower case.</param>
    /// <returns>The glider.</returns>
    /// <exception cref="ArgumentException">There is no such glider, or more than one.</exception>
    public static GliderDesign Find(string name)
    {
        var matches = All.Where(glider =>
                glider.Name.Contains(name, StringComparison.OrdinalIgnoreCase)
            )
            .ToArray();
        return matches is [var match]
            ? match
            : throw new ArgumentException(
                $"There are {matches.Length} gliders called '{name}'. Choose one of: {string.Join(", ", All.Select(glider => glider.Name))}."
            );
    }
}
