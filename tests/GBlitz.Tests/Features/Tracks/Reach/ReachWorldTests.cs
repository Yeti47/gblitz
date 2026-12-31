using System.Numerics;
using GBlitz.Features.Tracks.Reach;
using GBlitz.Simulation.Gliders;
using GBlitz.Simulation.Races;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Tests.Features.Tracks.Reach;

public sealed class ReachWorldTests
{
    private static readonly Track Bare = new(StormglassReach.Layout);
    private static readonly ReachWorld World = new(Bare);

    [Fact]
    public void Tunnel_IsFreeOfGroundAndWater()
    {
        var level = World
            .Build()
            .Where(mesh => mesh.Name is "Plains" or "Lake")
            .SelectMany(mesh =>
                mesh.Indices.Chunk(3).Select(face => face.Select(i => mesh.Vertices[i].Position))
            )
            .Select(corners => corners.Aggregate(Vector3.Add) / 3)
            .ToArray();

        for (var at = StormglassReach.TunnelStart; at < StormglassReach.TunnelEnd; at += 8)
        {
            var frame = Bare.FrameAt(at);
            if (!frame.IsClosed)
            {
                continue;
            }

            foreach (var place in level)
            {
                var along = Vector3.Dot(place - frame.Position, frame.Forward);
                if (MathF.Abs(along) < 4)
                {
                    Assert.True(frame.Project(place).Height < 0.5f, $"{place} is in the tunnel");
                }
            }
        }
    }

    [Fact]
    public void Road_StaysAboveGroundAndWater_AlsoWhereItIsBanked()
    {
        const int bucket = 50;
        var faces = World
            .Build()
            .Where(mesh => mesh.Name is "Plains" or "Lake")
            .SelectMany(mesh =>
                mesh.Indices.Chunk(3)
                    .Select(face => face.Select(i => mesh.Vertices[i].Position).ToArray())
            )
            .SelectMany(face =>
            {
                var first = (int)MathF.Floor(face.Min(corner => corner.Z) / bucket);
                var last = (int)MathF.Floor(face.Max(corner => corner.Z) / bucket);
                return Enumerable.Range(first, last - first + 1).Select(row => (row, face));
            })
            .ToLookup(entry => entry.row, entry => entry.face);
        var layout = StormglassReach.Layout;
        var fork = layout.Shortcuts[0];

        Check(0, StormglassReach.TunnelStart, road: 0);
        Check(StormglassReach.TunnelEnd, Bare.Length, road: 0);
        Check(fork.Start, fork.End, road: 1);

        void Check(float from, float to, int road)
        {
            for (var at = from; at < to; at += 5)
            {
                var frame = Bare.FrameAt(at, road);
                foreach (var share in (float[])[-1, -0.5f, 0, 0.5f, 1])
                {
                    var place = frame.At(share * frame.HalfWidth).Position;
                    var heights = faces[(int)MathF.Floor(place.Z / bucket)]
                        .Select(face => HeightOf(face, place))
                        .Where(height => height is not null)
                        .ToArray();
                    Assert.True(heights.Length > 0, $"no ground below {place} at {at}");
                    Assert.True(
                        place.Y - Track.Thickness > heights.Max(),
                        $"{place} on road {road} at {at} is below {heights.Max()}"
                    );
                }
            }
        }
    }

    /// <summary>Altitude of a triangle right above or below a place, if it is there at all.</summary>
    private static float? HeightOf(Vector3[] face, Vector3 place)
    {
        var (a, b, c) = (face[0], face[1], face[2]);
        var area = Cross(b - a, c - a);
        var (toB, toC) = (Cross(place - a, c - a) / area, Cross(b - a, place - a) / area);
        const float tolerance = -1e-4f;
        return toB >= tolerance && toC >= tolerance && 1 - toB - toC >= tolerance
            ? a.Y + toB * (b.Y - a.Y) + toC * (c.Y - a.Y)
            : null;

        static float Cross(Vector3 u, Vector3 v) => u.X * v.Z - u.Z * v.X;
    }

    [Fact]
    public void Ground_LeavesARaceAlone()
    {
        var track = Bare.WithGround(World.Ground);
        var tuning = new GliderTuning();
        var race = new TimeTrial(track, tuning, laps: 1);
        var pilot = new Autopilot(track, tuning);
        while (race.Phase < RacePhase.Finished)
        {
            race.Step(pilot.Decide(race.Glider));
        }

        Assert.Equal((RacePhase.Finished, 0), (race.Phase, race.Glider.Falls));
    }
}
