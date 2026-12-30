using System.Numerics;
using GBlitz.Simulation.Gliders;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Simulation.Tests.Tracks;

public sealed class BladeTests
{
    private static readonly Blade Blade = new()
    {
        Distance = 200,
        Pivot = 14,
        Height = 1.2f,
        Length = 14,
        Raised = 10,
        Lowered = -90,
        Period = 4,
        First = 1,
        Hold = 1.4f,
    };

    [Theory]
    [InlineData(0, 10)] // at rest
    [InlineData(1.5f, -90)] // down
    [InlineData(3.9f, 10)] // back up
    [InlineData(5.5f, -90)] // and again, a period later
    public void AngleAt_FollowsTheRhythm(float time, float angle) =>
        Assert.Equal(angle, Blade.AngleAt(time), tolerance: 0.01f);

    [Fact]
    public void Cuts_OnlyWhenDown_AndOnlyOnItsSide()
    {
        var (near, far) = (new Vector2(4, 0.5f), new Vector2(-8, 0.5f));
        var size = new Vector2(4.4f, 1);

        Assert.False(Blade.Cuts(near, near + size, time: 0));
        Assert.True(Blade.Cuts(near, near + size, time: 2));
        Assert.False(Blade.Cuts(far, far + size, time: 2));
    }

    [Fact]
    public void ThreatAt_WarnsBeforeTheStrike()
    {
        Assert.Equal(0, Blade.ThreatAt(0));
        Assert.InRange(Blade.ThreatAt(0.6f), 0.4f, 0.7f);
        Assert.Equal(1, Blade.ThreatAt(2));
    }

    [Theory]
    [InlineData(8, true)] // in its way
    [InlineData(-8, false)]
    public void Glider_LosesSpeedAndHealth_WhenItFliesIntoABlade(float lateral, bool isCut)
    {
        var track = new Track(
            TestTube.Layout with
            {
                Tubes = [],
                BoosterPads = [],
                Blades = [Blade with { First = 0, Hold = 60, Period = 100 }],
            }
        );
        var glider = new Glider(track, new GliderTuning(), 100, lateral);

        for (var i = 0; i < 600 && glider.Distance < 230; i++)
        {
            glider.Step(new GliderInput(Throttle: 1), 1f / 120);
        }

        Assert.Equal(isCut, glider.Hull.Health < 1);
        Assert.Equal(isCut ? 1 : 0, glider.ImpactCount);
    }
}
