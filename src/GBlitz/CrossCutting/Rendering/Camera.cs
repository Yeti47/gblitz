using System.Numerics;

namespace GBlitz.CrossCutting.Rendering;

/// <summary>A viewpoint.</summary>
/// <param name="Position">Where the camera is.</param>
/// <param name="Target">What it looks at.</param>
/// <param name="FieldOfView">Vertical field of view in radians.</param>
public readonly record struct Camera(Vector3 Position, Vector3 Target, float FieldOfView)
{
    private const float Near = 0.1f;
    private const float Far = 1000;

    /// <summary>World space to clip space (depth 0 to 1).</summary>
    /// <param name="aspectRatio">Width divided by height.</param>
    /// <returns>The matrix.</returns>
    public Matrix4x4 ViewProjection(float aspectRatio) =>
        Matrix4x4.CreateLookAt(Position, Target, Vector3.UnitY)
        * Matrix4x4.CreatePerspectiveFieldOfView(FieldOfView, aspectRatio, Near, Far);
}
