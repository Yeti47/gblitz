using System.Numerics;

namespace GBlitz.CrossCutting.Rendering;

/// <summary>A viewpoint.</summary>
/// <param name="Position">Where the camera is.</param>
/// <param name="Target">What it looks at.</param>
/// <param name="FieldOfView">
/// Vertical field of view in radians, for pictures of at least <see cref="FullAspectRatio"/>. Narrower ones keep the width of
/// the view instead, and show more above and below.
/// </param>
public readonly record struct Camera(Vector3 Position, Vector3 Target, float FieldOfView)
{
    /// <summary>The narrowest picture, as width divided by height, that is filled without showing more above and below.</summary>
    public const float FullAspectRatio = 16f / 9;

    private const float Near = 0.3f;
    private const float Far = 8000;

    /// <summary>What is up in the picture. Tilting it rolls the camera.</summary>
    public Vector3 Up { get; init; } = Vector3.UnitY;

    /// <summary>
    /// World space to clip space. Depth is reversed: 1 at the near plane, and 0 at the far one. Perspective squeezes
    /// everything beyond a few metres towards the far end, and floating-point numbers are only fine enough for that around
    /// zero. The other way around, 20 cm would look like the same depth at a distance of 1 km, and shores would flicker.
    /// </summary>
    /// <param name="aspectRatio">Width divided by height.</param>
    /// <returns>The matrix.</returns>
    public Matrix4x4 ViewProjection(float aspectRatio)
    {
        var growth = MathF.Max(1, FullAspectRatio / aspectRatio);
        var fieldOfView = 2 * MathF.Atan(MathF.Tan(FieldOfView / 2) * growth);
        var projection = Matrix4x4.CreatePerspectiveFieldOfView(
            fieldOfView,
            aspectRatio,
            Near,
            Far
        );
        // written out, because subtracting the usual depth from 1 would keep its rounding errors
        projection.M33 = Near / (Far - Near);
        projection.M43 = Near * Far / (Far - Near);
        return Matrix4x4.CreateLookAt(Position, Target, Up) * projection;
    }
}
