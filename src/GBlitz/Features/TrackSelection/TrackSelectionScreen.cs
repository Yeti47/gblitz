using System.Diagnostics;
using GBlitz.CrossCutting.Platform;
using GBlitz.Features.Tracks;

namespace GBlitz.Features.TrackSelection;

/// <summary>Lets the player choose a track in the window. The music of the glider selection goes on.</summary>
/// <param name="selection">What is selected.</param>
/// <param name="view">Shows it.</param>
/// <param name="window">Where it is drawn.</param>
/// <param name="input">The controls.</param>
/// <param name="audio">What is heard.</param>
internal sealed class TrackSelectionScreen(
    TrackSelection selection,
    TrackView view,
    WindowTarget window,
    IMenuInputReader input,
    TrackSelectionAudio audio
)
{
    // After a long pause, or while a track loads, continue where we were instead of jumping ahead.
    private const float MaxFrameSeconds = 0.1f;

    /// <summary>Runs until the player has decided.</summary>
    /// <param name="limit">Ends by itself after this time.</param>
    /// <param name="track">The selected track.</param>
    /// <returns>
    /// <see cref="TrackStep.Finished"/> to race on it, <see cref="TrackStep.Returned"/> to go back to the glider, or
    /// <see cref="TrackStep.Quit"/> to close the game.
    /// </returns>
    public TrackStep Choose(TimeSpan limit, out TrackDesign track)
    {
        selection.Start();
        view.Enter(selection);
        audio.Start();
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
            track = selection.Current;
            audio.Play(step, selection);
            if (step == TrackStep.Moved)
            {
                view.Enter(selection);
            }
            else if (step == TrackStep.Chosen)
            {
                view.Leave();
            }

            view.Update(MathF.Min(elapsed, MaxFrameSeconds));
            audio.Follow(view.HasArrived);
            if (step == TrackStep.None && view.HasLeft && !audio.IsSpeaking)
            {
                // the countdown would have cut off the track's name
                step = TrackStep.Finished;
            }

            if (isVisible)
            {
                view.Draw(frame, selection);
                window.End(frame);
            }
            else
            {
                Thread.Sleep(10); // minimized: don't spin
            }

            if (step is TrackStep.Finished or TrackStep.Returned or TrackStep.Quit)
            {
                return step;
            }

            if (Stopwatch.GetElapsedTime(started, now) >= limit)
            {
                return TrackStep.Quit;
            }
        }
    }
}
