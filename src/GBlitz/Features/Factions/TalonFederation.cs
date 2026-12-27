using System.Numerics;
using GBlitz.CrossCutting.Rendering;

namespace GBlitz.Features.Factions;

/// <summary>The first faction: birds of prey and other hunters of the sky, each bound to an element.</summary>
public static class TalonFederation
{
    // before the faction, which needs it: static members are initialized from top to bottom
    private static readonly Crest Sign = CreateCrest();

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

    /// <summary>An eagle's head between its wings, above three claws. Follows <c>crest.png</c>, without its details.</summary>
    private static Crest CreateCrest()
    {
        CrestShape[] left =
        [
            // feathers, from top to bottom
            CrestShape.Between(
                (new(-0.94f, -0.86f), new(-1.02f, -0.39f), new(-0.44f, -0.25f)),
                (new(-0.94f, -0.86f), new(-0.72f, -0.62f), new(-0.45f, -0.44f))
            ),
            CrestShape.Between(
                (new(-0.92f, -0.36f), new(-0.87f, 0.05f), new(-0.39f, -0.01f)),
                (new(-0.92f, -0.36f), new(-0.66f, -0.23f), new(-0.41f, -0.17f))
            ),
            CrestShape.Between(
                (new(-0.82f, 0.02f), new(-0.72f, 0.24f), new(-0.57f, 0.31f)),
                (new(-0.82f, 0.02f), new(-0.60f, 0.06f), new(-0.38f, 0.05f))
            ),
            // crown and cheek; the gap between them is the brow
            CrestShape.Between(
                (new(-0.38f, -0.50f), new(-0.27f, -0.76f), new(0, -0.77f)),
                (new(-0.38f, -0.50f), new(-0.19f, -0.47f), new(0, -0.35f))
            ),
            CrestShape.Between(
                (new(-0.39f, -0.42f), new(-0.38f, 0.04f), new(-0.02f, 0.14f)),
                (new(-0.30f, -0.40f), new(-0.19f, -0.20f), new(-0.02f, 0.06f))
            ),
            // toe and claw
            CrestShape.Between(
                (new(-0.49f, 0.29f), new(-0.36f, -0.01f), new(-0.21f, 0.32f)),
                (new(-0.49f, 0.29f), new(-0.35f, 0.16f), new(-0.21f, 0.32f))
            ),
            CrestShape.Between(
                (new(-0.44f, 0.28f), new(-0.56f, 0.52f), new(-0.16f, 0.81f)),
                (new(-0.25f, 0.33f), new(-0.40f, 0.48f), new(-0.16f, 0.81f))
            ),
        ];
        CrestShape[] middle =
        [
            // beak, toe, and claw
            CrestShape.Between(
                (new(0, -0.31f), new(-0.24f, -0.25f), new(0, 0.02f)),
                (new(0, -0.31f), new(0.24f, -0.25f), new(0, 0.02f))
            ),
            CrestShape.Between(
                (new(-0.16f, 0.41f), new(0, -0.03f), new(0.16f, 0.41f)),
                (new(-0.16f, 0.41f), new(0, 0.24f), new(0.16f, 0.41f))
            ),
            CrestShape.Between(
                (new(-0.11f, 0.37f), new(-0.11f, 0.58f), new(0, 0.96f)),
                (new(0.11f, 0.37f), new(0.11f, 0.58f), new(0, 0.96f))
            ),
        ];
        return new Crest(
            "talon_federation",
            new Vector3(0.81f, 0.57f, 0.13f),
            [.. left, .. left.Select(shape => shape.Mirror()), .. middle]
        );
    }
}
