using System.Numerics;

namespace GBlitz.Simulation.Tracks;

/// <summary>The solid world around a track. It is only there to not fall through: nothing can drive on it.</summary>
public interface IGround
{
    /// <summary>How much room there is at a place. Called in every step of some flights, so it must not allocate.</summary>
    /// <param name="place">The place.</param>
    /// <returns>Metres to the ground below, or to a wall if that is closer; negative inside of either.</returns>
    float ClearanceAt(Vector3 place);
}
