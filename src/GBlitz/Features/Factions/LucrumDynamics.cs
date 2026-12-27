using System.Numerics;
using GBlitz.CrossCutting.Rendering;
using GBlitz.Features.Factions.Lucrum;

namespace GBlitz.Features.Factions;

/// <summary>The second faction: a company that would sell its own pilots, if there were a margin in it.</summary>
public static class LucrumDynamics
{
    // before the faction, which needs it: static members are initialized from top to bottom
    private static readonly Crest Sign = new("lucrum_dynamics", new Vector3(0.10f, 0.50f, 0.30f));

    /// <summary>The faction.</summary>
    public static Faction Faction { get; } =
        new()
        {
            Name = "Lucrum Dynamics",
            Motto = "Shareholders first. Survivors second.",
            Lore =
            [
                "Another record quarter! To celebrate, the pit crew",
                "was let go. Brakes are a subscription, pilots are a",
                "rounding error, and every crash is tax-deductible.",
            ],
            Accent = new Vector3(0.62f, 0.95f, 0.70f),
            Crest = Sign,
            Backdrop = new Backdrop
            {
                Atmosphere = new Atmosphere
                {
                    // an evening in the smog, which is why it looks like money
                    Zenith = new Vector3(0.05f, 0.30f, 0.42f),
                    Horizon = new Vector3(0.92f, 0.76f, 0.50f),
                    SunDirection = new Vector3(-0.78f, 0.46f, 0.42f), // from the side, to bring out every shape
                    Sun = new Vector3(6.0f, 5.0f, 3.7f),
                    Below = new Vector3(0.15f, 0.18f, 0.17f),
                    Ground = new Vector3(0.62f, 0.56f, 0.42f),
                    Clouds = 1,
                },
                HazeDensity = 0.0024f,
                GroundHeight = -42,
                Scenery = LucrumPenthouse.Build(Sign),
                Flyer = LucrumBanknote.Build(),
                Flyers = 24,
                Flight = LucrumBanknote.FallAt,
            },
        };
}
