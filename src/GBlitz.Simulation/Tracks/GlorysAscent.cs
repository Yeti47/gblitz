using System.Numerics;

namespace GBlitz.Simulation.Tracks;

/// <summary>
/// A golden road above the clouds, for gliders that can take a hit and steer in the air: past a shortcut through sacred
/// fire, around a loop that ends in a dive to the ground, past a fan into a tube with pillars, straight back up, and off a rainbow into
/// a long flight through booster rings.
/// </summary>
public static class GlorysAscent
{
    // The final straight, the straight after the flight, and the way back up are what it takes to get back to the start
    // line. Changing any other length or angle means solving for these three again.
    private const float Final = 289.865f;
    private const float Landing = 697.643f;
    private const float Rise = 1397.168f;

    /// <summary>Altitude of most of the road. The ground is at 0.</summary>
    public const float SkyAltitude = 1500;

    /// <summary>Where the shortcut through the fire branches off, in metres from the start line.</summary>
    public const float ForkStart = 3445;

    /// <summary>Where it is back.</summary>
    public const float ForkEnd = 4775;

    /// <summary>Where the loop begins.</summary>
    public const float LoopStart = 5680;

    /// <summary>Where the loop has become a dive, straight down.</summary>
    public const float DiveStart = 6880;

    /// <summary>Where the dive reaches the ground.</summary>
    public const float GroundEntry = 8413;

    /// <summary>Where the way back up leaves the ground.</summary>
    public const float GroundExit = 10107;

    /// <summary>Where the ramp ends, and the flight begins.</summary>
    public const float RampEdge = 12687;

    /// <summary>Of the tube below the ground.</summary>
    public const float TubeRadius = 24;

    /// <summary>Where the fan turns, right behind the hole in the ground.</summary>
    public const float FanPlace = GroundEntry + 15;

    private const float TubeCurl = 260;
    private const float GapLength = 480;
    private const float PillarWidth = 6;
    private const float RingRadius = 11; // wide enough for two gliders at once

    private static readonly TrackSection[] Sections =
    [
        // out of the palace, and in a sweep along the aqueduct
        new(620),
        new(260) { Turn = 38 },
        new(440) { Turn = -76 },
        new(260) { Turn = 38 },
        new(80),
        new(440) { Turn = 90 },
        new(80),
        new(250) { Turn = -36 },
        new(400) { Turn = 72 },
        new(250) { Turn = -36 },
        new(380),
        // the long way around the fire: to the left, and in a wide bend back again
        new(340) { Turn = -62 },
        new(620) { Turn = 124 },
        new(340) { Turn = -62 },
        new(260),
        new(440) { Turn = 90 },
        new(220),
        // three quarters of a loop, wound around itself, and from there straight down
        new(1200)
        {
            Climb = 270,
            Twist = 360,
            Drift = 64,
            IsHeld = true,
        },
        // The dive winds around itself once, against the loop's direction: the ground stays ahead, and turns. It is steady
        // again before the tube closes, so that there is time to look out for the fan.
        new(120) { IsHeld = true },
        new(1120) { Twist = -360, IsHeld = true },
        new(360) { IsHeld = true },
        // below the ground
        new(300) { Climb = 90, IsHeld = true },
        new(960) { IsHeld = true },
        // and straight up again, through the clouds
        new(300) { Climb = 90, IsHeld = true },
        new(Rise) { IsHeld = true },
        new(320) { Climb = -90, IsHeld = true },
        new(160),
        new(440) { Turn = 90 },
        new(180),
        // the rainbow, and the flight
        new(110) { Climb = 18 },
        new(40),
        new(400) { Climb = -42 },
        new(160) { Climb = 24 },
        new(Landing),
        // back to the palace
        new(250) { Turn = -34 },
        new(420) { Turn = 68 },
        new(250) { Turn = -34 },
        new(60),
        new(440) { Turn = 90 },
        new(Final),
    ];

    /// <summary>The layout.</summary>
    public static TrackLayout Layout { get; } =
        new()
        {
            Name = "Glory's Ascent",
            Points = [.. TrackSection.Plot(new Vector3(0, SkyAltitude, 0), Sections)],
            Tubes =
            [
                // closes above the ground, and opens above it again
                new(GroundEntry - TubeCurl, GroundExit - GroundEntry + 2 * TubeCurl, TubeRadius)
                {
                    CurlLength = TubeCurl,
                },
            ],
            WideStretches =
            [
                // room for both roads, where they part and where they meet
                new(ForkStart - 200, 400, HalfWidth: 22),
                new(ForkEnd - 200, 400, HalfWidth: 22),
                // flights end anywhere here
                new(RampEdge + GapLength - 185, 1000, HalfWidth: 26),
            ],
            Shortcuts = [new(ForkStart, ForkEnd, Lateral: 11, HalfWidth: 9)],
            // 540 m of fire, which is about 100 m more than the longest jump with the hover-boosters
            HazardStrips =
            [
                new(ForkStart + 318, ForkEnd - ForkStart - 636, Lateral: 0, Width: 18, Road: 1),
            ],
            Gaps = [new(RampEdge, GapLength)],
            // Along the flight of a glider that hovers and hits them all. Each one is to be steered for; the first is on the
            // way of everyone who leaves the ramp in the middle.
            BoosterRings =
            [
                new(RampEdge + 150, Lateral: 0, Height: -1, RingRadius),
                new(RampEdge + 300, Lateral: -12, Height: 22, RingRadius),
                new(RampEdge + 450, Lateral: -14, Height: 74, RingRadius),
                new(RampEdge + 600, Lateral: 4, Height: 85, RingRadius),
                new(RampEdge + 760, Lateral: 10, Height: 56, RingRadius),
            ],
            Obstacles =
            [
                .. Pillars(GroundEntry + 545, turn: 0),
                .. Pillars(GroundEntry + 715, turn: 60),
                .. Pillars(GroundEntry + 885, turn: 120),
                .. Pillars(GroundEntry + 1055, turn: 0),
                .. Pillars(GroundEntry + 1205, turn: 90),
            ],
            // Slow enough to see from far up where its blades will be, and with room for several gliders between them: 36 m.
            Fans = [new(FanPlace, TubeRadius, Width: 14, Thickness: 3, Period: 15)],
            RechargeStrips =
            [
                new(Start: 40, Length: 190, Lateral: 8.5f, Width: 6),
                // before the loop: what the fire has cost
                new(Start: LoopStart - 190, Length: 150, Lateral: -8.5f, Width: 6),
            ],
            BoosterPads =
            [
                // up, out of the ground
                new(Start: GroundExit - 115, Length: 14, Lateral: 0, Width: 12),
                new(Start: GroundExit - 15, Length: 14, Lateral: 0, Width: 12),
                new(Start: GroundExit + 85, Length: 14, Lateral: 0, Width: 12),
                new(Start: GroundExit + 185, Length: 14, Lateral: 0, Width: 12),
                new(Start: GroundExit + 285, Length: 14, Lateral: -6, Width: 9),
                new(Start: GroundExit + 285, Length: 14, Lateral: 6, Width: 9),
                new(Start: GroundExit + 385, Length: 14, Lateral: 0, Width: 12),
                // from side to side
                new(Start: GroundExit + 505, Length: 14, Lateral: -7, Width: 9),
                new(Start: GroundExit + 625, Length: 14, Lateral: 7, Width: 9),
                new(Start: GroundExit + 745, Length: 14, Lateral: -7, Width: 9),
                new(Start: GroundExit + 865, Length: 14, Lateral: 7, Width: 9),
                new(Start: GroundExit + 985, Length: 14, Lateral: 0, Width: 12),
                new(Start: GroundExit + 1085, Length: 14, Lateral: -6, Width: 9),
                new(Start: GroundExit + 1085, Length: 14, Lateral: 6, Width: 9),
                new(Start: GroundExit + 1185, Length: 14, Lateral: 0, Width: 12),
                // Before the flight: enough even for a glider that starts again from a standstill.
                new(Start: RampEdge - 130, Length: 14, Lateral: 0, Width: 12),
                new(Start: RampEdge - 90, Length: 14, Lateral: 0, Width: 12),
                new(Start: RampEdge - 50, Length: 14, Lateral: -6, Width: 11),
                new(Start: RampEdge - 50, Length: 14, Lateral: 6, Width: 11),
            ],
        };

    /// <summary>A pillar through the axis of the tube. For gliders on the wall, that is one on either side.</summary>
    /// <param name="distance">Where it stands.</param>
    /// <param name="turn">How far it is turned to the right, in degrees. 0 is upright.</param>
    private static IEnumerable<Obstacle> Pillars(float distance, float turn)
    {
        var lateral = turn * MathF.PI / 180 * TubeRadius;
        var opposite = lateral - MathF.PI * TubeRadius;
        foreach (var foot in (float[])[lateral, opposite])
        {
            yield return new Obstacle(distance, foot, PillarWidth, PillarWidth, TubeRadius);
        }
    }
}
