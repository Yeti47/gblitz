using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.CrossCutting.Platform;
using GBlitz.CrossCutting.Rendering;
using GBlitz.CrossCutting.Rendering.Hud;
using GBlitz.Features.Gliders;
using GBlitz.Features.Tracks;
using GBlitz.Simulation.Gliders;

namespace GBlitz.Features.Race;

/// <summary>Everything that is visible in a race, except for the HUD.</summary>
internal sealed class RaceScene : IDisposable
{
    private const float ShadowRadius = 60;
    private const float ShadowLead = 35; // most of what is visible is ahead
    private const float HazeStart = 150;
    private const float Vignette = 0.45f; // at full speed
    private const float FullSpeed = 160;
    private const int GliderIndex = 1; // among the models

    // The screens' pictures of the race: about 10 a second, from ahead of the glider, a little to one side and above.
    private const float FeedInterval = 0.1f;
    private const float FeedAhead = 11;
    private const float FeedAside = 6;
    private const float FeedAbove = 3.5f;
    private const float FeedFieldOfView = 0.75f; // radians
    private static readonly Vector3 PetalColor = new(2.6f, 0.45f, 1.3f);

    private static readonly Vector3 TurboColor = new(4.2f, 0.9f, 5.5f);
    private static readonly Vector3 PadColor = new(0.4f, 3.0f, 4.0f);
    private static readonly Vector3 SparkColor = new(9, 3.6f, 0.8f);
    private static readonly Vector3 FireColor = new(2.1f, 0.5f, 0.05f); // adds up where fireballs overlap
    private static readonly Vector3 CyanColor = new(0.02f, 1.9f, 3.0f);
    private static readonly Vector3 WhiteColor = new(6, 7, 7);
    private static readonly Vector3 MarkerColor = new(0.1f, 0.9f, 1.3f);

    private readonly LoadedTrack _track;
    private readonly TrackLamps _lamps;
    private readonly Lamp[] _nearLamps = new Lamp[TrackLamps.Count];
    private readonly ISceneRenderer _renderer;
    private readonly GliderEffects _effects;
    private readonly GroundClearance _clearance;
    private readonly AirParticles _air;
    private readonly Sparks _sparks = new();
    private readonly Explosion _explosion = new();
    private readonly TeleportParticles _teleport;
    private readonly GpuModel _glider;
    private readonly GpuModel _flame;
    private readonly GpuModel _turboFlame;
    private readonly GpuModel _padGlow;
    private readonly GpuModel _marker;
    private readonly GpuModel _airStreak;
    private readonly GpuModel _spark;
    private readonly GpuModel _fireball;
    private readonly GpuModel _cyanBit;
    private readonly GpuModel _whiteBit;
    private readonly SceneModel[] _models;
    private readonly Matrix4x4[] _transforms;
    private readonly int _firstStreak;
    private readonly int _firstSpark;
    private readonly int _firstBit;
    private float _time; // for what moves by itself
    private float _untilFeed;
    private bool _isFeedDue;
    private float _lapPlace;
    private readonly ICreature? _creature;
    private readonly int _firstOfCreature;
    private readonly int _creatureCopies;

    /// <summary>Loads the glider.</summary>
    /// <param name="track">The track.</param>
    /// <param name="design">The glider.</param>
    /// <param name="gliders">The gliders' models.</param>
    /// <param name="uploader">Moves everything to the GPU.</param>
    /// <param name="renderer">Draws it.</param>
    public RaceScene(
        LoadedTrack track,
        GliderDesign design,
        GliderModels gliders,
        IModelUploader uploader,
        ISceneRenderer renderer
    )
    {
        _track = track;
        _lamps = new TrackLamps(track.Track, track.Design);
        _renderer = renderer;
        var glider = gliders.Get(design);
        _effects = new GliderEffects(glider.Data.Sockets);
        _clearance = new GroundClearance(glider.Data);
        _teleport = new TeleportParticles(glider.Data);
        _glider = glider.Model;
        _flame = uploader.Upload(LightShapes.Cone(design.JetColor));
        _turboFlame = uploader.Upload(LightShapes.Cone(TurboColor));
        _padGlow = uploader.Upload(LightShapes.Cone(PadColor));
        _marker = uploader.Upload(LightShapes.Ring(MarkerColor, inner: 1.7f, outer: 2.1f));
        _air = new AirParticles(track.Design.HasPetals);
        _airStreak = uploader.Upload(
            track.Design.HasPetals
                ? LightShapes.Petal(PetalColor)
                : LightShapes.Streak(track.Design.Particles)
        );
        _spark = uploader.Upload(LightShapes.Streak(SparkColor));
        _fireball = uploader.Upload(LightShapes.Disc(FireColor));
        _cyanBit = uploader.Upload(LightShapes.Square(CyanColor));
        _whiteBit = uploader.Upload(LightShapes.Square(WhiteColor));
        _firstStreak = 3 + _effects.Count;
        _firstSpark = _firstStreak + AirParticles.Count;
        _firstBit = _firstSpark + Sparks.Count + Explosion.Count;
        _creature = track.Design.Creature?.Create(track.Track);
        _creatureCopies = track.Creature.Sum(part => part.Copies);
        _firstOfCreature = _firstBit + TeleportParticles.Count;
        _models =
        [
            new SceneModel(track.Model, 0, 1),
            new SceneModel(_glider, 1, 1) { MovesWithCamera = true },
            new SceneModel(_marker, 2, 1),
            new SceneModel(_flame, 3, _effects.Jets),
            new SceneModel(_padGlow, 3 + _effects.Jets, _effects.Pads),
            new SceneModel(_turboFlame, 3 + _effects.Jets + _effects.Pads, _effects.Jets),
            new SceneModel(_airStreak, _firstStreak, AirParticles.Count),
            new SceneModel(_spark, _firstSpark, Sparks.Count),
            new SceneModel(_fireball, _firstSpark + Sparks.Count, Explosion.Count),
            new SceneModel(_cyanBit, _firstBit, TeleportParticles.CyanCount),
            new SceneModel(
                _whiteBit,
                _firstBit + TeleportParticles.CyanCount,
                TeleportParticles.WhiteCount
            ),
        ];
        var first = _firstOfCreature;
        foreach (var (model, copies) in track.Creature)
        {
            _models = [.. _models, new SceneModel(model, first, copies)];
            first += copies;
        }

        _transforms = new Matrix4x4[_firstOfCreature + _creatureCopies];
        _transforms[0] = Matrix4x4.Identity;
    }

    /// <summary>Lets the effects follow the glider.</summary>
    /// <param name="session">The race.</param>
    /// <param name="seconds">Time since the last update.</param>
    public void Update(RaceSession session, float seconds)
    {
        _time += seconds;
        // in the air, the glider's place on the lap stands still until it lands: estimate it
        var glider = session.Race.Glider;
        _lapPlace = glider.IsAirborne ? _lapPlace + glider.Speed * seconds : glider.Distance;
        _creature?.Advance(_lapPlace, seconds, glider.Clock);
        _untilFeed -= seconds;
        if (_untilFeed <= 0)
        {
            (_isFeedDue, _untilFeed) = (true, FeedInterval);
        }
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
        _transforms[2] = session.Race.Glider.IsAirborne ? LandingMarker(pose) : default;
        var cameraDistance = Vector3.Distance(view.Camera.Position, pose.Position);
        _effects.Write(_transforms[1], pose.PadCharge, cameraDistance, _transforms.AsSpan(3));
        _air.Write(
            view.Camera.Position,
            pose.Travel,
            pose.Speed,
            _time,
            _transforms.AsSpan(_firstStreak)
        );
        _sparks.Write(session.Race.Glider.Velocity, _transforms.AsSpan(_firstSpark));
        _explosion.Write(
            pose.Position,
            view.Camera.Position,
            _transforms.AsSpan(_firstSpark + Sparks.Count)
        );
        ShowTeleport(pose, view.Camera);
        if (session.Race.Glider.Hull.IsDestroyed)
        {
            _transforms.AsSpan(1, _firstStreak - 1).Clear(); // the glider and everything attached to it
        }

        _creature?.ShowTo(view.Camera);
        _creature?.Write(_transforms.AsSpan(_firstOfCreature, _creatureCopies));
        var world = _track.Design;
        var lamps = _lamps.Select(session.Race.Glider.Distance, _nearLamps);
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
                Atmosphere = world.Atmosphere,
                Daylight = world.DaylightAt(pose.Position.Y, session.Race.Glider.Distance),
                Lamps = _nearLamps.AsSpan(0, lamps),
                GroundHeight = world.GroundHeight,
                HazeDensity = world.HazeDensity,
                HazeStart = HazeStart,
                Time = _time,
                Bloom = world.Bloom,
                Feed = TakeFeed(pose),
                ShowsFeed = world.HasLiveScreens,
                Hud = hud,
            }
        );
    }

    /// <summary>Where the screens' next picture is taken from, when it is time for one.</summary>
    private Camera? TakeFeed(in GliderPose pose)
    {
        if (!_isFeedDue || !_track.Design.HasLiveScreens)
        {
            return null;
        }

        _isFeedDue = false;
        var right = Vector3.Cross(pose.Forward, pose.GravityUp);
        var place =
            pose.Position
            + pose.Forward * FeedAhead
            + right * FeedAside
            + pose.GravityUp * FeedAbove;
        return new Camera(place, pose.Position, FeedFieldOfView) { Up = pose.GravityUp };
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _flame.Dispose();
        _turboFlame.Dispose();
        _padGlow.Dispose();
        _marker.Dispose();
        _airStreak.Dispose();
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
            _transforms[2] = Matrix4x4.CreateScale(MathF.Sqrt(absence)) * LandingMarker(pose);
        }
    }

    /// <summary>A ring on the track below a flying glider. Without one below, it would fall: no ring.</summary>
    private Matrix4x4 LandingMarker(in GliderPose pose)
    {
        if (!_track.Track.TryFindBelow(pose.Position, pose.GravityUp, out var below))
        {
            return default; // scaled to nothing
        }

        var frame = below.Frame;
        var position = frame.Position + frame.Up * 0.08f;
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
