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

    // In a tube: looks this far ahead for pillars, and keeps this much room beside them.
    private const float PillarSeconds = 2.2f;
    private const float PillarMargin = 4;
    private const float FieldMargin = 5; // more: a pillar is wide enough to see a graze coming, lightning is not
    private const float ForkSeconds = 2.5f; // before a shortcut, it moves over to it
    private const float ForkMargin = 5; // but stays this far from the rail

    // In the air, on a track with booster rings: looks this far ahead, which is more than from one ring to the next, and
    // stays this far inside of them.
    private const float RingSeconds = 1.5f;
    private const float RingMargin = 3.5f;

    private readonly FloatingRock[] _rocks = [.. track.Layout.Rocks];
    private readonly FieldSense _fields = new(track, tuning);

    // The glider only knows its place on the ground, so the pilot keeps track of it during a flight.
    private float _distance;

    /// <summary>Takes every shortcut, whatever that costs. Otherwise, it stays on the lap.</summary>
    public bool TakesShortcuts { get; init; }

    /// <summary>Decides what to do in the glider's current situation.</summary>
    /// <param name="glider">The glider.</param>
    /// <returns>The input for the next step.</returns>
    public GliderInput Decide(Glider glider)
    {
        _distance = glider.IsAirborne
            ? track.Locate(glider.Position, _distance, glider.Road).Distance
            : glider.Distance;
        var speed = MathF.Max(glider.Speed, 0);
        var reaction = ReactionDistance + speed * LookaheadSeconds;
        var road = glider.Road != 0 ? glider.Road : ForkAhead(reaction);
        var ahead = track.FrameAt(_distance + reaction * ProgressPerMetre(road), road);
        var lane =
            road != 0 ? 0
            : ahead.IsCurled ? PastPillars(glider, speed)
            : _fields.LaneAt(
                _distance,
                track.Locate(glider.Position, _distance).Lateral,
                speed,
                glider.Clock
            )
                ?? TowardsFork(speed)
                ?? Lane(glider, speed);
        var target = ahead.At(lane).Position;
        var direction = Vector3.Normalize(target - glider.Position);
        var steer =
            glider.IsAirborne && !track.Rings.IsEmpty && road == 0
                ? SteerInAir(glider, AimInAir(glider, speed))
                : Math.Clamp(Vector3.Dot(direction, glider.Right) * SteerGain, -1, 1);
        var limit = MathF.Min(
            SpeedLimit(_distance, speed),
            _fields.SpeedLimit(_distance, speed, glider.Clock)
        );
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

    /// <summary>How much progress on the lap a metre on a road is.</summary>
    private float ProgressPerMetre(int road)
    {
        if (road == 0)
        {
            return 1;
        }

        var shortcut = track.Layout.Shortcuts[road - 1];
        return (shortcut.End - shortcut.Start) / track.LengthOf(road);
    }

    /// <summary>The shortcut that begins before the place it steers for, if it is about to take one. 0 is the lap.</summary>
    private int ForkAhead(float reaction)
    {
        for (var i = 0; TakesShortcuts && i < track.Layout.Shortcuts.Count; i++)
        {
            var passed = track.Difference(track.Layout.Shortcuts[i].Start, _distance + reaction);
            if (passed is > 0 and < Shortcut.JunctionLength)
            {
                return i + 1;
            }
        }

        return 0;
    }

    /// <summary>The lane that leads to the next shortcut, as soon as the lap is wide enough.</summary>
    private float? TowardsFork(float speed)
    {
        for (var i = 0; TakesShortcuts && i < track.Layout.Shortcuts.Count; i++)
        {
            var shortcut = track.Layout.Shortcuts[i];
            var ahead = track.Difference(_distance, shortcut.Start);
            if (ahead > 0 && ahead < speed * ForkSeconds)
            {
                var room = track.FrameAt(_distance).HalfWidth - ForkMargin;
                return Math.Clamp(shortcut.Lateral, -room, room);
            }
        }

        return null;
    }

    /// <summary>
    /// Where to fly to: through the next booster ring, on the side that is closest, and after the last one to the middle
    /// of the track.
    /// </summary>
    private Vector3 AimInAir(Glider glider, float speed)
    {
        var aim = track.FrameAt(_distance + speed * RingSeconds).Position;
        var nearest = speed * RingSeconds;
        foreach (var ring in track.Rings)
        {
            var offset = glider.Position - ring.Center;
            var ahead = -Vector3.Dot(offset, ring.Forward);
            if (ahead > 0 && ahead < nearest)
            {
                var right = Vector3.Cross(ring.Forward, ring.Up);
                var room = ring.Radius - RingMargin;
                var aside = Math.Clamp(Vector3.Dot(offset, right), -room, room);
                (aim, nearest) = (ring.Center + right * aside, ahead);
            }
        }

        return aim;
    }

    /// <summary>
    /// In the air, a glider follows its nose only slowly. So what has to point at the target is its movement, and the nose
    /// leads by as much as that is still off.
    /// </summary>
    private static float SteerInAir(Glider glider, Vector3 aim)
    {
        const float lead = 2;
        var up = glider.GravityUp;
        var travel = Vector3.Normalize(glider.Velocity - up * glider.ClimbRate);
        var right = Vector3.Cross(travel, up);
        var offset = aim - glider.Position;
        var error = MathF.Atan2(Vector3.Dot(offset, right), Vector3.Dot(offset, travel));
        var nose = Vector3.Dot(glider.Forward, right);
        return Math.Clamp((error * lead - nose) * SteerGain, -1, 1);
    }

    /// <summary>
    /// The way through a tube. There is no need to come down: it stays about as far up the wall as it is, drifting back to
    /// the floor, unless there is a pillar in that lane.
    /// </summary>
    private float PastPillars(Glider glider, float speed)
    {
        var place = track.Locate(glider.Position, _distance);
        var (best, bestCost) = (place.Lateral * WallShare, float.MaxValue);
        var reach = MathF.Floor(place.Frame.HalfWidth);
        for (var lane = -reach; lane <= reach; lane++)
        {
            var isBlocked = IsBlocked(place.Frame, lane, glider.Clock, speed);
            var cost = MathF.Abs(place.Frame.Across(place.Lateral * WallShare, lane));
            if (!isBlocked && cost < bestCost)
            {
                (best, bestCost) = (lane, cost);
            }
        }

        return bestCost <= 1 ? place.Lateral * WallShare : best;
    }

    /// <summary>Whether there is a pillar in a lane of a tube, or will be a fan's blade when the glider gets there.</summary>
    private bool IsBlocked(in TrackFrame here, float lane, float clock, float speed)
    {
        foreach (var pillar in track.Obstacles)
        {
            if (IsInLane(pillar, here))
            {
                return true;
            }
        }

        foreach (var fan in track.Fans)
        {
            // from further away, the tube is still open, and its frame doesn't know that lanes meet at the top
            var frame = track.FrameAt(fan.Distance);
            var ahead = track.Difference(_distance, fan.Distance);
            var arrival = clock + MathF.Max(ahead, 0) / MathF.Max(speed, MinBladeSpeed);
            for (var blade = 0; blade < Fan.Blades; blade++)
            {
                if (IsInLane(fan.BladeAt(blade, arrival), frame))
                {
                    return true;
                }
            }
        }

        return _fields.IsBlockedInTube(_distance, lane, FieldMargin, PillarSeconds, speed, clock);

        bool IsInLane(in Obstacle obstacle, in TrackFrame frame)
        {
            var ahead = track.Difference(_distance, obstacle.Distance);
            var room = MathF.Abs(frame.Across(obstacle.Lateral, lane)) - obstacle.Width / 2;
            return ahead > -ObstacleClearance - obstacle.Length / 2
                && ahead < MathF.Max(speed, MinBladeSpeed) * PillarSeconds
                && room < PillarMargin;
        }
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

        foreach (var field in track.ElectricFields)
        {
            if (
                field.IsJumpable
                && IsWithin(
                    glider,
                    field.Distance - ObstacleClearance,
                    takeoffDistance,
                    chargeDistance
                )
            )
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
