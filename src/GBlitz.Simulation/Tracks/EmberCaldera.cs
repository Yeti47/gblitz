using System.Numerics;

namespace GBlitz.Simulation.Tracks;

/// <summary>
/// A volcano, for gliders that are slow to get going and fast once they do: along the rim, down to the lava lake, and back
/// up through a tube that climbs the main vent.
/// </summary>
public static class EmberCaldera
{
    // The rim's length, the length of the straight across the crater, and the slope of the dips at both ends of the way down
    // are what it takes to get back to the start line. Changing any other length or angle means solving for these three
    // again. The climb back up is chosen so that the lake lies 150 m below the rim.
    private const float Rim = 1053.38f;
    private const float Across = 1169.22f;
    private const float Slope = 3.3466f;
    private const float Vent = 45;
    private const float Offset = 80; // of the far side of the jump, to the left
    private const float Descending = 4; // the far side of the jump still leads downwards
    private const float Climb = 5.1315f; // back up to the rim
    private const float RimAltitude = 153; // the lake is just above 0

    private static readonly TrackSection[] Sections =
    [
        // start straight along the rim
        new(Rim),
        // down into the crater: two wide bends with a long straight between them
        new(200) { Climb = -Slope },
        new(600) { Turn = 90 },
        new(Across),
        new(600) { Turn = 90 },
        new(200) { Climb = Slope },
        // S-bends across the lava lake
        new(200) { Turn = 30 },
        new(360) { Turn = -60 },
        new(200) { Turn = 30 },
        // into the lava tube, and around to the vent
        new(200),
        new(300) { Turn = 90 },
        new(30),
        // up the vent
        new(120) { Climb = Vent, IsHeld = true },
        new(100) { IsHeld = true },
        new(120) { Climb = -Vent, IsHeld = true },
        // the tube unrolls in the open
        new(150),
        // the great leap
        new(60) { Climb = 8 },
        new(20),
        // Far down and to the left, too far to get there by falling alone: the hover-boosters have to carry the glider.
        new(150) { Climb = -20 },
        new(450) { Drift = -Offset },
        new(150) { Climb = 12 - Descending },
        // the far side
        new(300),
        // the spiral: to the left and up, over the top once, and across the way it came
        new(150) { Climb = Descending + Climb },
        new(1300)
        {
            Turn = -270,
            Twist = -360,
            IsHeld = true,
        },
        new(150) { Climb = -Climb },
    ];

    private const float Edge = 5683; // the end of the ramp, in metres from the start line

    /// <summary>The layout.</summary>
    public static TrackLayout Layout { get; } =
        new()
        {
            Name = "Ember Caldera",
            Points = [.. TrackSection.Plot(new Vector3(0, RimAltitude, 0), Sections)],
            // closes before the bend towards the vent, and is flat again where the ramp begins
            Tubes = [new(Start: 4583, Length: 1020)],
            Gaps = [new(Start: Edge, Length: 750)],
            // on the lava lake: room to pass on either side of each of them
            Obstacles =
            [
                new(Distance: 3802, Lateral: 0, Length: 5, Width: 9, Height: 2.2f),
                new(Distance: 4002, Lateral: -8.5f, Length: 5, Width: 9, Height: 2.2f),
                new(Distance: 4352, Lateral: 8.5f, Length: 5, Width: 9, Height: 2.2f),
            ],
            RechargeStrips = [new(Start: 40, Length: 190, Lateral: 8.5f, Width: 6)],
            BoosterPads =
            [
                // on the tube's floor, for a run at the vent
                new(Start: 5016, Length: 14, Lateral: 0, Width: 9),
                new(Start: 5076, Length: 14, Lateral: 0, Width: 9),
                // Before the jump: enough even for a glider that starts again from a standstill.
                new(Start: Edge - 130, Length: 14, Lateral: 0, Width: 9),
                new(Start: Edge - 90, Length: 14, Lateral: 0, Width: 9),
                new(Start: Edge - 50, Length: 14, Lateral: -6, Width: 9),
                new(Start: Edge - 50, Length: 14, Lateral: 6, Width: 9),
            ],
        };
}
