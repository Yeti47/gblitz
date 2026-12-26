using System.Numerics;
using GBlitz.CrossCutting.Models;

namespace GBlitz.Features.Race;

/// <summary>
/// Keeps a leaning glider out of the ground: works out how far to lift the model, so that its lowest point, which
/// is usually a wing tip, stays just above the track.
/// </summary>
internal sealed class GroundClearance
{
    private const float MinClearance = 0.1f;

    // Only points that are the lowest one at some angle matter: a few dozen instead of thousands.
    private const float MaxAngle = 0.9f;
    private const int AngleSteps = 12;

    private readonly Vector3[] _lowPoints;

    /// <summary>Finds the points that can touch the ground.</summary>
    /// <param name="model">The glider.</param>
    public GroundClearance(ModelData model)
    {
        var points = model
            .Meshes.SelectMany(mesh => mesh.Vertices)
            .Select(vertex => vertex.Position)
            .ToArray();
        var found = new HashSet<Vector3>();
        for (var i = -AngleSteps; i <= AngleSteps; i++)
        {
            for (var j = -AngleSteps; j <= AngleSteps; j++)
            {
                var tilt = Quaternion.CreateFromYawPitchRoll(
                    0,
                    i * MaxAngle / AngleSteps,
                    j * MaxAngle / AngleSteps
                );
                var up = Vector3.Transform(Vector3.UnitY, tilt);
                found.Add(points.MinBy(point => Vector3.Dot(point, up)));
            }
        }

        _lowPoints = [.. found];
    }

    /// <summary>Lifts the glider if it would touch the ground.</summary>
    /// <param name="pose">The glider.</param>
    /// <returns>Its model-to-world matrix.</returns>
    public Matrix4x4 Place(in GliderPose pose)
    {
        var transform = pose.Transform;
        var lowest = float.MaxValue;
        foreach (var point in _lowPoints)
        {
            lowest = MathF.Min(
                lowest,
                Vector3.Dot(Vector3.TransformNormal(point, transform), pose.SurfaceUp)
            );
        }

        var lift = MathF.Max(0, MinClearance - lowest - pose.Height);
        return transform * Matrix4x4.CreateTranslation(pose.SurfaceUp * lift);
    }
}
