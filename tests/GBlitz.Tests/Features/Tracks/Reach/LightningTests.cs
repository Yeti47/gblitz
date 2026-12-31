using System.Numerics;
using GBlitz.Features.Tracks.Reach;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Tests.Features.Tracks.Reach;

public sealed class LightningTests
{
    private const float Tolerance = 2.5f; // how far bolts stray, from the clouds even more than elsewhere

    private static readonly Track Track = new(StormglassReach.Layout);

    [Theory]
    [InlineData(0)]
    [InlineData(3.7f)]
    [InlineData(101)]
    public void Bolts_AreDrawnWhereTheyHitGliders(float time)
    {
        var part = Assert.Single(new LightningDesign().LoadParts());
        var transforms = new Matrix4x4[part.Copies];
        var lightning = new LightningDesign().Create(Track);
        lightning.Advance(0, 0, time);
        lightning.Write(transforms);

        var next = 0;
        foreach (var field in Track.ElectricFields)
        {
            var frame = Track.FrameAt(field.Distance);
            for (var i = 0; i < Lightning.BoltsOf(field); i++)
            {
                var place = transforms[next++];
                if (field.ThreatAt(time) == 0)
                {
                    Assert.Equal(default, place); // off, and nothing to see
                    continue;
                }

                foreach (var end in (float[])[-0.5f, 0.5f])
                {
                    var (lateral, height) = frame.Project(
                        Vector3.Transform(new Vector3(end, 0, 0), place)
                    );
                    if (height < StormglassReach.TunnelRadius - 1) // on the axis, there is no telling which side it is on
                    {
                        var off = MathF.Abs(frame.Across(field.LateralAt(time), lateral));
                        Assert.InRange(off, 0, field.Width / 2 + 0.1f);
                    }

                    Assert.InRange(height, field.Bottom - 0.1f, field.Top + Tolerance);
                }
            }
        }

        Assert.Equal(transforms.Length, next);
    }
}
