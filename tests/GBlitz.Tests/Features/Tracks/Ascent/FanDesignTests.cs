using System.Numerics;
using GBlitz.Features.Tracks.Ascent;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Tests.Features.Tracks.Ascent;

public sealed class FanDesignTests
{
    private static readonly Track Track = new(GlorysAscent.Layout);
    private static readonly FanDesign Design = new();

    [Theory]
    [InlineData(0)]
    [InlineData(3.7f)]
    [InlineData(101)]
    public void Fan_IsDrawnWhereItHitsGliders(float time)
    {
        var fan = Track.Fans[0];
        var frame = Track.FrameAt(fan.Distance);
        var part = Assert.Single(Design.LoadParts());
        var place = PlaceAt(time);
        var filled = new bool[Fan.Blades];

        foreach (var mesh in part.Model.Meshes)
        {
            foreach (var vertex in mesh.Vertices)
            {
                var position = Vector3.Transform(vertex.Position, place);
                var (lateral, height) = frame.Project(position);
                Assert.True(height >= 0, $"{mesh.Name} reaches into the wall");
                var along = Vector3.Dot(position - frame.Position, frame.Forward);
                Assert.InRange(along, -fan.Thickness / 2 - 0.5f, fan.Thickness / 2 + 0.5f);
                if (height > 15)
                {
                    continue; // no glider gets that close to the axis
                }

                var isPartOfABlade = false;
                for (var i = 0; i < Fan.Blades; i++)
                {
                    var off = MathF.Abs(frame.Across(fan.BladeAt(i, time).Lateral, lateral));
                    isPartOfABlade |= off < fan.Width / 2 + 0.6f;
                    filled[i] |= off < 1 && height < 2;
                }

                Assert.True(isPartOfABlade, $"{mesh.Name} at {lateral}, {height}");
            }
        }

        Assert.All(filled, Assert.True);
    }

    [Fact]
    public void Shield_FacesTheGliders()
    {
        var frame = Track.FrameAt(Track.Fans[0].Distance);

        // models face +Z
        var facing = Vector3.TransformNormal(Vector3.UnitZ, PlaceAt(5));

        Assert.True(Vector3.Dot(facing, frame.Forward) < -0.999f);
    }

    private static Matrix4x4 PlaceAt(float time)
    {
        var transforms = new Matrix4x4[1];
        var fans = Design.Create(Track);
        fans.Advance(0, 0, time);
        fans.Write(transforms);
        return transforms[0];
    }
}
