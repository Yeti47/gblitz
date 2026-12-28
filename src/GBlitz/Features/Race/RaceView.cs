using GBlitz.CrossCutting.Platform;
using GBlitz.CrossCutting.Rendering;
using GBlitz.CrossCutting.Rendering.Hud;
using GBlitz.Features.Race.Hud;
using GBlitz.Simulation.Gliders;
using Microsoft.Extensions.Options;

namespace GBlitz.Features.Race;

/// <summary>A race and everything that shows it, independent of who drives and where it is drawn.</summary>
/// <param name="session">The race.</param>
/// <param name="scene">The world. Disposed together with the view.</param>
/// <param name="canvas">For the HUD.</param>
/// <param name="options">The strength of the motion blur.</param>
internal sealed class RaceView(
    RaceSession session,
    RaceScene scene,
    HudCanvas canvas,
    IOptions<GraphicsOptions> options
) : IDisposable
{
    // The same at every frame rate, or the game would look slower on faster computers.
    private const float ExposureSeconds = 0.018f;
    private const float HardHit = 35; // m/s
    private const float JumpClimbRate = 5;

    private readonly ChaseCamera _camera = new();
    private readonly RaceHud _hud = new(canvas, session.Race.Track);
    private readonly HealthGauge _health = new();
    private readonly float _exposure = ExposureSeconds * Math.Clamp(options.Value.MotionBlur, 0, 1);
    private ImpactWatcher _impacts;
    private RaceCameraView _view;
    private Camera? _shown; // in the last frame
    private Camera _departure; // where the camera was when the glider had dissolved
    private bool _wasAirborne;
    private bool _wasDestroyed;
    private int _turboUses;
    private int _dashes;
    private int _padBoosts;

    /// <summary>The race.</summary>
    public RaceSession Session => session;

    /// <summary>Starts over.</summary>
    public void Restart() => session.Restart();

    /// <summary>Moves the camera closer or away.</summary>
    /// <param name="step">-1 for closer, 1 for farther away.</param>
    public void MoveCamera(int step) => _camera.Move(step);

    /// <summary>Changes to the next camera distance.</summary>
    public void CycleCamera() => _camera.Cycle();

    /// <summary>Makes the camera look down less or more.</summary>
    /// <param name="step">-1 for flatter, 1 for steeper.</param>
    public void TiltCamera(int step) => _camera.Tilt(step);

    /// <summary>Changes to the next camera angle.</summary>
    public void CycleCameraTilt() => _camera.CycleTilt();

    /// <summary>Lets time pass.</summary>
    /// <param name="input">What the player does.</param>
    /// <param name="seconds">Time since the last frame.</param>
    public void Advance(in GliderInput input, double seconds)
    {
        session.Advance(input, seconds);
        ShowEvents(session.Race.Glider);

        var elapsed = (float)seconds;
        _health.Update(session.Race.Glider.Hull, elapsed);
        var previous = _shown ?? _camera.Camera;
        _camera.Update(session.Pose, elapsed);
        var camera = Follow(session.Pose.Teleport);
        _shown = camera;
        var isContinuous = elapsed > 0 && (!_camera.WasCut || session.Pose.Teleport.IsTravelling);
        _view = new RaceCameraView(
            camera,
            previous,
            isContinuous ? _exposure / elapsed : 0,
            _health.Alarm
        );
        scene.Update(session, elapsed);
    }

    /// <summary>Draws the current moment.</summary>
    /// <param name="frame">The frame to draw into.</param>
    /// <param name="hasGamepad">Name the gamepad's buttons instead of the keyboard's.</param>
    public void Draw(in Frame frame, bool hasGamepad)
    {
        _hud.Draw(session, _health, frame.Width, frame.Height, hasGamepad);
        scene.Draw(frame, session, _view, canvas.Quads);
    }

    /// <inheritdoc />
    public void Dispose() => scene.Dispose();

    /// <summary>The camera behind the glider, or on its way to where the glider will appear again.</summary>
    private Camera Follow(Teleport teleport)
    {
        if (teleport.IsTravelling)
        {
            return CameraFlight.Between(_departure, _camera.Camera, teleport.Travel);
        }

        _departure = _camera.Camera;
        return _departure;
    }

    private void ShowEvents(Glider glider)
    {
        if (_impacts.TryGetNew(glider, out var impact))
        {
            var strength = Math.Clamp(impact.Speed / HardHit, 0, 1);
            _camera.Hit(
                impact.Kind == ImpactKind.Landing ? 0.45f * strength : 0.35f + 0.65f * strength
            );
            scene.Show(impact, glider);
        }

        if (glider.Scraping != 0)
        {
            _camera.Hit(0.25f);
        }

        if (glider.IsAirborne && !_wasAirborne && glider.ClimbRate > JumpClimbRate)
        {
            _camera.Hit(0.3f);
        }

        _wasAirborne = glider.IsAirborne;
        if (glider.Turbo.Uses > _turboUses)
        {
            _camera.Hit(0.45f);
        }

        _turboUses = glider.Turbo.Uses;
        if (glider.PadBoost.Uses > _padBoosts)
        {
            _camera.Hit(0.35f);
        }

        _padBoosts = glider.PadBoost.Uses;
        if (glider.SideThrust.Uses > _dashes)
        {
            _camera.Hit(0.07f);
        }

        _dashes = glider.SideThrust.Uses;
        if (glider.Hull.IsDestroyed && !_wasDestroyed)
        {
            _camera.Hit(1);
            scene.Explode(glider);
        }

        _wasDestroyed = glider.Hull.IsDestroyed;
    }
}
