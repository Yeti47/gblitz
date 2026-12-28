using System.Numerics;
using GBlitz.Simulation.Gliders;

namespace GBlitz.Features.Race;

/// <summary>What is visible of a glider at one moment.</summary>
internal readonly record struct GliderPose
{
    // purely visual: the physics know nothing about leaning
    private const float TurnLean = 0.26f;
    private const float SlideLean = 0.16f;
    private const float DashLean = 0.19f;
    private const float DashBoost = 1.4f; // a flash, brighter than hovering ever gets
    private const float PitchPerClimbRate = 0.005f;

    // boosters support a slide on the ground, too, but far from their full power
    private const float GroundBoost = 0.35f;
    private const float MinTravelSpeed = 5;

    /// <summary>Starts with ordinary gravity.</summary>
    public GliderPose() { }

    /// <summary>Its centre.</summary>
    public required Vector3 Position { get; init; }

    /// <summary>From model space to world space, before leaning.</summary>
    public required Quaternion Rotation { get; init; }

    /// <summary>Direction it moves in, leaving out hovering and falling.</summary>
    public Vector3 Travel { get; init; }

    /// <summary>Forward speed in m/s.</summary>
    public float Speed { get; init; }

    /// <summary>Angle it leans to the right by, in radians.</summary>
    public float Lean { get; init; }

    /// <summary>Speed of a side thrust in m/s; positive is right.</summary>
    public float SideSpeed { get; init; }

    /// <summary>Upward speed in the air; 0 on the ground.</summary>
    public float ClimbRate { get; init; }

    /// <summary>Charge of the jump pads, 0 to 1.</summary>
    public float PadCharge { get; init; }

    /// <summary>Power of the boosters on the left, 0 to 1. Briefly more in a side thrust.</summary>
    public float LeftBoost { get; init; }

    /// <summary>Power of the boosters on the right, 0 to 1. Briefly more in a side thrust.</summary>
    public float RightBoost { get; init; }

    /// <summary>Height of the centre above the track.</summary>
    public float Height { get; init; }

    /// <summary>Away from the track.</summary>
    public Vector3 SurfaceUp { get; init; }

    /// <summary>Against gravity: straight up, except where the track holds gliders.</summary>
    public Vector3 GravityUp { get; init; } = Vector3.UnitY;

    /// <summary>The way back after a fall.</summary>
    public Teleport Teleport { get; init; }

    /// <summary>Where the nose points.</summary>
    public Vector3 Forward => Vector3.Transform(Vector3.UnitZ, Rotation);

    /// <summary>Where the canopy points, before leaning.</summary>
    public Vector3 Up => Vector3.Transform(Vector3.UnitY, Rotation);

    /// <summary>Model-to-world matrix, leaning into turns and following the flight path.</summary>
    public Matrix4x4 Transform =>
        Matrix4x4.CreateRotationZ(Lean)
        * Matrix4x4.CreateRotationX(-ClimbRate * PitchPerClimbRate)
        * Matrix4x4.CreateFromQuaternion(Rotation)
        * Matrix4x4.CreateTranslation(Position);

    /// <summary>Takes a snapshot.</summary>
    /// <param name="glider">The glider.</param>
    /// <returns>Its current pose.</returns>
    public static GliderPose Of(Glider glider)
    {
        // rows are where the model's axes end up; +X is the pilot's left
        var (x, y, z) = (-glider.Right, glider.Up, glider.Forward);
        var axes = new Matrix4x4(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1);
        var hover = glider.IsHovering ? 1 : 0;
        var boost = glider.IsAirborne ? 1 : GroundBoost;
        var dash = glider.SideThrust.Direction * glider.SideThrust.Strength;
        // into the lean and out of it again, without a jump at either end
        var dashLean =
            glider.SideThrust.Direction * MathF.Sin(MathF.PI * glider.SideThrust.Strength);
        return new GliderPose
        {
            Position = glider.Position,
            Rotation = Quaternion.CreateFromRotationMatrix(axes),
            Travel = TravelOf(glider),
            Speed = glider.Speed,
            Lean =
                Math.Clamp(glider.Turning, -1.2f, 1.2f) * TurnLean
                + glider.Slide * SlideLean
                + dashLean * DashLean,
            SideSpeed = glider.SideThrust.Speed,
            ClimbRate = glider.IsAirborne ? glider.ClimbRate : 0,
            PadCharge = glider.PadCharge,
            // the outer wing's boosters lift it, which rolls the glider into the slide
            LeftBoost = MathF.Max(hover, MathF.Max(glider.Slide * boost, dash * DashBoost)),
            RightBoost = MathF.Max(hover, MathF.Max(-glider.Slide * boost, -dash * DashBoost)),
            Height = glider.Height,
            SurfaceUp = glider.SurfaceUp,
            GravityUp = glider.GravityUp,
            Teleport = glider.Teleport,
        };
    }

    /// <summary>A pose between two others.</summary>
    /// <param name="a">The earlier one.</param>
    /// <param name="b">The later one.</param>
    /// <param name="amount">0 for the earlier, 1 for the later one.</param>
    /// <returns>The pose.</returns>
    public static GliderPose Lerp(in GliderPose a, in GliderPose b, float amount) =>
        new()
        {
            Position = Vector3.Lerp(a.Position, b.Position, amount),
            Rotation = Quaternion.Slerp(a.Rotation, b.Rotation, amount),
            Travel = Vector3.Lerp(a.Travel, b.Travel, amount),
            Speed = float.Lerp(a.Speed, b.Speed, amount),
            Lean = float.Lerp(a.Lean, b.Lean, amount),
            SideSpeed = float.Lerp(a.SideSpeed, b.SideSpeed, amount),
            ClimbRate = float.Lerp(a.ClimbRate, b.ClimbRate, amount),
            PadCharge = float.Lerp(a.PadCharge, b.PadCharge, amount),
            LeftBoost = float.Lerp(a.LeftBoost, b.LeftBoost, amount),
            RightBoost = float.Lerp(a.RightBoost, b.RightBoost, amount),
            Height = float.Lerp(a.Height, b.Height, amount),
            SurfaceUp = Vector3.Lerp(a.SurfaceUp, b.SurfaceUp, amount),
            GravityUp = Vector3.Normalize(Vector3.Lerp(a.GravityUp, b.GravityUp, amount)),
            Teleport = Teleport.Lerp(a.Teleport, b.Teleport, amount),
        };

    private static Vector3 TravelOf(Glider glider)
    {
        if (glider.Speed < MinTravelSpeed)
        {
            return glider.Forward;
        }

        var up = glider.IsAirborne ? glider.GravityUp : glider.Up;
        // a dash is no change of direction
        var travel = glider.Velocity - glider.SideVelocity;
        return Vector3.Normalize(travel - up * Vector3.Dot(travel, up));
    }
}
