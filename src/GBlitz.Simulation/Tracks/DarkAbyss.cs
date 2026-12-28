using System.Numerics;

namespace GBlitz.Simulation.Tracks;

/// <summary>
/// The second track, which leaves the ground behind: straight down into a rift, upside down below a crater field, and
/// through a loop that ends in a leap between floating rocks.
/// </summary>
public static class DarkAbyss
{
    private static readonly TrackSection[] Sections =
    [
        // start straight, and around a crater towards the rift
        new(330),
        new(330) { Turn = 75 },
        new(60),
        new(190) { Turn = -35 },
        new(190) { Turn = 35 },
        new(150),
        // over the edge, straight down, and out of the fall just above the floor
        new(120) { Climb = -90, IsHeld = true },
        new(38) { IsHeld = true },
        new(120) { Climb = 90, IsHeld = true },
        // along the bottom of the rift
        new(80),
        new(190) { Turn = 40 },
        new(280) { Turn = -65 },
        new(210) { Turn = 40 },
        // Back up to the light. Everything steep is held, except for the ramp: with ordinary gravity, a jump on the way up
        // would lead a hundred metres into the air.
        new(120) { Climb = 28, IsHeld = true },
        new(260) { IsHeld = true },
        new(140) { Climb = -28, IsHeld = true },
        new(420) { Turn = 90 },
        // higher, twist, and on upside down
        new(120) { Climb = 12, IsHeld = true },
        new(110) { IsHeld = true },
        new(120) { Climb = -12, IsHeld = true },
        new(260) { Roll = 180, IsHeld = true },
        new(180) { IsHeld = true },
        new(400) { Turn = -90, IsHeld = true },
        new(80) { IsHeld = true },
        new(240) { Roll = 180, IsHeld = true },
        new(110) { Climb = -13, IsHeld = true },
        new(60) { IsHeld = true },
        new(110) { Climb = 13, IsHeld = true },
        // the loop, and the leap right after it
        new(480)
        {
            Climb = 360,
            Drift = 36,
            IsHeld = true,
        },
        new(150),
        new(60) { Climb = 14 },
        new(20),
        new(180) { Climb = -30 },
        new(120) { Climb = 16 },
        new(560),
        // and back around to the start line
        new(340) { Turn = 90 },
    ];

    private const float Edge = 5729; // the end of the ramp, in metres from the start line

    /// <summary>The layout.</summary>
    public static TrackLayout Layout { get; } =
        new()
        {
            Name = "Dark Abyss",
            Points = [.. TrackSection.Plot(Vector3.Zero, Sections)],
            Gaps = [new(Start: Edge, Length: 360)],
            // along the left-hand rail, away from the ideal line into the first bend
            RechargeStrips = [new(Start: 40, Length: 190, Lateral: -8.5f, Width: 6)],
            BoosterPads =
            [
                // on the way out of the rift, and upside down: both a little off the ideal line
                new(Start: 2440, Length: 14, Lateral: 6, Width: 7),
                new(Start: 3900, Length: 14, Lateral: -6, Width: 7),
                // Before the leap. The last one alone is enough for a glider that starts again from a standstill.
                new(Start: 5535, Length: 14, Lateral: -6, Width: 9),
                new(Start: 5535, Length: 14, Lateral: 6, Width: 9),
                new(Start: 5575, Length: 14, Lateral: 0, Width: 9),
                new(Start: 5615, Length: 14, Lateral: -6, Width: 12),
                new(Start: 5615, Length: 14, Lateral: 6, Width: 12),
            ],
            // Heights are above the centre line, which stays far below the flight: gliders pass at 10 m after a flight of
            // 100 m, at 40 to 50 m from 200 m on, and come down after 440 to 580 m.
            Rocks =
            [
                // In the way. Turning takes time in the air, so there is one free lane past all of them: 3 m to the right,
                // to be lined up for on the ground. The middle leads into the first one.
                new(Edge + 125, Lateral: -8, Height: 16, Radius: 8),
                new(Edge + 238, Lateral: 14, Height: 47, Radius: 8),
                new(Edge + 246, Lateral: -18, Height: 48, Radius: 8),
                new(Edge + 350, Lateral: -10, Height: 43, Radius: 6.5f),
                // all around, against flying wide
                new(Edge + 80, Lateral: 34, Height: -12, Radius: 12),
                new(Edge + 105, Lateral: -40, Height: 26, Radius: 15),
                new(Edge + 180, Lateral: -30, Height: 8, Radius: 9),
                new(Edge + 200, Lateral: 41, Height: 34, Radius: 13),
                new(Edge + 235, Lateral: 25, Height: 82, Radius: 10),
                new(Edge + 255, Lateral: -48, Height: 64, Radius: 14),
                new(Edge + 300, Lateral: 46, Height: 20, Radius: 17),
                new(Edge + 330, Lateral: -31, Height: 31, Radius: 9),
                new(Edge + 350, Lateral: -26, Height: 78, Radius: 11),
                new(Edge + 355, Lateral: 29, Height: 60, Radius: 8),
            ],
        };
}
