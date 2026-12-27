using System.Numerics;
using GBlitz.CrossCutting.Rendering.Hud;
using GBlitz.Simulation.Races;

namespace GBlitz.Features.Race.Hud;

/// <summary>What the player has to know right now, in the middle.</summary>
/// <param name="canvas">Where it is drawn.</param>
internal sealed class RaceMessages(HudCanvas canvas)
{
    private const double GoSeconds = 1;
    private const double UnlockSeconds = 3;

    /// <summary>Draws the current message, if there is one.</summary>
    /// <param name="race">The race.</param>
    /// <param name="hasGamepad">Name the gamepad's buttons instead of the keyboard's.</param>
    public void Draw(TimeTrial race, bool hasGamepad)
    {
        Span<char> text = stackalloc char[16];
        var center = canvas.Width / 2;
        var middle = canvas.Height / 2;
        switch (race.Phase)
        {
            case RacePhase.Countdown:
                text.TryWrite($"{race.Countdown}", out var length);
                DrawTitle(text[..length], middle - 110, 230, RaceColors.White);
                break;
            case RacePhase.Racing when race.Time.TotalSeconds < GoSeconds:
                DrawTitle("GO!", middle - 110, 230, RaceColors.Ice);
                break;
            case RacePhase.Finished:
                DrawBand(middle - 300, 330, RaceColors.Ice);
                DrawTitle("FINISH", middle - 150, 170, RaceColors.White);
                DrawTitle(RaceTime.Format(race.Time, text), middle - 50, 88, RaceColors.Ice);
                DrawRestart(middle + 4, hasGamepad);
                break;
            case RacePhase.Destroyed:
                DrawBand(middle - 300, 250, RaceColors.Red);
                DrawTitle("DESTROYED", middle - 150, 170, RaceColors.Red);
                DrawRestart(middle - 76, hasGamepad);
                break;
            case RacePhase.Racing
                when race.LapTimes.Count == 1 && race.LapTime.TotalSeconds < UnlockSeconds:
                DrawBand(176, 104, RaceColors.Violet);
                DrawTitle("TURBO UNLOCKED", 254, 76, RaceColors.Violet);
                break;
        }
    }

    private void DrawTitle(ReadOnlySpan<char> text, float baseline, float size, Vector4 color) =>
        canvas.Text(text, canvas.Width / 2, baseline, size, color, HudAlign.Center);

    /// <summary>A dark band across the picture that keeps a message readable.</summary>
    private void DrawBand(float top, float height, Vector4 accent)
    {
        const float width = 1180;
        canvas.Panel(
            (canvas.Width - width) / 2,
            top,
            width,
            height,
            RaceColors.Panel,
            RaceColors.Edge,
            accent
        );
    }

    private void DrawRestart(float baseline, bool hasGamepad) =>
        DrawTitle(
            hasGamepad
                ? "BACK: RACE AGAIN     START: CHANGE GLIDER"
                : "R: RACE AGAIN     ESC: CHANGE GLIDER",
            baseline,
            34,
            RaceColors.White
        );
}
