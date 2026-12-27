using System.Numerics;
using GBlitz.Simulation.Gliders;

namespace GBlitz.Features.Gliders;

/// <summary>All gliders in the game.</summary>
public static class GliderRoster
{
    /// <summary>The all-rounder, in the colours of ice.</summary>
    public static GliderDesign ArcticEagle { get; } =
        new()
        {
            Name = "Arctic Eagle",
            Character = "All-rounder",
            Description = "Good at everything, and never caught off guard.",
            Model = "gliders/glider_01.glb",
            Stats = GliderStats.Balanced,
            JetColor = new Vector3(0.5f, 1.9f, 5.5f),
            Accent = new Vector3(0.42f, 0.80f, 1),
        };

    /// <summary>The thief: nimble on the ground and in the air, but it can't take much and is slow on long straights.</summary>
    public static GliderDesign NightRaven { get; } =
        new()
        {
            Name = "Night Raven",
            Character = "Thief",
            Description = "Nimble on the ground and in the air, but fragile.",
            Model = "gliders/glider_02.glb",
            Stats = new GliderStats(
                Durability: 2,
                MaxSpeed: 2,
                Turbo: 6.5f,
                Aerodynamics: 7,
                Acceleration: 6,
                Grip: 6.5f
            ),
            JetColor = new Vector3(0.3f, 4.2f, 3.2f),
            Accent = new Vector3(0.22f, 0.92f, 0.80f),
        };

    /// <summary>The sprinter: slow to get going and heavy to steer, but nothing is faster on a straight.</summary>
    public static GliderDesign RagingPhoenix { get; } =
        new()
        {
            Name = "Raging Phoenix",
            Character = "Sprinter",
            Description = "Slow to get going, but unbeatable on a straight.",
            Model = "gliders/glider_03.glb",
            Stats = new GliderStats(
                Durability: 5.5f,
                MaxSpeed: 8,
                Turbo: 6.5f,
                Aerodynamics: 3,
                Acceleration: 2.5f,
                Grip: 4.5f
            ),
            JetColor = new Vector3(5.5f, 1.7f, 0.25f),
            Accent = new Vector3(1, 0.56f, 0.16f),
        };

    /// <summary>
    /// A kestrel in a thunderstorm: four engines, but hardly any wings. It leaps out of every corner and has the best
    /// turbo, but slides on the ground and drops like a stone in the air.
    /// </summary>
    public static GliderDesign SparkingKestrel { get; } =
        new()
        {
            Name = "Sparking Kestrel",
            Character = "Daredevil",
            Description = "Explosive out of every corner, but hard to tame.",
            Model = "gliders/glider_04.glb",
            Stats = new GliderStats(
                Durability: 4,
                MaxSpeed: 6,
                Turbo: 8,
                Aerodynamics: 2,
                Acceleration: 7,
                Grip: 3
            ),
            JetColor = new Vector3(5, 3.9f, 0.45f),
            Accent = new Vector3(1, 0.87f, 0.12f),
        };

    /// <summary>Every glider, in the order in which they are offered.</summary>
    public static IReadOnlyList<GliderDesign> All { get; } =
    [ArcticEagle, NightRaven, RagingPhoenix, SparkingKestrel];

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
