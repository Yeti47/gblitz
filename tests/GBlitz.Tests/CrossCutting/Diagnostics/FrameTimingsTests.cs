using GBlitz.CrossCutting.Diagnostics;

namespace GBlitz.Tests.CrossCutting.Diagnostics;

public sealed class FrameTimingsTests
{
    [Fact]
    public void Summarize_WithoutFrames_IsZero()
    {
        Assert.Equal(default, new FrameTimings(10).Summarize());
    }

    [Fact]
    public void Summarize_ReportsSlowFramesSeparatelyFromTheTypicalOne()
    {
        var timings = new FrameTimings(200);
        for (var i = 0; i < 197; i++)
        {
            timings.Add(TimeSpan.FromMilliseconds(1));
        }

        timings.Add(TimeSpan.FromMilliseconds(20));
        timings.Add(TimeSpan.FromMilliseconds(20));
        timings.Add(TimeSpan.FromMilliseconds(50));

        var summary = timings.Summarize();

        Assert.Equal(1, summary.Median);
        Assert.Equal(20, summary.Percentile99);
        Assert.Equal(50, summary.Worst);
        Assert.Equal((197 + 20 + 20 + 50) / 200.0, summary.Average, precision: 6);
    }

    [Fact]
    public void Add_BeyondCapacity_ForgetsTheOldestFrames()
    {
        var timings = new FrameTimings(2);
        timings.Add(TimeSpan.FromMilliseconds(100));
        timings.Add(TimeSpan.FromMilliseconds(2));
        timings.Add(TimeSpan.FromMilliseconds(4));

        Assert.Equal(4, timings.Summarize().Worst);
        Assert.Equal(3, timings.Summarize().Average);
    }
}
