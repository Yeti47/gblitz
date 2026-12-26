namespace GBlitz.Simulation.Gliders;

/// <summary>How a glider handles. Units are metres, seconds and radians unless stated otherwise.</summary>
public sealed record GliderTuning
{
    /// <summary>Speed at which thrust and drag cancel out. 160 m/s are 576 km/h.</summary>
    public float TopSpeed { get; init; } = 160;

    /// <summary>Acceleration from standstill.</summary>
    public float Acceleration { get; init; } = 48;

    /// <summary>Deceleration at full brake.</summary>
    public float Braking { get; init; } = 75;

    /// <summary>Deceleration when coasting, as a share of the speed per second.</summary>
    public float Coasting { get; init; } = 0.12f;

    /// <summary>Turning speed at full steer.</summary>
    public float TurnRate { get; init; } = 0.95f;

    /// <summary>How quickly the glider reacts to steering, per second.</summary>
    public float SteerResponse { get; init; } = 8;

    /// <summary>How quickly sideways movement fades, per second. Lower drifts more.</summary>
    public float Grip { get; init; } = 5;

    /// <summary>Grip while sliding with one trigger.</summary>
    public float SlideGrip { get; init; } = 1.8f;

    /// <summary>Turning speed while sliding into the turn, relative to normal.</summary>
    public float SlideTurn { get; init; } = 1.4f;

    /// <summary>Sideways acceleration while sliding.</summary>
    public float SlideAcceleration { get; init; } = 22;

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

    /// <summary>Share of the gravity left while the hover-boosters run.</summary>
    public float HoverGravity { get; init; } = 0.3f;

    /// <summary>Fastest descent with the hover-boosters running.</summary>
    public float HoverSinkSpeed { get; init; } = 9;

    /// <summary>How long a full tank runs the hover-boosters.</summary>
    public float HoverTime { get; init; } = 1.8f;

    /// <summary>Time on the ground to fill an empty tank.</summary>
    public float HoverRefillTime { get; init; } = 2.5f;

    /// <summary>Steering and thrust in the air, relative to the ground.</summary>
    public float AirControl { get; init; } = 0.55f;
}
