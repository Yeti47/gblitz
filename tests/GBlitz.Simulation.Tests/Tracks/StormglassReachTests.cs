using System.Numerics;
using GBlitz.Simulation.Gliders;
using GBlitz.Simulation.Races;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Simulation.Tests.Tracks;

public sealed class StormglassReachTests
{
    // as in GliderRoster
    private static readonly GliderStats Eagle = GliderStats.Balanced;
    private static readonly GliderStats Kestrel = new(4, 6, 8, 2, 7, 3);

    private static readonly Track Track = new(StormglassReach.Layout);

    [Fact]
    public void Frames_AreWithoutKinks_AlsoAtTheStartLine()
    {
        for (var distance = 0f; distance < Track.Length; distance += 1.3f)
        {
            var frame = Track.FrameAt(distance);
            var next = Track.FrameAt(distance + 1.3f);

            Assert.True(Vector3.Dot(frame.Up, next.Up) > 0.998f, $"kink at {distance}");
            Assert.True(Vector3.Dot(frame.Forward, next.Forward) > 0.998f, $"kink at {distance}");
        }
    }

    [Fact]
    public void Landmarks_AreWhereTheLayoutSaysTheyAre()
    {
        Assert.InRange(Track.FrameAt(StormglassReach.RidgeStart).Position.Y, 65, 80);
        Assert.InRange(Track.FrameAt(StormglassReach.StrikeEnd).Position.Y, 65, 80);
        var middle = (StormglassReach.TunnelStart + StormglassReach.TunnelEnd) / 2;
        Assert.True(
            Track.FrameAt(middle).Position.Y + 2 * StormglassReach.TunnelRadius < -10,
            "the tunnel has to fit below the lake"
        );
        // out on the water, all the way home, as level as the lake
        for (var at = StormglassReach.TunnelEnd; at < Track.Length; at += 50)
        {
            Assert.InRange(
                Track.FrameAt(at).Position.Y - StormglassReach.LakeLevel,
                Track.Thickness,
                2.5f
            );
        }
    }

    [Fact]
    public void Coil_HoldsGlidersOnItsInside_AndTheLoopDivesThroughItsMiddle()
    {
        const float settled = 40; // metres, until the road lies fully against the coil
        var start = Track.FrameAt(StormglassReach.CoilStart + settled);
        var axis = start.Position + Level(start.Up) * StormglassReach.CoilRadius;
        for (
            var at = StormglassReach.CoilStart + settled;
            at < StormglassReach.CoilEnd - settled;
            at += 20
        )
        {
            var frame = Track.FrameAt(at);
            var toAxis = Level(axis - frame.Position);
            Assert.True(Vector3.Dot(frame.Up, Vector3.Normalize(toAxis)) > 0.97f, $"at {at}");
            Assert.InRange(toAxis.Length(), 105, 115);
        }

        var dive = Enumerable
            .Range((int)StormglassReach.CoilEnd, 800)
            .Select(at => Track.FrameAt(at))
            .Where(frame => frame.Forward.Y < -0.995f)
            .ToArray();
        Assert.NotEmpty(dive);
        Assert.All(dive, frame => Assert.InRange(Level(axis - frame.Position).Length(), 0, 10));

        static Vector3 Level(Vector3 way) => way with { Y = 0 };
    }

    [Fact]
    public void MagneticStrips_InTheCoil_LeaveAWayForTwoGliders()
    {
        const float room = 10;
        var strips = Track
            .Layout.MagneticStrips.Where(strip =>
                strip.Start > StormglassReach.CoilStart && strip.Start < StormglassReach.CoilEnd
            )
            .ToArray();

        Assert.NotEmpty(strips);
        foreach (var strip in strips)
        {
            var half = Track.FrameAt(strip.Start).HalfWidth;
            var left = strip.Lateral - strip.Width / 2 + half;
            var right = half - strip.Lateral - strip.Width / 2;
            Assert.True(MathF.Max(left, right) >= room, $"at {strip.Start}");
        }
    }

    [Fact]
    public void Ridge_CostsNeitherHealthNorTime_EvenIfItsFieldsNeverGoOut()
    {
        const float end = StormglassReach.StrikeStart;
        var lit = StormglassReach
            .Layout.ElectricFields.Where(field =>
                field.Distance > StormglassReach.RidgeStart && field.Distance < end
            )
            .Select(field => field with { Period = 0 })
            .ToArray();
        Assert.Equal(3, lit.Length);
        foreach (var stats in (GliderStats[])[Eagle, Kestrel])
        {
            var free = Cross([], stats);
            var blocked = Cross(lit, stats);

            Assert.Equal(0, blocked.Impacts);
            Assert.True(blocked.Seconds < free.Seconds + 0.2f, $"{blocked} instead of {free}");
        }

        static (int Impacts, float Seconds) Cross(ElectricField[] fields, GliderStats stats)
        {
            var track = new Track(StormglassReach.Layout with { ElectricFields = fields });
            var tuning = stats.ToTuning();
            // far enough away to be fast before the bend, like in a race
            var glider = new Glider(track, tuning, StormglassReach.RidgeStart - 900);
            var pilot = new Autopilot(track, tuning);
            while (glider.Distance < end)
            {
                glider.Step(pilot.Decide(glider), TimeTrial.StepSeconds);
            }

            return (glider.ImpactCount, glider.Clock);
        }
    }

    [Fact]
    public void MagneticFields_AmongTheGates_LeaveOneSlimLane()
    {
        const float gliderWidth = 4.4f;
        var fields = Track
            .Layout.MagneticStrips.Where(strip =>
                strip.Start >= StormglassReach.GateStart && strip.Start < StormglassReach.ForkStart
            )
            .GroupBy(strip => strip.Start)
            .ToArray();

        Assert.Equal(2, fields.Length);
        foreach (var field in fields)
        {
            var halves = field.OrderBy(strip => strip.Lateral).ToArray();
            Assert.Equal(2, halves.Length);
            var lane =
                halves[1].Lateral - halves[1].Width / 2 - (halves[0].Lateral + halves[0].Width / 2);
            Assert.InRange(lane, gliderWidth, gliderWidth + 1);
            Assert.Equal(-13, halves[0].Lateral - halves[0].Width / 2, tolerance: 0.01f);
            Assert.Equal(13, halves[1].Lateral + halves[1].Width / 2, tolerance: 0.01f);
        }
    }

    [Fact]
    public void MagneticFields_AmongTheGates_CanBeAvoidedByDrivingWell()
    {
        var tuning = new GliderTuning();
        var glider = new Glider(Track, tuning, StormglassReach.GateStart - 300);
        var pilot = new Autopilot(Track, tuning);
        var strongest = 0f;
        while (glider.Distance < StormglassReach.GateStart + 1250)
        {
            glider.Step(pilot.Decide(glider), TimeTrial.StepSeconds);
            strongest = MathF.Max(strongest, glider.Magnetism);
        }

        Assert.Equal(0, strongest);
    }

    [Fact]
    public void BendsAfterTheLoop_AreWide()
    {
        const float tightest = 180; // metres: with half of that, not even the Kestrel got around the corners
        for (var at = StormglassReach.LoopEnd; at < StormglassReach.GateStart; at += 5)
        {
            var radius = 1 / MathF.Max(MathF.Abs(Track.FrameAt(at).Curvature), 1e-6f);
            Assert.True(radius > tightest, $"{radius:F0} m at {at}");
        }
    }

    [Fact]
    public void Tunnel_IsClosed_WhereverItIsBelowTheWater()
    {
        for (var at = StormglassReach.TunnelStart; at < StormglassReach.TunnelEnd; at += 5)
        {
            var frame = Track.FrameAt(at);
            Assert.True(frame.IsClosed || frame.Position.Y > StormglassReach.LakeLevel, $"at {at}");
        }
    }

    [Fact]
    public void SeparateParts_KeepTheirDistance()
    {
        const float clearance = 50;
        for (var a = 0f; a < Track.Length; a += 12)
        {
            for (var b = a + 200; b < Track.Length; b += 12)
            {
                var distance = Vector3.Distance(
                    Track.FrameAt(a).Position,
                    Track.FrameAt(b).Position
                );
                Assert.True(
                    distance > clearance || MathF.Abs(Track.Difference(a, b)) < 200,
                    $"{distance:F0} m between {a} and {b}"
                );
            }
        }
    }

    [Fact]
    public void Fields_LeaveAWay_ForTwoGliders()
    {
        const float room = 10;
        foreach (var row in Track.Layout.ElectricFields.GroupBy(field => field.Distance))
        {
            var frame = Track.FrameAt(row.Key);
            // over it, or below it. That it goes off at times is no way: gliders can't choose when they arrive
            if (row.All(field => field.IsJumpable || field.Bottom >= 3))
            {
                continue;
            }

            var width = 2 * frame.HalfWidth;
            var closed = row.Sum(field => field.Width);
            var ways = frame.IsClosed ? row.Count() : 1;
            Assert.True((width - closed) / ways > room, $"at {row.Key}");
        }
    }

    [Theory]
    [InlineData(GliderStat.Durability, 0, false)]
    [InlineData(GliderStat.MaxSpeed, -5, false)]
    [InlineData(GliderStat.MaxSpeed, 5, false)]
    [InlineData(GliderStat.Turbo, 5, false)]
    [InlineData(GliderStat.Aerodynamics, -5, false)]
    [InlineData(GliderStat.Aerodynamics, 5, false)]
    [InlineData(GliderStat.Acceleration, -5, false)]
    [InlineData(GliderStat.Acceleration, 5, false)]
    [InlineData(GliderStat.Grip, -5, false)]
    [InlineData(GliderStat.Grip, 5, false)]
    [InlineData(GliderStat.Durability, 0, true)]
    [InlineData(GliderStat.Acceleration, 5, true)]
    public void EveryGlider_FinishesALap_WithoutFalling(GliderStat stat, float points, bool cut)
    {
        Assert.True(GliderStats.Balanced.TryShift(stat, points, out var stats));
        var tuning = stats.ToTuning();
        var race = new TimeTrial(Track, tuning, laps: 1);
        var pilot = new Autopilot(Track, tuning) { TakesShortcuts = cut };
        var tookShortcut = false;

        for (var i = 0; i < 150 * TimeTrial.StepRate && race.Phase < RacePhase.Finished; i++)
        {
            race.Step(pilot.Decide(race.Glider));
            tookShortcut |= race.Glider.Road != 0;
        }

        Assert.Equal((RacePhase.Finished, 0), (race.Phase, race.Glider.Falls));
        Assert.Equal(cut, tookShortcut);
    }

    [Fact]
    public void RechargeStrip_AfterTheRidge_CanBeReachedOutOfTheCorner()
    {
        const float cornerEnd = StormglassReach.StrikeEnd + 150;
        const float reaction = 0.3f; // seconds, before the driver heads for the strip
        var strip = Track.Layout.RechargeStrips.Single(strip =>
            strip.Start > StormglassReach.StrikeEnd && strip.Start < StormglassReach.TunnelStart
        );
        var tuning = Kestrel.ToTuning();
        var pilot = new Autopilot(Track, tuning);
        var glider = new Glider(Track, tuning, StormglassReach.StrikeStart);
        var (sinceCorner, onStrip) = (0f, 0f);
        var before = 0f;
        while (Track.Difference(glider.Distance, strip.Start + strip.Length) > 0)
        {
            var input = pilot.Decide(glider);
            var lateral = Track.Locate(glider.Position, glider.Distance).Lateral;
            var drift = (lateral - before) / TimeTrial.StepSeconds;
            before = lateral;
            if (glider.Distance > cornerEnd)
            {
                sinceCorner += TimeTrial.StepSeconds;
            }

            if (sinceCorner > reaction)
            {
                var steer = (strip.Lateral - lateral) * 0.06f - drift * 0.05f;
                input = input with { Steer = Math.Clamp(steer, -1, 1) };
            }

            glider.Step(input, TimeTrial.StepSeconds);
            var place = Track.Locate(glider.Position, glider.Distance);
            if (!glider.IsAirborne && Track.IsOnRechargeStrip(place))
            {
                onStrip += TimeTrial.StepSeconds;
            }
        }

        Assert.True(onStrip > 0.8f, $"only {onStrip:F2} s");
    }

    [Fact]
    public void Lodestone_IsAShortcut_ForThoseWhoAccelerateWell()
    {
        var slow = GliderStats.Balanced with { Acceleration = 2.5f };

        Assert.True(PassTheFork(Kestrel, cut: false) - PassTheFork(Kestrel, cut: true) > 0.2f);
        Assert.InRange(PassTheFork(Eagle, cut: false) - PassTheFork(Eagle, cut: true), -0.4f, 0.4f);
        Assert.True(PassTheFork(slow, cut: true) > PassTheFork(slow, cut: false));
    }

    /// <summary>Seconds from before the fork until well behind it, where everyone is fast again.</summary>
    private static float PassTheFork(GliderStats stats, bool cut)
    {
        var tuning = stats.ToTuning();
        var glider = new Glider(Track, tuning, StormglassReach.ForkStart - 330);
        var pilot = new Autopilot(Track, tuning) { TakesShortcuts = cut };
        var seconds = 0f;
        while (Track.Difference(glider.Distance, StormglassReach.ForkEnd + 220) > 0)
        {
            glider.Step(pilot.Decide(glider), TimeTrial.StepSeconds);
            seconds += TimeTrial.StepSeconds;
        }

        return seconds;
    }
}
