using System.Numerics;
using GBlitz.Simulation.Gliders;
using GBlitz.Simulation.Races;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Simulation.Tests.Tracks;

public sealed class GlorysAscentTests
{
    private const float Step = TimeTrial.StepSeconds;
    private const float FireMiddle = (GlorysAscent.ForkStart + GlorysAscent.ForkEnd) / 2;

    // as in GliderRoster
    private static readonly GliderStats Swan = new(8, 4, 3, 7, 4, 4);

    private static readonly Track Track = new(GlorysAscent.Layout);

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
        Assert.True(Track.FrameAt(GlorysAscent.DiveStart + 50).Forward.Y < -0.99f);
        Assert.InRange(Track.FrameAt(GlorysAscent.GroundEntry).Position.Y, -15, 15);
        Assert.InRange(Track.FrameAt(GlorysAscent.GroundExit).Position.Y, -15, 15);
        Assert.True(Track.FrameAt(GlorysAscent.GroundEntry).IsClosed);
        Assert.True(Track.FrameAt(GlorysAscent.GroundExit).IsClosed);
        Assert.True(Track.FrameAt(GlorysAscent.GroundExit + 100).Forward.Y > 0.99f);
        // the ramp
        Assert.InRange(Track.FrameAt(GlorysAscent.RampEdge - 5).Forward.Y, 0.25f, 0.35f);
    }

    [Fact]
    public void Loop_WindsAroundItself_AndIsHeld()
    {
        var tilts = Enumerable
            .Range((int)GlorysAscent.LoopStart, 1200)
            .Select(distance => Track.FrameAt(distance))
            .ToArray();

        // halfway, its surface is on the outside of the loop
        var right = tilts[0].Right;
        Assert.Contains(tilts, frame => Vector3.Dot(frame.Right, right) < -0.9f);
        Assert.True(Vector3.Dot(tilts[^1].Right, right) > 0.9f);
        Assert.Equal(Vector3.UnitY, Track.FrameAt(GlorysAscent.LoopStart - 60).GravityUp);
    }

    [Fact]
    public void Dive_WindsAroundItselfOnce_StraightDown_AndIsSteadyBeforeTheTube()
    {
        const float tubeBegins = GlorysAscent.GroundEntry - 260;
        const float step = 10;
        var turned = 0f;
        for (var at = GlorysAscent.DiveStart + 50; at < tubeBegins; at += step)
        {
            var (frame, next) = (Track.FrameAt(at), Track.FrameAt(at + step));
            Assert.True(frame.Forward.Y < -0.99f, $"not straight down at {at}");
            turned += MathF.Asin(Vector3.Dot(frame.Right, next.Up));
        }

        Assert.Equal(-MathF.Tau, turned, tolerance: 0.05f);
        var (before, after) = (Track.FrameAt(tubeBegins), Track.FrameAt(GlorysAscent.GroundEntry));
        Assert.True(Vector3.Dot(before.Up, after.Up) > 0.999f);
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
    [InlineData(GliderStat.Durability, 3, true)]
    [InlineData(GliderStat.Grip, 5, true)]
    public void EveryGlider_FinishesALap_WithoutFalling(GliderStat stat, float points, bool fire)
    {
        Assert.True(GliderStats.Balanced.TryShift(stat, points, out var stats));
        var tuning = stats.ToTuning();
        var race = new TimeTrial(Track, tuning, laps: 1);
        var pilot = new Autopilot(Track, tuning) { TakesShortcuts = fire };
        var tookFire = false;

        for (var i = 0; i < 150 * TimeTrial.StepRate && race.Phase < RacePhase.Finished; i++)
        {
            race.Step(pilot.Decide(race.Glider));
            tookFire |= race.Glider.Hull.IsBurning;
        }

        Assert.Equal((RacePhase.Finished, 0), (race.Phase, race.Glider.Falls));
        Assert.Equal(fire, tookFire);
    }

    [Fact]
    public void Fire_IsFaster_ButCostsHealth_AndTheSwanLessThanOthers()
    {
        var (longTime, longLoss) = PassTheFork(GliderStats.Balanced, fire: false);
        var (fireTime, fireLoss) = PassTheFork(GliderStats.Balanced, fire: true);
        var (_, swanLoss) = PassTheFork(Swan, fire: true);

        Assert.InRange(longTime - fireTime, 1.5f, 3.5f);
        Assert.Equal(0, longLoss, tolerance: 0.05f);
        Assert.InRange(fireLoss, 0.3f, 0.5f);
        Assert.InRange(swanLoss, 0.15f, 0.33f);
    }

    [Fact]
    public void Fire_IsSurvived_EvenByTheMostFragileGlider()
    {
        var (_, loss) = PassTheFork(GliderStats.Balanced with { Durability = 0 }, fire: true);

        Assert.InRange(loss, 0.5f, 0.8f);
    }

    [Fact]
    public void Fire_IsSlightlyTooLong_ToFlyOverIt()
    {
        // the best glider in the air, with a full charge right before the edge, hovering all the way
        var tuning = (GliderStats.Balanced with { Aerodynamics = 10 }).ToTuning();
        var fire = Assert.Single(Track.Layout.HazardStrips);
        var glider = new Glider(Track, tuning, GlorysAscent.ForkStart - 500);
        var pilot = new Autopilot(Track, tuning) { TakesShortcuts = true };
        var (hasJumped, burning, driving) = (false, 0f, 0f);
        while (Track.Difference(glider.Distance, GlorysAscent.ForkEnd - 50) > 0)
        {
            var untilFire = Track.Difference(glider.Distance, fire.Start);
            var charges = untilFire is > 12 and < 180 && glider.Road == 1;
            hasJumped |= glider.IsAirborne;
            var pads = charges || glider.IsAirborne;
            glider.Step(
                pilot.Decide(glider) with
                {
                    LeftTrigger = pads,
                    RightTrigger = pads,
                },
                Step
            );
            burning += glider.Hull.IsBurning ? Step : 0;
            driving += Track.IsOnHazard(Track.Locate(glider.Position, glider.Distance, glider.Road))
                ? Step
                : 0;
        }

        Assert.True(hasJumped);
        Assert.Equal(0, glider.Falls);
        Assert.InRange(burning, 0.1f, driving / 2);
    }

    [Theory]
    [InlineData(-8, 0)]
    [InlineData(12, 1)]
    public void Fork_LeadsToTheRoadOnThatSide(float lateral, int road)
    {
        // straight ahead, on either side of the wide stretch before it
        var glider = new Glider(Track, new GliderTuning(), GlorysAscent.ForkStart - 20, lateral);
        var pilot = new Autopilot(Track, new GliderTuning()) { TakesShortcuts = road == 1 };
        for (var i = 0; i < 10 * TimeTrial.StepRate && Progress(glider) < 0.5f; i++)
        {
            glider.Step(pilot.Decide(glider), Step);
        }

        Assert.Equal(road, glider.Road);
        Assert.Equal(0, glider.Falls);
    }

    [Fact]
    public void Progress_NeverJumps_WhenAGliderChangesRoads()
    {
        var glider = new Glider(Track, new GliderTuning(), GlorysAscent.ForkStart - 300);
        var pilot = new Autopilot(Track, new GliderTuning()) { TakesShortcuts = true };
        var (roads, travelled) = (new List<int> { 0 }, 0f);
        while (Track.Difference(glider.Distance, GlorysAscent.ForkEnd + 100) > 0)
        {
            var before = glider.Distance;
            glider.Step(pilot.Decide(glider), Step);
            var progress = Track.Difference(before, glider.Distance);
            Assert.InRange(progress, -80, 80);
            travelled += progress;
            if (glider.Road != roads[^1])
            {
                roads.Add(glider.Road);
            }
        }

        Assert.Equal([0, 1, 0], roads);
        Assert.Equal(GlorysAscent.ForkEnd - GlorysAscent.ForkStart + 400, travelled, tolerance: 5);
    }

    [Fact]
    public void FallFromTheShortcut_LeadsBackToTheFork()
    {
        var tuning = new GliderTuning();
        var glider = new Glider(Track, tuning, GlorysAscent.ForkStart - 100, lateral: 11);
        var pilot = new Autopilot(Track, tuning) { TakesShortcuts = true };
        while (glider.Distance < FireMiddle - 200)
        {
            glider.Step(pilot.Decide(glider), Step);
        }

        for (var i = 0; i < 10 * TimeTrial.StepRate && !glider.Teleport.HasMoved; i++)
        {
            var charges = i < 80;
            glider.Step(
                new GliderInput(
                    Steer: charges ? 0 : 1,
                    Throttle: 1,
                    LeftTrigger: charges,
                    RightTrigger: charges
                ),
                Step
            );
        }

        Assert.Equal((1, 0), (glider.Falls, glider.Road));
        Assert.Equal(GlorysAscent.ForkStart, glider.Distance, tolerance: 1);
    }

    [Fact]
    public void Pillars_StandInTheTube_AndLeaveRoomForTwoGliders()
    {
        Assert.NotEmpty(Track.Layout.Obstacles);
        foreach (var row in Track.Layout.Obstacles.GroupBy(pillar => pillar.Distance))
        {
            var frame = Track.FrameAt(row.Key);
            var pillars = row.ToArray();

            Assert.True(frame.IsClosed);
            var between = MathF.Abs(frame.Across(pillars[0].Lateral, pillars[1].Lateral));
            Assert.True(between - pillars[0].Width > 10);
        }
    }

    [Theory]
    [InlineData(700)] // at full speed
    [InlineData(140)] // put back after a fall, from a standstill
    public void Flight_WorksWithoutRingsAndHoverBoosters_EvenForSlowStarters(float runUp)
    {
        var tuning = (GliderStats.Balanced with { Acceleration = 0, Aerodynamics = 0 }).ToTuning();
        var track = new Track(GlorysAscent.Layout with { BoosterRings = [] });

        var (glider, _) = FlyFrom(track, tuning, runUp, hover: false);

        Assert.Equal(0, glider.Falls);
        Assert.InRange(track.Difference(GlorysAscent.RampEdge, glider.Distance), 480, 1250);
    }

    [Fact]
    public void Swan_CatchesEveryRing()
    {
        var (glider, rings) = FlyFrom(Track, Swan.ToTuning(), runUp: 700, hover: true);

        Assert.Equal(Track.Rings.Length, rings);
        Assert.Equal(0, glider.Falls);
    }

    [Fact]
    public void ClumsyGlider_MissesARing_AndLandsAnyway()
    {
        var tuning = (GliderStats.Balanced with { Aerodynamics = 0 }).ToTuning();

        var (glider, rings) = FlyFrom(Track, tuning, runUp: 700, hover: true);

        Assert.InRange(rings, 1, Track.Rings.Length - 1);
        Assert.Equal(0, glider.Falls);
    }

    [Fact]
    public void Ring_OnlyCounts_InRacingDirection_AndInside()
    {
        var ring = Track.Rings[0];
        var (before, after) = (ring.Center - ring.Forward, ring.Center + ring.Forward);
        var aside = ring.Up * (ring.Radius + 1);

        Assert.True(Track.PassesRing(before, after));
        Assert.False(Track.PassesRing(after, before));
        Assert.False(Track.PassesRing(before + aside, after + aside));
        Assert.False(Track.PassesRing(before, before));
    }

    private static float Progress(Glider glider) =>
        (glider.Distance - GlorysAscent.ForkStart)
        / (GlorysAscent.ForkEnd - GlorysAscent.ForkStart);

    /// <summary>Time and health that it takes to get past the fork, starting well before it.</summary>
    private static (float Seconds, float Loss) PassTheFork(GliderStats stats, bool fire)
    {
        var tuning = stats.ToTuning();
        var glider = new Glider(Track, tuning, GlorysAscent.ForkStart - 900);
        var pilot = new Autopilot(Track, tuning) { TakesShortcuts = fire };
        var (seconds, health) = (0f, 1f);
        while (Track.Difference(glider.Distance, GlorysAscent.ForkEnd + 100) > 0)
        {
            glider.Step(pilot.Decide(glider), Step);
            if (Track.Difference(glider.Distance, GlorysAscent.ForkStart - 100) > 0)
            {
                health = glider.Hull.Health;
            }
            else
            {
                seconds += Step;
            }
        }

        return (seconds, health - glider.Hull.Health);
    }

    /// <summary>Lets the autopilot take the ramp, until the glider lands or falls. Counts the rings on its way.</summary>
    private static (Glider Glider, int Rings) FlyFrom(
        Track track,
        GliderTuning tuning,
        float runUp,
        bool hover
    )
    {
        var glider = new Glider(track, tuning, GlorysAscent.RampEdge - runUp);
        var pilot = new Autopilot(track, tuning);
        var (rings, flown) = (0, false);
        for (var i = 0; i < 30 * TimeTrial.StepRate && glider.Falls == 0; i++)
        {
            var input = pilot.Decide(glider);
            var boosts = glider.PadBoost.Uses;
            glider.Step(
                hover ? input : input with { LeftTrigger = false, RightTrigger = false },
                Step
            );
            // small hops on the way up the ramp don't count
            if (glider.IsAirborne && track.Difference(GlorysAscent.RampEdge, glider.Distance) > -30)
            {
                flown = true;
                rings += glider.PadBoost.Uses - boosts;
            }
            else if (flown)
            {
                break;
            }
        }

        return (glider, rings);
    }
}
