using System.Numerics;
using GBlitz.CrossCutting.Rendering;

namespace GBlitz.Features.Race;

/// <summary>Follows the glider from behind. Reacts a little late, which makes turns and jumps readable.</summary>
internal sealed class ChaseCamera
{
    private const float FullSpeed = 160;
    private const float TurnResponse = 7; // per second, like the ones below

    // Looking partly where the glider goes, not only where it points, shows the nose turning into a slide.
    private const float TravelShare = 0.55f;
    private const float RollResponse = 5;
    private const float ClimbResponse = 5;
    private const float MaxClimbLag = 2.5f;
    private const float CutDistance = 30; // farther than any glider gets in a frame: it was put somewhere else

    private const float Distance = 7.5f;
    private const float ExtraDistance = 1.5f; // at full speed
    private const float Height = 2.7f;
    private const float LookAhead = 16;
    private const float MinFieldOfView = 58 * MathF.PI / 180;
    private const float MaxFieldOfView = 80 * MathF.PI / 180;

    private Vector3 _position;
    private Vector3 _forward = Vector3.UnitZ;
    private Vector3 _up = Vector3.UnitY;
    private float _altitude;
    private float _speedShare;

    /// <summary>The current viewpoint.</summary>
    public Camera Camera
    {
        get
        {
            var anchor = _position with { Y = _altitude };
            return new Camera(
                anchor - _forward * (Distance + ExtraDistance * _speedShare) + _up * Height,
                anchor + _forward * LookAhead + _up * 0.1f,
                float.Lerp(MinFieldOfView, MaxFieldOfView, _speedShare)
            )
            {
                Up = _up,
            };
        }
    }

    /// <summary>Follows the glider.</summary>
    /// <param name="pose">The glider.</param>
    /// <param name="seconds">Time since the last update.</param>
    public void Update(in GliderPose pose, float seconds)
    {
        var isCut = Vector3.Distance(_position, pose.Position) > CutDistance;
        _position = pose.Position;
        var heading = Vector3.Lerp(pose.Forward, pose.Travel, TravelShare);
        _forward = Vector3.Normalize(Vector3.Lerp(_forward, heading, Share(TurnResponse)));
        _up = Vector3.Normalize(Vector3.Lerp(_up, pose.Up, Share(RollResponse)));
        _altitude = float.Lerp(_altitude, _position.Y, Share(ClimbResponse));
        _altitude = Math.Clamp(_altitude, _position.Y - MaxClimbLag, _position.Y + MaxClimbLag);
        _speedShare = float.Lerp(_speedShare, Math.Clamp(pose.Speed / FullSpeed, 0, 1), Share(3));

        // independent of the frame rate, unlike a fixed share per frame
        float Share(float response) => isCut ? 1 : 1 - MathF.Exp(-response * seconds);
    }
}
