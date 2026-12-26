using System.Numerics;

namespace GBlitz.CrossCutting.Rendering;

/// <summary>A viewpoint.</summary>
/// <param name="Position">Where the camera is.</param>
/// <param name="Target">What it looks at.</param>
/// <param name="FieldOfView">Vertical field of view in radians.</param>
public readonly record struct Camera(Vector3 Position, Vector3 Target, float FieldOfView)
{
    // Depth precision depends almost only on the near plane: this keeps it below 20 cm at a distance of 1 km.
    private const float Near = 0.3f;
    private const float Far = 8000;

    /// <summary>What is up in the picture. Tilting it rolls the camera.</summary>
    public Vector3 Up { get; init; } = Vector3.UnitY;

    /// <summary>World space to clip space (depth 0 to 1).</summary>
    /// <param name="aspectRatio">Width divided by height.</param>
    /// <returns>The matrix.</returns>
    public Matrix4x4 ViewProjection(float aspectRatio) =>
        Matrix4x4.CreateLookAt(Position, Target, Up)
        * Matrix4x4.CreatePerspectiveFieldOfView(FieldOfView, aspectRatio, Near, Far);
}
