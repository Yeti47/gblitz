using GBlitz.Simulation.Gliders;

namespace GBlitz.Simulation.Tests.Gliders;

public sealed class SideThrustTests
{
    private const float Step = 1 / 120f;
    private static readonly GliderTuning Tuning = new();
    private static readonly GliderInput Left = new(LeftTrigger: true);
    private static readonly GliderInput Right = new(RightTrigger: true);
    private static readonly GliderInput Both = new(LeftTrigger: true, RightTrigger: true);

    private readonly SideThrust _thrust = new(Tuning);

    [Fact]
    public void DoubleTap_DashesToThatSide_AsFarAsTuned()
    {
        Hold(Right, 0.06f);
        Hold(default, 0.06f);
        Assert.False(_thrust.IsActive);

        var way = Hold(Right, 1);

        Assert.Equal((1, 1), (_thrust.Uses, _thrust.Direction));
        Assert.Equal(Tuning.SideThrustDistance, way, tolerance: 0.3f);
        Assert.False(_thrust.IsActive);
    }

    [Fact]
    public void SlowTaps_AndTapsOnDifferentSides_AreNoDoubleTap()
    {
        Hold(Left, 0.1f);
        Hold(default, 0.3f);
        Hold(Left, 0.1f);
        Hold(default, 0.4f);
        Hold(Right, 0.05f);
        Hold(default, 0.05f);
        Hold(Left, 0.05f);

        Assert.Equal(0, _thrust.Uses);
    }

    [Fact]
    public void ChargingThePadsTwice_IsNoDoubleTap_EvenIfTheFingersAreNotInSync()
    {
        for (var i = 0; i < 4; i++)
        {
            Hold(Left, 0.02f);
            Hold(Both, 0.05f);
            Hold(i % 2 == 0 ? Left : Right, 0.02f);
            Hold(default, 0.04f);
        }

        Assert.Equal(0, _thrust.Uses);
    }

    [Fact]
    public void Mashing_IsLimitedByThePause()
    {
        for (var i = 0; i < 30; i++)
        {
            Hold(Left, 0.05f);
            Hold(default, 0.05f);
        }

        var shortest = Tuning.SideThrustTime + Tuning.SideThrustPause;
        Assert.InRange(_thrust.Uses, 2, (int)(3 / shortest) + 1);
    }

    /// <returns>The way to the side meanwhile.</returns>
    private float Hold(GliderInput input, float seconds)
    {
        var way = 0f;
        for (var i = 0; i < MathF.Round(seconds / Step); i++)
        {
            _thrust.Update(input, Step);
            way += _thrust.Speed * Step;
        }

        return way;
    }
}
