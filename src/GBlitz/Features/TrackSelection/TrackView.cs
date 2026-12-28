using GBlitz.CrossCutting.Platform;
using GBlitz.CrossCutting.Rendering.Hud;

namespace GBlitz.Features.TrackSelection;

/// <summary>Everything that shows the track selection, independent of who controls it and where it is drawn.</summary>
/// <param name="scene">The selected track.</param>
/// <param name="canvas">For everything in front of it.</param>
internal sealed class TrackView(TrackScene scene, HudCanvas canvas)
{
    private const float FadeSeconds = 0.6f;

    private readonly TrackHud _hud = new(canvas);
    private float _cover; // of black, so that another track doesn't appear out of nowhere

    /// <summary>Fades in.</summary>
    /// <param name="selection">What is selected.</param>
    public void Enter(TrackSelection selection)
    {
        scene.Show(selection.Current);
        _cover = 1;
    }

    /// <summary>Lets time pass.</summary>
    /// <param name="seconds">Time since the last update.</param>
    public void Update(float seconds)
    {
        _cover = MathF.Max(0, _cover - seconds / FadeSeconds);
        scene.Update(seconds);
    }

    /// <summary>Draws the current moment.</summary>
    /// <param name="frame">The frame to draw into.</param>
    /// <param name="selection">What is selected.</param>
    public void Draw(in Frame frame, TrackSelection selection)
    {
        _hud.Draw(selection.Index, scene.Track, scene.Place, _cover, frame.Width, frame.Height);
        scene.Draw(frame, canvas.Quads);
    }
}
