using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.CrossCutting.Platform;
using GBlitz.CrossCutting.Rendering;
using GBlitz.CrossCutting.Rendering.Hud;
using GBlitz.Features.Factions;
using GBlitz.Features.Gliders;

namespace GBlitz.Features.GliderSelection;

/// <summary>All gliders on a carousel at the home of their faction, with the selected one in front.</summary>
internal sealed class SelectionScene : IDisposable
{
    private const float FieldOfView = 35 * MathF.PI / 180;
    private const float CarouselResponse = 7; // per second
    private const float ZoomResponse = 6;
    private const float SpinSpeed = 0.35f; // radians per second
    private const float FirstAngle = 0.75f; // shows the front and one side
    private const float BobHeight = 0.05f;
    private const float BobSpeed = 1.6f;

    // the longest glider is 7.4 m long, and its nose is 4.6 m from the centre; closer while tuning, as the attention is on
    // this one glider
    private const float ChoosingWidth = 10;
    private const float TuningWidth = 8.8f;
    private const float CameraHeight = 0.19f; // of the distance; sees into the pit, but also the sky
    private const float TargetHeight = 0.45f;

    // the flight at the beginning: from above the crest, over the gliders, to the place in front of them
    private const float FlightSeconds = 4.2f;
    private const float HurriedFlight = 4; // times as fast, once the player does something
    private static readonly Vector3 FlightStart = new(0, 15.5f, 3.2f - Backdrop.CarouselRadius);
    private static readonly Vector3 FlightTurn = new(-7, 13, 9);
    private static readonly Vector3 FlightTarget = new(
        0,
        Backdrop.FloorHeight,
        -Backdrop.CarouselRadius
    );

    private const float RingHeight = Backdrop.FloorHeight + 0.03f;
    private const float RingInner = 3.7f;
    private const float RingOuter = 3.82f;
    private const float RingBrightness = 1.6f;

    private readonly ISceneRenderer _renderer;
    private readonly int _count;
    private readonly GpuModel[] _rings;
    private readonly Dictionary<Faction, Stage> _stages = new(
        ReferenceEqualityComparer.Instance // comparing all of their content would be slow
    );
    private Stage _stage;
    private float _turn;
    private float _zoom;
    private float _time;
    private float _flight = 1;
    private bool _isHurried;

    /// <summary>Loads all gliders.</summary>
    /// <param name="gliders">Their models.</param>
    /// <param name="uploader">Moves the light rings below them to the GPU.</param>
    /// <param name="renderer">Draws everything.</param>
    public SelectionScene(GliderModels gliders, IModelUploader uploader, ISceneRenderer renderer)
    {
        _renderer = renderer;
        _count = GliderRoster.All.Count;
        _rings =
        [
            .. GliderRoster.All.Select(design =>
                uploader.Upload(
                    LightShapes.Ring(design.Accent * RingBrightness, RingInner, RingOuter)
                )
            ),
        ];
        SceneModel[] guests =
        [
            .. GliderRoster.All.Select(
                (design, i) => new SceneModel(gliders.Get(design).Model, i, 1)
            ),
            .. _rings.Select((ring, i) => new SceneModel(ring, _count + i, 1)),
        ];
        foreach (var faction in GliderRoster.All.Select(design => design.Faction))
        {
            if (!_stages.ContainsKey(faction))
            {
                _stages.Add(faction, new Stage(faction.Backdrop, guests, guests.Length, uploader));
            }
        }

        _stage = _stages[GliderRoster.All[0].Faction];
    }

    /// <summary>How far the camera has come on its way to the gliders, from 0 to 1.</summary>
    public float Arrival => _flight;

    /// <summary>Starts with a view of the faction's crest from above, and flies to the gliders from there.</summary>
    public void Enter()
    {
        _flight = 0;
        _isHurried = false;
    }

    /// <summary>Gets there sooner, because the player is already busy.</summary>
    public void Hurry() => _isHurried = true;

    /// <summary>Lets time pass.</summary>
    /// <param name="selection">What is selected.</param>
    /// <param name="seconds">Time since the last update.</param>
    public void Update(GliderSelection selection, float seconds)
    {
        _time += seconds;
        _flight = MathF.Min(
            1,
            _flight + seconds / FlightSeconds * (_isHurried ? HurriedFlight : 1)
        );
        // the short way around, also from the last glider to the first
        var way = MathF.IEEERemainder(selection.Index - _turn, _count);
        _turn += way * (1 - MathF.Exp(-CarouselResponse * seconds));
        _zoom = float.Lerp(
            _zoom,
            selection.IsTuning ? 1 : 0,
            1 - MathF.Exp(-ZoomResponse * seconds)
        );
        _stage = _stages[selection.Current.Design.Faction];
        _stage.Update(seconds);
        var transforms = _stage.Guests;
        for (var i = 0; i < _count; i++)
        {
            var (sin, cos) = MathF.SinCos((i - _turn) * MathF.Tau / _count);
            var place = new Vector3(sin, 0, cos - 1) * Backdrop.CarouselRadius;
            var bob = Vector3.UnitY * (MathF.Sin(_time * BobSpeed + i * 1.7f) * BobHeight);
            transforms[i] =
                Matrix4x4.CreateRotationY(FirstAngle + _time * SpinSpeed)
                * Matrix4x4.CreateTranslation(place + bob);
            transforms[_count + i] = Matrix4x4.CreateTranslation(
                place + Vector3.UnitY * RingHeight
            );
        }
    }

    /// <summary>Draws the gliders.</summary>
    /// <param name="frame">The frame to draw into.</param>
    /// <param name="hud">What to show in front.</param>
    /// <param name="panelWidth">How much of the right side is covered, relative to the height of a 16:9 picture.</param>
    public void Draw(in Frame frame, ReadOnlySpan<HudQuad> hud, float panelWidth)
    {
        // the camera shows a narrower picture as if it were 16:9, with more above and below
        var aspectRatio = MathF.Max(Camera.FullAspectRatio, (float)frame.Width / frame.Height);
        var camera = CameraFor(aspectRatio, panelWidth);
        _stage.Draw(_renderer, frame, camera, hud);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (var ring in _rings)
        {
            ring.Dispose();
        }

        foreach (var stage in _stages.Values)
        {
            stage.Dispose();
        }
    }

    /// <summary>A viewpoint from which the selected glider fills the space next to the panel.</summary>
    private Camera CameraFor(float aspectRatio, float panelWidth)
    {
        var width = float.Lerp(ChoosingWidth, TuningWidth, _zoom);
        var height = width / (aspectRatio - panelWidth);
        var distance = height / 2 / MathF.Tan(FieldOfView / 2);
        var aside = Vector3.UnitX * (height * panelWidth / 2);
        var place = aside + new Vector3(0, distance * CameraHeight, distance);
        var target = aside + Vector3.UnitY * TargetHeight;
        // rests above the crest for a moment, and slows down at the end
        var way = Ease(Math.Clamp((_flight - 0.12f) / 0.88f, 0, 1));
        return new Camera(
            Vector3.Lerp(
                Vector3.Lerp(FlightStart, FlightTurn, way),
                Vector3.Lerp(FlightTurn, place, way),
                way
            ),
            Vector3.Lerp(FlightTarget, target, way),
            FieldOfView
        );

        static float Ease(float t) => t * t * t * (t * (t * 6 - 15) + 10);
    }
}
