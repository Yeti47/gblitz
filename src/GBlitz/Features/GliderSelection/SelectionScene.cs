using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.CrossCutting.Platform;
using GBlitz.CrossCutting.Rendering;
using GBlitz.CrossCutting.Rendering.Hud;
using GBlitz.Features.Gliders;

namespace GBlitz.Features.GliderSelection;

/// <summary>All gliders on a carousel, with the selected one in front.</summary>
internal sealed class SelectionScene : IDisposable
{
    private const float FieldOfView = 35 * MathF.PI / 180;
    private const float CarouselRadius = 9;
    private const float CarouselResponse = 7; // per second
    private const float ZoomResponse = 6;
    private const float SpinSpeed = 0.35f; // radians per second
    private const float FirstAngle = 0.75f; // shows the front and one side
    private const float BobHeight = 0.05f;
    private const float BobSpeed = 1.6f;

    // the longest glider is 6.7 m long; closer while tuning, as the attention is on this one glider
    private const float ChoosingWidth = 10;
    private const float TuningWidth = 8.8f;
    private const float CameraHeight = 0.24f; // of the distance
    private const float TargetHeight = -0.45f; // leaves room below for the name

    private const float FloorHeight = -0.87f; // just above the ground
    private const float RingInner = 3.7f;
    private const float RingOuter = 3.82f;
    private const float RingBrightness = 1.6f;

    private readonly ISceneRenderer _renderer;
    private readonly int _count;
    private readonly GpuModel[] _rings;
    private readonly SceneModel[] _models;
    private readonly Matrix4x4[] _transforms;
    private float _turn;
    private float _zoom;
    private float _time;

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
        _models =
        [
            .. GliderRoster.All.Select(
                (design, i) => new SceneModel(gliders.Get(design).Model, i, 1)
            ),
            .. _rings.Select((ring, i) => new SceneModel(ring, _count + i, 1)),
        ];
        _transforms = new Matrix4x4[2 * _count];
    }

    /// <summary>Lets time pass.</summary>
    /// <param name="selection">What is selected.</param>
    /// <param name="seconds">Time since the last update.</param>
    public void Update(GliderSelection selection, float seconds)
    {
        _time += seconds;
        // the short way around, also from the last glider to the first
        var way = MathF.IEEERemainder(selection.Index - _turn, _count);
        _turn += way * (1 - MathF.Exp(-CarouselResponse * seconds));
        _zoom = float.Lerp(
            _zoom,
            selection.IsTuning ? 1 : 0,
            1 - MathF.Exp(-ZoomResponse * seconds)
        );
        for (var i = 0; i < _count; i++)
        {
            var (sin, cos) = MathF.SinCos((i - _turn) * MathF.Tau / _count);
            var place = new Vector3(sin, 0, cos - 1) * CarouselRadius;
            var bob = Vector3.UnitY * (MathF.Sin(_time * BobSpeed + i * 1.7f) * BobHeight);
            _transforms[i] =
                Matrix4x4.CreateRotationY(FirstAngle + _time * SpinSpeed)
                * Matrix4x4.CreateTranslation(place + bob);
            _transforms[_count + i] = Matrix4x4.CreateTranslation(
                place + Vector3.UnitY * FloorHeight
            );
        }
    }

    /// <summary>Draws the gliders.</summary>
    /// <param name="frame">The frame to draw into.</param>
    /// <param name="hud">What to show in front.</param>
    /// <param name="panelWidth">How much of the right side is covered, relative to the frame's height.</param>
    public void Draw(in Frame frame, ReadOnlySpan<HudQuad> hud, float panelWidth)
    {
        _renderer.Draw(
            frame,
            new Scene
            {
                Camera = CameraFor((float)frame.Width / frame.Height, panelWidth),
                Models = _models,
                Transforms = _transforms,
                ShadowRadius = 2 * CarouselRadius,
                ShadowCenter = -Vector3.UnitZ * CarouselRadius,
                Vignette = 0.4f,
                Hud = hud,
            }
        );
    }

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (var ring in _rings)
        {
            ring.Dispose();
        }
    }

    /// <summary>A viewpoint from which the selected glider fills the space next to the panel.</summary>
    private Camera CameraFor(float aspectRatio, float panelWidth)
    {
        var width = float.Lerp(ChoosingWidth, TuningWidth, _zoom);
        var height = width / (aspectRatio - panelWidth);
        var distance = height / 2 / MathF.Tan(FieldOfView / 2);
        var aside = Vector3.UnitX * (height * panelWidth / 2);
        return new Camera(
            aside + new Vector3(0, distance * CameraHeight, distance),
            aside + Vector3.UnitY * TargetHeight,
            FieldOfView
        );
    }
}
