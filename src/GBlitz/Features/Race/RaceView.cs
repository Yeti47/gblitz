using GBlitz.CrossCutting.Platform;
using GBlitz.CrossCutting.Rendering.Hud;
using GBlitz.Simulation.Gliders;

namespace GBlitz.Features.Race;

/// <summary>A race and everything that shows it, independent of who drives and where it is drawn.</summary>
/// <param name="session">The race.</param>
/// <param name="scene">The world.</param>
/// <param name="canvas">For the HUD.</param>
internal sealed class RaceView(RaceSession session, RaceScene scene, HudCanvas canvas)
{
    private readonly ChaseCamera _camera = new();
    private readonly RaceHud _hud = new(canvas);

    /// <summary>Starts over.</summary>
    public void Restart() => session.Restart();

    /// <summary>Lets time pass.</summary>
    /// <param name="input">What the player does.</param>
    /// <param name="seconds">Time since the last frame.</param>
    public void Advance(in GliderInput input, double seconds)
    {
        session.Advance(input, seconds);
        _camera.Update(session.Pose, (float)seconds);
        scene.Update(session, (float)seconds);
    }

    /// <summary>Draws the current moment.</summary>
    /// <param name="frame">The frame to draw into.</param>
    /// <param name="hasGamepad">Explain the gamepad's controls instead of the keyboard's.</param>
    public void Draw(in Frame frame, bool hasGamepad)
    {
        _hud.Draw(session, frame.Width, frame.Height, hasGamepad);
        scene.Draw(frame, session, _camera.Camera, canvas.Quads);
    }
}
