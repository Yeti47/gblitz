using GBlitz.CrossCutting.Platform;
using GBlitz.Features.Gliders;
using GBlitz.Simulation.Gliders;

namespace GBlitz.Features.GliderSelection;

/// <summary>What pressing a button in the selection led to.</summary>
internal enum SelectionStep
{
    /// <summary>Nothing.</summary>
    None,

    /// <summary>Another glider or faction, another stat, or a changed stat.</summary>
    Moved,

    /// <summary>The glider was chosen and can now be tuned.</summary>
    Chosen,

    /// <summary>Back from tuning to choosing.</summary>
    Returned,

    /// <summary>The stat is already at its limit.</summary>
    Refused,

    /// <summary>The glider is ready to race.</summary>
    Finished,

    /// <summary>The player wants to close the game.</summary>
    Quit,
}

/// <summary>
/// The player's way to a glider: first choose a faction and one of its gliders, then tune it. Remembers the tuning of every glider for as long as
/// the game runs.
/// </summary>
internal sealed class GliderSelection
{
    /// <summary>By how many points a stat changes at once, unless it reaches its limit before.</summary>
    public const float StepSize = 0.5f;

    private const int StatCount = 6;

    // by faction, in the order of the roster
    private readonly GliderSetup[][] _setups =
    [
        .. GliderRoster.Factions.Select(gliders =>
            gliders.Select(design => new GliderSetup(design)).ToArray()
        ),
    ];
    private readonly int[] _indices = new int[GliderRoster.Factions.Count];

    /// <summary>Which faction is selected, in the order of the roster.</summary>
    public int Faction { get; private set; }

    /// <summary>How many gliders this faction has.</summary>
    public int Count => _setups[Faction].Length;

    /// <summary>Which of the faction's gliders is selected. Each faction remembers its own.</summary>
    public int Index => _indices[Faction];

    /// <summary>The selected glider.</summary>
    public GliderSetup Current
    {
        get => _setups[Faction][Index];
        private set => _setups[Faction][Index] = value;
    }

    /// <summary>The glider is chosen and is now being tuned.</summary>
    public bool IsTuning { get; private set; }

    /// <summary>The stat that is being tuned.</summary>
    public GliderStat Stat { get; private set; }

    /// <summary>Starts over with choosing. The last glider stays selected, and all keep their tuning.</summary>
    public void Restart() => IsTuning = false;

    /// <summary>Reacts to the player.</summary>
    /// <param name="input">What was pressed.</param>
    /// <returns>What that led to.</returns>
    public SelectionStep Handle(in MenuInput input)
    {
        if (input.Quit)
        {
            return SelectionStep.Quit;
        }

        return IsTuning ? Tune(input) : Choose(input);
    }

    private SelectionStep Choose(in MenuInput input)
    {
        if (input.Escape)
        {
            return SelectionStep.Quit;
        }

        if (input.Confirm)
        {
            IsTuning = true;
            return SelectionStep.Chosen;
        }

        if (input.Vertical != 0)
        {
            Faction = Wrap(Faction + input.Vertical, _setups.Length);
            return SelectionStep.Moved;
        }

        if (input.Horizontal == 0)
        {
            return SelectionStep.None;
        }

        _indices[Faction] = Wrap(Index + input.Horizontal, Count);
        return SelectionStep.Moved;
    }

    private SelectionStep Tune(in MenuInput input)
    {
        if (input.Back || input.Escape)
        {
            IsTuning = false;
            return SelectionStep.Returned;
        }

        if (input.Confirm)
        {
            return SelectionStep.Finished;
        }

        if (input.Reset)
        {
            Current = new GliderSetup(Current.Design);
            return SelectionStep.Moved;
        }

        if (input.Vertical != 0)
        {
            Stat = (GliderStat)Wrap((int)Stat + input.Vertical, StatCount);
            return SelectionStep.Moved;
        }

        return input.Horizontal == 0 ? SelectionStep.None : Shift(input.Horizontal * StepSize);
    }

    private SelectionStep Shift(float points)
    {
        if (!Current.Stats.TryTune(Stat, points, Current.Design.Stats, out var stats))
        {
            return SelectionStep.Refused;
        }

        Current = Current with { Stats = stats };
        return SelectionStep.Moved;
    }

    private static int Wrap(int index, int count) => (index + count) % count;
}
