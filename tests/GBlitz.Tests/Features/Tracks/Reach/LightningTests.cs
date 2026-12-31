using System.Numerics;
using GBlitz.Features.Tracks.Reach;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Tests.Features.Tracks.Reach;

public sealed class LightningTests
{
    private const float Tolerance = 2.5f; // how far bolts stray

    private static readonly Track Track = new(StormglassReach.Layout);

    [Theory]
    [InlineData(0)]
    [InlineData(3.7f)]
    [InlineData(101)]
    public void Bolts_AreDrawnWhereTheyHitGliders(float time)
    {
        var transforms = new Matrix4x4[new LightningDesign().LoadParts().Sum(part => part.Copies)];
        var lightning = new LightningDesign().Create(Track);
        lightning.Advance(0, 0, time);
        lightning.Write(transforms);

        var next = 0;
        // bolts from the clouds have a model of their own, which comes last
        foreach (var field in StormglassReach.Layout.ElectricFields.OrderBy(Lightning.IsStrike))
        {
            // that one stands on its foot, while all others lie around their middle
            Vector3[] ends = Lightning.IsStrike(field)
                ? [Vector3.Zero, Vector3.UnitY]
                : [new(-0.5f, 0, 0), new(0.5f, 0, 0)];
            var frame = Track.FrameAt(field.Distance);
            for (var i = 0; i < Lightning.BoltsOf(field); i++)
            {
                var place = transforms[next++];
                if (field.ThreatAt(time) == 0)
                {
                    Assert.Equal(default, place); // off, and nothing to see
                    continue;
                }

                foreach (var end in ends)
                {
                    var (lateral, height) = frame.Project(Vector3.Transform(end, place));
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
