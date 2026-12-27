using System.Numerics;
using GBlitz.CrossCutting.Rendering;

namespace GBlitz.Features.Race;

/// <summary>A quick, smooth flight from one viewpoint to another, back to where a glider will appear again.</summary>
internal static class CameraFlight
{
    // A glider that missed a gap ends up below the track: the flight leads around it instead of through it.
    private const float Aside = 30;
    private const float Above = 12;

    /// <summary>A viewpoint on the way.</summary>
    /// <param name="from">Where the flight begins.</param>
    /// <param name="to">Where it ends.</param>
    /// <param name="progress">From 0 to 1.</param>
    /// <returns>The viewpoint.</returns>
    public static Camera Between(in Camera from, in Camera to, float progress)
    {
        var way = progress * progress * (3 - 2 * progress); // starts and ends gently
        var (start, end) = (Facing(from), Facing(to));
        var facing = Quaternion.Slerp(start, end, way);

        // out on the side it is already on
        var right = Vector3.Transform(Vector3.UnitX, end);
        var side = Vector3.Dot(from.Position - to.Position, right) < 0 ? -1 : 1;
        var detour = (right * (side * Aside) + Vector3.UnitY * Above) * (4 * way * (1 - way));

        var position = Vector3.Lerp(from.Position, to.Position, way) + detour;
        var distance = float.Lerp(Distance(from), Distance(to), way);
        return new Camera(
            position,
            position - Vector3.Transform(Vector3.UnitZ, facing) * distance,
            float.Lerp(from.FieldOfView, to.FieldOfView, way)
        )
        {
            Up = Vector3.Transform(Vector3.UnitY, facing),
        };
    }

    private static float Distance(in Camera camera) =>
        Vector3.Distance(camera.Position, camera.Target);

    private static Quaternion Facing(in Camera camera) =>
        Quaternion.CreateFromRotationMatrix(
            Matrix4x4.CreateWorld(Vector3.Zero, camera.Target - camera.Position, camera.Up)
        );
}
