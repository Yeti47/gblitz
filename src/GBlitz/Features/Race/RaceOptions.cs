using GBlitz.Features.Gliders;
using GBlitz.Features.Tracks;

namespace GBlitz.Features.Race;

/// <summary>How a race is set up.</summary>
public sealed class RaceOptions
{
    /// <summary>The configuration section these options are bound to.</summary>
    public const string SectionName = "Race";

    /// <summary>Laps until the finish.</summary>
    public int Laps { get; set; } = 3;

    /// <summary>
    /// The glider's name, or a part of it. Starts the race right away; without a name the player chooses.
    /// </summary>
    public string Glider { get; set; } = "";

    /// <summary>
    /// Changes to the glider's stats, like "speed+2,grip-1". Each one costs or returns points elsewhere. Empty for none.
    /// Also starts the race right away.
    /// </summary>
    public string Tune { get; set; } = "";

    /// <summary>
    /// The track's name, or a part of it. Also starts the race right away; Blizzard Peak, if only the glider is given.
    /// </summary>
    public string Track { get; set; } = "";

    /// <summary>The autopilot drives. Always on in benchmarks.</summary>
    public bool Demo { get; set; }

    /// <summary>The autopilot takes every shortcut, whatever that costs.</summary>
    public bool Shortcuts { get; set; }

    /// <summary>Closes the window after this many seconds. 0 leaves it open until the player closes it.</summary>
    public double Seconds { get; set; }

    /// <summary>Measures this many frames offscreen, then exits. 0 opens the window instead.</summary>
    public int BenchmarkFrames { get; set; }

    /// <summary>Where in the race a benchmark begins, in seconds after loading.</summary>
    public double BenchmarkStart { get; set; }

    /// <summary>Saves the last benchmark frame to this PNG file; empty for none.</summary>
    public string Screenshot { get; set; } = "";

    /// <summary>The glider, the track, and everything else is decided: no need to ask the player.</summary>
    public bool IsDecided =>
        Glider.Length > 0 || Tune.Length > 0 || Track.Length > 0 || Demo || BenchmarkFrames > 0;

    /// <summary>The race these options ask for.</summary>
    /// <returns>The tuned glider and the track. The Arctic Eagle and Blizzard Peak, if no names are given.</returns>
    internal RaceSetup ToSetup()
    {
        var design = Glider.Length > 0 ? GliderRoster.Find(Glider) : GliderRoster.ArcticEagle;
        return new RaceSetup(
            new GliderSetup(design, TuneOption.Apply(design.Stats, Tune)),
            Track.Length > 0 ? TrackRoster.Find(Track) : TrackRoster.BlizzardPeak
        );
    }
}
