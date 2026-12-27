using System.Diagnostics;
using GBlitz.CrossCutting.Diagnostics;
using GBlitz.CrossCutting.Platform;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace GBlitz.Features.Race;

/// <summary>Measures how long a race takes to simulate and draw, with the autopilot driving. Also takes pictures.</summary>
/// <param name="start">Starts the race.</param>
/// <param name="target">Where it is drawn.</param>
/// <param name="options">What to measure.</param>
/// <param name="logger">Receives the results.</param>
internal sealed class RaceBenchmark(
    RaceStarter start,
    OffscreenTarget target,
    IOptions<RaceOptions> options,
    ILogger<RaceBenchmark> logger
)
{
    private const double SecondsPerFrame = 1 / 60.0;

    /// <summary>Measures, logs the results, and saves the screenshot if one is wanted.</summary>
    public void Run()
    {
        using var view = start(options.Value.ToSetup());
        for (var time = 0.0; time < options.Value.BenchmarkStart; time += SecondsPerFrame)
        {
            view.Advance(default, SecondsPerFrame);
        }

        var frames = options.Value.BenchmarkFrames;
        var cpu = new FrameTimings(frames);
        var gpu = new FrameTimings(frames);
        var allocated = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < frames; i++)
        {
            var started = Stopwatch.GetTimestamp();
            view.Advance(default, SecondsPerFrame);
            target.TryBegin(out var frame);
            view.Draw(frame, hasGamepad: false);
            var recorded = Stopwatch.GetTimestamp();
            target.End(frame);
            cpu.Add(Stopwatch.GetElapsedTime(started, recorded));
            gpu.Add(Stopwatch.GetElapsedTime(recorded));
        }

        allocated = GC.GetAllocatedBytesForCurrentThread() - allocated;
        logger.LogInformation("CPU, simulating and recording a frame: {Timings}", cpu.Summarize());
        logger.LogInformation("GPU, submit to finished: {Timings}", gpu.Summarize());
        logger.LogInformation("Heap: {Bytes:F1} bytes per frame", (double)allocated / frames);
        if (options.Value.Screenshot.Length > 0)
        {
            target.SavePng(options.Value.Screenshot);
            logger.LogInformation("Saved {Path}", options.Value.Screenshot);
        }
    }
}
