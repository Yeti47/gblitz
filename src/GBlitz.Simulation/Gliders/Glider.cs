using System.Numerics;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Simulation.Gliders;

/// <summary>
/// A glider on a track. On the ground it follows the surface; in the air it moves freely, and lands on
/// whatever part of the track is below.
/// </summary>
public sealed class Glider
{
    // the glider's size for collisions, from its centre
    private const float HalfWidth = 2.2f;
    private const float HalfLength = 3;
    private const float BellyDepth = 0.39f;

    // Suspension: 14 rad/s settles within a third of a second. Slightly underdamped, for a visible dip.
    private const float SuspensionFrequency = 14;
    private const float SuspensionDamping = 0.75f;

    private const float FullSteerSpeed = 30; // below this, turning gets weaker
    private const float AirGrip = 1.2f;
    private const float AirLeveling = 1.5f;
    private const float Bounce = 0.35f; // sideways speed kept after hitting something
    private const float ImpactLoss = 0.6f; // forward speed lost per sideways speed into a rail
    private const float FallDepth = 30;
    private const float RespawnSetback = 140; // a run-up for the gap that was missed
    private const float RespawnSpeed = 55;

    private readonly Track _track;
    private readonly GliderTuning _tuning;
    private float _yawRate;
    private float _safeDistance;
    private float _safeAltitude;

    /// <summary>Places a glider on the track.</summary>
    /// <param name="track">The track.</param>
    /// <param name="tuning">How it handles.</param>
    /// <param name="distance">Where it starts, in metres from the start line.</param>
    /// <param name="lateral">Where it starts across the track; positive is right.</param>
    public Glider(Track track, GliderTuning tuning, float distance = 0, float lateral = 0)
    {
        _track = track;
        _tuning = tuning;
        HoverEnergy = 1;
        PlaceOnTrack(track.Wrap(distance), lateral, speed: 0);
    }

    /// <summary>The glider's centre of mass.</summary>
    public Vector3 Position { get; private set; }

    /// <summary>Movement in m/s.</summary>
    public Vector3 Velocity { get; private set; }

    /// <summary>Where the nose points.</summary>
    public Vector3 Forward { get; private set; }

    /// <summary>Where the canopy points.</summary>
    public Vector3 Up { get; private set; }

    /// <summary>Where the right wing points.</summary>
    public Vector3 Right => Vector3.Cross(Forward, Up);

    /// <summary>Speed in the direction of the nose.</summary>
    public float Speed => Vector3.Dot(Velocity, Forward);

    /// <summary>Last known place along the track. In the air, this is where the glider took off.</summary>
    public float Distance { get; private set; }

    /// <summary>Not held by the track.</summary>
    public bool IsAirborne { get; private set; }

    /// <summary>The hover-boosters are running.</summary>
    public bool IsHovering { get; private set; }

    /// <summary>Charge of the boost pads, 0 to 1.</summary>
    public float PadCharge { get; private set; }

    /// <summary>What is left in the hover-boosters' tank, 0 to 1.</summary>
    public float HoverEnergy { get; private set; }

    /// <summary>How hard the glider turns, -1 (left) to 1 (right).</summary>
    public float Turning => _yawRate / _tuning.TurnRate;

    /// <summary>How often it fell off the track.</summary>
    public int Falls { get; private set; }

    /// <summary>Advances by one step.</summary>
    /// <param name="input">What the pilot does.</param>
    /// <param name="seconds">Length of the step.</param>
    public void Step(in GliderInput input, float seconds)
    {
        if (IsAirborne)
        {
            Fly(input, seconds);
        }
        else
        {
            Drive(input, seconds);
        }
    }

    private void Drive(in GliderInput input, float seconds)
    {
        // Carry the speed over into the surface's current direction, so slopes and banking don't cost any.
        var forwardSpeed = Vector3.Dot(Velocity, Forward);
        var sideSpeed = Vector3.Dot(Velocity, Right);
        var liftSpeed = Vector3.Dot(Velocity, Up);
        var here = _track.Locate(Position, Distance);
        Orient(here.Frame.Up);
        Turn(input, forwardSpeed, 1, seconds);

        forwardSpeed = Accelerate(input, forwardSpeed, 1, seconds);
        sideSpeed += input.Slide * _tuning.SlideAcceleration * seconds;
        sideSpeed *= MathF.Exp(-(input.Slide == 0 ? _tuning.Grip : _tuning.SlideGrip) * seconds);

        var jump = UpdatePads(input, seconds);
        if (jump > 0)
        {
            liftSpeed = jump;
        }
        else
        {
            var target = _tuning.HoverHeight - _tuning.ChargeSquat * PadCharge;
            var spring = (target - here.Height) * SuspensionFrequency * SuspensionFrequency;
            var damping = 2 * SuspensionDamping * SuspensionFrequency * liftSpeed;
            liftSpeed += (spring - damping) * seconds;
        }

        Velocity = Forward * forwardSpeed + Right * sideSpeed + Up * liftSpeed;
        Position += Velocity * seconds;
        here = _track.Locate(Position, Distance);
        Distance = here.Distance;
        CollideWithTrack(here);
        if (jump > 0 || !here.Frame.HasSurface)
        {
            IsAirborne = true;
            PadCharge = 0;
            return;
        }

        KeepAboveSurface();
        _safeDistance = Distance;
        _safeAltitude = Position.Y;
    }

    private void Fly(in GliderInput input, float seconds)
    {
        IsHovering = input.Pads && HoverEnergy > 0;
        if (IsHovering)
        {
            HoverEnergy = MathF.Max(0, HoverEnergy - seconds / _tuning.HoverTime);
        }

        Orient(
            Vector3.Normalize(
                Vector3.Lerp(Up, Vector3.UnitY, 1 - MathF.Exp(-AirLeveling * seconds))
            )
        );
        var speed = Speed;
        Turn(input, speed, _tuning.AirControl, seconds);

        // Sideways and forward movement follow the nose; falling is left to gravity.
        var level = Vector3.Normalize(new Vector3(Forward.X, 0, Forward.Z));
        var horizontal = new Vector3(Velocity.X, 0, Velocity.Z);
        var along = Vector3.Dot(horizontal, level);
        var across = horizontal - level * along;
        along = Accelerate(input, along, _tuning.AirControl, seconds);
        across *= MathF.Exp(-AirGrip * seconds);

        var fall = Velocity.Y - _tuning.Gravity * (IsHovering ? _tuning.HoverGravity : 1) * seconds;
        if (IsHovering && fall < -_tuning.HoverSinkSpeed)
        {
            // the boosters catch a fall within moments, but not instantly
            fall = float.Lerp(fall, -_tuning.HoverSinkSpeed, 1 - MathF.Exp(-6 * seconds));
        }

        Velocity = level * along + across + Vector3.UnitY * fall;
        Position += Velocity * seconds;
        if (_track.TryFindBelow(Position, out var below))
        {
            CollideWithTrack(below);
            if (below.Height <= _tuning.HoverHeight && Vector3.Dot(Velocity, below.Frame.Up) <= 0)
            {
                Land(below);
            }
        }
        else if (Position.Y < _safeAltitude - FallDepth)
        {
            Respawn();
        }
    }

    private void Land(in TrackLocation surface)
    {
        IsAirborne = false;
        IsHovering = false;
        PadCharge = 0;
        Distance = surface.Distance;
        Orient(surface.Frame.Up);
        KeepAboveSurface();
    }

    /// <summary>Charges the pads while both triggers are held, and fires them on release.</summary>
    /// <returns>The upward speed of a jump, or 0.</returns>
    private float UpdatePads(in GliderInput input, float seconds)
    {
        HoverEnergy = MathF.Min(1, HoverEnergy + seconds / _tuning.HoverRefillTime);
        if (input.Pads)
        {
            PadCharge = MathF.Min(1, PadCharge + seconds / _tuning.ChargeTime);
            return 0;
        }

        return PadCharge > 0 ? _tuning.JumpSpeed * float.Lerp(_tuning.MinJump, 1, PadCharge) : 0;
    }

    private void Turn(in GliderInput input, float speed, float control, float seconds)
    {
        var target = Math.Clamp(input.Steer, -1, 1) * _tuning.TurnRate * control;
        target *= Math.Clamp(speed / FullSteerSpeed, -1, 1);
        if (input.Slide != 0 && input.Slide == MathF.Sign(input.Steer))
        {
            target *= _tuning.SlideTurn;
        }

        _yawRate += (target - _yawRate) * (1 - MathF.Exp(-_tuning.SteerResponse * seconds));
        // turning about the up axis leads to the left, hence the minus
        var turn = Quaternion.CreateFromAxisAngle(Up, -_yawRate * seconds);
        Forward = Vector3.Normalize(Vector3.Transform(Forward, turn));
    }

    private float Accelerate(in GliderInput input, float speed, float control, float seconds)
    {
        var ratio = speed / _tuning.TopSpeed;
        var thrust = Math.Clamp(input.Throttle, 0, 1) * _tuning.Acceleration * control;
        speed += thrust * (1 - ratio * MathF.Abs(ratio)) * seconds;
        speed -= speed * _tuning.Coasting * (1 - Math.Clamp(input.Throttle, 0, 1)) * seconds;
        var braking = Math.Clamp(input.Brake, 0, 1) * _tuning.Braking * control * seconds;
        return speed > 0 ? MathF.Max(0, speed - braking) : speed;
    }

    private void CollideWithTrack(in TrackLocation here)
    {
        if (here.Height - BellyDepth < Track.RailHeight && here.Frame.HasSurface)
        {
            var limit = _track.Layout.HalfWidth - HalfWidth;
            var excess = MathF.Abs(here.Lateral) - limit;
            if (excess > 0)
            {
                HitRail(here.Frame.Right * MathF.Sign(here.Lateral), excess, here.Frame);
            }
        }

        foreach (var obstacle in _track.Obstacles)
        {
            CollideWithObstacle(obstacle, here);
        }
    }

    private void HitRail(Vector3 outward, float excess, in TrackFrame frame)
    {
        Position -= outward * excess;
        var impact = Vector3.Dot(Velocity, outward);
        if (impact <= 0)
        {
            return;
        }

        Velocity -= outward * impact * (1 + Bounce);
        Velocity -= Forward * MathF.Min(impact * ImpactLoss, MathF.Max(0, Speed) * 0.5f);

        // turn the nose along the rail, so holding the throttle leads out of the collision
        var facing = Vector3.Dot(Forward, outward);
        if (facing > 0)
        {
            Forward = Vector3.Normalize(Forward - outward * facing * 0.5f);
            Orient(frame.Up);
        }
    }

    private void CollideWithObstacle(in Obstacle obstacle, in TrackLocation here)
    {
        var along = _track.Difference(obstacle.Distance, here.Distance);
        var across = here.Lateral - obstacle.Lateral;
        var alongDepth = obstacle.Length / 2 + HalfLength - MathF.Abs(along);
        var acrossDepth = obstacle.Width / 2 + HalfWidth - MathF.Abs(across);
        var topDepth = obstacle.Height - (here.Height - BellyDepth);
        if (alongDepth <= 0 || acrossDepth <= 0 || topDepth <= 0)
        {
            return;
        }

        // push out the shortest way; clipping the top edge while descending slides over it
        var (depth, away) =
            topDepth < alongDepth && topDepth < acrossDepth ? (topDepth, here.Frame.Up)
            : alongDepth < acrossDepth ? (alongDepth, here.Frame.Forward * MathF.Sign(along))
            : (acrossDepth, here.Frame.Right * MathF.Sign(across));
        Position += away * depth;
        var impact = -Vector3.Dot(Velocity, away);
        if (impact > 0)
        {
            Velocity += away * impact * (1 + Bounce);
        }
    }

    private void KeepAboveSurface()
    {
        var here = _track.Locate(Position, Distance);
        var depth = BellyDepth + 0.05f - here.Height;
        if (depth > 0)
        {
            Position += here.Frame.Up * depth;
            Velocity -= here.Frame.Up * MathF.Min(0, Vector3.Dot(Velocity, here.Frame.Up));
        }
    }

    private void Respawn()
    {
        Falls++;
        var distance = _track.Wrap(_safeDistance - RespawnSetback);
        PlaceOnTrack(distance, lateral: 0, RespawnSpeed);
    }

    private void PlaceOnTrack(float distance, float lateral, float speed)
    {
        var frame = _track.FrameAt(distance);
        Distance = distance;
        Forward = frame.Forward;
        Up = frame.Up;
        Position = frame.Position + frame.Right * lateral + frame.Up * _tuning.HoverHeight;
        Velocity = frame.Forward * speed;
        IsAirborne = false;
        IsHovering = false;
        PadCharge = 0;
        _yawRate = 0;
        _safeDistance = distance;
        _safeAltitude = Position.Y;
    }

    /// <summary>Sets the up direction, keeping the nose's direction as far as possible.</summary>
    private void Orient(Vector3 up)
    {
        Up = up;
        Forward = Vector3.Normalize(Forward - up * Vector3.Dot(Forward, up));
    }
}
