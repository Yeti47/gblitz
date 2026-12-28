using GBlitz.CrossCutting.Models;
using GBlitz.CrossCutting.Rendering;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks;

/// <summary>
/// The tracks and their surroundings. Each one is generated once and then kept, because that takes up to a second.
/// </summary>
/// <param name="uploader">Moves them to the GPU.</param>
public sealed class TrackModels(IModelUploader uploader) : IDisposable
{
    private readonly Dictionary<string, Task<(Track Track, ModelData Data)>> _generated = [];
    private readonly Dictionary<string, LoadedTrack> _loaded = [];

    /// <summary>Generates all tracks in the background, so that <see cref="Get"/> has less to do later.</summary>
    public void Prepare()
    {
        foreach (var design in TrackRoster.All)
        {
            if (!_loaded.ContainsKey(design.Name))
            {
                Generate(design);
            }
        }
    }

    /// <summary>Gets a track. Slow the first time.</summary>
    /// <param name="design">The track.</param>
    /// <returns>The track, whose model stays the property of this class.</returns>
    public LoadedTrack Get(TrackDesign design)
    {
        if (!_loaded.TryGetValue(design.Name, out var loaded))
        {
            var (track, data) = Generate(design).GetAwaiter().GetResult();
            loaded = new LoadedTrack(design, track, uploader.Upload(data));
            _loaded.Add(design.Name, loaded);
            _generated.Remove(design.Name); // the GPU has its own copy
        }

        return loaded;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (var loaded in _loaded.Values)
        {
            loaded.Model.Dispose();
        }

        _loaded.Clear();
    }

    private Task<(Track Track, ModelData Data)> Generate(TrackDesign design)
    {
        if (!_generated.TryGetValue(design.Name, out var generation))
        {
            generation = Task.Run(() =>
            {
                var track = new Track(design.Layout);
                var scenery = design.CreateScenery(track);
                var data = new TrackModel(track, design, scenery).Build();
                return (track.WithGround(scenery.Ground), data);
            });
            _generated.Add(design.Name, generation);
        }

        return generation;
    }
}

/// <summary>A track that can be raced on and drawn.</summary>
/// <param name="Design">What it is called, and its light.</param>
/// <param name="Track">Its course.</param>
/// <param name="Model">It and everything around it.</param>
public sealed record LoadedTrack(TrackDesign Design, Track Track, GpuModel Model);
