using GBlitz.Features.Gliders;

namespace GBlitz.Features.Race;

/// <summary>How a race is set up.</summary>
public sealed class RaceOptions
{
    /// <summary>The configuration section these options are bound to.</summary>
    public const string SectionName = "Race";

    /// <summary>Laps until the finish.</summary>
    public int Laps { get; set; } = 3;

    /// <summary>The glider's name, or a part of it.</summary>
    public string Glider { get; set; } = GliderRoster.ArcticEagle.Name;

    /// <summary>
    /// Changes to the glider's stats, like "speed+2,grip-1". Each one costs or returns points elsewhere. Empty for none.
    /// </summary>
    public string Tune { get; set; } = "";

    /// <summary>The autopilot drives. Always on in benchmarks.</summary>
    public bool Demo { get; set; }

    /// <summary>Closes the window after this many seconds. 0 leaves it open until the player closes it.</summary>
    public double Seconds { get; set; }

    /// <summary>Measures this many frames offscreen, then exits. 0 opens the window instead.</summary>
    public int BenchmarkFrames { get; set; }

    /// <summary>Where in the race a benchmark begins, in seconds after loading.</summary>
    public double BenchmarkStart { get; set; }

    /// <summary>Saves the last benchmark frame to this PNG file; empty for none.</summary>
    public string Screenshot { get; set; } = "";
}
