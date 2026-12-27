using System.Numerics;
using GBlitz.Features.Factions;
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
            Faction = TalonFederation.Faction,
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
            Faction = TalonFederation.Faction,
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
            Faction = TalonFederation.Faction,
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
            Faction = TalonFederation.Faction,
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

    /// <summary>
    /// A crane out of a ghost story, with sickles for wings. Holds its line through every corner and takes a hit, but the
    /// long straights belong to others.
    /// </summary>
    public static GliderDesign PhantomCrane { get; } =
        new()
        {
            Name = "Phantom Crane",
            Faction = TalonFederation.Faction,
            Character = "Swordmaster",
            Description = "Slices through the tightest bends, and leaves top speed to others.",
            Model = "gliders/glider_05.glb",
            Stats = new GliderStats(
                Durability: 6,
                MaxSpeed: 3,
                Turbo: 4,
                Aerodynamics: 3,
                Acceleration: 6,
                Grip: 8
            ),
            JetColor = new Vector3(1.9f, 1.2f, 6),
            Accent = new Vector3(0.68f, 0.56f, 1),
        };

    /// <summary>
    /// A swan that carries the armour of a valkyrie. Shrugs off almost anything and feels at home in the air, but takes its
    /// time everywhere else.
    /// </summary>
    public static GliderDesign ValkyrieSwan { get; } =
        new()
        {
            Name = "Valkyrie Swan",
            Faction = TalonFederation.Faction,
            Character = "Guardian",
            Description = "Shrugs off every blow and rules the air, but never hurries.",
            Model = "gliders/glider_06.glb",
            Stats = new GliderStats(
                Durability: 8,
                MaxSpeed: 4,
                Turbo: 3,
                Aerodynamics: 7,
                Acceleration: 4,
                Grip: 4
            ),
            JetColor = new Vector3(4.6f, 3.7f, 2.3f),
            Accent = new Vector3(1, 0.93f, 0.72f),
        };

    /// <summary>
    /// A luxury cruiser with the engraving of a banknote. Few are as fast in a straight line, but its
    /// wings are only there for the looks.
    /// </summary>
    public static GliderDesign MoneyMaker { get; } =
        new()
        {
            Name = "Money Maker",
            Faction = LucrumDynamics.Faction,
            Character = "Tycoon",
            Description = "Buys its way down every straight, but flies like a safe.",
            Model = "gliders/glider_07.glb",
            Stats = new GliderStats(
                Durability: 4,
                MaxSpeed: 7.5f,
                Turbo: 7.5f,
                Aerodynamics: 2,
                Acceleration: 4,
                Grip: 5
            ),
            JetColor = new Vector3(0.7f, 4.8f, 1.5f),
            Accent = new Vector3(0.30f, 0.86f, 0.50f),
        };

    /// <summary>
    /// A steel truck with the arms of a robot and the engines of a rocket. Flies better than anything else, as long as it
    /// doesn't touch anything.
    /// </summary>
    public static GliderDesign MechaRig { get; } =
        new()
        {
            Name = "The Mecha Rig",
            Faction = LucrumDynamics.Faction,
            Character = "Visionary",
            Description = "Rules the air, as promised. Everything else is still in beta.",
            Model = "gliders/glider_08.glb",
            Stats = new GliderStats(
                Durability: 1,
                MaxSpeed: 4.5f,
                Turbo: 6.5f,
                Aerodynamics: 8,
                Acceleration: 6,
                Grip: 4
            ),
            JetColor = new Vector3(5.2f, 2.0f, 2.6f),
            Accent = new Vector3(0.76f, 0.84f, 0.92f),
        };

    /// <summary>How many gliders a faction has once it is complete.</summary>
    public const int FactionSize = 6;

    /// <summary>The gliders of each faction, in the order in which they are offered.</summary>
    public static IReadOnlyList<IReadOnlyList<GliderDesign>> Factions { get; } =
    [
        [ArcticEagle, NightRaven, RagingPhoenix, SparkingKestrel, PhantomCrane, ValkyrieSwan],
        [MoneyMaker, MechaRig],
    ];

    /// <summary>Every glider, one faction after the other.</summary>
    public static IReadOnlyList<GliderDesign> All { get; } =
    [.. Factions.SelectMany(gliders => gliders)];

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
