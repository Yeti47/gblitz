using GBlitz.CrossCutting.Models;
using GBlitz.CrossCutting.Rendering;

namespace GBlitz.Features.Gliders;

/// <summary>
/// The gliders' models. Each one is loaded when it is needed for the first time and then kept, because loading takes
/// almost half a second.
/// </summary>
/// <param name="loader">Reads the files.</param>
/// <param name="uploader">Moves them to the GPU.</param>
public sealed class GliderModels(IModelLoader loader, IModelUploader uploader) : IDisposable
{
    private readonly Dictionary<string, LoadedGlider> _loaded = [];

    /// <summary>Gets a glider's model. Slow the first time.</summary>
    /// <param name="design">The glider.</param>
    /// <returns>The model, which stays the property of this class.</returns>
    public LoadedGlider Get(GliderDesign design)
    {
        if (!_loaded.TryGetValue(design.Model, out var glider))
        {
            var data = loader.Load(design.Model);
            glider = new LoadedGlider(data, uploader.Upload(data));
            _loaded.Add(design.Model, glider);
        }

        return glider;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (var glider in _loaded.Values)
        {
            glider.Model.Dispose();
        }

        _loaded.Clear();
    }
}

/// <summary>A glider's model.</summary>
/// <param name="Data">Its shape and sockets, for calculations.</param>
/// <param name="Model">The same on the GPU, for drawing.</param>
public sealed record LoadedGlider(ModelData Data, GpuModel Model);
