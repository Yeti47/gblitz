using GBlitz.Features.GliderSelection;

namespace GBlitz.Tests.Features.GliderSelection;

public sealed class TurntableTests
{
    [Fact]
    public void Untouched_StaysInSync()
    {
        var turntable = new Turntable();

        Run(turntable, turn: 0, seconds: 10);

        Assert.Equal(0, turntable.Offset);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void Turn_FollowsThePlayer(int direction)
    {
        var turntable = new Turntable();

        Run(turntable, direction, seconds: 0.8f);

        Assert.True(turntable.Offset * direction > 1, $"{turntable.Offset}");
    }

    [Fact]
    public void LettingGo_KeepsTheGliderStill_AndLaterReturnsToTheOthers()
    {
        var turntable = new Turntable();
        Run(turntable, turn: 1, seconds: 0.8f);
        Run(turntable, turn: 0, seconds: 1); // slows down
        var before = turntable.Offset;

        Run(turntable, turn: 0, seconds: 2);
        // standing still, while the others turn
        Assert.Equal(before - 2 * Turntable.OwnSpeed, turntable.Offset, tolerance: 0.01f);

        Run(turntable, turn: 0, seconds: 3);
        Assert.Equal(0, turntable.Offset, tolerance: 0.01f);
    }

    [Fact]
    public void Release_ReturnsRightAway()
    {
        var turntable = new Turntable();
        Run(turntable, turn: 1, seconds: 0.8f);

        turntable.Release();
        Run(turntable, turn: 0, seconds: 1);

        Assert.Equal(0, turntable.Offset, tolerance: 0.01f);
    }

    [Fact]
    public void Offset_AfterManyTurns_LeavesOnlyTheShortWayBack()
    {
        var turntable = new Turntable();

        for (var i = 0; i < 20; i++)
        {
            Run(turntable, turn: 1, seconds: 0.5f);
            Assert.InRange(turntable.Offset, -MathF.PI - 0.001f, MathF.PI + 0.001f);
        }
    }

    private static void Run(Turntable turntable, float turn, float seconds)
    {
        for (var i = 0; i < (int)MathF.Round(seconds * 60); i++)
        {
            turntable.Update(turn, 1 / 60f);
        }
    }
}
