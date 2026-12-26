using System.Diagnostics;
using GBlitz.CrossCutting.Diagnostics;
using GBlitz.CrossCutting.Platform;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace GBlitz.Features.Showroom;

/// <summary>Shows the gliders in the window. Drag to look around, scroll to zoom, Escape to leave.</summary>
/// <param name="showroom">The gliders.</param>
/// <param name="window">Where they are drawn.</param>
/// <param name="input">Moves the camera.</param>
/// <param name="options">When to close by itself.</param>
/// <param name="logger">Receives the frame times when the user leaves.</param>
public sealed class ShowroomViewer(
    Showroom showroom,
    WindowTarget window,
    IViewerInputReader input,
    IOptions<ShowroomOptions> options,
    ILogger<ShowroomViewer> logger
)
{
    private static readonly TimeSpan TitleInterval = TimeSpan.FromSeconds(1);

    /// <summary>Runs until the user leaves.</summary>
    public void Run()
    {
        var timings = new FrameTimings(capacity: 1000);
        var limit =
            options.Value.Seconds > 0
                ? TimeSpan.FromSeconds(options.Value.Seconds)
                : TimeSpan.MaxValue;
        var start = Stopwatch.GetTimestamp();
        var lastFrame = start;
        var lastTitle = start;
        while (true)
        {
            var now = Stopwatch.GetTimestamp();
            var elapsed = Stopwatch.GetElapsedTime(lastFrame, now);
            lastFrame = now;
            var user = input.Read();
            if (user.Quit || Stopwatch.GetElapsedTime(start, now) >= limit)
            {
                logger.LogInformation("Time between frames: {Timings}", timings.Summarize());
                return;
            }

            showroom.Camera.Update(user.Drag, user.Zoom, (float)elapsed.TotalSeconds);
            if (!window.TryBegin(out var frame))
            {
                Thread.Sleep(10); // minimized: don't spin
                continue;
            }

            showroom.Draw(frame, (float)Stopwatch.GetElapsedTime(start, now).TotalSeconds);
            window.End(frame);

            timings.Add(elapsed);
            if (Stopwatch.GetElapsedTime(lastTitle, now) >= TitleInterval)
            {
                var summary = timings.Summarize();
                window.SetTitle($"G-Blitz | {1000 / summary.Average:F0} fps | {summary}");
                lastTitle = now;
            }
        }
    }
}
