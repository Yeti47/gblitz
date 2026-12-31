using System.Numerics;
using GBlitz.CrossCutting.Rendering;
using GBlitz.Features.Factions;
using GBlitz.Features.Tracks.Abyss;
using GBlitz.Features.Tracks.Ascent;
using GBlitz.Features.Tracks.Caldera;
using GBlitz.Features.Tracks.Peak;
using GBlitz.Features.Tracks.Reach;
using GBlitz.Features.Tracks.Veil;

namespace GBlitz.Features.Tracks;

/// <summary>All tracks in the game.</summary>
public static class TrackRoster
{
    /// <summary>A frozen lake at dawn. Fast, over a mountain, and down a slope of snow, watched by a spirit of ice.</summary>
    public static TrackDesign BlizzardPeak { get; } =
        new()
        {
            Faction = TalonFederation.Faction,
            Description = "Past the glacier, through a cave of ice, and down the great slope.",
            Callout = "announcer/blizzard_peak.wav",
            Music = "music/blizzard-peak.mp3",
            Layout = Simulation.Tracks.BlizzardPeak.Layout,
            CreateScenery = track => new PeakWorld(track),
            Creature = new SpiritDesign(),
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
            GroundHeight = PeakField.LakeLevel - 1,
            Lights = new Vector3(0.15f, 0.9f, 2.4f),
            Lines = new Vector3(0.10f, 0.55f, 1.0f),
            LampLight = new Vector3(10, 34, 52), // of the crystals in the cave
            Particles = new Vector3(1.1f, 1.35f, 1.6f),
            HasOwnObstacles = true,
            Caves =
            [
                (Simulation.Tracks.BlizzardPeak.CaveStart, Simulation.Tracks.BlizzardPeak.CaveEnd),
            ],
            Snowed =
            [
                (
                    Simulation.Tracks.BlizzardPeak.CaveEnd + 20,
                    Simulation.Tracks.BlizzardPeak.SlopeEnd
                ),
            ],
            Bare =
            [
                (
                    Simulation.Tracks.BlizzardPeak.CaveStart - 30,
                    Simulation.Tracks.BlizzardPeak.CaveEnd + 30
                ),
            ],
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

    /// <summary>A city at night, full of neon and cherry blossom, with a hall of swinging katanas and a tower to drive up.</summary>
    public static TrackDesign BlacklightVeil { get; } =
        new()
        {
            Faction = TalonFederation.Faction,
            Description =
                "Neon slalom, a hall of swinging katanas, and a spiral up the great tower.",
            Callout = "announcer/blacklight_veil.wav",
            Music = "music/blacklight-veil.mp3",
            Layout = Simulation.Tracks.BlacklightVeil.Layout,
            CreateScenery = track => new VeilWorld(track),
            Creature = new StatuesDesign(),
            // matches assets/skies/veil.py: the moon is ahead on the way up the tower
            Atmosphere = new Atmosphere
            {
                SunDirection = new Vector3(0.2f, 0.342f, -0.92f),
                Sun = new Vector3(0.7f, 0.68f, 1.15f),
                Zenith = new Vector3(0.012f, 0.008f, 0.032f),
                Horizon = new Vector3(0.17f, 0.050f, 0.17f),
                Below = new Vector3(0.11f, 0.040f, 0.10f),
                Ground = new Vector3(0.012f, 0.010f, 0.022f),
                Grid = new Vector3(0.05f, 0.02f, 0.07f),
            },
            HazeDensity = 0.00065f,
            GroundHeight = -0.3f,
            Lights = new Vector3(3.0f, 0.3f, 1.7f),
            Lines = new Vector3(0.12f, 0.9f, 1.25f),
            LampLight = new Vector3(34, 16, 52),
            Particles = new Vector3(2.6f, 0.45f, 1.3f),
            Bloom = 0.8f,
            HasPetals = true,
            HasLiveScreens = true,
            Bare =
            [
                (
                    Simulation.Tracks.BlacklightVeil.DojoStart - 60,
                    Simulation.Tracks.BlacklightVeil.DojoEnd + 60
                ),
            ],
        };

    /// <summary>
    /// A golden road above the clouds, with a dive to the roots of the world tree, and a rainbow that leads back into the sky.
    /// </summary>
    public static TrackDesign GlorysAscent { get; } =
        new()
        {
            Faction = TalonFederation.Faction,
            Description = "Through sacred fire, down to earth, and off the rainbow into the sky.",
            Callout = "announcer/glorys_ascent.wav",
            Music = "music/glorys-ascent.mp3",
            Layout = Simulation.Tracks.GlorysAscent.Layout,
            CreateScenery = track => new AscentWorld(track),
            Creature = new FanDesign(),
            // matches assets/skies/glory.png: a low, golden sun
            Atmosphere = new Atmosphere
            {
                SunDirection = AscentWorld.SunDirection,
                Sun = new Vector3(6.2f, 4.1f, 2.4f),
                Zenith = new Vector3(0.12f, 0.12f, 0.29f),
                Horizon = new Vector3(0.78f, 0.43f, 0.28f),
                Below = new Vector3(0.24f, 0.17f, 0.13f),
                CloudLayer = CloudSea.Layer,
                SunBelowClouds = 0.16f,
                Mist = new CloudLayer(-20, 36, 0.0045f, new Vector3(0.34f, 0.34f, 0.33f)),
            },
            HazeDensity = 0.00018f,
            GroundHeight = AscentWorld.BelowEverything,
            Road = "gilded_road",
            RoadTint = new Vector3(1.8f, 2.2f, 2.9f),
            Tube = "roots",
            TubeTint = new Vector3(1.35f, 1.4f, 1.35f),
            TubeTile = MathF.Tau * Simulation.Tracks.GlorysAscent.TubeRadius / 4,
            HasOwnObstacles = true,
            Structure = "gilded",
            StructureTint = new Vector3(2.7f, 2.5f, 2.1f),
            Lights = new Vector3(3.2f, 1.7f, 0.35f),
            Lines = new Vector3(1.5f, 0.85f, 0.2f),
            LampLight = new Vector3(34, 37, 33), // below the ground
            Particles = new Vector3(2.2f, 1.5f, 0.6f),
            Bloom = 0.7f,
            HasOwnGate = true,
            // the ramp; at its end, the colours leave the road and go on through the air
            Rainbows =
            [
                (
                    Simulation.Tracks.GlorysAscent.RampEdge - 620,
                    Simulation.Tracks.GlorysAscent.RampEdge + 110
                ),
            ],
            Bare = [(0, float.MaxValue)], // Roadside.cs has something better than poles
            Caves =
            [
                (
                    Simulation.Tracks.GlorysAscent.GroundEntry - 60,
                    Simulation.Tracks.GlorysAscent.GroundExit + 60
                ),
            ],
        };

    /// <summary>
    /// Wide plains below a thunderstorm, with a coil that the road climbs, a ridge that lightning strikes, and a calm lake at
    /// the end.
    /// </summary>
    public static TrackDesign StormglassReach { get; } =
        new()
        {
            Faction = TalonFederation.Faction,
            Description = "Through gates of lightning, below a lake, and home across its mirror.",
            Callout = "announcer/stormglass_reach.wav",
            Music = "music/stormglass-reach.mp3",
            Layout = Simulation.Tracks.StormglassReach.Layout,
            CreateScenery = track => new ReachWorld(track),
            Creature = new ReachLifeDesign(),
            // The storm ends in the west, so the light comes in below it, from ahead on the way home across the lake.
            Atmosphere = new Atmosphere
            {
                SunDirection = new Vector3(0.24f, 0.27f, 0.93f),
                Sun = new Vector3(2.5f, 2.1f, 1.5f),
                Zenith = new Vector3(0.060f, 0.068f, 0.105f),
                Horizon = new Vector3(0.21f, 0.22f, 0.28f),
                Below = new Vector3(0.035f, 0.038f, 0.036f),
            },
            HazeDensity = 0.00020f,
            GroundHeight = ReachWorld.BelowEverything,
            Lights = new Vector3(3.2f, 2.5f, 0.3f),
            Lines = new Vector3(1.3f, 1.0f, 0.12f),
            LampLight = new Vector3(34, 32, 48), // below the lake
            Wetness = 1,
            // dark plates, with the wiring of Tunnel.cs on them
            Tube = "metal",
            TubeTint = new Vector3(0.72f, 0.70f, 0.78f),
            TubeTile = MathF.Tau * Simulation.Tracks.StormglassReach.TunnelRadius / 7,
            Particles = new Vector3(0.9f, 1.0f, 1.5f),
            Bloom = 0.8f,
            Caves =
            [
                (
                    Simulation.Tracks.StormglassReach.TunnelStart + 100,
                    Simulation.Tracks.StormglassReach.TunnelEnd - 60
                ),
            ],
        };

    /// <summary>Every track, in the order in which they are offered.</summary>
    public static IReadOnlyList<TrackDesign> All { get; } =
    [BlizzardPeak, DarkAbyss, EmberCaldera, BlacklightVeil, GlorysAscent, StormglassReach];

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
