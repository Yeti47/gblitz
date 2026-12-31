using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Features.Tracks.Ascent;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Tests.Features.Tracks.Ascent;

public sealed class AscentWorldTests
{
    private static readonly Track Track = new(GlorysAscent.Layout);
    private static readonly MeshData Ground = Assert.Single(new AscentWorld(Track).Build());

    [Theory]
    [InlineData(GlorysAscent.GroundEntry)]
    [InlineData(GlorysAscent.GroundExit)]
    public void Ground_IsOpenWhereTheTubeGoesThroughIt_AndClosedAroundIt(float distance)
    {
        var frame = Track.FrameAt(distance);
        for (var angle = 0f; angle < MathF.Tau; angle += 0.1f)
        {
            var across = frame.Right * MathF.Sin(angle) - frame.Up * MathF.Cos(angle);
            var axis = frame.Position + frame.Up * GlorysAscent.TubeRadius;

            for (var radius = 0f; radius < GlorysAscent.TubeRadius; radius += 4)
            {
                Assert.False(IsCovered(axis + across * radius));
            }

            Assert.True(IsCovered(axis + across * (GlorysAscent.TubeRadius + 2)));
            Assert.True(IsCovered(axis + across * 200));
        }
    }

    [Fact]
    public void Tube_StaysAboveTheEndlessPlane()
    {
        for (var at = GlorysAscent.GroundEntry; at < GlorysAscent.GroundExit; at += 10)
        {
            var lowest = Track.FrameAt(at).Position.Y - 2 * GlorysAscent.TubeRadius;
            Assert.True(lowest > AscentWorld.BelowEverything);
        }
    }

    private static bool IsCovered(Vector3 place)
    {
        for (var i = 0; i < Ground.Indices.Length; i += 3)
        {
            var (a, b, c) = (Corner(i), Corner(i + 1), Corner(i + 2));
            var (ab, bc, ca) = (Side(a, b), Side(b, c), Side(c, a));
            if (ab >= 0 && bc >= 0 && ca >= 0 || ab <= 0 && bc <= 0 && ca <= 0)
            {
                return true;
            }
        }

        return false;

        Vector2 Corner(int index)
        {
            var position = Ground.Vertices[Ground.Indices[index]].Position;
            return new(position.X - place.X, position.Z - place.Z);
        }

        static float Side(Vector2 from, Vector2 to) => from.X * to.Y - from.Y * to.X;
    }
}
