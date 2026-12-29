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
    private readonly Dictionary<string, Task<Generated>> _generated = [];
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
            var (track, data, creature) = Generate(design).GetAwaiter().GetResult();
            loaded = new LoadedTrack(design, track, uploader.Upload(data))
            {
                Creature = [.. creature.Select(part => (uploader.Upload(part.Model), part.Copies))],
            };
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
            foreach (var (model, _) in loaded.Creature)
            {
                model.Dispose();
            }
        }

        _loaded.Clear();
    }

    private Task<Generated> Generate(TrackDesign design)
    {
        if (!_generated.TryGetValue(design.Name, out var generation))
        {
            generation = Task.Run(() =>
            {
                var track = new Track(design.Layout);
                var scenery = design.CreateScenery(track);
                var data = new TrackModel(track, design, scenery).Build();
                return new Generated(
                    track.WithGround(scenery.Ground),
                    data,
                    design.Creature?.LoadParts() ?? []
                );
            });
            _generated.Add(design.Name, generation);
        }

        return generation;
    }

    private sealed record Generated(
        Track Track,
        ModelData Data,
        IReadOnlyList<CreaturePart> Creature
    );
}

/// <summary>A track that can be raced on and drawn.</summary>
/// <param name="Design">What it is called, and its light.</param>
/// <param name="Track">Its course.</param>
/// <param name="Model">It and everything around it.</param>
public sealed record LoadedTrack(TrackDesign Design, Track Track, GpuModel Model)
{
    /// <summary>The pieces of what lives there, and how many copies of each.</summary>
    public IReadOnlyList<(GpuModel Model, int Copies)> Creature { get; init; } = [];
}
