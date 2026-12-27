using GBlitz.CrossCutting.Platform;
using GBlitz.Features.Gliders;
using GBlitz.Features.GliderSelection;
using GBlitz.Simulation.Gliders;

namespace GBlitz.Tests.Features.GliderSelection;

using GliderSelection = GBlitz.Features.GliderSelection.GliderSelection;

public sealed class GliderSelectionTests
{
    private static readonly MenuInput Left = new(Horizontal: -1);
    private static readonly MenuInput Right = new(Horizontal: 1);
    private static readonly MenuInput Up = new(Vertical: -1);
    private static readonly MenuInput Down = new(Vertical: 1);
    private static readonly MenuInput Confirm = new(Confirm: true);
    private static readonly MenuInput Back = new(Back: true);
    private static readonly MenuInput Escape = new(Escape: true);
    private static readonly MenuInput Reset = new(Reset: true);

    private readonly GliderSelection _selection = new();

    [Fact]
    public void Choosing_GoesAroundInBothDirections_WithinTheFaction()
    {
        Assert.Equal(SelectionStep.Moved, _selection.Handle(Left));
        Assert.Same(GliderRoster.Factions[0][^1], _selection.Current.Design);

        Assert.Equal(SelectionStep.Moved, _selection.Handle(Right));
        Assert.Same(GliderRoster.All[0], _selection.Current.Design);
    }

    [Fact]
    public void UpAndDown_GoAroundTheFactions_WhichRememberTheirGlider()
    {
        _selection.Handle(Right);
        Assert.Equal(SelectionStep.Moved, _selection.Handle(Down));
        Assert.Same(GliderRoster.Factions[1][0], _selection.Current.Design);
        _selection.Handle(Right);

        _selection.Handle(Up);
        Assert.Same(GliderRoster.Factions[0][1], _selection.Current.Design);
        Assert.Equal((0, 1), (_selection.Faction, _selection.Index));

        _selection.Handle(Up);
        Assert.Same(GliderRoster.Factions[^1][1], _selection.Current.Design);
    }

    [Fact]
    public void Confirming_LeadsToTuning_AndThenToTheRace()
    {
        _selection.Handle(Right);

        Assert.Equal(SelectionStep.Chosen, _selection.Handle(Confirm));
        Assert.True(_selection.IsTuning);
        Assert.Equal(SelectionStep.Finished, _selection.Handle(Confirm));
        Assert.Equal(new GliderSetup(GliderRoster.All[1]), _selection.Current);
    }

    [Fact]
    public void Restart_KeepsTheGliderAndItsTuning()
    {
        _selection.Handle(Right);
        _selection.Handle(Confirm);
        _selection.Handle(Right);
        var setup = _selection.Current;

        _selection.Restart();

        Assert.False(_selection.IsTuning);
        Assert.Same(setup, _selection.Current);
    }

    [Fact]
    public void Tuning_ChangesTheSelectedStat_AtTheCostOfOthers()
    {
        _selection.Handle(Confirm);
        _selection.Handle(Down);
        Assert.Equal(GliderStat.MaxSpeed, _selection.Stat);

        Assert.Equal(SelectionStep.Moved, _selection.Handle(Right));

        var stats = _selection.Current.Stats;
        Assert.Equal((5.5f, 4.75f), (stats.MaxSpeed, stats.Acceleration));
        Assert.Equal(GliderStats.Balanced.Total, stats.Total);
    }

    [Fact]
    public void Stats_GoAroundInBothDirections()
    {
        _selection.Handle(Confirm);
        _selection.Handle(Up);
        Assert.Equal(GliderStat.Grip, _selection.Stat);

        _selection.Handle(Down);
        Assert.Equal(GliderStat.Durability, _selection.Stat);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void Tuning_StopsAfterTwoPoints(int direction)
    {
        _selection.Handle(Confirm);
        for (var i = 0; i < GliderStats.MaxTuning / GliderSelection.StepSize; i++)
        {
            Assert.Equal(SelectionStep.Moved, _selection.Handle(new(Horizontal: direction)));
        }

        Assert.Equal(SelectionStep.Refused, _selection.Handle(new(Horizontal: direction)));
        Assert.Equal(5 + direction * GliderStats.MaxTuning, _selection.Current.Stats.Durability);
    }

    [Fact]
    public void Tuning_LowersAStat_EvenIfItsOppositeIsAtTheLimit()
    {
        while (_selection.Current.Design != GliderRoster.RagingPhoenix)
        {
            _selection.Handle(Right);
        }

        _selection.Handle(Confirm);
        TuneToTheLimit(GliderStat.MaxSpeed, Right);
        Assert.Equal(10, _selection.Current.Stats.MaxSpeed);
        TuneToTheLimit(GliderStat.Acceleration, Right);
        Assert.Equal((4.5f, 8.5f), Speeds());

        Select(GliderStat.MaxSpeed);
        Assert.Equal(SelectionStep.Moved, _selection.Handle(Left));
        Assert.Equal((4.5f, 8), Speeds());

        TuneToTheLimit(GliderStat.MaxSpeed, Left);
        Assert.Equal(6, _selection.Current.Stats.MaxSpeed);

        (float, float) Speeds() =>
            (_selection.Current.Stats.Acceleration, _selection.Current.Stats.MaxSpeed);
    }

    [Fact]
    public void Tuning_IsOnlyRefused_WhenTheStatOrEverythingThatPaysForItIsAtTheLimit()
    {
        var random = new Random(1);
        foreach (var glider in GliderRoster.All)
        {
            while (_selection.Current.Design.Faction != glider.Faction)
            {
                _selection.Handle(Down);
            }

            Assert.Same(glider, _selection.Current.Design);
            _selection.Handle(Confirm);
            var original = _selection.Current.Design.Stats;
            for (var i = 0; i < 20_000; i++)
            {
                Select((GliderStat)random.Next(6));
                var direction = random.Next(2) * 2 - 1;
                var step = _selection.Handle(new(Horizontal: direction));

                var stats = _selection.Current.Stats;
                Assert.True(stats.IsTuningOf(original), $"{stats}");
                Assert.Equal(original.Total, stats.Total, tolerance: 0.001f);
                if (step == SelectionStep.Refused)
                {
                    var isAtLimit = IsAtLimit(_selection.Stat, direction);
                    // only possible for a glider with a stat close to 0 or 10, which has less to give than the others
                    var isAnyShort = Enum.GetValues<GliderStat>()
                        .Any(stat =>
                            original[stat]
                                is < GliderStats.MaxTuning
                                    or > 10 - GliderStats.MaxTuning
                        );
                    var canNobodyPay = Enumerable
                        .Range(2, 3)
                        .All(i =>
                            IsAtLimit((GliderStat)(((int)_selection.Stat + i) % 6), -direction)
                        );
                    Assert.True(
                        isAtLimit || (isAnyShort && canNobodyPay),
                        $"{_selection.Stat} {stats}"
                    );
                }
            }

            _selection.Handle(Back);
            _selection.Handle(Right);

            bool IsAtLimit(GliderStat stat, int direction)
            {
                var limit = Math.Clamp(
                    original[stat] + direction * GliderStats.MaxTuning,
                    GliderStats.Min,
                    GliderStats.Max
                );
                return MathF.Abs(_selection.Current.Stats[stat] - limit) < 0.001f;
            }
        }
    }

    [Fact]
    public void Tuning_IsRememberedForEveryGlider_UntilItIsReset()
    {
        _selection.Handle(Confirm);
        _selection.Handle(Right);
        Assert.Equal(SelectionStep.Returned, _selection.Handle(Back));
        _selection.Handle(Right);
        Assert.Equal(_selection.Current.Design.Stats, _selection.Current.Stats);

        _selection.Handle(Left);
        Assert.Equal(5.5f, _selection.Current.Stats.Durability);

        _selection.Handle(Confirm);
        _selection.Handle(Reset);
        Assert.Equal(GliderStats.Balanced, _selection.Current.Stats);
    }

    [Fact]
    public void Escape_GoesBackFirst_AndThenQuits()
    {
        _selection.Handle(Confirm);

        Assert.Equal(SelectionStep.Returned, _selection.Handle(Escape));
        Assert.Equal(SelectionStep.Quit, _selection.Handle(Escape));
    }

    [Fact]
    public void Back_DoesNotQuit() => Assert.Equal(SelectionStep.None, _selection.Handle(Back));

    [Fact]
    public void ClosingTheWindow_AlwaysQuits()
    {
        _selection.Handle(Confirm);

        Assert.Equal(SelectionStep.Quit, _selection.Handle(new(Quit: true)));
    }

    private void Select(GliderStat stat)
    {
        while (_selection.Stat != stat)
        {
            _selection.Handle(Down);
        }
    }

    private void TuneToTheLimit(GliderStat stat, MenuInput direction)
    {
        Select(stat);
        while (_selection.Handle(direction) != SelectionStep.Refused) { }
    }
}
