using GBlitz.Simulation.Tracks;

namespace GBlitz.Simulation.Gliders;

/// <summary>
/// The part of an <see cref="Autopilot"/> that gets it past electric fields, and around magnetic strips where there is room.
/// </summary>
/// <param name="track">The track.</param>
/// <param name="tuning">What the glider is capable of.</param>
internal sealed class FieldSense(Track track, GliderTuning tuning)
{
    private const float Seconds = 2.6f; // looks this far ahead
    private const float MinSpeed = 25; // for how soon it gets there, when it is slow
    private const float Passed = 4; // half the glider's length, and a little more
    private const float Margin = 3; // half the glider's width, and a little more
    private const float Comfort = 1.5f; // more room than that, if it costs no big detour
    private const float ComfortCost = 2; // per metre that is missing
    private const float DriftSeconds = 0.3f; // how far it stays behind a lane that moves
    private const float Doubt = 0.15f; // seconds that it may arrive sooner or later than it thinks
    private const float LaneStep = 0.5f;
    private const float RoofHeight = 2; // a field that begins above this is no obstacle on the ground
    private const float WaitingDistance = 420; // from here on, it slows down for a field that will be on
    private const float SlowestApproach = 20; // m/s: it never quite stops
    private const float NearestCost = 100;
    private const float LaterCost = 10; // for those behind the next one
    private const float MagnetCost = 6; // less than a shock, but worth a detour of a few metres
    private const float MagnetMargin = 1.5f; // metres beside them: on their very edge, the slightest drift is too much
    private const float MagnetSeconds = 2.2f; // how early it looks for a way past them: a lane can be on the other side
    private const float Group = 25; // metres: fields this close to each other matter equally

    /// <summary>The best lane on the ground.</summary>
    /// <param name="distance">Where the glider is.</param>
    /// <param name="lateral">Its lane.</param>
    /// <param name="speed">Its speed.</param>
    /// <param name="clock">The race time.</param>
    /// <returns>The lane, or null if there is nothing to care about.</returns>
    public float? LaneAt(float distance, float lateral, float speed, float clock)
    {
        var pace = MathF.Max(speed, MinSpeed);
        var next = float.MaxValue;
        foreach (var field in track.ElectricFields)
        {
            var ahead = track.Difference(distance, field.Distance);
            if (IsInTheWay(field) && ahead > -Passed && ahead < next)
            {
                next = ahead;
            }
        }

        var isMagnetAhead = false;
        foreach (var strip in track.MagneticStrips)
        {
            isMagnetAhead |= IsAhead(strip, distance, pace);
        }

        if (next > pace * Seconds && !isMagnetAhead)
        {
            return null;
        }

        var reach = track.FrameAt(distance).HalfWidth - Margin;
        var (best, bestCost) = (0f, float.MaxValue);
        for (var lane = -reach; lane <= reach; lane += LaneStep)
        {
            var cost = 0.3f * MathF.Abs(lane - lateral) + 0.1f * MathF.Abs(lane);
            foreach (var field in track.ElectricFields)
            {
                var ahead = track.Difference(distance, field.Distance);
                if (!IsInTheWay(field) || ahead <= -Passed || ahead > pace * Seconds)
                {
                    continue;
                }

                if (MayBeLit(field, clock + ahead / pace))
                {
                    cost += CostOf(
                        MathF.Abs(field.Lateral - lane) - field.Width / 2,
                        isNext: ahead <= next + Group
                    );
                }
            }

            foreach (var strip in track.MagneticStrips)
            {
                if (
                    IsAhead(strip, distance, pace)
                    && MathF.Abs(strip.Lateral - lane) < strip.Width / 2 + MagnetMargin
                )
                {
                    cost += MagnetCost;
                }
            }

            if (cost < bestCost)
            {
                (best, bestCost) = (lane, cost);
            }
        }

        return best;
    }

    /// <summary>
    /// How fast it may be to arrive at the next field across the whole track while that is off. Those low enough to jump
    /// over don't matter.
    /// </summary>
    /// <param name="distance">Where the glider is.</param>
    /// <param name="speed">Its speed.</param>
    /// <param name="clock">The race time.</param>
    /// <returns>The speed; infinity if there is no need to slow down.</returns>
    public float SpeedLimit(float distance, float speed, float clock)
    {
        // only for the nearest: how fast it gets to the ones behind that depends on when it gets through
        var (limit, nearest) = (float.PositiveInfinity, WaitingDistance);
        foreach (var field in track.ElectricFields)
        {
            var ahead = track.Difference(distance, field.Distance) - Passed;
            if (
                field.IsJumpable
                || field.Bottom > RoofHeight
                || field.Period <= 0
                || field.Width < track.Layout.HalfWidth * 2 - 1
                || ahead < 0
                || ahead > nearest
            )
            {
                continue;
            }

            (limit, nearest) = (float.PositiveInfinity, ahead);
            var arrival = clock + SecondsAtFullThrottle(ahead, speed);
            if (MayBeLit(field, arrival))
            {
                // it is on in the middle of that doubt, or about to come on, or just gone out
                var comesOn = field.IsLitAt(arrival) ? arrival : arrival + Doubt;
                var dark = comesOn + field.SecondsUntilDark(comesOn) + Doubt;
                limit = MathF.Max(ahead / (dark - clock), SlowestApproach);
            }
        }

        return limit;
    }

    /// <summary>Whether a field will be in a lane of a closed tube when the glider gets there.</summary>
    /// <param name="distance">Where the glider is.</param>
    /// <param name="lane">The lane.</param>
    /// <param name="margin">How far away from it a field has to be.</param>
    /// <param name="seconds">How far to look ahead.</param>
    /// <param name="speed">The glider's speed.</param>
    /// <param name="clock">The race time.</param>
    public bool IsBlockedInTube(
        float distance,
        float lane,
        float margin,
        float seconds,
        float speed,
        float clock
    )
    {
        var pace = MathF.Max(speed, MinSpeed);
        foreach (var field in track.ElectricFields)
        {
            var ahead = track.Difference(distance, field.Distance);
            if (ahead <= -Passed || ahead > pace * seconds)
            {
                continue;
            }

            // from further away, the tube may still be open, and its frame doesn't know that lanes meet at the top
            var frame = track.FrameAt(field.Distance);
            var place = field.LateralAt(clock + MathF.Max(ahead, 0) / pace);
            var room = margin + MathF.Abs(field.Drift) * DriftSeconds;
            if (MathF.Abs(frame.Across(place, lane)) - field.Width / 2 < room)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// How long a distance takes from here on without holding back. Going by the current speed instead, a glider that has
    /// waited would never dare to go.
    /// </summary>
    private float SecondsAtFullThrottle(float distance, float speed)
    {
        const float share = 0.8f; // of its acceleration from standstill, until it is nearly at full speed
        var thrust = tuning.Acceleration * share;
        var end = MathF.Min(
            MathF.Sqrt(speed * speed + 2 * thrust * distance),
            MathF.Max(speed, tuning.TopSpeed)
        );
        var gaining = (end * end - speed * speed) / (2 * thrust);
        return (end - speed) / thrust + (distance - gaining) / end;
    }

    /// <summary>How bad it is to pass something at this distance to its side.</summary>
    private static float CostOf(float room, bool isNext)
    {
        if (room < Margin)
        {
            return isNext ? NearestCost : LaterCost;
        }

        return isNext ? MathF.Max(0, Margin + Comfort - room) * ComfortCost : 0;
    }

    private static bool IsInTheWay(in ElectricField field) =>
        !field.IsJumpable && field.Bottom < RoofHeight;

    private static bool MayBeLit(in ElectricField field, float time) =>
        field.IsLitAt(time - Doubt) || field.IsLitAt(time) || field.IsLitAt(time + Doubt);

    /// <summary>Strips that leave no room beside them aren't worth steering for: the best way is straight across.</summary>
    private bool IsAhead(in MagneticStrip strip, float distance, float pace)
    {
        var ahead = track.Difference(distance, strip.Start);
        return strip.Road == 0
            && strip.Width < track.Layout.HalfWidth * 2 - 1
            && ahead < pace * MagnetSeconds
            && ahead > -strip.Length;
    }
}
