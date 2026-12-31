using System.Numerics;
using GBlitz.CrossCutting.Rendering;
using GBlitz.Features.Factions;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks;

/// <summary>A track the player can race on: its layout, and the world around it.</summary>
public sealed record TrackDesign
{
    /// <summary>What it is called.</summary>
    public string Name => Layout.Name;

    /// <summary>Whose home it leads through.</summary>
    public required Faction Faction { get; init; }

    /// <summary>What it is like to race on it, in one sentence.</summary>
    public required string Description { get; init; }

    /// <summary>The announcer saying its name, as a file below the asset folder.</summary>
    public required string Callout { get; init; }

    /// <summary>What plays during a race, as a file below the asset folder.</summary>
    public required string Music { get; init; }

    /// <summary>Where it goes.</summary>
    public required TrackLayout Layout { get; init; }

    /// <summary>Builds what is around it.</summary>
    public required Func<Track, IScenery> CreateScenery { get; init; }

    /// <summary>What else lives there, if anything.</summary>
    public ICreatureDesign? Creature { get; init; }

    /// <summary>The light and the sky's colours.</summary>
    public required Atmosphere Atmosphere { get; init; }

    /// <summary>How quickly things fade into the distance, per metre.</summary>
    public required float HazeDensity { get; init; }

    /// <summary>Altitude of the ground plane, which has to be hidden below the scenery.</summary>
    public required float GroundHeight { get; init; }

    /// <summary>
    /// Altitudes between which daylight fades, for tracks that lead below the ground: all of it at the first (X), and hardly
    /// any at the second (Y). Without a difference, it is the same everywhere.
    /// </summary>
    public Vector2 Dusk { get; init; }

    /// <summary>What the road is made of: a folder below <c>assets/materials</c>. If that has a light image, its light has the colour of <see cref="Lines"/>.</summary>
    public string Road { get; init; } = "road";

    /// <summary>Multiplied with the road's colour.</summary>
    public Vector3 RoadTint { get; init; } = new(2.1f);

    /// <summary>
    /// What closed tubes are made of instead of <see cref="Road"/>: another folder. They have no markings and no rings of light
    /// then. Empty where the road just goes on.
    /// </summary>
    public string Tube { get; init; } = string.Empty;

    /// <summary>Multiplied with the colour of <see cref="Tube"/>.</summary>
    public Vector3 TubeTint { get; init; } = Vector3.One;

    /// <summary>Metres that a picture of <see cref="Tube"/> covers. A whole number of them should fit around.</summary>
    public float TubeTile { get; init; } = 13;

    /// <summary>What rails, poles, arches, and pillars are made of: another folder.</summary>
    public string Structure { get; init; } = "metal";

    /// <summary>Multiplied with the colour of <see cref="Structure"/>.</summary>
    public Vector3 StructureTint { get; init; } = new(1.7f, 1.7f, 1.8f);

    /// <summary>Colour of the lights along the rails, in linear HDR.</summary>
    public required Vector3 Lights { get; init; }

    /// <summary>Colour of the lines along the edges of the surface, in linear HDR.</summary>
    public required Vector3 Lines { get; init; }

    /// <summary>What the poles beside the track shed on gliders, in linear HDR. Zero where it is bright enough.</summary>
    public Vector3 LampLight { get; init; }

    /// <summary>Colour of what floats in the air, in linear HDR.</summary>
    public required Vector3 Particles { get; init; }

    /// <summary>How strongly very bright things glow into their surroundings, for places full of fire. 0 leaves it out.</summary>
    public float Bloom { get; init; }

    /// <summary>What floats in the air is cherry blossoms: they drift and tumble, even while the glider stands.</summary>
    public bool HasPetals { get; init; }

    /// <summary>Its screens show pictures of the race.</summary>
    public bool HasLiveScreens { get; init; }

    /// <summary>Stretches without poles and arches, because the scenery needs the room. In metres from the start line.</summary>
    public IReadOnlyList<(float Start, float End)> Bare { get; init; } = [];

    /// <summary>
    /// Stretches inside a mountain, in metres from the start line. Daylight fades there, and <see cref="LampLight"/> takes
    /// over; if there are any, it shines nowhere else.
    /// </summary>
    public IReadOnlyList<(float Start, float End)> Caves { get; init; } = [];

    /// <summary>Stretches where snow covers the track, in metres from the start line.</summary>
    public IReadOnlyList<(float Start, float End)> Snowed { get; init; } = [];

    /// <summary>
    /// Stretches where the road is a rainbow, in metres from the start line. There can't be any recharge strips on them.
    /// </summary>
    public IReadOnlyList<(float Start, float End)> Rainbows { get; init; } = [];

    /// <summary>How wet the road is, from 0 to 1. Only below a thunderstorm, because that is what it mirrors.</summary>
    public float Wetness { get; init; }

    /// <summary>The scenery has its own gate over the start line.</summary>
    public bool HasOwnGate { get; init; }

    /// <summary>The scenery has its own obstacles, exactly where the layout has them. Otherwise, they are metal blocks.</summary>
    public bool HasOwnObstacles { get; init; }

    /// <summary>How much daylight there is, from 0 to 1.</summary>
    /// <param name="altitude">The altitude.</param>
    /// <param name="distance">The place on the track.</param>
    /// <returns>The share.</returns>
    public float DaylightAt(float altitude, float distance)
    {
        const float darkest = 0.15f;
        const float inCave = 0.3f; // ice lets some of it through
        const float fade = 170; // after this much of a cave, its end is out of sight
        foreach (var (start, end) in Caves)
        {
            if (distance > start && distance < end)
            {
                var deep = Math.Clamp(MathF.Min(distance - start, end - distance) / fade, 0, 1);
                return float.Lerp(1, inCave, deep * deep * (3 - 2 * deep));
            }
        }

        if (Dusk.X <= Dusk.Y)
        {
            return 1;
        }

        var depth = Math.Clamp((Dusk.X - altitude) / (Dusk.X - Dusk.Y), 0, 1);
        return float.Lerp(1, darkest, depth * depth * (3 - 2 * depth));
    }
}
