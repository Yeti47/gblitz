using System.Numerics;
using GBlitz.CrossCutting.Rendering;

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
                    Zenith = new Vector3(0.0f, 0.19f, 1.05f),
                    Horizon = new Vector3(1.0f, 0.73f, 0.58f),
                    Sun = new Vector3(3.7f, 3.0f, 2.3f),
                    Below = new Vector3(0.13f, 0.13f, 0.19f),
                    Ground = new Vector3(0.80f, 0.76f, 0.80f),
                    Clouds = 1,
                },
                HazeDensity = 0.0042f,
                GroundHeight = -16,
                Scenery = new TalonAerie().Build(Sign),
                Flyer = TalonAerie.Bird(),
                Flyers = 18,
            },
        };
}
