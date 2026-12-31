using System.Numerics;
using GBlitz.CrossCutting.Platform;
using GBlitz.CrossCutting.Rendering;
using GBlitz.CrossCutting.Rendering.Hud;
using GBlitz.Features.Tracks;

namespace GBlitz.Features.TrackSelection;

/// <summary>A flight along the selected track.</summary>
/// <param name="tracks">The tracks.</param>
/// <param name="renderer">Draws them.</param>
internal sealed class TrackScene(TrackModels tracks, ISceneRenderer renderer)
{
    private const float ShadowRadius = 90;
    private const float HazeStart = 150; // as in a race
    private const float Vignette = 0.35f;

    private readonly Lamp[] _nearLamps = new Lamp[TrackLamps.Count];
    private readonly Dictionary<string, Sight> _sights = [];
    private Sight? _sight;
    private float _time; // for what moves by itself

    /// <summary>The track that is shown.</summary>
    public LoadedTrack Track => Current.Track;

    /// <summary>Where on the track the camera is.</summary>
    public Vector3 Place => Current.Flight.Camera.Position;

    private Sight Current =>
        _sight ?? throw new InvalidOperationException("Show a track before using the scene.");

    /// <summary>Changes to another track. Slow the first time.</summary>
    /// <param name="design">The track.</param>
    public void Show(TrackDesign design)
    {
        if (!_sights.TryGetValue(design.Name, out var sight))
        {
            var track = tracks.Get(design);
            sight = new Sight(track);
            _sights.Add(design.Name, sight);
        }

        _sight = sight;
    }

    /// <summary>Lets time pass.</summary>
    /// <param name="seconds">Time since the last update.</param>
    public void Update(float seconds)
    {
        _time += seconds;
        Current.Flight.Update(seconds);
        Current.Creature?.Advance(Current.Flight.Distance, seconds, _time);
    }

    /// <summary>Draws the current moment.</summary>
    /// <param name="frame">The frame to draw into.</param>
    /// <param name="hud">What to show in front.</param>
    public void Draw(in Frame frame, ReadOnlySpan<HudQuad> hud)
    {
        var sight = Current;
        var (track, flight, lamps) = (sight.Track, sight.Flight, sight.Lamps);
        var design = track.Design;
        var camera = flight.Camera;
        sight.Creature?.ShowTo(camera);
        sight.Creature?.Write(sight.Transforms.AsSpan(1));
        var count = lamps.Select(flight.Distance, _nearLamps);
        renderer.Draw(
            frame,
            new Scene
            {
                Camera = camera,
                PreviousCamera = camera,
                Vignette = Vignette,
                Models = sight.Models,
                Transforms = sight.Transforms,
                ShadowCenter = camera.Position,
                ShadowRadius = ShadowRadius,
                Atmosphere = design.Atmosphere,
                Daylight = design.DaylightAt(camera.Position.Y, flight.Distance),
                Lamps = _nearLamps.AsSpan(0, count),
                GroundHeight = design.GroundHeight,
                HazeDensity = design.HazeDensity,
                HazeStart = HazeStart,
                Time = _time,
                Bloom = design.Bloom,
                Hud = hud,
            }
        );
    }

    /// <summary>A track, the flight along it, and everything that is drawn: the track first, then what lives there.</summary>
    private sealed class Sight
    {
        public Sight(LoadedTrack track)
        {
            Track = track;
            Flight = new TrackFlight(track.Track);
            Lamps = new TrackLamps(track.Track, track.Design);
            Creature = track.Design.Creature?.Create(track.Track);

            var models = new List<SceneModel> { new(track.Model, 0, 1) };
            var first = 1;
            foreach (var (model, copies) in track.Creature)
            {
                models.Add(new SceneModel(model, first, copies));
                first += copies;
            }

            Models = [.. models];
            Transforms = new Matrix4x4[first];
            Transforms[0] = Matrix4x4.Identity;
        }

        public LoadedTrack Track { get; }

        public TrackFlight Flight { get; }

        public TrackLamps Lamps { get; }

        public ICreature? Creature { get; }

        public SceneModel[] Models { get; }

        public Matrix4x4[] Transforms { get; }
    }
}
