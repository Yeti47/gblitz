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
            Callout = "announcer/arctic_eagle.wav",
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
            Callout = "announcer/night_raven.wav",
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
            Callout = "announcer/raging_phoenix.wav",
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
            Callout = "announcer/sparking_kestrel.wav",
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
            Callout = "announcer/phantom_crane.wav",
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
            Callout = "announcer/valkyrie_swan.wav",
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
            Callout = "announcer/money_maker.wav",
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
            Callout = "announcer/mecha_rig.wav",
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

    /// <summary>A white glider with a single camera and engines like earbuds. Good at turbo, and at looking simple.</summary>
    public static GliderDesign Ld900 { get; } =
        new()
        {
            Name = "LD-900",
            Faction = LucrumDynamics.Faction,
            Character = "Minimalist",
            Description = "Beautifully simple. The charger is sold separately.",
            Model = "gliders/glider_09.glb",
            Callout = "announcer/ld_900.wav",
            Stats = new GliderStats(
                Durability: 4,
                MaxSpeed: 6,
                Turbo: 7.5f,
                Aerodynamics: 4.5f,
                Acceleration: 4,
                Grip: 4
            ),
            JetColor = new Vector3(2.9f, 3.7f, 5.0f),
            Accent = new Vector3(0.62f, 0.82f, 1.0f),
        };

    /// <summary>The LD-900 in black and gold, with a third engine and nine cameras. Faster, heavier, and more expensive.</summary>
    public static GliderDesign Ld900PremiumPro { get; } =
        new()
        {
            Name = "LD-900 Premium Pro",
            Faction = LucrumDynamics.Faction,
            Character = "Influencer",
            Description = "Everything you loved about the LD-900, at twice the price.",
            Model = "gliders/glider_10.glb",
            Callout = "announcer/ld_900_premium_pro.wav",
            Stats = new GliderStats(
                Durability: 5,
                MaxSpeed: 7,
                Turbo: 7,
                Aerodynamics: 3,
                Acceleration: 3,
                Grip: 5
            ),
            JetColor = new Vector3(5.4f, 3.0f, 0.8f),
            Accent = new Vector3(0.97f, 0.76f, 0.38f),
        };

    /// <summary>
    /// A tank in blue camouflage with pinstripes, sent by the department for human resources. Hard to break and hard to push
    /// aside, but it takes its time, and it doesn't like to fly.
    /// </summary>
    public static GliderDesign UnionBuster { get; } =
        new()
        {
            Name = "Union Buster",
            Faction = LucrumDynamics.Faction,
            Character = "Enforcer",
            Description = "Your opinion matters. Please step away from the vehicle.",
            Model = "gliders/glider_11.glb",
            Callout = "announcer/union_buster.wav",
            Stats = new GliderStats(
                Durability: 9,
                MaxSpeed: 4,
                Turbo: 6,
                Aerodynamics: 1.5f,
                Acceleration: 2.5f,
                Grip: 7
            ),
            JetColor = new Vector3(1.1f, 2.4f, 5.8f),
            Accent = new Vector3(0.38f, 0.60f, 1.0f),
        };

    /// <summary>
    /// A bronze dart with a single, far too large booster, and a chart on its wings that goes up on the left and down on the
    /// right. Nothing gets going faster, and nothing has a lower top speed.
    /// </summary>
    public static GliderDesign PumpAndDump { get; } =
        new()
        {
            Name = "Pump & Dump",
            Faction = LucrumDynamics.Faction,
            Character = "Speculator",
            Description = "Takes off like a hot tip, and peaks just as early.",
            Model = "gliders/glider_12.glb",
            Callout = "announcer/pump_and_dump.wav",
            Stats = new GliderStats(
                Durability: 3.5f,
                MaxSpeed: 2,
                Turbo: 5,
                Aerodynamics: 5.5f,
                Acceleration: 8,
                Grip: 6
            ),
            JetColor = new Vector3(5.8f, 2.1f, 0.35f),
            Accent = new Vector3(0.96f, 0.60f, 0.34f),
        };

    /// <summary>How many gliders a faction has once it is complete.</summary>
    public const int FactionSize = 6;

    /// <summary>The gliders of each faction, in the order in which they are offered.</summary>
    public static IReadOnlyList<IReadOnlyList<GliderDesign>> Factions { get; } =
    [
        [ArcticEagle, NightRaven, RagingPhoenix, SparkingKestrel, PhantomCrane, ValkyrieSwan],
        [MoneyMaker, MechaRig, Ld900, Ld900PremiumPro, UnionBuster, PumpAndDump],
    ];

    /// <summary>Every glider, one faction after the other.</summary>
    public static IReadOnlyList<GliderDesign> All { get; } =
    [.. Factions.SelectMany(gliders => gliders)];

    /// <summary>
    /// Finds a glider by its name or a part of it, like "raven". A full name always finds its glider, even if another
    /// glider's name contains it.
    /// </summary>
    /// <param name="name">The name, in upper or lower case.</param>
    /// <returns>The glider.</returns>
    /// <exception cref="ArgumentException">There is no such glider, or more than one.</exception>
    public static GliderDesign Find(string name)
    {
        var exact = All.FirstOrDefault(glider =>
            glider.Name.Equals(name, StringComparison.OrdinalIgnoreCase)
        );
        if (exact is not null)
        {
            return exact;
        }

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
