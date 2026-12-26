using System.Diagnostics;
using GBlitz.CrossCutting.Diagnostics;
using GBlitz.CrossCutting.Platform;
using GBlitz.Simulation.Gliders;
using Microsoft.Extensions.Logging;

namespace GBlitz.Features.Race;

/// <summary>Lets the player race in the window.</summary>
/// <param name="view">The race.</param>
/// <param name="window">Where it is drawn.</param>
/// <param name="input">The controls.</param>
/// <param name="audio">What is heard.</param>
/// <param name="logger">Receives the frame times at the end.</param>
internal sealed class RaceGame(
    RaceView view,
    WindowTarget window,
    IPilotInputReader input,
    RaceAudio audio,
    ILogger<RaceGame> logger
)
{
    /// <summary>Runs until the player leaves.</summary>
    /// <param name="limit">Closes by itself after this time.</param>
    public void Run(TimeSpan limit)
    {
        var timings = new FrameTimings(capacity: 5000);
        audio.Start();
        var start = Stopwatch.GetTimestamp();
        var last = start;
        while (true)
        {
            // Waits for the display first and reads the controls after, so what is drawn is as recent as possible.
            var isVisible = window.TryBegin(out var frame);
            var user = input.Read();
            var now = Stopwatch.GetTimestamp();
            var elapsed = Stopwatch.GetElapsedTime(last, now);
            last = now;
            HandleKeys(user);
            if (isVisible)
            {
                view.Advance(
                    new GliderInput(
                        user.Steer,
                        user.Throttle,
                        user.Brake,
                        user.LeftTrigger,
                        user.RightTrigger,
                        user.Pitch,
                        user.Turbo
                    ),
                    elapsed.TotalSeconds
                );
                audio.Update(view.Session, (float)elapsed.TotalSeconds);
                view.Draw(frame, input.HasGamepad);
                window.End(frame);
                timings.Add(elapsed);
            }
            else
            {
                audio.Pause();
                Thread.Sleep(10); // minimized: the race waits
            }

            if (user.Quit || Stopwatch.GetElapsedTime(start, now) >= limit)
            {
                logger.LogInformation("Time between frames: {Timings}", timings.Summarize());
                return;
            }
        }
    }

    private void HandleKeys(in PilotInput user)
    {
        if (user.Restart)
        {
            view.Restart();
        }

        if (user.ToggleMusic)
        {
            audio.ToggleMusic();
        }

        if (user.CameraStep != 0)
        {
            view.MoveCamera(user.CameraStep);
        }

        if (user.CycleCamera)
        {
            view.CycleCamera();
        }
    }
}
