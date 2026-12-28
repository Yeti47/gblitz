using System.Diagnostics;
using GBlitz.CrossCutting.Diagnostics;
using GBlitz.CrossCutting.Platform;
using GBlitz.Simulation.Gliders;
using Microsoft.Extensions.Logging;

namespace GBlitz.Features.Race;

/// <summary>Lets the player race in the window.</summary>
/// <param name="start">Starts the race.</param>
/// <param name="window">Where it is drawn.</param>
/// <param name="input">The controls.</param>
/// <param name="audio">What is heard.</param>
/// <param name="logger">Receives the setup at the start and the frame times at the end.</param>
internal sealed class RaceGame(
    RaceStarter start,
    WindowTarget window,
    IPilotInputReader input,
    RaceAudio audio,
    ILogger<RaceGame> logger
)
{
    /// <summary>Runs until the player leaves.</summary>
    /// <param name="setup">The player's glider and the track.</param>
    /// <param name="limit">Ends by itself after this time.</param>
    /// <returns>True if the player wants to choose another glider, false to close the game.</returns>
    public bool Run(RaceSetup setup, TimeSpan limit)
    {
        logger.LogInformation(
            "Racing on {Track} with {Glider}: {Stats}",
            setup.Track.Name,
            setup.Glider.Design.Name,
            setup.Glider.Stats
        );
        using var view = start(setup);
        var timings = new FrameTimings(capacity: 5000);
        audio.Start(setup.Track.Music);
        var started = Stopwatch.GetTimestamp();
        var last = started;
        while (true)
        {
            // Waits for the display first and reads the controls after, so what is drawn is as recent as possible.
            var isVisible = window.TryBegin(out var frame);
            var user = input.Read();
            var now = Stopwatch.GetTimestamp();
            var elapsed = Stopwatch.GetElapsedTime(last, now);
            last = now;
            HandleKeys(view, user);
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

            var isOver = user.Quit || Stopwatch.GetElapsedTime(started, now) >= limit;
            if (isOver || user.Leave)
            {
                audio.Pause();
                logger.LogInformation("Time between frames: {Timings}", timings.Summarize());
                return !isOver;
            }
        }
    }

    private void HandleKeys(RaceView view, in PilotInput user)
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

        if (user.CameraTilt != 0)
        {
            view.TiltCamera(user.CameraTilt);
        }

        if (user.CycleCameraTilt)
        {
            view.CycleCameraTilt();
        }
    }
}
