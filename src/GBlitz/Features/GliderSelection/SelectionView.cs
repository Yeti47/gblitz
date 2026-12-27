using GBlitz.CrossCutting.Platform;
using GBlitz.CrossCutting.Rendering.Hud;

namespace GBlitz.Features.GliderSelection;

/// <summary>Everything that shows the selection, independent of who controls it and where it is drawn.</summary>
/// <param name="scene">The gliders.</param>
/// <param name="canvas">For everything in front of them.</param>
internal sealed class SelectionView(SelectionScene scene, HudCanvas canvas)
{
    private const float RefusalSeconds = 1.6f;
    private const float HudStart = 0.72f; // of the flight

    private readonly SelectionHud _hud = new(canvas);
    private float _refusal;

    /// <summary>The camera has arrived at the gliders.</summary>
    public bool HasArrived => scene.Arrival >= 1;

    /// <summary>Starts with a flight to the gliders.</summary>
    public void Enter() => scene.Enter();

    /// <summary>Shows what the player has just done.</summary>
    /// <param name="step">What it led to.</param>
    public void Show(SelectionStep step)
    {
        if (step != SelectionStep.None)
        {
            _refusal = step == SelectionStep.Refused ? 1 : 0;
            scene.Hurry();
        }
    }

    /// <summary>Lets time pass.</summary>
    /// <param name="selection">What is selected.</param>
    /// <param name="turn">How the player turns the selected glider, from -1 to 1.</param>
    /// <param name="seconds">Time since the last update.</param>
    public void Update(GliderSelection selection, float turn, float seconds)
    {
        _refusal = MathF.Max(0, _refusal - seconds / RefusalSeconds);
        scene.Update(selection, turn, seconds);
    }

    /// <summary>Draws the current moment.</summary>
    /// <param name="frame">The frame to draw into.</param>
    /// <param name="selection">What is selected.</param>
    public void Draw(in Frame frame, GliderSelection selection)
    {
        var opacity = Math.Clamp((scene.Arrival - HudStart) / (1 - HudStart), 0, 1);
        _hud.Draw(selection, _refusal, frame.Width, frame.Height, opacity);
        scene.Draw(frame, canvas.Quads, SelectionHud.PanelWidth / HudCanvas.MinHeight);
    }
}
