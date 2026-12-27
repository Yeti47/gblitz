using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.CrossCutting.Platform;
using GBlitz.CrossCutting.Rendering;
using GBlitz.CrossCutting.Rendering.Hud;
using GBlitz.Features.Gliders;
using GBlitz.Simulation.Gliders;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Race;

/// <summary>Everything that is visible in a race, except for the HUD.</summary>
internal sealed class RaceScene : IDisposable
{
    private const float ShadowRadius = 60;
    private const float ShadowLead = 35; // most of what is visible is ahead
    private const float HazeDensity = 0.00055f;
    private const float HazeStart = 150;
    private const float Vignette = 0.45f; // at full speed
    private const float FullSpeed = 160;
    private const int GliderIndex = 1; // among the models

    private static readonly Vector3 TurboColor = new(4.2f, 0.9f, 5.5f);
    private static readonly Vector3 PadColor = new(0.4f, 3.0f, 4.0f);
    private static readonly Vector3 IceColor = new(1.1f, 1.35f, 1.6f);
    private static readonly Vector3 SparkColor = new(9, 3.6f, 0.8f);
    private static readonly Vector3 FireColor = new(2.1f, 0.5f, 0.05f); // adds up where fireballs overlap
    private static readonly Vector3 CyanColor = new(0.02f, 1.9f, 3.0f);
    private static readonly Vector3 WhiteColor = new(6, 7, 7);
    private static readonly Vector3 MarkerColor = new(0.1f, 0.9f, 1.3f);

    // matches the light in assets/skies/frostline.png, only with a higher sun, or everything would lie in shadow
    private static readonly Atmosphere Dawn = new()
    {
        SunDirection = new Vector3(0.62f, 0.36f, 0.62f),
        Sun = new Vector3(5.0f, 3.7f, 2.8f),
        Zenith = new Vector3(0.10f, 0.25f, 0.36f),
        Horizon = new Vector3(0.40f, 0.46f, 0.55f),
        Below = new Vector3(0.05f, 0.07f, 0.09f),
    };

    private readonly Track _track;
    private readonly ISceneRenderer _renderer;
    private readonly GliderEffects _effects;
    private readonly GroundClearance _clearance;
    private readonly IceParticles _ice = new();
    private readonly Sparks _sparks = new();
    private readonly Explosion _explosion = new();
    private readonly TeleportParticles _teleport;
    private readonly GpuModel _landscape;
    private readonly GpuModel _glider;
    private readonly GpuModel _flame;
    private readonly GpuModel _turboFlame;
    private readonly GpuModel _padGlow;
    private readonly GpuModel _marker;
    private readonly GpuModel _iceStreak;
    private readonly GpuModel _spark;
    private readonly GpuModel _fireball;
    private readonly GpuModel _cyanBit;
    private readonly GpuModel _whiteBit;
    private readonly SceneModel[] _models;
    private readonly Matrix4x4[] _transforms;
    private readonly int _firstIce;
    private readonly int _firstSpark;
    private readonly int _firstBit;

    /// <summary>Loads the glider and builds the track.</summary>
    /// <param name="track">The track.</param>
    /// <param name="design">The glider.</param>
    /// <param name="gliders">The gliders' models.</param>
    /// <param name="uploader">Moves everything to the GPU.</param>
    /// <param name="renderer">Draws it.</param>
    public RaceScene(
        Track track,
        GliderDesign design,
        GliderModels gliders,
        IModelUploader uploader,
        ISceneRenderer renderer
    )
    {
        _track = track;
        _renderer = renderer;
        var glider = gliders.Get(design);
        _effects = new GliderEffects(glider.Data.Sockets);
        _clearance = new GroundClearance(glider.Data);
        _teleport = new TeleportParticles(glider.Data);
        _glider = glider.Model;
        _landscape = uploader.Upload(new TrackModel(track).Build());
        _flame = uploader.Upload(LightShapes.Cone(design.JetColor));
        _turboFlame = uploader.Upload(LightShapes.Cone(TurboColor));
        _padGlow = uploader.Upload(LightShapes.Cone(PadColor));
        _marker = uploader.Upload(LightShapes.Ring(MarkerColor, inner: 1.7f, outer: 2.1f));
        _iceStreak = uploader.Upload(LightShapes.Streak(IceColor));
        _spark = uploader.Upload(LightShapes.Streak(SparkColor));
        _fireball = uploader.Upload(LightShapes.Disc(FireColor));
        _cyanBit = uploader.Upload(LightShapes.Square(CyanColor));
        _whiteBit = uploader.Upload(LightShapes.Square(WhiteColor));
        _firstIce = 3 + _effects.Count;
        _firstSpark = _firstIce + IceParticles.Count;
        _firstBit = _firstSpark + Sparks.Count + Explosion.Count;
        _models =
        [
            new SceneModel(_landscape, 0, 1),
            new SceneModel(_glider, 1, 1) { MovesWithCamera = true },
            new SceneModel(_marker, 2, 1),
            new SceneModel(_flame, 3, _effects.Jets),
            new SceneModel(_padGlow, 3 + _effects.Jets, _effects.Pads),
            new SceneModel(_turboFlame, 3 + _effects.Jets + _effects.Pads, _effects.Jets),
            new SceneModel(_iceStreak, _firstIce, IceParticles.Count),
            new SceneModel(_spark, _firstSpark, Sparks.Count),
            new SceneModel(_fireball, _firstSpark + Sparks.Count, Explosion.Count),
            new SceneModel(_cyanBit, _firstBit, TeleportParticles.CyanCount),
            new SceneModel(
                _whiteBit,
                _firstBit + TeleportParticles.CyanCount,
                TeleportParticles.WhiteCount
            ),
        ];
        _transforms = new Matrix4x4[_firstBit + TeleportParticles.Count];
        _transforms[0] = Matrix4x4.Identity;
    }

    /// <summary>Lets the effects follow the glider.</summary>
    /// <param name="session">The race.</param>
    /// <param name="seconds">Time since the last update.</param>
    public void Update(RaceSession session, float seconds)
    {
        var isTurbo = session.Race.Glider.Turbo.IsActive;
        _effects.Update(session.Pose, session.Throttle, isTurbo, seconds);
        _sparks.Update(session.Race.Glider, seconds);
        _explosion.Update(seconds);
    }

    /// <summary>Shows a collision.</summary>
    /// <param name="impact">The collision.</param>
    /// <param name="glider">The glider.</param>
    public void Show(in Impact impact, Glider glider)
    {
        if (impact.Kind != ImpactKind.Landing)
        {
            _sparks.Burst(impact, glider.Velocity);
        }
    }

    /// <summary>Shows the end of a glider.</summary>
    /// <param name="glider">The glider.</param>
    public void Explode(Glider glider)
    {
        _explosion.Start();
        _sparks.Explode(glider.Position, glider.Velocity);
    }

    /// <summary>Draws the race.</summary>
    /// <param name="frame">The frame to draw into.</param>
    /// <param name="session">The race.</param>
    /// <param name="view">The viewpoint.</param>
    /// <param name="hud">What to show in front.</param>
    public void Draw(
        in Frame frame,
        RaceSession session,
        in RaceCameraView view,
        ReadOnlySpan<HudQuad> hud
    )
    {
        var pose = session.Pose;
        _transforms[1] = _clearance.Place(pose);
        _transforms[2] = session.Race.Glider.IsAirborne ? LandingMarker(pose.Position) : default;
        var cameraDistance = Vector3.Distance(view.Camera.Position, pose.Position);
        _effects.Write(_transforms[1], pose.PadCharge, cameraDistance, _transforms.AsSpan(3));
        _ice.Write(view.Camera.Position, pose.Travel, pose.Speed, _transforms.AsSpan(_firstIce));
        _sparks.Write(session.Race.Glider.Velocity, _transforms.AsSpan(_firstSpark));
        _explosion.Write(
            pose.Position,
            view.Camera.Position,
            _transforms.AsSpan(_firstSpark + Sparks.Count)
        );
        ShowTeleport(pose, view.Camera);
        if (session.Race.Glider.Hull.IsDestroyed)
        {
            _transforms.AsSpan(1, _firstIce - 1).Clear(); // the glider and everything attached to it
        }

        _renderer.Draw(
            frame,
            new Scene
            {
                Camera = view.Camera,
                PreviousCamera = view.Previous,
                Shutter = view.Shutter,
                Vignette = Vignette * Math.Clamp(pose.Speed / FullSpeed, 0, 1),
                Alarm = view.Alarm,
                Models = _models,
                Transforms = _transforms,
                ShadowCenter = pose.Position + pose.Forward * ShadowLead,
                ShadowRadius = ShadowRadius,
                Atmosphere = Dawn,
                GroundHeight = TrackModel.GroundHeight - 1, // hidden by the ice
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
        _flame.Dispose();
        _turboFlame.Dispose();
        _padGlow.Dispose();
        _marker.Dispose();
        _iceStreak.Dispose();
        _spark.Dispose();
        _fireball.Dispose();
        _cyanBit.Dispose();
        _whiteBit.Dispose();
    }

    /// <summary>Takes the glider apart after a fall, and puts it together again.</summary>
    private void ShowTeleport(in GliderPose pose, in Camera camera)
    {
        var absence = pose.Teleport.Absence;
        _models[GliderIndex] = _models[GliderIndex] with
        {
            Dissolved = TeleportParticles.Dissolved(absence),
        };
        _teleport.Write(_transforms[1], absence, camera, _transforms.AsSpan(_firstBit));
        if (!pose.Teleport.IsActive)
        {
            return;
        }

        _transforms.AsSpan(3, _effects.Count).Clear(); // no power for the jets and pads
        if (pose.Teleport.IsTravelling)
        {
            _transforms[1] = default;
        }
        else if (pose.Teleport.HasMoved)
        {
            // shows where it will be, and shrinks as it takes shape
            _transforms[2] =
                Matrix4x4.CreateScale(MathF.Sqrt(absence)) * LandingMarker(pose.Position);
        }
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

/// <summary>What the camera sees, and how it got there.</summary>
/// <param name="Camera">The viewpoint.</param>
/// <param name="Previous">The viewpoint in the previous frame.</param>
/// <param name="Shutter">How long the shutter is open, relative to the time since then. 0 is without motion blur.</param>
/// <param name="Alarm">How red the edges of the picture are, from 0 to 1.</param>
internal readonly record struct RaceCameraView(
    Camera Camera,
    Camera Previous,
    float Shutter,
    float Alarm
);
