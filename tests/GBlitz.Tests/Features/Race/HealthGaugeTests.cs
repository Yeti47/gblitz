using GBlitz.Features.Race;
using GBlitz.Simulation.Gliders;

namespace GBlitz.Tests.Features.Race;

public sealed class HealthGaugeTests
{
    private readonly Hull _hull = new(durability: 100);
    private readonly HealthGauge _gauge = new();

    [Fact]
    public void Loss_StaysVisibleForAMoment_AndFlashes()
    {
        _hull.Hit(ImpactKind.Rail, 30);
        Run(0.2f);
        Assert.Equal(0.7f, _gauge.Health, tolerance: 0.001f);
        Assert.Equal(1, _gauge.Recent);
        Assert.True(_gauge.Alarm > 0.3f);

        Run(2);
        Assert.Equal(_gauge.Health, _gauge.Recent);
        Assert.Equal(0, _gauge.Alarm);
    }

    [Fact]
    public void CriticalHealth_KeepsTheAlarmOn_ButNotAfterTheEnd()
    {
        _hull.Hit(ImpactKind.Rail, 40);
        _hull.Hit(ImpactKind.Rail, 40);
        Run(3);
        Assert.InRange(_gauge.Alarm, 0.1f, 0.5f);

        _hull.Hit(ImpactKind.Rail, 40);
        Run(3);
        Assert.Equal(0, _gauge.Alarm);
    }

    [Fact]
    public void Burning_TurnsThePictureRed_UntilItIsOver()
    {
        for (var i = 0; i < 50; i++)
        {
            _hull.Burn(isOnHazard: true, 0.01f);
            _gauge.Update(_hull, 0.01f);
        }

        Assert.True(_gauge.Alarm > 0.4f);

        _hull.Burn(isOnHazard: false, 0.01f);
        Run(2);
        Assert.Equal(0, _gauge.Alarm, tolerance: 0.001f);
    }

    [Fact]
    public void SpentHealth_IsShown_ButIsNoReasonForAlarm()
    {
        _hull.Spend(0.2f);
        Run(0.1f);

        Assert.Equal((0.8f, 1f), (_gauge.Health, _gauge.Recent));
        Assert.Equal(0, _gauge.Alarm);
    }

    [Fact]
    public void NewRace_IsNoLoss()
    {
        _hull.Hit(ImpactKind.Rail, 40);
        Run(3);

        _gauge.Update(new Hull(durability: 100), 0.01f);

        Assert.Equal((1f, 1f, 0f), (_gauge.Health, _gauge.Recent, _gauge.Alarm));
    }

    private void Run(float seconds)
    {
        for (var time = 0f; time < seconds; time += 0.01f)
        {
            _gauge.Update(_hull, 0.01f);
        }
    }
}
