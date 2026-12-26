namespace GBlitz.Simulation.Gliders;

/// <summary>How a glider handles. Units are metres, seconds and radians unless stated otherwise.</summary>
public sealed record GliderTuning
{
    /// <summary>
    /// How much the hull withstands: the sum of all impact speeds, in m/s, that destroys an undamaged glider.
    /// </summary>
    public float Durability { get; init; } = 250;

    /// <summary>Speed at which thrust and drag cancel out. 160 m/s are 576 km/h.</summary>
    public float TopSpeed { get; init; } = 160;

    /// <summary>Acceleration from standstill.</summary>
    public float Acceleration { get; init; } = 48;

    /// <summary>Deceleration at full brake.</summary>
    public float Braking { get; init; } = 75;

    /// <summary>Deceleration when coasting, as a share of the speed per second.</summary>
    public float Coasting { get; init; } = 0.12f;

    /// <summary>Turning speed of the nose at full steer.</summary>
    public float TurnRate { get; init; } = 1;

    /// <summary>How quickly a turn builds up, per second. Low enough that a tap on a key is a small correction.</summary>
    public float SteerResponse { get; init; } = 7;

    /// <summary>How quickly a turn ends when the steering is released, per second.</summary>
    public float SteerReturn { get; init; } = 9;

    /// <summary>
    /// How quickly the direction of travel follows the nose, per second. In a steady turn, the nose points
    /// inwards by the turning speed divided by this.
    /// </summary>
    public float Grip { get; init; } = 7;

    /// <summary>Grip in a full slide: the glider's weight carries it on, with the nose well into the turn.</summary>
    public float SlideGrip { get; init; } = 3.6f;

    /// <summary>Turning speed in a full slide into the turn, relative to normal.</summary>
    public float SlideTurn { get; init; } = 2;

    /// <summary>Sideways acceleration in a full slide.</summary>
    public float SlideAcceleration { get; init; } = 45;

    /// <summary>How quickly a slide builds up, per second.</summary>
    public float SlideResponse { get; init; } = 6;

    /// <summary>Angle between nose and travel that costs no speed. Normal turns stay just within it.</summary>
    public float FreeSlip { get; init; } = 0.17f;

    /// <summary>Share of the speed lost per second, for every radian beyond <see cref="FreeSlip"/>.</summary>
    public float SlipDrag { get; init; } = 0.9f;

    /// <summary>Height of the glider's centre above the track.</summary>
    public float HoverHeight { get; init; } = 0.9f;

    /// <summary>How far charging the pads pulls the glider down.</summary>
    public float ChargeSquat { get; init; } = 0.3f;

    /// <summary>Time to charge the pads fully.</summary>
    public float ChargeTime { get; init; } = 0.7f;

    /// <summary>Upward speed from a full charge.</summary>
    public float JumpSpeed { get; init; } = 19;

    /// <summary>Upward speed from the shortest tap, relative to a full charge.</summary>
    public float MinJump { get; init; } = 0.35f;

    /// <summary>Downward acceleration in the air. Higher than on Earth, to keep jumps snappy.</summary>
    public float Gravity { get; init; } = 35;

    /// <summary>Share of the gravity left while all hover-boosters run.</summary>
    public float HoverGravity { get; init; } = 0.3f;

    /// <summary>Share of the gravity left while the hover-boosters of one side run.</summary>
    public float SideBoostGravity { get; init; } = 0.65f;

    /// <summary>Fastest descent with all hover-boosters running.</summary>
    public float HoverSinkSpeed { get; init; } = 9;

    /// <summary>How long a full tank runs all hover-boosters. One side alone runs twice as long.</summary>
    public float HoverTime { get; init; } = 1.8f;

    /// <summary>Time on the ground to fill an empty tank.</summary>
    public float HoverRefillTime { get; init; } = 2.5f;

    /// <summary>Thrust in the air, relative to the ground.</summary>
    public float AirThrust { get; init; } = 0.55f;

    /// <summary>Turning speed in the air, relative to the ground.</summary>
    public float AirTurn { get; init; } = 0.75f;

    /// <summary>Additional turning speed with the nose pulled up.</summary>
    public float PullTurn { get; init; } = 0.45f;

    /// <summary>Grip in the air.</summary>
    public float AirGrip { get; init; } = 3;

    /// <summary>How quickly the nose moves up and down, per second.</summary>
    public float PitchResponse { get; init; } = 4.5f;

    /// <summary>Farthest the nose can be pulled up.</summary>
    public float MaxPullUp { get; init; } = 0.38f;

    /// <summary>Farthest the nose can be pushed down.</summary>
    public float MaxDive { get; init; } = 0.45f;

    /// <summary>Additional forward acceleration in a full dive. Can exceed the top speed for a while.</summary>
    public float DiveAcceleration { get; init; } = 32;

    /// <summary>Additional downward acceleration in a full dive.</summary>
    public float DiveSink { get; init; } = 28;

    /// <summary>Share of the speed lost per second with the nose pulled up.</summary>
    public float PullDrag { get; init; } = 0.3f;

    /// <summary>Share of the gravity that pulling the nose up takes away while sinking.</summary>
    public float PullLift { get; init; } = 0.4f;

    /// <summary>How much faster than <see cref="TopSpeed"/> the turbo can get.</summary>
    public float TurboSpeed { get; init; } = 50;

    /// <summary>Additional forward acceleration while the turbo fires.</summary>
    public float TurboAcceleration { get; init; } = 75;

    /// <summary>How long one burst lasts.</summary>
    public float TurboTime { get; init; } = 1.2f;

    /// <summary>Share of the full health that one burst costs.</summary>
    public float TurboCost { get; init; } = 0.12f;

    /// <summary>How far a side thrust moves the glider, in metres.</summary>
    public float SideThrustDistance { get; init; } = 3.2f;

    /// <summary>How long that takes.</summary>
    public float SideThrustTime { get; init; } = 0.35f;

    /// <summary>Shortest time between the end of one side thrust and the next.</summary>
    public float SideThrustPause { get; init; } = 0.35f;
}
