using System.Numerics;
using GBlitz.CrossCutting.Rendering;

namespace GBlitz.Features.Race;

/// <summary>How far the camera is from the glider.</summary>
internal enum CameraDistance
{
    /// <summary>Right behind it.</summary>
    Close,

    /// <summary>The default.</summary>
    Normal,

    /// <summary>With an overview of the track.</summary>
    Far,
}

/// <summary>How steeply the camera looks down.</summary>
internal enum CameraAngle
{
    /// <summary>The default: sees the farthest ahead.</summary>
    Flat,

    /// <summary>A bit more of the glider and the track below it.</summary>
    Tilted,

    /// <summary>The glider from above, with the track ahead.</summary>
    Steep,

    /// <summary>Less of what is ahead.</summary>
    VerySteep,

    /// <summary>Mostly the track around the glider.</summary>
    Steepest,
}

/// <summary>
/// Follows the glider from behind, and makes forces visible: it falls back when the glider accelerates, closes in
/// when it brakes, is pushed outwards in bends, and shakes with speed and collisions.
/// </summary>
internal sealed class ChaseCamera
{
    private const float FullSpeed = 160;
    private const float MaxSpeedShare = 1.3f; // with the turbo
    private const float CutDistance = 30; // farther than any glider gets in a frame: it was put somewhere else

    // how quickly it follows, per second
    private const float TurnResponse = 7;
    private const float RollResponse = 5;
    private const float ClimbResponse = 5;
    private const float SwayResponse = 4;
    private const float SurgeResponse = 2;
    private const float MaxClimbLag = 2.5f;

    // Looking partly where the glider goes, not only where it points, shows the nose turning into a slide.
    private const float TravelShare = 0.55f;

    // behind and above the glider, by distance
    private static readonly Vector2[] Offsets =
    [
        new(6.2f, 2.5f),
        new(8.6f, 3.25f),
        new(12.8f, 4.6f),
    ];
    private const float SettingResponse = 7;

    // By angle, in addition to the slight downward view that the offsets already have. There is none below that: with the
    // turbo, a flatter camera dips into the track where a slope begins.
    private static readonly float[] Tilts =
    [
        0,
        6 * MathF.PI / 180,
        12 * MathF.PI / 180,
        18 * MathF.PI / 180,
        24 * MathF.PI / 180,
    ];

    // Above the glider. The arches are 10 m high, and the camera can be up to 2 m higher above the track, because it
    // follows slopes with a delay.
    private const float MaxHeight = 7.4f;
    private const float ExtraDistance = 1; // at full speed
    private const float LookAhead = 16;

    // closer to the ground at speed, where it rushes by faster
    private const float FullSpeedHeight = 0.8f; // relative to standing still
    private const float MinFieldOfView = 58 * MathF.PI / 180;
    private const float MaxFieldOfView = 84 * MathF.PI / 180;

    // Surge: how far the glider's speed is ahead of what the camera is used to. Full throttle from standstill: 24 m/s.
    private const float DistancePerSurge = 0.075f;
    private const float FieldOfViewPerSurge = 0.0035f;
    private const float MaxSurge = 35;

    // Sway follows the glider's lean, at most about 0.5
    private const float RollPerSway = 0.32f;
    private const float ShiftPerSway = 1.7f;

    // A dash leaves the camera behind for a moment, so it is the glider that visibly moves.
    private const float DashCatchUp = 6; // per second

    private const float SpeedShake = 0.02f; // metres, at full speed
    private const float HitShake = 0.5f;
    private const float HitFade = 1.7f; // per second

    private Vector3 _position;
    private Vector3 _forward = Vector3.UnitZ;
    private Vector3 _up = Vector3.UnitY;
    private Vector2 _offset = Offsets[(int)CameraDistance.Normal];
    private float _tilt;
    private float _dashLag;
    private Vector3 _gravityUp = Vector3.UnitY;
    private float _climbLag; // how much higher than the glider it still is
    private float _speedShare;
    private float _usualSpeed;
    private float _surge;
    private float _sway;
    private float _hit;
    private float _time;

    /// <summary>The last update moved it to a completely different place.</summary>
    public bool WasCut { get; private set; }

    /// <summary>How far away it is.</summary>
    public CameraDistance Distance { get; private set; } = CameraDistance.Normal;

    /// <summary>How steeply it looks down.</summary>
    public CameraAngle Angle { get; private set; } = CameraAngle.Flat;

    /// <summary>The current viewpoint.</summary>
    public Camera Camera
    {
        get
        {
            var right = Vector3.Cross(_forward, _up);
            var anchor = _position + _gravityUp * _climbLag - right * _dashLag;
            // Tilting swings the camera around the glider, which stays where it is in the picture.
            var (sin, cos) = MathF.SinCos(_tilt);
            var ahead = _forward * cos - _up * sin;
            var above = _up * cos + _forward * sin;
            var distance = _offset.X + ExtraDistance * _speedShare + DistancePerSurge * _surge;
            var height = _offset.Y * float.Lerp(1, FullSpeedHeight, _speedShare);
            // rather closer than less steep, so that every angle makes a difference at every distance
            var closeness = MathF.Min(1, MaxHeight / (distance * sin + height * cos));
            distance *= closeness;
            height *= closeness;

            // Shaking the target more than the position turns the view, which is what being thrown around feels like.
            var shake =
                SpeedShake * _speedShare * _speedShare * _speedShare + HitShake * _hit * _hit;
            var jolt = (right * Noise(0) + above * Noise(2.4f)) * shake;
            var shift = right * (-ShiftPerSway * _sway);
            return new Camera(
                anchor - ahead * distance + above * height + shift + jolt * 0.5f,
                anchor + ahead * LookAhead + above * 0.1f + shift * 0.4f + jolt * 1.6f,
                float.Lerp(MinFieldOfView, MaxFieldOfView, _speedShare)
                    + FieldOfViewPerSurge * _surge
            )
            {
                Up = Vector3.Normalize(
                    above + right * (RollPerSway * _sway + 0.12f * shake * Noise(4.1f))
                ),
            };
        }
    }

    /// <summary>Changes the distance. Stays where it is at either end.</summary>
    /// <param name="step">-1 for closer, 1 for farther away.</param>
    public void Move(int step) =>
        Distance = (CameraDistance)Math.Clamp((int)Distance + step, 0, Offsets.Length - 1);

    /// <summary>Changes to the next distance, and from the last one back to the first.</summary>
    public void Cycle() => Distance = (CameraDistance)(((int)Distance + 1) % Offsets.Length);

    /// <summary>Changes the angle. Stays where it is at either end.</summary>
    /// <param name="step">-1 for flatter, 1 for steeper.</param>
    public void Tilt(int step) =>
        Angle = (CameraAngle)Math.Clamp((int)Angle + step, 0, Tilts.Length - 1);

    /// <summary>Changes to the next angle, and from the last one back to the first.</summary>
    public void CycleTilt() => Angle = (CameraAngle)(((int)Angle + 1) % Tilts.Length);

    /// <summary>Shakes the view.</summary>
    /// <param name="strength">0 to 1.</param>
    public void Hit(float strength) => _hit = MathF.Max(_hit, Math.Clamp(strength, 0, 1));

    /// <summary>Follows the glider.</summary>
    /// <param name="pose">The glider.</param>
    /// <param name="seconds">Time since the last update.</param>
    public void Update(in GliderPose pose, float seconds)
    {
        WasCut = Vector3.Distance(_position, pose.Position) > CutDistance;
        FollowGravity(pose.GravityUp);
        _climbLag -= Vector3.Dot(pose.Position - _position, _gravityUp);
        _position = pose.Position;
        var heading = Vector3.Lerp(pose.Forward, pose.Travel, TravelShare);
        _forward = Vector3.Normalize(Vector3.Lerp(_forward, heading, Share(TurnResponse)));
        _up = Vector3.Normalize(Vector3.Lerp(_up, pose.Up, Share(RollResponse)));
        _climbLag *= 1 - Share(ClimbResponse);
        _climbLag = Math.Clamp(_climbLag, -MaxClimbLag, MaxClimbLag);
        _speedShare = float.Lerp(
            _speedShare,
            Math.Clamp(pose.Speed / FullSpeed, 0, MaxSpeedShare),
            Share(3)
        );
        _sway = float.Lerp(_sway, pose.Lean, Share(SwayResponse));
        _offset = Vector2.Lerp(_offset, Offsets[(int)Distance], Share(SettingResponse));
        _tilt = float.Lerp(_tilt, Tilts[(int)Angle], Share(SettingResponse));
        _dashLag = (_dashLag + pose.SideSpeed * seconds) * (1 - Share(DashCatchUp));

        _usualSpeed = float.Lerp(_usualSpeed, pose.Speed, Share(SurgeResponse));
        // smoothed once more, so that a collision's sudden loss of speed doesn't make the view jump
        // a teleport stops the glider, too, but the camera has to keep all of it in view
        var surge = pose.Teleport.IsActive
            ? 0
            : Math.Clamp(pose.Speed - _usualSpeed, -MaxSurge, MaxSurge);
        _surge = float.Lerp(_surge, surge, Share(6));
        _hit = WasCut ? 0 : MathF.Max(0, _hit - HitFade * seconds);
        _time += seconds;

        // independent of the frame rate, unlike a fixed share per frame
        float Share(float response) => WasCut ? 1 : 1 - MathF.Exp(-response * seconds);
    }

    /// <summary>
    /// Turns together with gravity. Where the track holds the glider, in loops and twists, the world turns around both: a camera
    /// that lags behind there would end up below the track.
    /// </summary>
    private void FollowGravity(Vector3 up)
    {
        var axis = Vector3.Cross(_gravityUp, up);
        var sin = axis.Length();
        if (sin > 1e-6f)
        {
            var turn = Quaternion.CreateFromAxisAngle(
                axis / sin,
                MathF.Atan2(sin, Vector3.Dot(_gravityUp, up))
            );
            _forward = Vector3.Transform(_forward, turn);
            _up = Vector3.Transform(_up, turn);
        }

        _gravityUp = up;
    }

    /// <summary>Smooth and irregular, between -1 and 1. Different offsets are unrelated to each other.</summary>
    private float Noise(float offset) =>
        0.6f * MathF.Sin(_time * 83 + offset * 7) + 0.4f * MathF.Sin(_time * 137 + offset * 11);
}
