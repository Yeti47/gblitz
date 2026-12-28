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

    private readonly SceneModel[] _models = new SceneModel[1];
    private readonly Matrix4x4[] _transforms = [Matrix4x4.Identity];
    private readonly Lamp[] _nearLamps = new Lamp[TrackLamps.Count];
    private readonly Dictionary<string, Sight> _sights = [];
    private Sight? _sight;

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
            sight = new Sight(
                track,
                new TrackFlight(track.Track),
                new TrackLamps(track.Track, design.LampLight)
            );
            _sights.Add(design.Name, sight);
        }

        _sight = sight;
        _models[0] = new SceneModel(sight.Track.Model, 0, 1);
    }

    /// <summary>Lets time pass.</summary>
    /// <param name="seconds">Time since the last update.</param>
    public void Update(float seconds) => Current.Flight.Update(seconds);

    /// <summary>Draws the current moment.</summary>
    /// <param name="frame">The frame to draw into.</param>
    /// <param name="hud">What to show in front.</param>
    public void Draw(in Frame frame, ReadOnlySpan<HudQuad> hud)
    {
        var (track, flight, lamps) = Current;
        var design = track.Design;
        var camera = flight.Camera;
        var count = lamps.Select(flight.Distance, _nearLamps);
        renderer.Draw(
            frame,
            new Scene
            {
                Camera = camera,
                PreviousCamera = camera,
                Vignette = Vignette,
                Models = _models,
                Transforms = _transforms,
                ShadowCenter = camera.Position,
                ShadowRadius = ShadowRadius,
                Atmosphere = design.Atmosphere,
                Daylight = design.DaylightAt(camera.Position.Y),
                Lamps = _nearLamps.AsSpan(0, count),
                GroundHeight = design.GroundHeight,
                HazeDensity = design.HazeDensity,
                HazeStart = HazeStart,
                Hud = hud,
            }
        );
    }

    private sealed record Sight(LoadedTrack Track, TrackFlight Flight, TrackLamps Lamps);
}
