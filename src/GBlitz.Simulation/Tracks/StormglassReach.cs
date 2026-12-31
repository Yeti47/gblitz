using System.Numerics;

namespace GBlitz.Simulation.Tracks;

/// <summary>
/// Wide plains below a thunderstorm, for gliders that get going quickly and live off their turbo: up the inside of a magnetic
/// coil and in a loop back down through its middle, a gate of lightning, a ridge that the storm strikes, a tunnel below a
/// lake, and at last a long run home across its calm water.
/// </summary>
public static class StormglassReach
{
    // The ridge, the way up out of the tunnel, and the run across the lake are what it takes to get back to the start line.
    // Changing any other length or angle means solving for these three again.
    private const float West = 760.959f;
    private const float Rise = 144.029f;
    private const float Lake = 1477.938f;

    /// <summary>Altitude of the road on the plains and on the lake.</summary>
    public const float RoadAltitude = 2;

    /// <summary>Altitude of the water: just below the road, and below the plains, or it would flood them.</summary>
    public const float LakeLevel = -0.2f;

    /// <summary>The distance from the coil's axis to the road that climbs its inside.</summary>
    public const float CoilRadius = 110;

    /// <summary>Where the road lies against the coil and begins to spiral up, in metres from the start line.</summary>
    public const float CoilStart = 1540;

    /// <summary>Where it leaves the coil for the loop.</summary>
    public const float CoilEnd = 2851;

    /// <summary>Where the loop's dive has levelled out, below the coil.</summary>
    public const float LoopEnd = 3677;

    /// <summary>Where the straight with the lightning gates begins.</summary>
    public const float GateStart = 5927;

    /// <summary>Where the shortcut across the lodestone branches off.</summary>
    public const float ForkStart = 7912;

    /// <summary>Where it is back.</summary>
    public const float ForkEnd = 9242;

    /// <summary>Where the ridge begins, with fields that go on and off.</summary>
    public const float RidgeStart = 10857;

    /// <summary>Where the stretch begins that the storm strikes.</summary>
    public const float StrikeStart = 11527;

    /// <summary>Where it ends.</summary>
    public const float StrikeEnd = 12288;

    /// <summary>Where the road begins to curl up into the tunnel, still above the ground.</summary>
    public const float TunnelStart = 13052;

    /// <summary>Where it is flat again, on the lake.</summary>
    public const float TunnelEnd = 15511;

    /// <summary>Of the tunnel.</summary>
    public const float TunnelRadius = 14;

    /// <summary>How long the tunnel takes to close, and to open again.</summary>
    public const float TunnelCurl = 160;

    private const float HalfWidth = 13;
    private const float FullWidth = 2 * HalfWidth;
    private const float LaneWidth = 5; // between the halves of a magnetic field: a glider is 4.4 m wide

    // Low enough to jump, and too high to slip below: a glider's belly hovers half a metre above the road.
    private const float LowBottom = 0.7f;
    private const float LowTop = 2.4f;

    private const float GateHeight = 4.5f; // not to be jumped at the last moment, but low enough to fly over

    // The coil, and the loop through it. The angles and lengths of the loop are solved so that its dive follows the coil's
    // axis, and ends level, at the road's altitude, and in the direction the road had before the coil.
    private const float Pitch = 5.5f; // of the way up, in degrees: 66 m per turn, for a road that is 26 m wide
    private const float CoilTurns = 1.88827f;
    private const float Dive = 93.460f;

    // the length of that many turns at this slope
    private static readonly float CoilLength =
        CoilRadius * MathF.Tau * CoilTurns / MathF.Cos(Pitch * MathF.PI / 180);

    private static readonly TrackSection[] Sections =
    [
        // out of the calm, and towards the storm
        new(560),
        new(420) { Turn = 90 },
        new(40),
        // up, and onto the inside of the coil
        new(160) { Climb = Pitch, IsHeld = true },
        new(120) { IsHeld = true },
        new(240) { Roll = 90, IsHeld = true },
        new(CoilLength) { Spiral = 360 * CoilTurns, IsHeld = true },
        // It goes on bending towards its surface, which turns upright meanwhile: that makes a loop, without any steering.
        // The loop leads over the top, straight down through the middle of the coil, and out below it.
        new(200)
        {
            Climb = 90.159f,
            Roll = -72.797f,
            IsHeld = true,
        },
        new(292.689f)
        {
            Climb = 202.995f,
            Roll = 59.096f,
            IsHeld = true,
        },
        new(Dive) { IsHeld = true },
        new(240) { Climb = 90, IsHeld = true },
        new(210),
        // wide bends through the open plains
        new(340) { Turn = -40 },
        new(900) { Turn = 170 },
        new(500) { Turn = -80 },
        new(300) { Turn = 40 },
        // the gate
        new(2000),
        // the long way around the lodestone: to the left, and in a wide bend back again
        new(340) { Turn = -62 },
        new(620) { Turn = 124 },
        new(340) { Turn = -62 },
        new(240),
        new(420) { Turn = 90 },
        new(80),
        // up to the ridge, and along it
        new(160) { Climb = 7 },
        new(420),
        new(160) { Climb = -7 },
        new(150) { Turn = -90 },
        new(520),
        new(150) { Turn = 90 },
        new(West),
        new(150) { Turn = 90 },
        new(320), // long enough to recover from the corner, and to reach the recharge strip
        // down, and below the lake
        new(200) { Climb = -11 },
        new(420),
        new(200) { Climb = 11 },
        new(300),
        new(400) { Turn = 28 },
        new(400) { Turn = -28 },
        new(200),
        // up again, and home across the water
        new(160) { Climb = 9 },
        new(Rise),
        new(160) { Climb = -9 },
        new(Lake),
    ];

    // where the row's gates are, and which side of the road they close
    private static IReadOnlyList<(float Distance, int Side)> GateRow { get; } =
    [(GateStart + 1270, -1), (GateStart + 1430, 1), (GateStart + 1590, -1)];

    /// <summary>The layout.</summary>
    public static TrackLayout Layout { get; } =
        new()
        {
            Name = "Stormglass Reach",
            HalfWidth = HalfWidth,
            Points = [.. TrackSection.Plot(new Vector3(0, RoadAltitude, 0), Sections)],
            Tubes =
            [
                new(TunnelStart, TunnelEnd - TunnelStart, TunnelRadius) { CurlLength = TunnelCurl },
            ],
            WideStretches =
            [
                // room for both roads, where they part and where they meet
                new(ForkStart - 200, 400, HalfWidth: 22),
                new(ForkEnd - 200, 400, HalfWidth: 22),
            ],
            Shortcuts = [new(ForkStart, ForkEnd, Lateral: 11, HalfWidth: 9)],
            MagneticStrips =
            [
                // up the coil: the left half, the right half, the left half again, and at last the middle
                new(CoilStart + 80, 140, Lateral: -7, Width: 12),
                new(CoilStart + 380, 140, Lateral: 7, Width: 12),
                new(CoilStart + 680, 140, Lateral: -7, Width: 12),
                new(CoilStart + 980, 140, Lateral: 0, Width: 6),
                // before the gates: a race for who is back at full speed first, unless someone hits the lane
                .. SplitField(GateStart + 110, 120, lane: -6.5f),
                // before the row of gates: too slow now to fly over all of it, unless with a turbo. The lane leads to the open
                // side of the first one
                .. SplitField(GateStart + 1050, 150, lane: 6.5f),
                // the lodestone
                new(ForkStart + 440, ForkEnd - ForkStart - 880, Lateral: 0, Width: 18, Road: 1),
                // the last one: from here on, it is all about the turbo
                new(TunnelEnd + 200, 250, Lateral: 0, FullWidth),
            ],
            ElectricFields =
            [
                // the first gates: over, below, and over
                Low(GateStart + 450),
                High(GateStart + 650),
                Low(GateStart + 850),
                // the row: a slalom, or one long flight
                .. GateRow.Select(HalfGate),
                // the ridge: one side is always open, and whoever gets straight through the first one finds the others off, too
                Curtain(RidgeStart + 200, side: -1, first: 0),
                Curtain(RidgeStart + 380, side: 1, first: 1.15f),
                Curtain(RidgeStart + 560, side: -1, first: 2.3f),
                // lightning that strikes one side, then the other, then the middle
                .. Enumerable
                    .Range(0, 5)
                    .SelectMany(row => StrikesAt(StrikeStart + 130 + 130 * row, row)),
                // below the lake
                .. Spinner(TunnelStart + 560, turn: 0, metresPerSecond: 0),
                .. Spinner(TunnelStart + 800, turn: 90, metresPerSecond: 0),
                .. Spinner(TunnelStart + 1040, turn: 0, metresPerSecond: 9),
                .. Spinner(TunnelStart + 1280, turn: 45, metresPerSecond: -9),
                .. Spinner(TunnelStart + 1520, turn: 0, metresPerSecond: 12),
                .. Spinner(TunnelStart + 1520, turn: 90, metresPerSecond: 12),
            ],
            RechargeStrips =
            [
                new(Start: 40, Length: 190, Lateral: 8.5f, Width: 6),
                // after the fork
                new(Start: ForkEnd + 20, Length: 170, Lateral: -8.5f, Width: 6),
                // after the ridge
                new(Start: StrikeEnd + 250, Length: 170, Lateral: -8.5f, Width: 6),
                // out on the lake
                new(Start: TunnelEnd + 10, Length: 170, Lateral: -8.5f, Width: 6),
            ],
            BoosterPads =
            [
                // up to the ridge
                new(Start: 10167, Length: 14, Lateral: -5, Width: 8),
                new(Start: 10367, Length: 14, Lateral: 5, Width: 8),
            ],
        };

    /// <summary>From one side of the road to the other, to be jumped over.</summary>
    private static ElectricField Low(float distance) =>
        new()
        {
            Distance = distance,
            Width = FullWidth,
            Bottom = LowBottom,
            Top = LowTop,
        };

    /// <summary>As high as jumps get: harmless for those who stay on the ground.</summary>
    private static ElectricField High(float distance) =>
        new()
        {
            Distance = distance,
            Width = FullWidth,
            Bottom = 3,
            Top = 7.5f,
        };

    /// <summary>From a prong in the middle of the road to one side. The other one is free. The prong is slim, and part of the
    /// field: solid, it would stop whoever cuts it too close, and everyone behind.</summary>
    private static ElectricField HalfGate((float Distance, int Side) gate) =>
        new()
        {
            Distance = gate.Distance,
            Lateral = gate.Side * HalfWidth / 2,
            Width = HalfWidth,
            Bottom = LowBottom,
            Top = GateHeight,
        };

    /// <summary>A magnetic field across the whole road, except for one lane that is hardly wider than a glider.</summary>
    /// <param name="start">Where it begins.</param>
    /// <param name="length">Size along the track.</param>
    /// <param name="lane">The middle of the lane; positive is right.</param>
    private static IEnumerable<MagneticStrip> SplitField(float start, float length, float lane)
    {
        var (left, right) = (lane - LaneWidth / 2, lane + LaneWidth / 2);
        yield return new(start, length, (left - HalfWidth) / 2, left + HalfWidth);
        yield return new(start, length, (right + HalfWidth) / 2, HalfWidth - right);
    }

    /// <summary>
    /// Closes one half of the road, up to where no jump leads, but only at times. It never closes all of it: gliders
    /// arrive at any moment, and those that find it lit need somewhere to go.
    /// </summary>
    /// <param name="distance">Where it is.</param>
    /// <param name="side">The side that it closes: -1 is left, 1 is right.</param>
    /// <param name="first">When it comes on, in seconds after the start signal.</param>
    private static ElectricField Curtain(float distance, int side, float first) =>
        new()
        {
            Distance = distance,
            Lateral = side * HalfWidth / 2,
            Width = HalfWidth,
            Top = 9,
            Period = 2.8f,
            Lit = 1.1f,
            First = first,
        };

    /// <summary>Lightning from the sky, on the left, on the right, and in the middle, one after the other.</summary>
    private static IEnumerable<ElectricField> StrikesAt(float distance, int row)
    {
        const float period = 2.7f;
        foreach (var (lane, turn) in ((int, int)[])[(-1, 0), (1, 1), (0, 2)])
        {
            yield return new()
            {
                Distance = distance,
                Lateral = lane * 8.5f,
                Width = 5,
                Top = 200, // from the clouds
                Period = period,
                Lit = 0.45f,
                First = (turn + row) % 3 * period / 3,
            };
        }
    }

    /// <summary>
    /// Lightning through the axis of the tunnel, from one wall to the other. For gliders on the wall, that is one on either
    /// side.
    /// </summary>
    /// <param name="distance">Where it is.</param>
    /// <param name="turn">How far it is turned to the right at the start signal, in degrees. 0 is upright.</param>
    /// <param name="metresPerSecond">How fast its ends move along the wall, to the right.</param>
    private static IEnumerable<ElectricField> Spinner(
        float distance,
        float turn,
        float metresPerSecond
    )
    {
        var foot = turn * MathF.PI / 180 * TunnelRadius;
        foreach (var lateral in (float[])[foot, foot - MathF.PI * TunnelRadius])
        {
            yield return new()
            {
                Distance = distance,
                Lateral = lateral,
                Width = 1.5f,
                Top = TunnelRadius,
                Drift = metresPerSecond,
            };
        }
    }
}
