using System.Numerics;
using GBlitz.CrossCutting.Platform;
using GBlitz.CrossCutting.Rendering;
using GBlitz.CrossCutting.Rendering.Hud;
using GBlitz.Features.Factions;

namespace GBlitz.Features.GliderSelection;

/// <summary>A faction's home on the GPU, with the gliders in it.</summary>
internal sealed class Stage : IDisposable
{
    // the flyers circle far behind the gliders, where all of them are in view
    private static readonly Vector3 FlightCenter = new(4, 6, -75);
    private const float MinDistance = 12;
    private const float DistanceSteps = 3;
    private const float HeightSteps = 1.5f;
    private const float FlightSpeed = 5; // metres per second
    private const float Bank = 0.35f;
    private const float BeatSpeed = 5.5f;
    private const float GoldenAngle = 2.39996f; // spreads any number of them evenly

    private readonly Backdrop _backdrop;
    private readonly GpuModel _scenery;
    private readonly GpuModel _flyer;
    private readonly SceneModel[] _models;
    private readonly Matrix4x4[] _transforms;
    private readonly int _guests;
    private float _time;

    /// <summary>Loads the scenery.</summary>
    /// <param name="backdrop">The place.</param>
    /// <param name="guests">The models to show there, whose transforms change.</param>
    /// <param name="transforms">How many transforms they have.</param>
    /// <param name="uploader">Moves models to the GPU.</param>
    public Stage(
        Backdrop backdrop,
        IEnumerable<SceneModel> guests,
        int transforms,
        IModelUploader uploader
    )
    {
        _backdrop = backdrop;
        _guests = transforms;
        _scenery = uploader.Upload(backdrop.Scenery);
        _flyer = uploader.Upload(backdrop.Flyer);
        _models =
        [
            .. guests,
            new SceneModel(_scenery, transforms, 1),
            new SceneModel(_flyer, transforms + 1, backdrop.Flyers),
        ];
        _transforms = new Matrix4x4[transforms + 1 + backdrop.Flyers];
        _transforms[transforms] = Matrix4x4.Identity;
    }

    /// <summary>Where the guests are. To be filled before every frame.</summary>
    public Span<Matrix4x4> Guests => _transforms.AsSpan(0, _guests);

    /// <summary>Lets time pass.</summary>
    /// <param name="seconds">Time since the last update.</param>
    public void Update(float seconds)
    {
        _time += seconds;
        for (var i = 0; i < _backdrop.Flyers; i++)
        {
            var distance = MinDistance + i * 7 % 13 * DistanceSteps;
            var angle = i * GoldenAngle + _time * FlightSpeed / distance;
            var (sin, cos) = MathF.SinCos(angle);
            // beats its wings for a while, then glides
            var effort = Math.Clamp(MathF.Sin(_time * 0.6f + i * 1.9f) * 2, 0, 1);
            var wings = 0.45f + 0.75f * effort * MathF.Sin(_time * BeatSpeed + i);
            _transforms[_guests + 1 + i] =
                Matrix4x4.CreateScale(1, wings, 1)
                * Matrix4x4.CreateRotationZ(-Bank)
                * Matrix4x4.CreateRotationY(angle + MathF.PI / 2)
                * Matrix4x4.CreateTranslation(
                    FlightCenter
                        + new Vector3(sin * distance, i * 5 % 9 * HeightSteps, cos * distance)
                );
        }
    }

    /// <summary>Draws the place with its guests.</summary>
    /// <param name="renderer">Draws it.</param>
    /// <param name="frame">The frame to draw into.</param>
    /// <param name="camera">The viewpoint.</param>
    /// <param name="hud">What to show in front.</param>
    public void Draw(
        ISceneRenderer renderer,
        in Frame frame,
        in Camera camera,
        ReadOnlySpan<HudQuad> hud
    ) =>
        renderer.Draw(
            frame,
            new Scene
            {
                Camera = camera,
                Models = _models,
                Transforms = _transforms,
                Atmosphere = _backdrop.Atmosphere,
                HazeDensity = _backdrop.HazeDensity,
                GroundHeight = _backdrop.GroundHeight,
                ShadowRadius = 2.2f * Backdrop.CarouselRadius,
                ShadowCenter = -Vector3.UnitZ * Backdrop.CarouselRadius,
                Vignette = 0.4f,
                Hud = hud,
            }
        );

    /// <inheritdoc />
    public void Dispose()
    {
        _scenery.Dispose();
        _flyer.Dispose();
    }
}
