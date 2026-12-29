using System.Numerics;
using GBlitz.CrossCutting.Rendering;
using GBlitz.Features.Factions;
using GBlitz.Features.Tracks.Abyss;
using GBlitz.Features.Tracks.Caldera;
using GBlitz.Features.Tracks.Peak;

namespace GBlitz.Features.Tracks;

/// <summary>All tracks in the game.</summary>
public static class TrackRoster
{
    /// <summary>A frozen lake at dawn. Fast, and mostly on the ground.</summary>
    public static TrackDesign BlizzardPeak { get; } =
        new()
        {
            Faction = TalonFederation.Faction,
            Description = "Fast and icy, with one gap to jump and one hairpin to fly across.",
            Callout = "announcer/blizzard_peak.wav",
            Music = "music/blizzard-peak.mp3",
            Layout = Simulation.Tracks.BlizzardPeak.Layout,
            CreateScenery = track => new IceField(track),
            // matches the light in assets/skies/frostline.png, only with a higher sun, or everything would lie in shadow
            Atmosphere = new Atmosphere
            {
                SunDirection = new Vector3(0.62f, 0.36f, 0.62f),
                Sun = new Vector3(5.0f, 3.7f, 2.8f),
                Zenith = new Vector3(0.10f, 0.25f, 0.36f),
                Horizon = new Vector3(0.40f, 0.46f, 0.55f),
                Below = new Vector3(0.05f, 0.07f, 0.09f),
            },
            HazeDensity = 0.00055f,
            GroundHeight = IceField.GroundHeight - 1,
            Lights = new Vector3(0.15f, 0.9f, 2.4f),
            Lines = new Vector3(0.10f, 0.55f, 1.0f),
            Particles = new Vector3(1.1f, 1.35f, 1.6f),
        };

    /// <summary>A crater field below a black sun. Leaves the ground behind again and again.</summary>
    public static TrackDesign DarkAbyss { get; } =
        new()
        {
            Faction = TalonFederation.Faction,
            Description = "Down into a rift, upside down, and out of a loop into a leap.",
            Callout = "announcer/dark_abyss.wav",
            Music = "music/dark-abyss.mp3",
            Layout = Simulation.Tracks.DarkAbyss.Layout,
            CreateScenery = track => new CraterWorld(track),
            // matches assets/skies/abyss.png: a black sun gives little light, and most of it comes from the towers
            Atmosphere = new Atmosphere
            {
                SunDirection = new Vector3(-0.42f, 0.375f, 0.83f), // as high as in assets/skies/build.py
                Sun = new Vector3(2.7f, 2.5f, 3.3f),
                Zenith = new Vector3(0.060f, 0.062f, 0.115f),
                Horizon = new Vector3(0.135f, 0.100f, 0.175f),
                Below = new Vector3(0.060f, 0.036f, 0.045f),
            },
            HazeDensity = 0.0008f,
            GroundHeight = -420,
            Dusk = new Vector2(-15, -120),
            Lights = new Vector3(1.5f, 0.5f, 3.2f),
            Lines = new Vector3(0.62f, 0.16f, 1.25f),
            LampLight = new Vector3(20, 14, 30),
            Particles = new Vector3(1.6f, 0.75f, 0.45f),
        };

    /// <summary>
    /// Not offered to players: only <see cref="Find"/> knows it, so `--track tube` leads there. For tuning how tubes feel.
    /// Borrows Dark Abyss's sounds.
    /// </summary>
    public static TrackDesign TestTube { get; } =
        new()
        {
            Faction = TalonFederation.Faction,
            Description = "A tube to try out.",
            Callout = "announcer/dark_abyss.wav",
            Music = "music/dark-abyss.mp3",
            Layout = Simulation.Tracks.TestTube.Layout,
            CreateScenery = _ => new TestGround(),
            Atmosphere = BlizzardPeak.Atmosphere,
            HazeDensity = 0.00055f,
            GroundHeight = TestGround.GroundHeight - 1,
            Lights = new Vector3(2.6f, 0.9f, 0.15f),
            Lines = new Vector3(1.2f, 0.4f, 0.05f),
            LampLight = new Vector3(60, 30, 12),
            Particles = new Vector3(1.6f, 0.75f, 0.45f),
        };

    /// <summary>The inside of a volcano under a sky of ash, watched over by a dragon. Ends in a steered free fall.</summary>
    public static TrackDesign EmberCaldera { get; } =
        new()
        {
            Faction = TalonFederation.Faction,
            Description = "Down to the lava, up through the vent, and over the crater.",
            Callout = "announcer/ember_caldera.wav",
            Music = "music/ember-caldera.mp3",
            Layout = Simulation.Tracks.EmberCaldera.Layout,
            CreateScenery = track => new CalderaWorld(track),
            Creature = new DragonDesign(),
            // matches assets/skies/ember.png: the sun is behind the eruption, and the lava lights everything from below
            Atmosphere = new Atmosphere
            {
                SunDirection = new Vector3(-0.55f, 0.42f, -0.72f),
                Sun = new Vector3(5.2f, 2.1f, 0.9f),
                Zenith = new Vector3(0.060f, 0.026f, 0.024f),
                Horizon = new Vector3(0.20f, 0.060f, 0.022f),
                Below = new Vector3(0.17f, 0.038f, 0.010f),
            },
            HazeDensity = 0.00026f,
            GroundHeight = -60,
            Lights = new Vector3(3.2f, 1.1f, 0.16f),
            Lines = new Vector3(1.5f, 0.42f, 0.04f),
            LampLight = new Vector3(46, 24, 11),
            Particles = new Vector3(3.4f, 0.9f, 0.14f),
            Bloom = 0.9f,
        };

    /// <summary>Every track, in the order in which they are offered.</summary>
    public static IReadOnlyList<TrackDesign> All { get; } = [BlizzardPeak, DarkAbyss, EmberCaldera];

    /// <summary>Finds a track by its name or a part of it, like "abyss".</summary>
    /// <param name="name">The name, in upper or lower case.</param>
    /// <returns>The track.</returns>
    /// <exception cref="ArgumentException">There is no such track, or more than one.</exception>
    public static TrackDesign Find(string name)
    {
        var matches = All.Append(TestTube)
            .Where(track => track.Name.Contains(name, StringComparison.OrdinalIgnoreCase))
            .ToArray();
        return matches is [var match]
            ? match
            : throw new ArgumentException(
                $"There are {matches.Length} tracks called '{name}'. Choose one of: {string.Join(", ", All.Select(track => track.Name))}."
            );
    }
}
