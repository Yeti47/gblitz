using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.CrossCutting.Rendering;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks;

/// <summary>
/// Something that lives around a track, and moves by itself. It is only to look at: what it can do to a glider is the
/// simulation's business.
/// </summary>
public interface ICreatureDesign
{
    /// <summary>The pieces it is made of, and how many of each. Slow: loads them.</summary>
    /// <returns>The pieces.</returns>
    IReadOnlyList<CreaturePart> LoadParts();

    /// <summary>Brings it to life, for one race.</summary>
    /// <param name="track">The track it lives around.</param>
    /// <returns>The creature.</returns>
    ICreature Create(Track track);
}

/// <summary>A creature during a race.</summary>
public interface ICreature
{
    /// <summary>Lets time pass.</summary>
    /// <param name="distance">Where the player is on the lap, which it keeps an eye on.</param>
    /// <param name="seconds">Time since the last frame.</param>
    /// <param name="clock">Seconds since the start signal, for what keeps time with the race.</param>
    void Advance(float distance, float seconds, float clock);

    /// <summary>Tells where it is seen from, before each <see cref="Write"/>. Only few need to know.</summary>
    /// <param name="camera">The viewpoint.</param>
    void ShowTo(in Camera camera) { }

    /// <summary>Places all its pieces.</summary>
    /// <param name="transforms">
    /// Room for every copy of every piece, in the order of <see cref="ICreatureDesign.LoadParts"/>.
    /// </param>
    void Write(Span<Matrix4x4> transforms);
}

/// <summary>A piece of a creature.</summary>
/// <param name="Model">Its shape, centred on its spine, facing +Z.</param>
/// <param name="Copies">How many of it there are.</param>
public sealed record CreaturePart(ModelData Model, int Copies);
