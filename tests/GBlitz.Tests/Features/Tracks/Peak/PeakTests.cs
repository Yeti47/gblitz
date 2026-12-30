using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Features.Tracks;
using GBlitz.Features.Tracks.Peak;
using GBlitz.Simulation.Gliders;
using GBlitz.Simulation.Races;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Tests.Features.Tracks.Peak;

public sealed class PeakTests
{
    private const float Hairpin = 2950; // its tip, in metres from the start line
    private const float LowestFlight = 2.5f; // closer to the ground, and a glider is lost

    private static readonly Track Track = new(BlizzardPeak.Layout);
    private static readonly PeakField Field = new(Track);
    private static readonly PeakGround Ground = new(Field);

    // generating it takes a moment, so all tests share it
    private static readonly MeshData[] Meshes = [.. new PeakWorld(Track).Build()];

    [Fact]
    public void Ground_StaysBelowTheTrack()
    {
        var failures = new List<string>();
        for (var distance = 0f; distance < Track.Length; distance += 4)
        {
            var frame = Track.FrameAt(distance);
            foreach (var side in (float[])[-1, -0.5f, 0, 0.5f, 1])
            {
                var room = Ground.ClearanceAt(frame.At(side * frame.HalfWidth).Position);
                if (frame.HasSurface && room < LowestFlight)
                {
                    failures.Add($"{distance} m, side {side}: {room:F1} m");
                }
            }
        }

        Assert.Empty(failures);
    }

    [Fact]
    public void Scenery_StaysOutOfTheWay()
    {
        const float height = 7;
        var frames = Enumerable
            .Range(0, (int)(Track.Length / 6))
            .Select(i => Track.FrameAt(i * 6))
            .ToArray();
        var grid = frames
            .SelectMany(frame =>
                from x in Enumerable.Range(-2, 5)
                from z in Enumerable.Range(-2, 5)
                let cell = CellOf(frame.Position)
                select (Cell: (cell.X + x, cell.Z + z), Frame: frame)
            )
            .ToLookup(entry => entry.Cell, entry => entry.Frame);
        var failures = new HashSet<string>();
        foreach (
            var mesh in Meshes.Where(mesh => mesh.Name is not ("Obstacles" or "Sky" or "Smoke"))
        )
        {
            foreach (var vertex in mesh.Vertices)
            {
                foreach (var frame in grid[CellOf(vertex.Position)])
                {
                    var offset = vertex.Position - frame.Position;
                    if (
                        MathF.Abs(Vector3.Dot(offset, frame.Forward)) < 3
                        && MathF.Abs(Vector3.Dot(offset, frame.Right)) < frame.HalfWidth
                        && Vector3.Dot(offset, frame.Up) is > 0 and < height
                    )
                    {
                        failures.Add($"{mesh.Name} at {vertex.Position:F0}");
                    }
                }
            }
        }

        Assert.Empty(failures);

        static (int X, int Z) CellOf(Vector3 place) =>
            ((int)MathF.Floor(place.X / 30), (int)MathF.Floor(place.Z / 30));
    }

    [Fact]
    public void Glacier_StandsBetweenTheHairpinAndTheFinishLine()
    {
        const float highestJump = 30; // above the track, more than any glider manages
        var failures = new List<string>();
        for (var from = Hairpin - 250; from <= Hairpin + 250; from += 25)
        {
            for (var to = -250f; to <= 350; to += 25)
            {
                var (start, end) = (
                    Track.FrameAt(from).Position + Vector3.UnitY * highestJump,
                    Track.FrameAt(Track.Wrap(to)).Position + Vector3.UnitY * highestJump
                );
                var isBlocked = Enumerable
                    .Range(0, 200)
                    .Any(i => Ground.ClearanceAt(Vector3.Lerp(start, end, i / 200f)) < 0);
                if (!isBlocked)
                {
                    failures.Add($"from {from} to {to}");
                }
            }
        }

        Assert.Empty(failures);
    }

    [Fact]
    public void Hairpin_LeavesRoomToSwingOutWide()
    {
        // Gliders that hover around the tip are carried out beyond the rail. They dissolve about 30 m before they would hit
        // something, so it takes far more room than they are wide.
        const float swing = 70;
        for (var distance = Hairpin - 150; distance <= Hairpin + 150; distance += 10)
        {
            var frame = Track.FrameAt(distance);
            var outward = Vector3.Normalize(-frame.Right with { Y = 0 }); // it is a bend to the right
            for (var aside = 0f; aside <= frame.HalfWidth + swing; aside += 5)
            {
                var room = Ground.ClearanceAt(frame.Position + outward * aside);
                Assert.True(room > 8, $"{distance} m, {aside} m aside: {room:F0} m");
            }
        }
    }

    [Theory]
    [InlineData(2125)]
    [InlineData(2140)]
    [InlineData(2155)]
    public void JumpFromTheBendBeforeTheHairpin_LandsInLineWithTheTrack(float from)
    {
        const float step = 1f / TimeTrial.StepRate;
        const float charge = 0.7f; // seconds
        var track = Track.WithGround(Ground);
        var tuning = GliderStats.Balanced.ToTuning();
        var glider = new Glider(track, tuning, from - 700);
        var pilot = new Autopilot(track, tuning);
        while (glider.Distance < from)
        {
            glider.Step(pilot.Decide(glider), step);
        }

        for (var time = 0f; time < charge; time += step)
        {
            var input = pilot.Decide(glider) with { LeftTrigger = true, RightTrigger = true };
            glider.Step(input with { Throttle = 1, Brake = 0 }, step);
        }

        var goal = Track.FrameAt(3700);
        glider.Step(new GliderInput(Throttle: 1), step);
        for (var time = 0f; glider.IsAirborne && !glider.Teleport.IsActive; time += step)
        {
            var way = goal.Position - glider.Position;
            var side = Vector3.Dot(Vector3.Normalize(way with { Y = 0 }), glider.Right);
            var hovers = time > 0.2f;
            glider.Step(
                new GliderInput(Math.Clamp(side * 4, -1, 1), 1, 0, hovers, hovers, 0.3f),
                step
            );
        }

        Assert.False(glider.Teleport.IsActive);
        Assert.InRange(glider.Distance, 3300, 4000);
        var heading = Vector3.Normalize(glider.Velocity with { Y = 0 });
        var along = Vector3.Normalize(Track.FrameAt(glider.Distance).Forward with { Y = 0 });
        Assert.True(Vector3.Dot(heading, along) > 0.8f, "lands across the track");

        var health = glider.Hull.Health;
        for (var time = 0f; time < 2; time += step)
        {
            glider.Step(pilot.Decide(glider), step);
        }

        Assert.Equal(health, glider.Hull.Health); // no rail in the way
    }

    [Theory]
    [InlineData(2450)]
    [InlineData(2500)]
    [InlineData(2550)] // later than that, it was never more than luck
    public void Hairpin_CanBeCutByHovering(float from)
    {
        const float step = 1f / TimeTrial.StepRate;
        const float charge = 0.7f; // seconds
        var track = Track.WithGround(Ground);
        var tuning = GliderStats.Balanced.ToTuning();
        var landings = 0;
        foreach (var goal in (float[])[3050, 3150, 3250])
        {
            foreach (var brake in (float[])[0, 0.3f, 0.6f])
            {
                var glider = new Glider(track, tuning, from - 600);
                var pilot = new Autopilot(track, tuning);
                while (glider.Distance < from)
                {
                    glider.Step(pilot.Decide(glider), step);
                }

                for (var time = 0f; time < brake + charge; time += step)
                {
                    var isCharging = time > brake;
                    var input = pilot.Decide(glider) with
                    {
                        LeftTrigger = isCharging,
                        RightTrigger = isCharging,
                        Brake = isCharging ? 0 : 1,
                    };
                    glider.Step(input, step);
                }

                var target = Track.FrameAt(goal).Position;
                glider.Step(new GliderInput(Throttle: 1), step);
                for (var time = 0f; glider.IsAirborne && !glider.Teleport.IsActive; time += step)
                {
                    var way = target - glider.Position;
                    var side = Vector3.Dot(Vector3.Normalize(way with { Y = 0 }), glider.Right);
                    var steer = Vector3.Dot(way, glider.Forward) < 0 ? 1 : side * 4;
                    var hovers = time > 0.2f;
                    glider.Step(
                        new GliderInput(Math.Clamp(steer, -1, 1), 0.7f, 0, hovers, hovers, 0.6f),
                        step
                    );
                }

                landings += !glider.Teleport.IsActive && glider.Distance > Hairpin + 50 ? 1 : 0;
            }
        }

        Assert.True(landings >= 2, $"{landings} of 9 attempts land behind the hairpin");
    }

    [Fact]
    public void Obstacles_FillTheBoxesThatGlidersHit()
    {
        const float tolerance = 0.45f;
        var places = Meshes
            .Single(mesh => mesh.Name == "Obstacles")
            .Vertices.Select(vertex => vertex.Position)
            .ToArray();
        foreach (var obstacle in Track.Layout.Obstacles)
        {
            var (width, length) = (obstacle.Width, obstacle.Length);
            var frame = Track.FrameAt(obstacle.Distance).At(obstacle.Lateral);
            var own = places
                .Select(place => place - frame.Position)
                .Where(offset => offset.Length() < width + length)
                .Select(offset => new Vector3(
                    Vector3.Dot(offset, frame.Right),
                    Vector3.Dot(offset, frame.Up),
                    Vector3.Dot(offset, frame.Forward)
                ))
                .Where(local => MathF.Abs(local.X) < width / 2 + 2)
                .ToArray();

            Assert.InRange(own.Max(local => local.X), width * 0.4f, width / 2 + tolerance);
            Assert.InRange(
                own.Max(local => local.Y),
                obstacle.Height * 0.8f,
                obstacle.Height + tolerance
            );
            Assert.InRange(own.Max(local => local.Z), length * 0.4f, length / 2 + tolerance);
        }
    }

    [Fact]
    public void Autopilot_FinishesALap_WithTheGroundInPlace()
    {
        var track = Track.WithGround(Ground);
        var tuning = GliderStats.Balanced.ToTuning();
        var race = new TimeTrial(track, tuning, laps: 1);
        var pilot = new Autopilot(track, tuning);
        for (var i = 0; i < 90 * TimeTrial.StepRate && race.Phase < RacePhase.Finished; i++)
        {
            race.Step(pilot.Decide(race.Glider));
        }

        Assert.Equal(RacePhase.Finished, race.Phase);
        Assert.Equal(0, race.Glider.Falls);
    }

    [Fact]
    public void Spirit_FollowsThePlayerWithItsHead_ButKeepsItsSeat()
    {
        var spirit = new Spirit(Track);
        var transforms = new Matrix4x4[Spirit.Count];
        var turns = new List<float>();
        for (var distance = 0f; distance < Track.Length; distance += 200)
        {
            for (var i = 0; i < 100; i++)
            {
                spirit.Advance(distance, 0.1f, clock: 0);
            }

            spirit.Write(transforms);
            var way = Vector3.TransformNormal(Vector3.UnitZ, transforms[1]);
            var player = Track.FrameAt(distance).Position - transforms[1].Translation;
            var turn = MathF.Atan2(way.X, way.Z);
            var off = MathF.IEEERemainder(turn - MathF.Atan2(player.X, player.Z), MathF.Tau);

            // it sees all of the track without breaking its neck
            Assert.InRange(off, -0.05f, 0.05f);
            Assert.Equal(PeakField.Throne.X, transforms[0].Translation.X, tolerance: 0.1f);
            turns.Add(turn < 0 ? turn + MathF.Tau : turn);
        }

        Assert.True(turns.Max() - turns.Min() > 0.5f);
    }

    [Fact]
    public void Spirit_HasAPlaceForEveryPiece() =>
        Assert.Equal(Spirit.Count, new SpiritDesign().LoadParts().Sum(part => part.Copies));

    [Fact]
    public void Spirit_SitsOnFlatGround()
    {
        for (var angle = 0f; angle < MathF.Tau; angle += 0.3f)
        {
            var (sin, cos) = MathF.SinCos(angle);
            var place = PeakField.Throne + new Vector2(sin, cos) * 200;

            Assert.Equal(PeakField.ThroneAltitude, Field.HeightAt(place), tolerance: 3f);
        }
    }
}
