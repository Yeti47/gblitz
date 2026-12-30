namespace GBlitz.Simulation.Tracks;

/// <summary>
/// The first track. Teaches short-range flight: a barrier, a hairpin that can be flown across, and a gap. In between, it
/// climbs a mountain, leads through an ice cave, and comes down on a wide slope of snow.
/// </summary>
public static class BlizzardPeak
{
    /// <summary>Where the way up the mountain begins, in metres from the start line.</summary>
    public const float ClimbStart = 4460;

    /// <summary>Where the track goes into the mountain, in metres from the start line.</summary>
    public const float CaveStart = 5499;

    /// <summary>Where it comes out again.</summary>
    public const float CaveEnd = 6269;

    /// <summary>Where the track begins to widen into the slope.</summary>
    public const float SlopeStart = 6309;

    /// <summary>Where the slope is as narrow as the rest of the track again.</summary>
    public const float SlopeEnd = 7299;

    /// <summary>Solid blocks of ice.</summary>
    public static IReadOnlyList<Obstacle> IceBlocks { get; } =
    [
        // a warm-up: room to pass on either side of the middle block
        new(Distance: 420, Lateral: 0, Length: 5, Width: 9, Height: 2.2f),
        // two blocks with a narrow lane in between, or over the top
        new(Distance: 1350, Lateral: -8.5f, Length: 5, Width: 9, Height: 2.2f),
        new(Distance: 1350, Lateral: 8.5f, Length: 5, Width: 9, Height: 2.2f),
        // on the slope
        new(Distance: 6699, Lateral: 27, Length: 7, Width: 8, Height: 5),
        new(Distance: 6849, Lateral: -21, Length: 7, Width: 9, Height: 5.5f),
        new(Distance: 7049, Lateral: 22, Length: 7, Width: 8, Height: 5),
    ];

    /// <summary>Rocks under a cap of snow, all of them on the slope, and too tall to jump over.</summary>
    public static IReadOnlyList<Obstacle> Boulders { get; } =
    [
        new(Distance: 6609, Lateral: -24, Length: 10, Width: 11, Height: 7),
        new(Distance: 6779, Lateral: 3, Length: 11, Width: 12, Height: 8),
        new(Distance: 6919, Lateral: 34, Length: 11, Width: 12, Height: 8),
        new(Distance: 6979, Lateral: -6, Length: 9, Width: 10, Height: 6.5f),
    ];

    /// <summary>The layout.</summary>
    public static TrackLayout Layout { get; } =
        new()
        {
            Name = "Blizzard Peak",
            Points =
            [
                // start straight
                new(0, 0, 0),
                new(0, 0, 250),
                new(0, 3, 520),
                // long climb to the straight at the top
                new(60, 12, 790),
                new(200, 22, 960),
                new(380, 30, 1010),
                new(560, 35, 1010),
                new(740, 38, 1010),
                new(890, 39, 890),
                new(900, 34, 660),
                new(820, 27, 470),
                // downhill to the hairpin; its two straights are 150 m apart, the second one lower
                new(690, 22, 390),
                new(500, 17, 345),
                new(330, 16, 335),
                new(228, 14, 333),
                new(175, 13, 311),
                new(152, 11.5f, 257),
                new(175, 10, 203),
                new(228, 8, 181),
                new(330, 6, 180),
                new(500, 5, 174),
                // away from the hairpin, into a straight that whoever jumps from the bend before the hairpin lands on
                new(610, 5, 146),
                new(692, 5, 78),
                new(733, 6, -15),
                new(744, 6, -115),
                new(750, 7, -215),
                // right, all the way around, and up the mountain
                new(797, 9, -315),
                new(905, 12, -362),
                new(1020, 16, -325),
                new(1085, 23, -220),
                new(1102, 36, -90),
                new(1108, 58, 80),
                new(1112, 84, 250),
                new(1118, 119, 440),
                new(1138, 148, 610),
                new(1170, 172, 770),
                // through it, in one long bend to the left
                new(1215, 192, 910),
                new(1320, 208, 1040),
                new(1475, 214, 1095),
                new(1635, 215, 1050),
                new(1740, 213, 925),
                new(1775, 209, 780),
                // down the slope
                new(1782, 186, 660),
                new(1770, 134, 510),
                new(1740, 79, 350),
                new(1718, 38, 190),
                new(1700, 17, 20),
                new(1665, 10, -150),
                // back around the south side, with a straight for the gap
                new(1560, 8, -310),
                new(1380, 8, -435),
                new(1160, 9, -475),
                new(900, 10, -480),
                new(660, 10, -480),
                new(440, 10, -470),
                new(260, 8, -440),
                new(90, 3, -360),
                new(10, 0, -180),
            ],
            WideStretches =
            [
                // where those who jump from the bend before the hairpin come down, and not yet in line with the track
                new(Start: 3300, Length: 680, HalfWidth: 22),
                new(Start: SlopeStart, Length: SlopeEnd - SlopeStart, HalfWidth: 48),
            ],
            Obstacles = [.. IceBlocks.Concat(Boulders).OrderBy(obstacle => obstacle.Distance)],
            Gaps = [new(Start: 8465, Length: 70)],
            // off the ideal line, along the right-hand rail, and over in time for the first obstacle
            RechargeStrips = [new(Start: 40, Length: 190, Lateral: 8.5f, Width: 6)],
            BoosterPads =
            [
                // out of the hairpin, for a run at the mountain
                new(Start: 4470, Length: 14, Lateral: 0, Width: 9),
                // on the long straight before the gap
                new(Start: 8095, Length: 14, Lateral: 0, Width: 9),
            ],
        };
}
