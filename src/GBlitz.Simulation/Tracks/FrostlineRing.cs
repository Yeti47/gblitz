namespace GBlitz.Simulation.Tracks;

/// <summary>The first track. Teaches short-range flight: a barrier, a gap, and a hairpin that can be flown across.</summary>
public static class FrostlineRing
{
    /// <summary>The layout.</summary>
    public static TrackLayout Layout { get; } =
        new()
        {
            Name = "Frostline Ring",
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
                new(500, 5, 172),
                // back around the south side, with a straight for the gap
                new(680, 5, 105),
                new(780, 7, -70),
                new(760, 9, -270),
                new(620, 10, -410),
                new(440, 10, -440),
                new(260, 8, -440),
                new(90, 3, -360),
                new(10, 0, -180),
            ],
            Obstacles =
            [
                // a warm-up: room to pass on either side of the middle block
                new(Distance: 420, Lateral: 0, Length: 5, Width: 9, Height: 2.2f),
                // two blocks with a narrow lane in between, or over the top
                new(Distance: 1350, Lateral: -8.5f, Length: 5, Width: 9, Height: 2.2f),
                new(Distance: 1350, Lateral: 8.5f, Length: 5, Width: 9, Height: 2.2f),
            ],
            Gaps = [new(Start: 4290, Length: 70)],
            // off the ideal line, along the right-hand rail, and over in time for the first obstacle
            RechargeStrips = [new(Start: 40, Length: 190, Lateral: 8.5f, Width: 6)],
        };
}
