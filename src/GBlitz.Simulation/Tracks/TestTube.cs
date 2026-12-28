using System.Numerics;

namespace GBlitz.Simulation.Tracks;

/// <summary>
/// Not a race track: a plain oval to try tubes on. The tube covers most of the first straight and the bend after it.
/// </summary>
public static class TestTube
{
    private static readonly TrackSection[] Sections =
    [
        new(1200),
        new(700) { Turn = 180 },
        new(1200),
        new(700) { Turn = 180 },
    ];

    /// <summary>The layout.</summary>
    public static TrackLayout Layout { get; } =
        new()
        {
            Name = "Test Tube",
            Points = [.. TrackSection.Plot(Vector3.Zero, Sections)],
            Tubes = [new(Start: 250, Length: 1400)],
        };
}
