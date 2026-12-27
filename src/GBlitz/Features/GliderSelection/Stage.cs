using System.Numerics;
using GBlitz.CrossCutting.Platform;
using GBlitz.CrossCutting.Rendering;
using GBlitz.CrossCutting.Rendering.Hud;
using GBlitz.Features.Factions;

namespace GBlitz.Features.GliderSelection;

/// <summary>A faction's home on the GPU, with the gliders in it.</summary>
internal sealed class Stage : IDisposable
{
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
            _transforms[_guests + 1 + i] = _backdrop.Flight(i, _time);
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
