using System.Diagnostics;
using GBlitz.CrossCutting.Platform;
using GBlitz.Features.Gliders;

namespace GBlitz.Features.GliderSelection;

/// <summary>Lets the player choose and tune a glider in the window.</summary>
/// <param name="selection">What is selected.</param>
/// <param name="view">Shows it.</param>
/// <param name="window">Where it is drawn.</param>
/// <param name="input">The controls.</param>
/// <param name="audio">What is heard.</param>
internal sealed class GliderSelectionScreen(
    GliderSelection selection,
    SelectionView view,
    WindowTarget window,
    IMenuInputReader input,
    SelectionAudio audio
)
{
    // After a long pause, or while the models load, continue where we were instead of jumping ahead.
    private const float MaxFrameSeconds = 0.1f;

    /// <summary>Runs until the player has decided.</summary>
    /// <param name="limit">Ends by itself after this time.</param>
    /// <param name="isReturning">The player comes back from the track selection: goes on with tuning, right away.</param>
    /// <param name="setup">The glider to race with, if the result is true.</param>
    /// <returns>False to close the game.</returns>
    public bool TryChoose(TimeSpan limit, bool isReturning, out GliderSetup setup)
    {
        if (!isReturning)
        {
            selection.Restart();
            audio.Start();
            view.Enter();
        }

        var started = Stopwatch.GetTimestamp();
        var last = started;
        while (true)
        {
            var isVisible = window.TryBegin(out var frame);
            var user = input.Read();
            var now = Stopwatch.GetTimestamp();
            var elapsed = (float)Stopwatch.GetElapsedTime(last, now).TotalSeconds;
            last = now;
            if (user.ToggleMusic)
            {
                audio.ToggleMusic();
            }

            var step = selection.Handle(user);
            setup = selection.Current;
            audio.Play(step, selection);
            view.Show(step);
            view.Update(selection, user.Turn, MathF.Min(elapsed, MaxFrameSeconds));
            audio.Follow(view.HasArrived);
            if (isVisible)
            {
                view.Draw(frame, selection);
                window.End(frame);
            }
            else
            {
                Thread.Sleep(10); // minimized: don't spin
            }

            if (step == SelectionStep.Finished)
            {
                return true;
            }

            if (step == SelectionStep.Quit || Stopwatch.GetElapsedTime(started, now) >= limit)
            {
                return false;
            }
        }
    }
}
