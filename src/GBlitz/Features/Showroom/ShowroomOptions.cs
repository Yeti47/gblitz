using GBlitz.Features.Gliders;

namespace GBlitz.Features.Showroom;

/// <summary>What the showroom shows.</summary>
public sealed class ShowroomOptions
{
    /// <summary>The configuration section these options are bound to.</summary>
    public const string SectionName = "Showroom";

    /// <summary>The glider on display: its name, or a part of it.</summary>
    public string Glider { get; set; } = GliderRoster.ArcticEagle.Name;

    /// <summary>How many copies to show. 30 is a full starting grid.</summary>
    public int Gliders { get; set; } = 1;

    /// <summary>Closes the window after this many seconds. 0 leaves it open until the user closes it.</summary>
    public double Seconds { get; set; }

    /// <summary>Measures this many frames offscreen, then exits. 0 opens the window instead.</summary>
    public int BenchmarkFrames { get; set; }

    /// <summary>Saves the last benchmark frame to this PNG file; empty for none.</summary>
    public string Screenshot { get; set; } = "";
}
