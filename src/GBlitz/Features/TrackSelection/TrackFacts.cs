using System.Globalization;
using System.Numerics;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.TrackSelection;

/// <summary>What a track has to offer, in numbers. Written out once, because a frame must not allocate.</summary>
internal sealed class TrackFacts
{
    private const int Step = 10; // metres

    /// <summary>Measures a track.</summary>
    /// <param name="track">The track.</param>
    public TrackFacts(Track track)
    {
        var held = 0;
        for (var distance = 0; distance < track.Length; distance += Step)
        {
            held += track.FrameAt(distance).GravityUp == Vector3.UnitY ? 0 : Step;
        }

        Lines =
        [
            ("LENGTH", Kilometres(track.Length)),
            ("ANTI-GRAVITY", held == 0 ? "NONE" : Kilometres(held)),
            ("LEAPS", Count(track.Layout.Gaps.Count)),
            ("BOOSTER PADS", Count(track.Layout.BoosterPads.Count)),
        ];
    }

    /// <summary>Names and values.</summary>
    public IReadOnlyList<(string Name, string Value)> Lines { get; }

    private static string Kilometres(float metres) =>
        string.Create(CultureInfo.InvariantCulture, $"{metres / 1000:0.0} KM");

    private static string Count(int count) =>
        count == 0 ? "NONE" : count.ToString(CultureInfo.InvariantCulture);
}
