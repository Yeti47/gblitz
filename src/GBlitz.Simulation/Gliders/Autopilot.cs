using System.Numerics;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Simulation.Gliders;

/// <summary>
/// Drives a glider around the track: follows the centre line, brakes for bends, slides through the tight ones,
/// and jumps over whatever is in the way. Used to demonstrate and test tracks; a starting point for computer opponents.
/// </summary>
/// <param name="track">The track.</param>
/// <param name="tuning">What the glider is capable of.</param>
public sealed class Autopilot(Track track, GliderTuning tuning)
{
    private const float ReactionDistance = 18;
    private const float LookaheadSeconds = 0.3f;
    private const float SteerGain = 3.5f;

    // Across a jump: how far ahead the sideways movement counts, how close to the middle is good enough, how far onto the
    // far side it wants to reach, and how sharply the nose aims for the middle.
    private const float DriftSeconds = 0.5f;
    private const float AsideTolerance = 4;
    private const float LandingReserve = 60;
    private const float AimDistance = 200;
    private const float MaxAim = 0.25f;
    private const float WallShare = 0.8f; // of its way up a tube's wall that it aims for

    // turning ability relative to normal steering; a slide would allow 2
    private const float SlideCornering = 1.3f;
    private const float SlideThreshold = 0.6f;
    private const float TakeoffSeconds = 0.22f;
    private const float ObstacleClearance = 4; // half the glider's length, and a little more

    // Around rocks in the air: looks this far ahead, for a lane that is free. Already on the ground, because turning takes
    // time in the air.
    private const float RockSeconds = 3.5f; // from the loop before them to the last one
    private const float RockClearance = 2.8f; // from the surface to the middle of the glider
    private const float LaneStep = 0.5f;

    // Blades: looks this far ahead. Those this close behind the next one count too, but less: there has to be a way on
    // from the lane it takes. Keeps this much room to the side of a blade, and arrives this much sooner or later than it thinks.
    private const float BladeSeconds = 3;
    private const float BladeGroup = 25;
    private const float BlockSeconds = 2;
    private const float BlockMargin = 6; // generous, because a clipped corner stops it dead
    private const float BladeOutlook = 220; // metres beyond the next one
    private const float BladeMargin = 3; // half the glider's width, and a little more
    private const float BladeDoubt = 0.2f; // seconds
    private const float MinBladeSpeed = 25; // for how soon it gets there, when it is slow

    // A ramp has to carry a glider this much farther than its gap is long. Otherwise, it jumps, too.
    private const float RampReserve = 1.05f;

    private readonly FloatingRock[] _rocks = [.. track.Layout.Rocks];

    // The glider only knows its place on the ground, so the pilot keeps track of it during a flight.
    private float _distance;

    /// <summary>Decides what to do in the glider's current situation.</summary>
    /// <param name="glider">The glider.</param>
    /// <returns>The input for the next step.</returns>
    public GliderInput Decide(Glider glider)
    {
        _distance = glider.IsAirborne
            ? track.Locate(glider.Position, _distance).Distance
            : glider.Distance;
        var speed = MathF.Max(glider.Speed, 0);
        var ahead = track.FrameAt(_distance + ReactionDistance + speed * LookaheadSeconds);
        // In a tube, there is no need to come down: it stays about as far up the wall as it is, drifting back to the floor.
        var lane = ahead.IsCurled
            ? track.Locate(glider.Position, _distance).Lateral * WallShare
            : Lane(glider, speed);
        var target = ahead.At(lane).Position;
        var direction = Vector3.Normalize(target - glider.Position);
        var steer = Math.Clamp(Vector3.Dot(direction, glider.Right) * SteerGain, -1, 1);
        var limit = SpeedLimit(_distance, speed);
        var pads = glider.IsAirborne
            ? glider.ClimbRate < 0 && IsOverGap(glider)
            : ShouldCharge(glider, speed);
        var slide =
            pads || glider.IsAirborne ? 0 : SlideInto(_distance + speed * LookaheadSeconds, speed);
        if (glider.IsAirborne && OffsetGapAhead() is { } gap)
        {
            return FlyAcross(glider, gap, speed < limit);
        }

        return new GliderInput(
            steer,
            Throttle: speed < limit ? 1 : 0,
            Brake: speed > limit * 1.03f ? 1 : 0,
            LeftTrigger: pads || slide < 0,
            RightTrigger: pads || slide > 0
        );
    }

    /// <summary>The gap being flown across, if its far side lies beside the line of the jump.</summary>
    private TrackGap? OffsetGapAhead()
    {
        foreach (var gap in track.Gaps)
        {
            var (edge, landing) = (track.FrameAt(gap.Start), track.FrameAt(gap.End));
            var aside = Vector3.Dot(landing.Position - edge.Position, edge.Right);
            var toEnd = track.Difference(_distance, gap.End);
            if (MathF.Abs(aside) > track.Layout.HalfWidth && toEnd > 0 && toEnd < gap.Length)
            {
                return gap;
            }
        }

        return null;
    }

    /// <summary>
    /// Runs all boosters for as long as a fall would end short of the far side. After that, the boosters of one side move
    /// it over, early enough to stop drifting before it gets there. The stick turns the nose towards the landing strip.
    /// </summary>
    private GliderInput FlyAcross(Glider glider, in TrackGap gap, bool throttle)
    {
        var landing = track.FrameAt(gap.End);
        var offset = glider.Position - landing.Position;
        var drifting = Vector3.Dot(glider.Velocity, landing.Right);
        var aside = Vector3.Dot(offset, landing.Right) + drifting * DriftSeconds;

        // how long until it has fallen to the far side's altitude, and how far that carries it
        var climb = glider.ClimbRate;
        var height = MathF.Max(0, Vector3.Dot(offset, Vector3.UnitY));
        var seconds =
            (climb + MathF.Sqrt(climb * climb + 2 * tuning.Gravity * height)) / tuning.Gravity;
        var reach = seconds * Vector3.Dot(glider.Velocity, landing.Forward);
        var isShort = reach < -Vector3.Dot(offset, landing.Forward) + LandingReserve;

        var heading = Vector3.Dot(glider.Forward, landing.Right);
        var wanted = -Math.Clamp(aside / AimDistance, -MaxAim, MaxAim);
        return new GliderInput(
            Math.Clamp((wanted - heading) * SteerGain, -1, 1),
            Throttle: throttle ? 1 : 0,
            LeftTrigger: isShort || aside > AsideTolerance,
            RightTrigger: isShort || aside < -AsideTolerance
        );
    }

    /// <summary>The highest speed from which every bend ahead can still be braked for.</summary>
    private float SpeedLimit(float distance, float speed)
    {
        const float step = 10;
        var limit = float.MaxValue;
        var horizon = speed * speed / (2 * tuning.Braking) + 40;
        for (var ahead = 0f; ahead < horizon; ahead += step)
        {
            var curvature = MathF.Abs(track.FrameAt(distance + ahead).Curvature);
            var corner = tuning.TurnRate * SlideCornering / MathF.Max(curvature, 1e-4f);
            limit = MathF.Min(
                limit,
                MathF.Sqrt(corner * corner + 2 * tuning.Braking * 0.8f * ahead)
            );
        }

        return limit;
    }

    /// <summary>-1 or 1 when the bend is too tight for steering alone, otherwise 0.</summary>
    private int SlideInto(float distance, float speed)
    {
        var curvature = track.FrameAt(distance).Curvature;
        var isTight = MathF.Abs(curvature) * speed > tuning.TurnRate * SlideThreshold;
        return isTight ? MathF.Sign(curvature) : 0;
    }

    private bool ShouldCharge(Glider glider, float speed)
    {
        var chargeDistance = speed * (tuning.ChargeTime + TakeoffSeconds + 0.1f);
        var takeoffDistance = speed * TakeoffSeconds;
        foreach (var obstacle in track.Obstacles)
        {
            var edge = obstacle.Distance - obstacle.Length / 2 - ObstacleClearance;
            if (!IsPassedBy(obstacle) && IsWithin(glider, edge, takeoffDistance, chargeDistance))
            {
                return true;
            }
        }

        foreach (var gap in track.Gaps)
        {
            if (
                IsWithin(glider, gap.Start, takeoffDistance * 0.5f, chargeDistance)
                && !IsCarriedOver(gap, speed)
            )
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Whether the ramp before a gap is enough to get across, without a jump.</summary>
    private bool IsCarriedOver(in TrackGap gap, float speed)
    {
        var (edge, landing) = (track.FrameAt(gap.Start), track.FrameAt(gap.End));
        var climb = speed * edge.Forward.Y;
        var drop = edge.Position.Y - landing.Position.Y;
        var root = climb * climb + 2 * tuning.Gravity * drop;
        if (root < 0)
        {
            return false;
        }

        var seconds = (climb + MathF.Sqrt(root)) / tuning.Gravity;
        var reach = seconds * speed * MathF.Sqrt(1 - edge.Forward.Y * edge.Forward.Y);
        return reach > gap.Length * RampReserve;
    }

    /// <summary>
    /// How far to the right of the centre line to steer: in the middle, or past the rocks ahead in a lane that is close to
    /// where the glider is.
    /// </summary>
    private float Lane(Glider glider, float speed)
    {
        if (_rocks.Length == 0)
        {
            return track.Blades.IsEmpty ? PastBlocks(glider, speed) : PastBlades(glider, speed);
        }

        var reach = track.Layout.HalfWidth - 5; // it has to come down on the track again
        var lateral = track.Locate(glider.Position, _distance).Lateral;
        var (best, bestCost, isBlocked) = (0f, float.MaxValue, false);
        for (var lane = -reach; lane <= reach; lane += LaneStep)
        {
            var cost = MathF.Abs(lane - lateral) + 0.1f * MathF.Abs(lane);
            foreach (var rock in _rocks)
            {
                var ahead = track.Difference(_distance, rock.Distance);
                var room = MathF.Abs(rock.Lateral - lane) - rock.Radius - RockClearance;
                if (ahead > -rock.Radius && ahead < speed * RockSeconds && room < 0)
                {
                    isBlocked = true;
                    cost += 1000 - ahead; // when everything is blocked, the nearest rock matters most
                }
            }

            if (cost < bestCost)
            {
                (best, bestCost) = (lane, cost);
            }
        }

        return isBlocked ? best : 0;
    }

    /// <summary>The lane closest to the middle that the next blades won't be in when the glider gets there.</summary>
    private float PastBlades(Glider glider, float speed)
    {
        var next = float.MaxValue;
        foreach (var blade in track.Blades)
        {
            var ahead = track.Difference(_distance, blade.Distance);
            if (ahead > -ObstacleClearance && ahead < next)
            {
                next = ahead;
            }
        }

        if (next > MathF.Max(speed, MinBladeSpeed) * BladeSeconds)
        {
            return PastBlocks(glider, speed);
        }

        var reach = track.Layout.HalfWidth - 3;
        var lateral = track.Locate(glider.Position, _distance).Lateral;
        var (best, bestCost) = (0f, float.MaxValue);
        for (var lane = -reach; lane <= reach; lane += LaneStep)
        {
            var cost = 0.3f * MathF.Abs(lane - lateral) + 0.2f * MathF.Abs(lane);
            foreach (var blade in track.Blades)
            {
                var ahead = track.Difference(_distance, blade.Distance);
                if (ahead <= -ObstacleClearance || ahead > next + BladeOutlook)
                {
                    continue;
                }

                var weight = ahead > next + BladeGroup ? 10 : 100;
                var arrival = glider.Clock + ahead / MathF.Max(speed, MinBladeSpeed);
                for (var doubt = -BladeDoubt; doubt <= BladeDoubt; doubt += BladeDoubt)
                {
                    var low = new Vector2(lane - BladeMargin, 0);
                    var high = new Vector2(lane + BladeMargin, 2);
                    if (blade.Cuts(low, high, arrival + doubt))
                    {
                        cost += weight;
                    }
                }
            }

            if (cost < bestCost)
            {
                (best, bestCost) = (lane, cost);
            }
        }

        return best;
    }

    /// <summary>Steers around the next block that it doesn't jump over.</summary>
    private float PastBlocks(Glider glider, float speed)
    {
        foreach (var obstacle in track.Obstacles)
        {
            var ahead = track.Difference(_distance, obstacle.Distance);
            if (
                IsPassedBy(obstacle)
                // the middle of the track is free beside this one: the next one matters more
                && MathF.Abs(obstacle.Lateral) < obstacle.Width / 2 + BlockMargin
                && ahead > -ObstacleClearance
                && ahead < MathF.Max(speed, MinBladeSpeed) * BlockSeconds
            )
            {
                // past whichever side is nearer to it, and leaves room
                var lateral = track.Locate(glider.Position, _distance).Lateral;
                var side = obstacle.Width / 2 + BlockMargin;
                var (left, right) = (obstacle.Lateral - side, obstacle.Lateral + side);
                var reach = track.FrameAt(obstacle.Distance).HalfWidth - 3;
                var isLeft = right > reach || left >= -reach && lateral < obstacle.Lateral;
                return isLeft ? MathF.Min(left, 0) : MathF.Max(right, 0);
            }
        }

        return 0;
    }

    /// <summary>Too tall for a jump, or where the track holds gliders, and a jump is hard to land.</summary>
    private bool IsPassedBy(in Obstacle obstacle) =>
        !obstacle.IsJumpable || IsHeld(obstacle.Distance);

    private bool IsHeld(float distance) => track.FrameAt(distance).GravityUp != Vector3.UnitY;

    private bool IsWithin(Glider glider, float place, float nearest, float farthest)
    {
        var ahead = track.Difference(glider.Distance, place);
        return ahead > nearest && ahead < farthest;
    }

    private bool IsOverGap(Glider glider) =>
        !track.TryFindBelow(glider.Position, glider.GravityUp, out _);
}
