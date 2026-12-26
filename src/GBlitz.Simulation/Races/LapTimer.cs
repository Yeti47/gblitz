using GBlitz.Simulation.Tracks;

namespace GBlitz.Simulation.Races;

/// <summary>
/// Counts laps by the way made along the track. A shortcut counts like the stretch it skips, as long as that
/// is less than half a lap. Going backwards takes progress away again.
/// </summary>
/// <param name="track">The track.</param>
/// <param name="distance">Where the glider starts.</param>
public sealed class LapTimer(Track track, float distance)
{
    private readonly List<TimeSpan> _laps = [];
    private float _distance = distance;

    // starting behind the line means the first lap still has to begin
    private float _progress = track.Difference(0, distance);
    private TimeSpan _lapStart;

    /// <summary>Times of the finished laps.</summary>
    public IReadOnlyList<TimeSpan> Laps => _laps;

    /// <summary>The fastest finished lap; null before the first one.</summary>
    public TimeSpan? Best { get; private set; }

    /// <summary>Metres driven towards the finish, not counting the way back.</summary>
    public float Progress => _progress;

    /// <summary>Time since the current lap began.</summary>
    /// <param name="now">Race time.</param>
    /// <returns>The time.</returns>
    public TimeSpan CurrentLap(TimeSpan now) => now - _lapStart;

    /// <summary>Follows the glider.</summary>
    /// <param name="distance">Where it is now.</param>
    /// <param name="now">Race time.</param>
    public void Update(float distance, TimeSpan now)
    {
        _progress += track.Difference(_distance, distance);
        _distance = distance;
        if (_progress < (_laps.Count + 1) * track.Length)
        {
            return;
        }

        var lap = CurrentLap(now);
        _laps.Add(lap);
        _lapStart = now;
        Best = Best is { } best && best < lap ? best : lap;
    }
}
