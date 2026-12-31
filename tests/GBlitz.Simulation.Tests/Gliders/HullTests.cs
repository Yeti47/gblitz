using GBlitz.Simulation.Gliders;

namespace GBlitz.Simulation.Tests.Gliders;

public sealed class HullTests
{
    private readonly Hull _hull = new(durability: 200);

    [Fact]
    public void Impact_CostsHealthInProportionToItsSpeed()
    {
        _hull.Hit(ImpactKind.Rail, 20);

        Assert.Equal(0.9f, _hull.Health, tolerance: 0.001f);
    }

    [Fact]
    public void Landing_IsHarmless()
    {
        _hull.Hit(ImpactKind.Landing, 30);

        Assert.Equal(1, _hull.Health);
    }

    [Fact]
    public void HigherDurability_LosesLessHealth()
    {
        var tough = new Hull(durability: 400);

        tough.Hit(ImpactKind.Obstacle, 40);
        _hull.Hit(ImpactKind.Obstacle, 40);

        Assert.Equal(1 - tough.Health, (1 - _hull.Health) / 2, tolerance: 0.001f);
    }

    [Fact]
    public void WorstImpact_IsSurvivedTwice_ButNotAThirdTime()
    {
        _hull.Hit(ImpactKind.Obstacle, 500);
        Assert.False(_hull.IsCritical);

        _hull.Hit(ImpactKind.Obstacle, 500);
        Assert.True(_hull.IsCritical);
        Assert.False(_hull.IsDestroyed);

        _hull.Hit(ImpactKind.Obstacle, 500);
        Assert.True(_hull.IsDestroyed);
        Assert.Equal(0, _hull.Health);
    }

    [Fact]
    public void Burning_CostsHealthOverTime_AndToughGlidersLess()
    {
        var tough = new Hull(durability: 400);

        _hull.Burn(isOnHazard: true, 1);
        tough.Burn(isOnHazard: true, 1);

        Assert.True(_hull.IsBurning);
        Assert.InRange(_hull.Health, 0.8f, 0.9f);
        Assert.Equal(1 - tough.Health, (1 - _hull.Health) / 2, tolerance: 0.001f);

        _hull.Burn(isOnHazard: false, 1);
        Assert.False(_hull.IsBurning);
    }

    [Fact]
    public void Recharging_StopsWhenFull()
    {
        _hull.Hit(ImpactKind.Rail, 40);

        _hull.Recharge(isOnStrip: true, 0.3f);
        Assert.True(_hull.IsRecharging);
        Assert.Equal(0.9f, _hull.Health, tolerance: 0.001f);

        _hull.Recharge(isOnStrip: true, 10);
        _hull.Recharge(isOnStrip: true, 0.1f);
        Assert.Equal(1, _hull.Health);
        Assert.False(_hull.IsRecharging);
    }

    [Fact]
    public void DestroyedHull_CannotBeRecharged()
    {
        for (var i = 0; i < 3; i++)
        {
            _hull.Hit(ImpactKind.Edge, 500);
        }

        _hull.Recharge(isOnStrip: true, 1);

        Assert.True(_hull.IsDestroyed);
    }
}
