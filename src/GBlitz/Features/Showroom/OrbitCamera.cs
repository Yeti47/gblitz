using System.Numerics;
using GBlitz.CrossCutting.Rendering;

namespace GBlitz.Features.Showroom;

/// <summary>A camera circling a point. Turns by itself until the user takes over.</summary>
/// <param name="distance">Initial distance to the centre in metres.</param>
internal sealed class OrbitCamera(float distance)
{
    private const float FieldOfView = 35 * MathF.PI / 180;
    private const float RadiansPerPixel = 0.005f;
    private const float RadiansPerSecond = 0.25f;
    private const float ZoomPerStep = 0.9f;

    // low enough to see the pads, but above the ground
    private const float MinPitch = -0.08f;
    private const float MaxPitch = 1.5f;
    private const float MinDistance = 2;
    private const float MaxDistance = 150;

    private float _yaw = 0.6f;
    private float _pitch = 0.3f;
    private float _distance = Math.Clamp(distance, MinDistance, MaxDistance);
    private bool _isManual;

    /// <summary>The current viewpoint.</summary>
    public Camera Camera
    {
        get
        {
            var (sinYaw, cosYaw) = MathF.SinCos(_yaw);
            var (sinPitch, cosPitch) = MathF.SinCos(_pitch);
            var position = new Vector3(sinYaw * cosPitch, sinPitch, cosYaw * cosPitch) * _distance;
            return new Camera(position, Vector3.Zero, FieldOfView);
        }
    }

    /// <summary>Moves the camera.</summary>
    /// <param name="drag">Mouse movement in pixels.</param>
    /// <param name="zoom">Wheel steps; positive moves closer.</param>
    /// <param name="seconds">Time since the last update.</param>
    public void Update(Vector2 drag, float zoom, float seconds)
    {
        _isManual |= drag != Vector2.Zero;
        _yaw += _isManual ? -drag.X * RadiansPerPixel : RadiansPerSecond * seconds;
        _pitch = Math.Clamp(_pitch + drag.Y * RadiansPerPixel, MinPitch, MaxPitch);
        _distance = Math.Clamp(_distance * MathF.Pow(ZoomPerStep, zoom), MinDistance, MaxDistance);
    }
}
