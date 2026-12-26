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

    // turning ability relative to normal steering; a slide would allow 2
    private const float SlideCornering = 1.3f;
    private const float SlideThreshold = 0.75f;
    private const float TakeoffSeconds = 0.22f;
    private const float ObstacleClearance = 4; // half the glider's length, and a little more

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
        var target = track
            .FrameAt(_distance + ReactionDistance + speed * LookaheadSeconds)
            .Position;
        var direction = Vector3.Normalize(target - glider.Position);
        var steer = Math.Clamp(Vector3.Dot(direction, glider.Right) * SteerGain, -1, 1);
        var limit = SpeedLimit(_distance, speed);
        var pads = glider.IsAirborne
            ? glider.Velocity.Y < 0 && IsOverGap(glider)
            : ShouldCharge(glider, speed);
        var slide =
            pads || glider.IsAirborne ? 0 : SlideInto(_distance + speed * LookaheadSeconds, speed);
        return new GliderInput(
            steer,
            Throttle: speed < limit ? 1 : 0,
            Brake: speed > limit * 1.03f ? 1 : 0,
            LeftTrigger: pads || slide < 0,
            RightTrigger: pads || slide > 0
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
            if (IsWithin(glider, edge, takeoffDistance, chargeDistance))
            {
                return true;
            }
        }

        foreach (var gap in track.Gaps)
        {
            if (IsWithin(glider, gap.Start, takeoffDistance * 0.5f, chargeDistance))
            {
                return true;
            }
        }

        return false;
    }

    private bool IsWithin(Glider glider, float place, float nearest, float farthest)
    {
        var ahead = track.Difference(glider.Distance, place);
        return ahead > nearest && ahead < farthest;
    }

    private bool IsOverGap(Glider glider) => !track.TryFindBelow(glider.Position, out _);
}
