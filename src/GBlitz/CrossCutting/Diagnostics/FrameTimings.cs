namespace GBlitz.CrossCutting.Diagnostics;

/// <summary>Collects frame times and summarizes them. Adding never allocates.</summary>
/// <param name="capacity">How many frames to keep; older ones are overwritten.</param>
internal sealed class FrameTimings(int capacity)
{
    private readonly double[] _milliseconds = new double[capacity];
    private int _next;
    private int _count;

    public void Add(TimeSpan duration)
    {
        _milliseconds[_next] = duration.TotalMilliseconds;
        _next = (_next + 1) % _milliseconds.Length;
        _count = Math.Min(_count + 1, _milliseconds.Length);
    }

    /// <summary>Summarizes the kept frames. All zero when there are none.</summary>
    public FrameTimingSummary Summarize()
    {
        if (_count == 0)
        {
            return default;
        }

        var sorted = _milliseconds.AsSpan(0, _count).ToArray();
        Array.Sort(sorted);
        return new FrameTimingSummary(
            sorted.Average(),
            sorted[_count / 2],
            sorted[Math.Min(_count - 1, (int)(_count * 0.99))],
            sorted[^1]
        );
    }
}

/// <summary>Frame times in milliseconds. The slow frames matter most: they are the ones felt as stutter.</summary>
internal readonly record struct FrameTimingSummary(
    double Average,
    double Median,
    double Percentile99,
    double Worst
)
{
    public override string ToString() =>
        $"avg {Average:F2} | median {Median:F2} | p99 {Percentile99:F2} | worst {Worst:F2} ms";
}
