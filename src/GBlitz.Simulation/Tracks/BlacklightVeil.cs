using System.Numerics;

namespace GBlitz.Simulation.Tracks;

/// <summary>
/// A city at night, for gliders that hold on to every bend: a boulevard full of screens, slaloms between skyscrapers, the
/// hairpins of the old quarter, a hall of statues that swing katanas, and at last up the wall of a great tower and down
/// from its top.
/// </summary>
public static class BlacklightVeil
{
    // The sweep back, the dive, and the final straight are what it takes to get back to the start line. Changing any other
    // length or angle means solving for these three again.
    private const float Sweep = 241.589f;
    private const float Dive = 1451.716f;
    private const float Final = 233.019f;
    private const float StreetAltitude = 30; // above the city's ground
    private const float Pitch = 14; // of the way up the tower
    private const float Descent = 22; // of the way down

    /// <summary>The distance from the tower's axis to the road that climbs it.</summary>
    public const float SpiralRadius = 100;

    /// <summary>Where the old quarter begins, in metres from the start line.</summary>
    public const float QuarterStart = 4450;

    /// <summary>Where it ends.</summary>
    public const float QuarterEnd = 5680;

    /// <summary>Where the hall of statues begins.</summary>
    public const float DojoStart = 7310;

    /// <summary>Where it ends.</summary>
    public const float DojoEnd = 8310;

    /// <summary>Where the road begins to climb and roll towards the tower.</summary>
    public const float RampStart = 10300;

    /// <summary>Where it lies against the tower, and begins to spiral up.</summary>
    public const float SpiralStart = 11065;

    /// <summary>Where it leaves the tower, two and a half turns later.</summary>
    public const float SpiralEnd = 12683;

    /// <summary>Where the dive from the top has levelled out.</summary>
    public const float DiveEnd = 14895;

    private const float SpiralTurns = 2.5f;

    // the length of that many turns at this slope
    private static readonly float SpiralLength =
        SpiralRadius * MathF.Tau * SpiralTurns / MathF.Cos(Pitch * MathF.PI / 180);

    private static readonly TrackSection[] Sections =
    [
        // the boulevard of screens, towards the great one
        new(1250),
        new(330) { Turn = 90 },
        // slalom through downtown
        new(220) { Turn = 28 },
        new(300) { Turn = -56 },
        new(300) { Turn = 56 },
        new(300) { Turn = -56 },
        new(300) { Turn = 56 },
        new(300) { Turn = -56 },
        new(300) { Turn = 56 },
        new(300) { Turn = -56 },
        new(220) { Turn = 28 },
        new(330) { Turn = 90 },
        // the old quarter: two hairpins
        new(420),
        new(290) { Turn = 165 },
        new(110),
        new(290) { Turn = -165 },
        new(120),
        // slalom through the neon canyon
        new(200) { Turn = 26 },
        new(300) { Turn = -52 },
        new(300) { Turn = 52 },
        new(300) { Turn = -52 },
        new(200) { Turn = 26 },
        new(330) { Turn = 90 },
        // the hall of statues
        new(1000),
        new(330) { Turn = 90 },
        // slalom towards the tower
        new(220) { Turn = -28 },
        new(300) { Turn = 56 },
        new(300) { Turn = -56 },
        new(300) { Turn = 56 },
        new(300) { Turn = -56 },
        new(220) { Turn = 28 },
        // up and over the streets, and onto the wall
        new(20),
        new(200) { Climb = Pitch, IsHeld = true },
        new(325) { IsHeld = true },
        new(240) { Roll = 90, IsHeld = true },
        new(SpiralLength) { Spiral = -360 * SpiralTurns, IsHeld = true },
        new(240) { Roll = -90, IsHeld = true },
        // off the top, and down
        new(260) { Climb = -Pitch - Descent, IsHeld = true },
        new(Dive) { IsHeld = true },
        new(260) { Climb = Descent, IsHeld = true },
        new(420) { Turn = 90 },
        new(Sweep),
        new(420) { Turn = 90 },
        new(Final),
    ];

    // Statues at the side lay their blades across the road at about a glider's height.
    private const float LowHand = 1.2f;
    private const float Beside = 14; // of the pivot from the centre line: just outside the rails

    /// <summary>The layout.</summary>
    public static TrackLayout Layout { get; } =
        new()
        {
            Name = "Blacklight Veil",
            Points = [.. TrackSection.Plot(new Vector3(0, StreetAltitude, 0), Sections)],
            Blades =
            [
                // one at a time
                Chop(DojoStart + 120, side: 1, length: 14, period: 4, first: 0),
                Chop(DojoStart + 280, side: -1, length: 14, period: 4, first: 2),
                // two facing each other leave the middle
                Chop(DojoStart + 440, side: 1, length: 9, period: 4.4f, first: 1),
                Chop(DojoStart + 440, side: -1, length: 9, period: 4.4f, first: 1),
                // from high up across the middle: pass on either side
                new()
                {
                    Distance = DojoStart + 580,
                    Pivot = Beside,
                    Height = 3.5f,
                    Length = 17,
                    Raised = 10,
                    Lowered = -100,
                    Period = 3.6f,
                    First = 0.6f,
                    Hold = 1.2f,
                },
                // the weave
                Chop(DojoStart + 700, side: 1, length: 13, period: 3.2f, first: 0),
                Chop(DojoStart + 790, side: -1, length: 13, period: 3.2f, first: 1.6f),
                // the master: one blade after the other, and each leaves only the far side
                Chop(DojoStart + 920, side: 1, length: 18, period: 6, first: 0, hold: 2),
                Chop(DojoStart + 920, side: -1, length: 18, period: 6, first: 3, hold: 2),
            ],
            RechargeStrips =
            [
                new(Start: 40, Length: 190, Lateral: -8.5f, Width: 6),
                // out of the hall of statues
                new(Start: DojoEnd + 10, Length: 170, Lateral: 8.5f, Width: 6),
                // out of the old quarter
                new(Start: QuarterEnd + 20, Length: 170, Lateral: -8.5f, Width: 6),
                // before the climb
                new(Start: RampStart - 220, Length: 170, Lateral: -8.5f, Width: 6),
            ],
            BoosterPads =
            [
                new(Start: SpiralStart + 140, Length: 14, Lateral: -6, Width: 7),
                new(Start: SpiralStart + 480, Length: 14, Lateral: 6, Width: 7),
                new(Start: SpiralStart + 810, Length: 14, Lateral: 6, Width: 7),
                new(Start: SpiralStart + 1150, Length: 14, Lateral: -5, Width: 7),
                // on the way down
                new(Start: 13350, Length: 14, Lateral: 0, Width: 8),
                new(Start: 14000, Length: 14, Lateral: 0, Width: 8),
            ],
        };

    /// <summary>A statue beside the road that brings its sword down flat across it.</summary>
    private static Blade Chop(
        float distance,
        int side,
        float length,
        float period,
        float first,
        float hold = 1.4f
    ) =>
        new()
        {
            Distance = distance,
            Pivot = side * Beside,
            Height = LowHand,
            Length = length,
            Raised = side * 10,
            Lowered = side * -90,
            Period = period,
            First = first,
            Hold = hold,
        };
}
