using GBlitz.Simulation.Gliders;

namespace GBlitz.Features.Gliders;

/// <summary>A glider the way it starts in a race.</summary>
/// <param name="Design">The glider.</param>
/// <param name="Stats">Its stats after tuning.</param>
public sealed record GliderSetup(GliderDesign Design, GliderStats Stats)
{
    /// <summary>The glider without any tuning.</summary>
    /// <param name="design">The glider.</param>
    public GliderSetup(GliderDesign design)
        : this(design, design.Stats) { }
}
