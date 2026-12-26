using System.Numerics;
using GBlitz.Simulation.Gliders;

namespace GBlitz.Features.Race;

/// <summary>What is visible of a glider at one moment.</summary>
/// <param name="Position">Its centre.</param>
/// <param name="Rotation">From model space to world space.</param>
/// <param name="Speed">Forward speed in m/s.</param>
/// <param name="Turning">-1 (left) to 1 (right).</param>
/// <param name="ClimbRate">Upward speed in the air; 0 on the ground.</param>
/// <param name="PadCharge">0 to 1.</param>
/// <param name="Hover">1 while the hover-boosters run.</param>
internal readonly record struct GliderPose(
    Vector3 Position,
    Quaternion Rotation,
    float Speed,
    float Turning,
    float ClimbRate,
    float PadCharge,
    float Hover
)
{
    // purely visual: the physics know nothing about leaning
    private const float LeanAngle = 0.42f;
    private const float PitchPerClimbRate = 0.009f;

    /// <summary>Where the nose points.</summary>
    public Vector3 Forward => Vector3.Transform(Vector3.UnitZ, Rotation);

    /// <summary>Where the canopy points.</summary>
    public Vector3 Up => Vector3.Transform(Vector3.UnitY, Rotation);

    /// <summary>Model-to-world matrix, leaning into turns and following the flight path.</summary>
    public Matrix4x4 Transform =>
        Matrix4x4.CreateRotationZ(Turning * LeanAngle)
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
        return new GliderPose(
            glider.Position,
            Quaternion.CreateFromRotationMatrix(axes),
            glider.Speed,
            glider.Turning,
            glider.IsAirborne ? glider.Velocity.Y : 0,
            glider.PadCharge,
            glider.IsHovering ? 1 : 0
        );
    }

    /// <summary>A pose between two others.</summary>
    /// <param name="a">The earlier one.</param>
    /// <param name="b">The later one.</param>
    /// <param name="amount">0 for the earlier, 1 for the later one.</param>
    /// <returns>The pose.</returns>
    public static GliderPose Lerp(in GliderPose a, in GliderPose b, float amount) =>
        new(
            Vector3.Lerp(a.Position, b.Position, amount),
            Quaternion.Slerp(a.Rotation, b.Rotation, amount),
            float.Lerp(a.Speed, b.Speed, amount),
            float.Lerp(a.Turning, b.Turning, amount),
            float.Lerp(a.ClimbRate, b.ClimbRate, amount),
            float.Lerp(a.PadCharge, b.PadCharge, amount),
            float.Lerp(a.Hover, b.Hover, amount)
        );
}
