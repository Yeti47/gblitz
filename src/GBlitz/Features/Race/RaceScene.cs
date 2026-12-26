using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.CrossCutting.Platform;
using GBlitz.CrossCutting.Rendering;
using GBlitz.CrossCutting.Rendering.Hud;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Race;

/// <summary>Everything that is visible in a race, except for the HUD.</summary>
internal sealed class RaceScene : IDisposable
{
    private const string GliderModel = "gliders/glider_01.glb";
    private const float ShadowRadius = 60;
    private const float ShadowLead = 35; // most of what is visible is ahead
    private const float HazeDensity = 0.00055f;
    private const float HazeStart = 150;

    private static readonly Vector3 JetColor = new(0.5f, 1.9f, 5.5f);
    private static readonly Vector3 PadColor = new(0.4f, 3.0f, 4.0f);
    private static readonly Vector3 MarkerColor = new(0.1f, 0.9f, 1.3f);

    private readonly Track _track;
    private readonly ISceneRenderer _renderer;
    private readonly GliderEffects _effects;
    private readonly GroundClearance _clearance;
    private readonly GpuModel _landscape;
    private readonly GpuModel _glider;
    private readonly GpuModel _flame;
    private readonly GpuModel _padGlow;
    private readonly GpuModel _marker;
    private readonly SceneModel[] _models;
    private readonly Matrix4x4[] _transforms;

    /// <summary>Loads the glider and builds the track.</summary>
    /// <param name="track">The track.</param>
    /// <param name="loader">Reads the glider.</param>
    /// <param name="uploader">Moves everything to the GPU.</param>
    /// <param name="renderer">Draws it.</param>
    public RaceScene(
        Track track,
        IModelLoader loader,
        IModelUploader uploader,
        ISceneRenderer renderer
    )
    {
        _track = track;
        _renderer = renderer;
        var glider = loader.Load(GliderModel);
        _effects = new GliderEffects(glider.Sockets);
        _clearance = new GroundClearance(glider);
        _glider = uploader.Upload(glider);
        _landscape = uploader.Upload(new TrackModel(track).Build());
        _flame = uploader.Upload(GliderEffects.Cone(JetColor));
        _padGlow = uploader.Upload(GliderEffects.Cone(PadColor));
        _marker = uploader.Upload(GliderEffects.Ring(MarkerColor, inner: 1.7f, outer: 2.1f));
        _models =
        [
            new SceneModel(_landscape, 0, 1),
            new SceneModel(_glider, 1, 1),
            new SceneModel(_marker, 2, 1),
            new SceneModel(_flame, 3, _effects.Jets),
            new SceneModel(_padGlow, 3 + _effects.Jets, _effects.Pads),
        ];
        _transforms = new Matrix4x4[3 + _effects.Jets + _effects.Pads];
        _transforms[0] = Matrix4x4.Identity;
    }

    /// <summary>Lets the effects follow the glider.</summary>
    /// <param name="session">The race.</param>
    /// <param name="seconds">Time since the last update.</param>
    public void Update(RaceSession session, float seconds) =>
        _effects.Update(session.Pose, session.Throttle, seconds);

    /// <summary>Draws the race.</summary>
    /// <param name="frame">The frame to draw into.</param>
    /// <param name="session">The race.</param>
    /// <param name="camera">The viewpoint.</param>
    /// <param name="hud">What to show in front.</param>
    public void Draw(
        in Frame frame,
        RaceSession session,
        in Camera camera,
        ReadOnlySpan<HudQuad> hud
    )
    {
        var pose = session.Pose;
        _transforms[1] = _clearance.Place(pose);
        _transforms[2] = session.Race.Glider.IsAirborne ? LandingMarker(pose.Position) : default;
        _effects.Write(_transforms[1], pose.PadCharge, _transforms.AsSpan(3));
        _renderer.Draw(
            frame,
            new Scene
            {
                Camera = camera,
                Models = _models,
                Transforms = _transforms,
                ShadowCenter = pose.Position + pose.Forward * ShadowLead,
                ShadowRadius = ShadowRadius,
                GroundHeight = TrackModel.GroundHeight,
                HazeDensity = HazeDensity,
                HazeStart = HazeStart,
                Hud = hud,
            }
        );
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _landscape.Dispose();
        _glider.Dispose();
        _flame.Dispose();
        _padGlow.Dispose();
        _marker.Dispose();
    }

    /// <summary>A ring on the track below a flying glider. Without one below, it would fall: no ring.</summary>
    private Matrix4x4 LandingMarker(Vector3 glider)
    {
        if (!_track.TryFindBelow(glider, out var below))
        {
            return default; // scaled to nothing
        }

        var frame = below.Frame;
        var position = frame.Position + frame.Right * below.Lateral + frame.Up * 0.08f;
        return Matrix4x4.CreateWorld(position, -frame.Forward, frame.Up);
    }
}
