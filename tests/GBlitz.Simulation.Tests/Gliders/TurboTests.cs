using GBlitz.Simulation.Gliders;

namespace GBlitz.Simulation.Tests.Gliders;

public sealed class TurboTests
{
    private const float Step = 1 / 120f;
    private static readonly GliderTuning Tuning = new();

    private readonly Hull _hull = new(durability: 100);
    private readonly Turbo _turbo = new(Tuning) { IsUnlocked = true };

    [Fact]
    public void LockedTurbo_DoesNothing_EvenIfTheButtonIsStillHeldWhenItUnlocks()
    {
        var turbo = new Turbo(Tuning);

        turbo.Update(isPressed: true, _hull, Step);
        turbo.IsUnlocked = true;
        turbo.Update(isPressed: true, _hull, Step);

        Assert.False(turbo.IsActive);
        Assert.Equal(1, _hull.Health);
    }

    [Fact]
    public void Press_FiresOnce_ForItsTimeAndPrice()
    {
        var active = 0f;
        for (var time = 0f; time < 5; time += Step)
        {
            _turbo.Update(isPressed: true, _hull, Step);
            active += _turbo.IsActive ? Step : 0;
        }

        Assert.Equal(1, _turbo.Uses);
        Assert.Equal(Tuning.TurboTime, active, tolerance: 0.02f);
        Assert.Equal(1 - Tuning.TurboCost, _hull.Health, tolerance: 0.001f);
        Assert.Equal(Tuning.TurboCost, _hull.Spent, tolerance: 0.001f);
    }

    [Fact]
    public void Mashing_NeverDestroysTheGlider()
    {
        for (var i = 0; i < 60 * 120; i++)
        {
            _turbo.Update(isPressed: i % 2 == 0, _hull, Step);
        }

        Assert.InRange(_hull.Health, 0.001f, Tuning.TurboCost);
        Assert.False(_turbo.IsAffordable(_hull));
        Assert.Equal((int)(1 / Tuning.TurboCost), _turbo.Uses);
    }
}
