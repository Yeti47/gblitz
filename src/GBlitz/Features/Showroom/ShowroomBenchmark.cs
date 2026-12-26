using System.Diagnostics;
using GBlitz.CrossCutting.Diagnostics;
using GBlitz.CrossCutting.Platform;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace GBlitz.Features.Showroom;

/// <summary>Measures how long the showroom takes to draw, without the display limiting it.</summary>
/// <param name="showroom">The gliders.</param>
/// <param name="target">Where they are drawn.</param>
/// <param name="options">How many frames to measure.</param>
/// <param name="logger">Receives the results.</param>
public sealed class ShowroomBenchmark(
    Showroom showroom,
    OffscreenTarget target,
    IOptions<ShowroomOptions> options,
    ILogger<ShowroomBenchmark> logger
)
{
    // the JIT and the driver settle during the first frames
    private const int WarmupFrames = 120;
    private const float SecondsPerFrame = 1 / 60f;

    /// <summary>Measures, logs the results, and saves the screenshot if one is wanted.</summary>
    public void Run()
    {
        var frames = options.Value.BenchmarkFrames;
        var cpu = new FrameTimings(frames);
        var gpu = new FrameTimings(frames);
        var allocated = 0L;
        var collections = 0;
        for (var i = -WarmupFrames; i < frames; i++)
        {
            if (i == 0)
            {
                allocated = GC.GetAllocatedBytesForCurrentThread();
                collections = GC.CollectionCount(0);
            }

            var started = Stopwatch.GetTimestamp();
            showroom.Camera.Update(default, 0, SecondsPerFrame);
            target.TryBegin(out var frame);
            showroom.Draw(frame, i * SecondsPerFrame);
            var recorded = Stopwatch.GetTimestamp();
            target.End(frame);
            if (i >= 0)
            {
                cpu.Add(Stopwatch.GetElapsedTime(started, recorded));
                gpu.Add(Stopwatch.GetElapsedTime(recorded));
            }
        }

        allocated = GC.GetAllocatedBytesForCurrentThread() - allocated;
        logger.LogInformation("CPU, recording a frame: {Timings}", cpu.Summarize());
        logger.LogInformation("GPU, submit to finished: {Timings}", gpu.Summarize());
        logger.LogInformation(
            "Heap: {Bytes:F1} bytes per frame, {Collections} garbage collections",
            (double)allocated / frames,
            GC.CollectionCount(0) - collections
        );
        if (options.Value.Screenshot.Length > 0)
        {
            target.SavePng(options.Value.Screenshot);
            logger.LogInformation("Saved {Path}", options.Value.Screenshot);
        }
    }
}
