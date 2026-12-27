using System.Numerics;
using GBlitz.CrossCutting.Rendering;
using GBlitz.Features.Factions.Talons;

namespace GBlitz.Features.Factions;

/// <summary>The first faction: birds of prey and other hunters of the sky, each bound to an element.</summary>
public static class TalonFederation
{
    // before the faction, which needs it: static members are initialized from top to bottom
    private static readonly Crest Sign = new("talon_federation", new Vector3(0.81f, 0.57f, 0.13f));

    /// <summary>The faction.</summary>
    public static Faction Faction { get; } =
        new()
        {
            Name = "Talon Federation",
            Motto = "The sky belongs to those who dive.",
            Lore =
            [
                "High above the clouds, every element chose a bird.",
                "Now all of them share one nest, and they settle",
                "their quarrels on the track.",
            ],
            Accent = new Vector3(1, 0.80f, 0.48f),
            Crest = Sign,
            Backdrop = new Backdrop
            {
                Atmosphere = new Atmosphere
                {
                    Zenith = new Vector3(0.0f, 0.14f, 0.92f),
                    Horizon = new Vector3(1.08f, 0.64f, 0.45f),
                    SunDirection = new Vector3(-0.80f, 0.52f, 0.38f), // from the side, to bring out every shape
                    Sun = new Vector3(6.6f, 4.5f, 2.7f),
                    Below = new Vector3(0.13f, 0.13f, 0.19f),
                    Ground = new Vector3(0.80f, 0.76f, 0.80f),
                    Clouds = 1,
                },
                HazeDensity = 0.0023f,
                GroundHeight = -16,
                Scenery = TalonAerie.Build(Sign),
                Flyer = TalonBird.Build(),
                Flyers = 18,
                Flight = TalonBird.FlightAt,
            },
        };
}
