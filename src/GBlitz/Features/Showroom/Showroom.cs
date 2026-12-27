using System.Diagnostics;
using GBlitz.CrossCutting.Models;
using GBlitz.CrossCutting.Platform;
using GBlitz.CrossCutting.Rendering;
using GBlitz.Features.Gliders;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace GBlitz.Features.Showroom;

/// <summary>The gliders on display, ready to be drawn from any angle to any target.</summary>
public sealed class Showroom : IDisposable
{
    // room for the gliders' own size around their centres
    private const float Margin = 6;

    private readonly ISceneRenderer _renderer;
    private readonly GpuModel _model;
    private readonly SceneModel[] _models;
    private readonly StartingGrid _grid;
    private readonly float _shadowRadius;

    /// <summary>Loads the gliders.</summary>
    /// <param name="loader">Reads the model.</param>
    /// <param name="uploader">Moves it to the GPU.</param>
    /// <param name="renderer">Draws it.</param>
    /// <param name="options">What to show.</param>
    /// <param name="logger">Logs what was loaded, and how long it took.</param>
    public Showroom(
        IModelLoader loader,
        IModelUploader uploader,
        ISceneRenderer renderer,
        IOptions<ShowroomOptions> options,
        ILogger<Showroom> logger
    )
    {
        _renderer = renderer;
        var started = Stopwatch.GetTimestamp();
        var glider = GliderRoster.Find(options.Value.Glider);
        _model = uploader.Upload(loader.Load(glider.Model));
        _grid = new StartingGrid(options.Value.Gliders);
        _models = [new SceneModel(_model, 0, options.Value.Gliders)];
        _shadowRadius = _grid.Radius + Margin;
        Camera = new OrbitCamera(9 + _grid.Radius * 1.6f);
        logger.LogInformation(
            "Loaded {Glider} in {Milliseconds:F0} ms: {Triangles} triangles, {TextureMegabytes} MB of textures, shown {Copies}x",
            glider.Name,
            Stopwatch.GetElapsedTime(started).TotalMilliseconds,
            _model.Triangles,
            _model.TextureBytes / 1_000_000,
            options.Value.Gliders
        );
    }

    internal OrbitCamera Camera { get; }

    /// <summary>Draws the gliders.</summary>
    /// <param name="frame">The frame to draw into.</param>
    /// <param name="seconds">Time since the start, for the hover animation.</param>
    public void Draw(in Frame frame, float seconds)
    {
        _grid.Update(seconds);
        _renderer.Draw(
            frame,
            new Scene
            {
                Camera = Camera.Camera,
                Models = _models,
                Transforms = _grid.Transforms,
                ShadowRadius = _shadowRadius,
            }
        );
    }

    /// <inheritdoc />
    public void Dispose() => _model.Dispose();
}
