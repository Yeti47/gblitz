using System.Numerics;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Simulation.Gliders;

/// <summary>
/// A glider on a track. On the ground it follows the surface; in the air it moves freely, and lands on
/// whatever part of the track is below. Where the track holds gliders, "below" is towards the track: a jump in a loop or
/// upside down leads back to it, just as on level ground.
/// </summary>
public sealed class Glider
{
    // the glider's size for collisions, from its centre
    private const float HalfWidth = 2.2f;
    private const float HalfLength = 3;
    private const float BellyDepth = 0.39f;
    private const float FinHeight = 0.6f;

    // Suspension: 14 rad/s settles within a third of a second. Slightly underdamped, for a visible dip.
    private const float SuspensionFrequency = 14;
    private const float SuspensionDamping = 0.75f;

    private const float FullSteerSpeed = 30; // below this, turning gets weaker
    private const float AirLeveling = 2.5f;
    private const float NothingBelow = 1000;
    private const float MinCarveSpeed = 1; // slower than this, there is no direction of travel to speak of

    // Of a tube's radius: up to this far from the wall, gravity turns with the wall below. Jumps stay within it.
    private const float TubeWallReach = 0.5f;
    private const float TubeRollRate = 6; // radians per second, so that coming from across the tube doesn't snap
    private const float Bounce = 0.35f; // sideways speed kept after hitting something
    private const float EdgeBounce = 0.12f;

    // A cut costs health as a hit at this speed would, however fast the glider is, and takes much of its speed.
    private const float CutImpact = 45;
    private const float CutSpeedKept = 0.55f;
    private const float CutPause = 1; // seconds in which the same blade can't cut again
    private const float BladeThickness = 0.3f;

    // A shock costs health as a hit at this speed would: about as much as a turbo. Whoever stays in the field gets another
    // one after the pause.
    private const float ShockImpact = 25;
    private const float ShockSpeedKept = 0.9f;
    private const float ShockPause = 0.5f; // seconds
    private const float FieldThickness = 0.5f; // to either side: lightning isn't straight

    // Magnetic strips slow a glider down by this share of its speed per second. Because that is a force like the air's, a
    // glider that accelerates well loses less there. In the air, they add to the gravity, up to this far above the surface.
    private const float MagnetDrag = 0.5f;
    private const float MagnetPull = 45; // m/s²: more than the gravity itself
    private const float MagnetReach = 10;
    private const float HoveringPull = 0.6f; // what is left of the pull while all hover-boosters run

    private const float RockReach = 1.7f; // rocks are round, and so is this: the wing tips may slip past
    private const float MaxRockDeflection = 15; // m/s upwards, or a hit from below would throw the glider sky-high
    private const float MinImpactSpeed = 2.5f; // leaning against a rail is no impact
    private const float MinLandingSpeed = 4;
    private const float ImpactLoss = 0.6f; // forward speed lost per sideways speed into a rail
    private const float FallDepth = 20;
    private const float GapApproach = 200; // a jump that begins this far before a gap may still be meant for it
    private const float DepthBelowEverything = 2; // when no part of the track is lower, there is no need to wait any longer

    // Per second: something catches the glider while it dissolves. Its fall ends first, before it reaches the ground.
    private const float TeleportDrag = 5;
    private const float TeleportFallDrag = 10;
    private const float GroundMargin = 2.5f; // the wings, and ground that is a little rougher than it says
    private const float MaxGroundLift = 1.5f; // per step
    private const int GroundChecks = 4; // at full speed, one every 8 m
    private const float LandingHeight = 20; // above the track: as high as jumps get. From farther up, landing isn't certain
    private const float RespawnSetback = 140; // a run-up for the gap that was missed
    private const float WreckDrag = 4; // per second: comes to rest within a second, and before leaving the track far behind

    private readonly Track _track;
    private readonly GliderTuning _tuning;
    private float _yawRate;
    private float _pitch;
    private double _clock;
    private float _cutUntil;
    private float _shockUntil;
    private float _safeDistance;
    private int _safeRoad;
    private float _safeAltitude;
    private float _fallFloor; // the lowest altitude that a flight can be expected to end at
    private float _flightDistance; // the part of the track it flies along
    private Vector3 _flightTrackUp = Vector3.UnitY; // the track's gravity there
    private float _flightRoll; // how far around a tube's wall gravity points, in radians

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
        Hull = new Hull(tuning.Durability);
        Turbo = new Turbo(tuning);
        SideThrust = new SideThrust(tuning);
        PadBoost = new PadBoost();
        PlaceOnTrack(track.Wrap(distance), lateral);
    }

    /// <summary>
    /// Seconds it has been stepped, which in a race is the time since the start signal. Blades swing to it.
    /// </summary>
    public float Clock => (float)_clock;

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

    /// <summary>Which of the track's roads it is on, or flies along. See <see cref="TrackLocation.Road"/>.</summary>
    public int Road { get; private set; }

    /// <summary>Not held by the track.</summary>
    public bool IsAirborne { get; private set; }

    /// <summary>The hover-boosters are running.</summary>
    public bool IsHovering { get; private set; }

    /// <summary>
    /// How far it is into a slide, -1 (left) to 1 (right). In the air, the boosters under the opposite wing push it.
    /// </summary>
    public float Slide { get; private set; }

    /// <summary>Away from the surface below. On the ground, this is the same as <see cref="Up"/>.</summary>
    public Vector3 SurfaceUp { get; private set; } = Vector3.UnitY;

    /// <summary>
    /// The opposite of where it falls: straight up, except where the track holds gliders. There, away from the track.
    /// </summary>
    public Vector3 GravityUp { get; private set; } = Vector3.UnitY;

    /// <summary>Speed away from what it falls towards; negative while sinking.</summary>
    public float ClimbRate => Vector3.Dot(Velocity, GravityUp);

    /// <summary>Height above the track, or a large number when there is none below.</summary>
    public float Height { get; private set; }

    /// <summary>Charge of its jump pads, 0 to 1.</summary>
    public float PadCharge { get; private set; }

    /// <summary>What is left in the hover-boosters' tank, 0 to 1.</summary>
    public float HoverEnergy { get; private set; }

    /// <summary>How hard the glider turns, -1 (left) to 1 (right). Goes beyond that in a slide.</summary>
    public float Turning => _yawRate / _tuning.TurnRate;

    /// <summary>Its health.</summary>
    public Hull Hull { get; }

    /// <summary>Its turbo.</summary>
    public Turbo Turbo { get; }

    /// <summary>Its side thrust.</summary>
    public SideThrust SideThrust { get; }

    /// <summary>The push from the track's booster pads.</summary>
    public PadBoost PadBoost { get; }

    /// <summary>
    /// How strongly a magnetic strip holds it, from 0 to 1. 1 is on the surface, and less the higher it is above one.
    /// </summary>
    public float Magnetism { get; private set; }

    /// <summary>
    /// The part of <see cref="Velocity"/> that comes from the side thrust. Kept apart from the rest, so that a dash moves
    /// the glider aside without changing its speed or its course.
    /// </summary>
    public Vector3 SideVelocity { get; private set; }

    /// <summary>How many times it hit something. When this changes, there is a new <see cref="LastImpact"/>.</summary>
    public int ImpactCount { get; private set; }

    /// <summary>The most recent collision.</summary>
    public Impact LastImpact { get; private set; }

    /// <summary>Which rail it touches: -1 is the left one, 1 the right one, 0 none.</summary>
    public int Scraping { get; private set; }

    /// <summary>How often it fell off the track.</summary>
    public int Falls { get; private set; }

    /// <summary>The way back after a fall. Until it is over, the glider can't be controlled.</summary>
    public Teleport Teleport { get; private set; }

    /// <summary>Advances by one step.</summary>
    /// <param name="input">What the pilot does.</param>
    /// <param name="seconds">Length of the step.</param>
    public void Step(in GliderInput input, float seconds)
    {
        Scraping = 0;
        _clock += seconds;
        if (Hull.IsDestroyed)
        {
            Drift(seconds);
            return;
        }

        if (Teleport.IsActive)
        {
            Return(seconds);
            return;
        }

        Turbo.Update(input.Turbo, Hull, seconds);
        SideThrust.Update(input, seconds);
        Velocity -= SideVelocity; // added again below, in the glider's new direction

        if (IsAirborne)
        {
            Fly(input, seconds);
        }
        else
        {
            Drive(input, seconds);
        }

        if (Scraping != 0)
        {
            Hull.Scrape(Speed, seconds);
        }

        var place = _track.Locate(Position, Distance, Road);
        Hull.Burn(!IsAirborne && _track.IsOnHazard(place), seconds);
        Hull.Recharge(!IsAirborne && _track.IsOnRechargeStrip(place), seconds);
        PadBoost.Update(!IsAirborne && _track.IsOnBoosterPad(place), seconds);
    }

    /// <summary>What is left of a destroyed glider: no controls, no collisions, and soon no speed.</summary>
    private void Drift(float seconds)
    {
        IsAirborne = false;
        IsHovering = false;
        PadCharge = 0;
        Slide = 0;
        _yawRate = 0;
        Turbo.Stop();
        PadBoost.Stop();
        Magnetism = 0;
        EndSideThrust();
        Velocity *= MathF.Exp(-WreckDrag * seconds);
        Position += Velocity * seconds;
    }

    private void Drive(in GliderInput input, float seconds)
    {
        // Carry the speed over into the surface's current direction, so slopes and banking don't cost any.
        var forwardSpeed = Vector3.Dot(Velocity, Forward);
        var sideSpeed = Vector3.Dot(Velocity, Right);
        var liftSpeed = Vector3.Dot(Velocity, Up);
        var here = _track.Locate(Position, Distance, Road);
        Orient(here.Frame.Up);
        var travel = Forward * forwardSpeed + Right * sideSpeed;

        UpdateSlide(input.Slide, seconds);
        Turn(input.Steer, forwardSpeed, 1, seconds);
        var grip = float.Lerp(_tuning.Grip, _tuning.SlideGrip, MathF.Abs(Slide));
        travel = Carve(travel, Forward, Right, grip, seconds);
        travel += Forward * (Accelerate(input, forwardSpeed, 1, seconds) - forwardSpeed);
        travel -= Forward * BrakingLoss(input.Brake, forwardSpeed, seconds);
        Magnetism = _track.IsOnMagneticStrip(here) ? 1 : 0;
        travel -= Forward * MagneticLoss(forwardSpeed, seconds);
        var before = here;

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

        SideVelocity = Right * SideThrust.Speed;
        Velocity = travel + Up * liftSpeed + SideVelocity;
        Position = _track.Reshape(Position + Velocity * seconds, before);
        here = ChangeRoads(_track.Locate(Position, Distance, Road));
        Distance = here.Distance;
        GravityUp = here.Frame.GravityUp;
        CollideWithTrack(here);
        if (jump > 0 || !here.Frame.HasSurface)
        {
            TakeOff();
            return;
        }

        KeepAboveSurface();
        _safeDistance = Distance;
        _safeRoad = Road;
        _safeAltitude = Position.Y;
    }

    /// <summary>
    /// Where a shortcut leaves the lap or comes back to it, a glider that leaves its own road for the other one has
    /// changed roads. There are no rails between the two.
    /// </summary>
    private TrackLocation ChangeRoads(in TrackLocation here)
    {
        var isLeaving = MathF.Abs(here.Lateral) > here.Frame.HalfWidth - HalfWidth;
        var isAtEnd = Road != 0 && !_track.Layout.Shortcuts[Road - 1].IsWellInside(here.Distance);
        if (
            (isLeaving || isAtEnd)
            && _track.TryFindOtherRoad(Position, here, HalfWidth, out var other)
        )
        {
            Road = other.Road;
            return other;
        }

        return here;
    }

    private void TakeOff()
    {
        IsAirborne = true;
        PadCharge = 0;
        _flightDistance = Distance;
        _fallFloor = LowestLandingAltitude();
        _flightTrackUp = _track.FrameAt(Distance, Road).GravityUp;
        var place = _track.Locate(Position, Distance, Road);
        _flightRoll = place.Lateral * place.Frame.Curl;
        _pitch = MathF.Asin(Math.Clamp(Vector3.Dot(Forward, GravityUp), -1, 1));
    }

    /// <summary>
    /// Where a flight that begins here may end without being a fall: where it began, or on the far side of a jump ahead,
    /// which can lie far below.
    /// </summary>
    private float LowestLandingAltitude()
    {
        var altitude = _safeAltitude;
        foreach (var gap in _track.Gaps)
        {
            if (_track.Wrap(gap.End - Distance) <= gap.Length + GapApproach)
            {
                altitude = MathF.Min(altitude, _track.FrameAt(gap.End).Position.Y);
            }
        }

        return altitude;
    }

    private void Fly(in GliderInput input, float seconds)
    {
        FollowGravity(seconds);
        var start = _track.Locate(Position, _flightDistance, Road);
        Magnetism = MagnetismAt(start);
        IsHovering = input.Pads && HoverEnergy > 0;
        UpdateSlide(HoverEnergy > 0 ? input.Slide : 0, seconds);
        var boosters = IsHovering ? 1 : MathF.Abs(Slide) / 2;
        HoverEnergy = MathF.Max(0, HoverEnergy - boosters * seconds / _tuning.HoverTime);

        // there is nothing to brake against in the air: pulling the nose up is what slows down
        var stick = Math.Clamp(input.Pitch + input.Brake, -1, 1);
        var target = stick * (stick > 0 ? _tuning.MaxPullUp : _tuning.MaxDive);
        _pitch += (target - _pitch) * (1 - MathF.Exp(-_tuning.PitchResponse * seconds));
        var pull = Math.Clamp(_pitch / _tuning.MaxPullUp, 0, 1);
        var dive = Math.Clamp(-_pitch / _tuning.MaxDive, 0, 1);

        Turn(input.Steer, Speed, _tuning.AirTurn * (1 + _tuning.PullTurn * pull), seconds);
        var level = Vector3.Normalize(Forward - GravityUp * Vector3.Dot(Forward, GravityUp));
        var right = Vector3.Cross(level, GravityUp);
        AimNose(level, seconds);

        // Sideways and forward movement follow the nose's heading; up and down is a matter of forces.
        var climbRate = ClimbRate;
        var travel = Velocity - GravityUp * climbRate;
        travel = Carve(travel, level, right, _tuning.AirGrip, seconds);
        var speed = Vector3.Dot(travel, level);
        var change = Accelerate(input, speed, _tuning.AirThrust, seconds) - speed;
        change +=
            (_tuning.DiveAcceleration * dive - _tuning.PullDrag * pull * MathF.Max(0, speed))
            * seconds;
        change -= MagneticLoss(speed, seconds);
        travel += level * change;

        SideVelocity = right * SideThrust.Speed;
        Velocity = travel + GravityUp * Fall(climbRate, pull, dive, seconds) + SideVelocity;
        var before = Position;
        Position = _track.Reshape(Position + Velocity * seconds, start);
        CollideWithGapEdges(before);
        CollideWithRocks();
        if (_track.PassesRing(before, Position))
        {
            PadBoost.Trigger();
        }

        Height = NothingBelow;
        var along = ChangeRoads(_track.Locate(Position, _flightDistance, Road));
        _flightDistance = along.Distance;
        var isAboveTrack = _track.TryFindBelow(Position, GravityUp, out var below);
        if (!isAboveTrack && along.Frame.IsCurled)
        {
            CollideWithTrack(along); // beyond the edge of a tube that is opening
        }

        if (isAboveTrack)
        {
            // In a loop, another part of it can be below. Going by its direction of gravity would throw the glider around.
            if (_track.FrameAt(below.Distance, below.Road).GravityUp == _flightTrackUp)
            {
                _flightDistance = below.Distance;
                Road = below.Road;
            }

            Height = below.Height;
            SurfaceUp = below.Frame.Up;
            CollideWithTrack(below);
            if (below.Height <= _tuning.HoverHeight && Vector3.Dot(Velocity, below.Frame.Up) <= 0)
            {
                Land(below);
            }
        }

        if (IsAirborne && (IsHittingGround() || !isAboveTrack && IsLost(along)))
        {
            GiveUp(seconds);
        }
    }

    /// <summary>
    /// Turns the flight along with the direction of gravity. Without that, a jump on the way into a dive would lead off into
    /// nowhere, and one in a loop straight into its other side. Where the track twists, the glider stays above it: otherwise
    /// the track would swing right through the glider.
    /// </summary>
    private void FollowGravity(float seconds)
    {
        var frame = _track.FrameAt(_flightDistance, Road);
        RollGravity(frame, seconds);
        var up = frame.GravityUp;
        if (up == _flightTrackUp)
        {
            GravityUp = Rolled(up, frame);
            return;
        }

        var axis = Vector3.Cross(_flightTrackUp, up);
        var sin = axis.Length();
        if (sin > 1e-6f)
        {
            var angle = MathF.Atan2(sin, Vector3.Dot(_flightTrackUp, up));
            var turn = Quaternion.CreateFromAxisAngle(axis / sin, angle);
            Velocity = Vector3.Transform(Velocity, turn);
            Forward = Vector3.Normalize(Vector3.Transform(Forward, turn));
            Up = Vector3.Normalize(Vector3.Transform(Up, turn));
            // only the twist: bends upwards and downwards are part of the way that the glider flies anyway
            var twist = Quaternion.CreateFromAxisAngle(
                frame.Forward,
                Twist(_flightTrackUp, up, frame)
            );
            Position = frame.Position + Vector3.Transform(Position - frame.Position, twist);
        }

        _flightTrackUp = up;
        GravityUp = Rolled(up, frame);
    }

    /// <summary>
    /// In a tube, "down" is the wall that the glider is closest to. Near the axis, there is no telling which one that is,
    /// so it keeps falling where it did before.
    /// </summary>
    private void RollGravity(in TrackFrame frame, float seconds)
    {
        var target = 0f;
        if (frame.IsCurled)
        {
            var place = _track.Locate(Position, _flightDistance, Road);
            if (place.Height > TubeWallReach / place.Frame.Curl)
            {
                return;
            }

            target = place.Lateral * place.Frame.Curl;
        }

        var step = TubeRollRate * seconds;
        var turn = MathF.IEEERemainder(target - _flightRoll, MathF.Tau);
        _flightRoll = MathF.Abs(turn) <= step ? target : _flightRoll + MathF.CopySign(step, turn);
    }

    /// <summary>The track's gravity, turned around a tube's wall.</summary>
    private Vector3 Rolled(Vector3 up, in TrackFrame frame) =>
        _flightRoll == 0
            ? up
            : Vector3.Transform(up, Quaternion.CreateFromAxisAngle(frame.Forward, -_flightRoll));

    /// <summary>The angle between two directions, as seen along the track.</summary>
    private static float Twist(Vector3 from, Vector3 to, in TrackFrame frame) =>
        MathF.Atan2(
            Vector3.Dot(Vector3.Cross(from, to), frame.Forward),
            Vector3.Dot(from, to)
                - Vector3.Dot(from, frame.Forward) * Vector3.Dot(to, frame.Forward)
        );

    /// <summary>Nothing is below: whether it has fallen so far that nothing will be.</summary>
    /// <param name="along">The glider, as seen from the part of the track it flew along.</param>
    private bool IsLost(in TrackLocation along) =>
        Position.Y < _track.LowestAltitude - DepthBelowEverything
        || (
            GravityUp == Vector3.UnitY
                ? Position.Y < _fallFloor - FallDepth
                : along.Height < -FallDepth
        );

    /// <summary>Whether it is time to dissolve, to be gone before it reaches the ground.</summary>
    private bool IsHittingGround()
    {
        if (_track.Ground is not { } ground)
        {
            return false;
        }

        if (Height < LandingHeight)
        {
            // it is about to land, so where it would come to rest otherwise says nothing
            return ground.ClearanceAt(Position) < GroundMargin;
        }

        // the way it would take while it dissolves, until it comes to rest: the fall ends in half the time
        var fall = GravityUp * ClimbRate;
        var ahead = (Velocity - fall) / TeleportDrag;
        for (var i = 0; i <= GroundChecks; i++)
        {
            var share = (float)i / GroundChecks;
            var sunk = 1 - (1 - share) * (1 - share);
            var place = Position + ahead * share + fall / TeleportFallDrag * sunk;
            if (ground.ClearanceAt(place) < GroundMargin)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The climb rate after this step.</summary>
    private float Fall(float climbRate, float pull, float dive, float seconds)
    {
        var gravity = _tuning.Gravity;
        gravity *= IsHovering
            ? _tuning.HoverGravity
            : float.Lerp(1, _tuning.SideBoostGravity, MathF.Abs(Slide));
        if (climbRate < 0)
        {
            // only while sinking: it stretches a flight, but doesn't make the jump higher
            gravity *= 1 - _tuning.PullLift * pull;
        }

        gravity += MagnetPull * Magnetism * (IsHovering ? HoveringPull : 1);
        var fall = climbRate - (gravity + _tuning.DiveSink * dive) * seconds;
        var limit = -_tuning.HoverSinkSpeed * (1 + 3 * dive) * (1 + Magnetism);
        if (IsHovering && fall < limit)
        {
            // the boosters catch a fall within moments, but not instantly
            fall = float.Lerp(fall, limit, 1 - MathF.Exp(-6 * seconds));
        }

        return fall;
    }

    /// <summary>Points the nose along the heading, up or down by the pitch, and levels the wings over time.</summary>
    private void AimNose(Vector3 heading, float seconds)
    {
        var (sin, cos) = MathF.SinCos(_pitch);
        Forward = heading * cos + GravityUp * sin;
        var up = Vector3.Lerp(Up, GravityUp, 1 - MathF.Exp(-AirLeveling * seconds));
        Up = Vector3.Normalize(up - Forward * Vector3.Dot(up, Forward));
    }

    private void Land(in TrackLocation surface)
    {
        IsAirborne = false;
        IsHovering = false;
        PadCharge = 0;
        _pitch = 0;
        Distance = surface.Distance;
        Road = surface.Road;
        GravityUp = surface.Frame.GravityUp;
        var up = surface.Frame.Up;
        Report(ImpactKind.Landing, -Vector3.Dot(Velocity, up), up, HalfWidth / 2, MinLandingSpeed);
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

    /// <summary>Eases in and out of a slide, like something with weight.</summary>
    private void UpdateSlide(int direction, float seconds) =>
        Slide += (direction - Slide) * (1 - MathF.Exp(-_tuning.SlideResponse * seconds));

    private void Turn(float steer, float speed, float control, float seconds)
    {
        var target = Math.Clamp(steer, -1, 1) * _tuning.TurnRate * control;
        target *= Math.Clamp(speed / FullSteerSpeed, -1, 1);
        target *= 1 + (_tuning.SlideTurn - 1) * MathF.Max(0, Slide * MathF.Sign(steer));

        var isEnding = MathF.Abs(target) < MathF.Abs(_yawRate) || target * _yawRate < 0;
        var response = isEnding ? _tuning.SteerReturn : _tuning.SteerResponse;
        _yawRate += (target - _yawRate) * (1 - MathF.Exp(-response * seconds));
        // turning about the up axis leads to the left, hence the minus
        var turn = Quaternion.CreateFromAxisAngle(Up, -_yawRate * seconds);
        Forward = Vector3.Normalize(Vector3.Transform(Forward, turn));
    }

    /// <summary>
    /// Bends the direction of travel towards the nose. That alone costs no speed; a wide angle between the two
    /// does. A slide pushes sideways on top.
    /// </summary>
    private Vector3 Carve(Vector3 travel, Vector3 nose, Vector3 right, float grip, float seconds)
    {
        travel += right * (Slide * _tuning.SlideAcceleration * seconds);
        var keep = MathF.Exp(-grip * seconds);
        var ahead = Vector3.Dot(travel, nose);
        var aside = Vector3.Dot(travel, right);
        if (ahead < MinCarveSpeed)
        {
            return nose * ahead + right * (aside * keep);
        }

        var slip = MathF.Atan2(aside, ahead);
        var speed = travel.Length();
        speed -=
            speed * _tuning.SlipDrag * MathF.Max(0, MathF.Abs(slip) - _tuning.FreeSlip) * seconds;
        var (sin, cos) = MathF.SinCos(slip * keep);
        return (nose * cos + right * sin) * speed;
    }

    /// <summary>The forward speed after this step, from thrust and drag.</summary>
    private float Accelerate(in GliderInput input, float speed, float share, float seconds)
    {
        var topSpeed = _tuning.TopSpeed;
        var throttle = Math.Clamp(input.Throttle, 0, 1);
        var thrust = throttle * _tuning.Acceleration * share;
        var boost = 0f;
        // both are as strong in the air as on the ground, and work without touching the throttle
        if (Turbo.IsActive)
        {
            boost = _tuning.TurboSpeed;
            thrust += _tuning.TurboAcceleration;
            throttle = 1;
        }

        if (PadBoost.IsActive)
        {
            // together with the turbo, it takes less time to get fast, but it doesn't get any faster
            boost = MathF.Max(boost, PadBoost.Speed);
            thrust += PadBoost.Acceleration;
            throttle = 1;
        }

        topSpeed += boost;
        var ratio = speed / topSpeed;
        speed += thrust * (1 - ratio * MathF.Abs(ratio)) * seconds;
        return speed - speed * _tuning.Coasting * (1 - throttle) * seconds;
    }

    /// <summary>How much speed the brakes take away in this step. They stop the glider, but don't reverse it.</summary>
    private float BrakingLoss(float brake, float speed, float seconds) =>
        Math.Clamp(Math.Clamp(brake, 0, 1) * _tuning.Braking * seconds, 0, MathF.Max(0, speed));

    /// <summary>How much speed a magnetic strip takes away in this step.</summary>
    private float MagneticLoss(float speed, float seconds) =>
        MathF.Max(0, speed) * MagnetDrag * Magnetism * seconds;

    /// <summary>How strong a magnetic strip is in the air: less with every metre of height.</summary>
    private float MagnetismAt(in TrackLocation place) =>
        _track.IsOnMagneticStrip(place)
            ? Math.Clamp(1 - (place.Height - _tuning.HoverHeight) / MagnetReach, 0, 1)
            : 0;

    private void CollideWithTrack(in TrackLocation here)
    {
        // Where the track twists away below a glider, it rises above the rail for a moment. That is no way off the track.
        var isBehindRail =
            !IsAirborne || here.Frame.IsCurled || here.Height - BellyDepth < Track.RailHeight;
        if (isBehindRail && here.Frame.HasSurface && !here.Frame.IsClosed)
        {
            var limit = here.Frame.HalfWidth - HalfWidth;
            var excess = MathF.Abs(here.Lateral) - limit;
            if (excess > 0)
            {
                var side = MathF.Sign(here.Lateral);
                if (here.Frame.IsCurled)
                {
                    GuideIntoTrack(here, side * limit);
                }
                else
                {
                    Scraping = side;
                    HitRail(here.Frame.Right * side, excess, here.Frame);
                }
            }
        }

        if (here.Road != 0)
        {
            return; // everything in the way is on the lap
        }

        foreach (var obstacle in _track.Obstacles)
        {
            CollideWithObstacle(obstacle, here);
        }

        foreach (var fan in _track.Fans)
        {
            for (var blade = 0; blade < Fan.Blades; blade++)
            {
                CollideWithObstacle(fan.BladeAt(blade, Clock), here);
            }
        }

        CollideWithBlades(here);
        CollideWithFields(here);
    }

    /// <summary>A blade cuts through: it doesn't stop the glider, but costs it speed and health.</summary>
    private void CollideWithBlades(in TrackLocation here)
    {
        if (Clock < _cutUntil)
        {
            return;
        }

        foreach (var blade in _track.Blades)
        {
            var along = _track.Difference(blade.Distance, here.Distance);
            if (
                MathF.Abs(along) > HalfLength + BladeThickness
                || !blade.Cuts(
                    new Vector2(here.Lateral - HalfWidth, here.Height - BellyDepth),
                    new Vector2(here.Lateral + HalfWidth, here.Height + FinHeight),
                    Clock
                )
            )
            {
                continue;
            }

            _cutUntil = Clock + CutPause;
            Report(ImpactKind.Blade, CutImpact, -here.Frame.Forward, HalfLength);
            Velocity *= CutSpeedKept;
            EndSideThrust();
            PadBoost.Stop();
            return;
        }
    }

    /// <summary>Lightning goes right through: it costs health, and only a little speed.</summary>
    private void CollideWithFields(in TrackLocation here)
    {
        if (Clock < _shockUntil)
        {
            return;
        }

        foreach (var field in _track.ElectricFields)
        {
            var along = _track.Difference(field.Distance, here.Distance);
            if (MathF.Abs(along) > HalfLength + FieldThickness || !field.IsLitAt(Clock))
            {
                continue;
            }

            var across = here.Frame.Across(field.LateralAt(Clock), here.Lateral);
            if (
                MathF.Abs(across) < field.Width / 2 + HalfWidth
                && here.Height - BellyDepth < field.Top
                && here.Height + FinHeight > field.Bottom
            )
            {
                _shockUntil = Clock + ShockPause;
                Report(ImpactKind.Shock, ShockImpact, -here.Frame.Forward, HalfLength);
                Velocity *= ShockSpeedKept;
                return;
            }
        }
    }

    /// <summary>
    /// Where a tube opens or closes, its edges move across the glider. They only guide it along: a glider on the ceiling
    /// is brought down without any harm.
    /// </summary>
    private void GuideIntoTrack(in TrackLocation here, float lateral)
    {
        var edge = _track.FrameAt(here.Distance, here.Road).At(lateral);
        var outward = here.Frame.Right * MathF.Sign(here.Lateral);
        Velocity -= outward * MathF.Max(0, Vector3.Dot(Velocity, outward));
        // the nose, too, or it would still point at the rail when the surface has become flat again
        Forward = Vector3.Normalize(
            Forward - outward * MathF.Max(0, Vector3.Dot(Forward, outward))
        );
        Position = edge.Position + edge.Up * here.Height;
    }

    /// <summary>A jump that is too short ends at the front of the track on the other side.</summary>
    private void CollideWithGapEdges(Vector3 before)
    {
        foreach (var gap in _track.Gaps)
        {
            var edge = _track.FrameAt(gap.End);
            var offset = Position - edge.Position;
            var reach = Vector3.Dot(offset, edge.Forward) + HalfLength;
            var reachBefore = Vector3.Dot(before - edge.Position, edge.Forward) + HalfLength;
            var height = Vector3.Dot(offset, edge.Up);
            if (
                reachBefore <= 0
                && reach > 0
                && height is < 0 and > -(Track.Thickness + FinHeight)
                && MathF.Abs(Vector3.Dot(offset, edge.Right)) < _track.Layout.HalfWidth + HalfWidth
            )
            {
                Position -= edge.Forward * reach;
                Report(
                    ImpactKind.Edge,
                    Vector3.Dot(Velocity, edge.Forward),
                    -edge.Forward,
                    HalfLength
                );
                Velocity -= edge.Forward * (Vector3.Dot(Velocity, edge.Forward) * (1 + EdgeBounce));
                EndSideThrust();
            }
        }
    }

    private void CollideWithRocks()
    {
        foreach (var rock in _track.Rocks)
        {
            var offset = Position - rock.Center;
            var distance = offset.Length();
            var depth = rock.Radius + RockReach - distance;
            if (depth <= 0 || distance == 0)
            {
                continue;
            }

            var away = offset / distance;
            Position += away * depth;
            var impact = -Vector3.Dot(Velocity, away);
            if (impact > 0)
            {
                Report(ImpactKind.Obstacle, impact, away, RockReach);
                Velocity += away * impact * (1 + Bounce);
                Velocity -= GravityUp * MathF.Max(0, ClimbRate - MaxRockDeflection);
                EndSideThrust();
            }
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

        Report(ImpactKind.Rail, impact, -outward, HalfWidth);
        Velocity -= outward * impact * (1 + Bounce);
        EndSideThrust();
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
        var across = here.Frame.Across(obstacle.Lateral, here.Lateral);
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
            Report(ImpactKind.Obstacle, impact, away, HalfWidth);
            Velocity += away * impact * (1 + Bounce);
            EndSideThrust();
        }
    }

    /// <summary>After a collision, its speed has become part of the bounce.</summary>
    private void EndSideThrust()
    {
        SideThrust.Stop();
        SideVelocity = Vector3.Zero;
    }

    private void Report(
        ImpactKind kind,
        float speed,
        Vector3 away,
        float distance,
        float threshold = MinImpactSpeed
    )
    {
        if (speed > threshold)
        {
            ImpactCount++;
            LastImpact = new Impact(kind, speed, Position - away * distance, away);
            Hull.Hit(kind, speed);
        }
    }

    private void KeepAboveSurface()
    {
        var here = _track.Locate(Position, Distance, Road);
        Height = here.Height;
        SurfaceUp = here.Frame.Up;
        var depth = BellyDepth + 0.05f - here.Height;
        if (depth > 0)
        {
            Height += depth;
            Position += here.Frame.Up * depth;
            Velocity -= here.Frame.Up * MathF.Min(0, Vector3.Dot(Velocity, here.Frame.Up));
        }
    }

    /// <summary>There is nothing left to land on: begins to dissolve.</summary>
    private void GiveUp(float seconds)
    {
        Falls++;
        Teleport = Teleport.Advance(seconds);
        IsHovering = false;
        PadCharge = 0;
        Slide = 0;
        _yawRate = 0;
        Turbo.Stop();
        PadBoost.Stop();
        Magnetism = 0;
        EndSideThrust();
    }

    /// <summary>Dissolves where it is, and materializes on the track, standing still.</summary>
    private void Return(float seconds)
    {
        var hadMoved = Teleport.HasMoved;
        Teleport = Teleport.Advance(seconds);
        SideThrust.Update(default, seconds); // forgets a tap from before the fall
        if (!Teleport.IsActive || hadMoved)
        {
            return;
        }

        if (Teleport.HasMoved)
        {
            PlaceOnTrack(RespawnDistance(), lateral: 0);
            return;
        }

        var fall = ClimbRate;
        Velocity =
            (Velocity - GravityUp * fall) * MathF.Exp(-TeleportDrag * seconds)
            + GravityUp * (fall * MathF.Exp(-TeleportFallDrag * seconds));
        var next = Position + Velocity * seconds;
        if (_track.Ground is { } ground && ground.ClearanceAt(next) is var room and < GroundMargin)
        {
            // Slides up a ridge that was overlooked. A wall is too steep for that, and ends the movement.
            var lift = GroundMargin - room;
            next += Vector3.UnitY * lift;
            if (lift > MaxGroundLift || ground.ClearanceAt(next) < GroundMargin / 2)
            {
                Velocity = Vector3.Zero;
                return;
            }

            Velocity -= Vector3.UnitY * MathF.Min(0, Velocity.Y);
        }

        Position = next;
    }

    /// <summary>
    /// A little before the fall. After a gap that was already crossed, that has to be on its far side. A shortcut has to be
    /// chosen again: starting from a standstill there could cost more health than the glider has left.
    /// </summary>
    private float RespawnDistance()
    {
        if (_safeRoad != 0)
        {
            return _track.Layout.Shortcuts[_safeRoad - 1].Start;
        }

        var distance = _track.Wrap(_safeDistance - RespawnSetback);
        foreach (var gap in _track.Gaps)
        {
            var into = _track.Wrap(distance - gap.Start);
            if (into < gap.Length + HalfLength)
            {
                return _track.Wrap(gap.End + HalfLength);
            }
        }

        return distance;
    }

    private void PlaceOnTrack(float distance, float lateral)
    {
        var frame = _track.FrameAt(distance).At(lateral);
        Distance = distance;
        Road = 0;
        Forward = frame.Forward;
        Up = frame.Up;
        Position = frame.Position + frame.Up * _tuning.HoverHeight;
        Velocity = Vector3.Zero;
        IsAirborne = false;
        IsHovering = false;
        PadCharge = 0;
        Slide = 0;
        Height = _tuning.HoverHeight;
        SurfaceUp = Up;
        GravityUp = frame.GravityUp;
        _yawRate = 0;
        _pitch = 0;
        Turbo.Stop();
        PadBoost.Stop();
        Magnetism = 0;
        EndSideThrust();
        _safeDistance = distance;
        _safeRoad = 0;
        _safeAltitude = Position.Y;
    }

    /// <summary>Sets the up direction, keeping the nose's direction as far as possible.</summary>
    private void Orient(Vector3 up)
    {
        Up = up;
        Forward = Vector3.Normalize(Forward - up * Vector3.Dot(Forward, up));
    }
}
