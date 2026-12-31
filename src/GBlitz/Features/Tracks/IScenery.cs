using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks;

/// <summary>The world around a track: the ground, what stands on it, and the sky.</summary>
public interface IScenery
{
    /// <summary>What gliders can't fall through. Outlives the scenery, so it must not hold on to its meshes.</summary>
    IGround Ground { get; }

    /// <summary>Generates it.</summary>
    /// <returns>Its parts, in world space.</returns>
    IEnumerable<MeshData> Build();

    /// <summary>The water that mirrors all of this, if there is any.</summary>
    Mirror? Mirror => null;

    /// <summary>Where a pillar below the track ends.</summary>
    /// <param name="place">A place on the track.</param>
    /// <returns>Altitude of the ground below it.</returns>
    float GroundBelow(Vector3 place);
}
