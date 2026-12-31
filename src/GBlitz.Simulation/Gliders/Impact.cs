using System.Numerics;

namespace GBlitz.Simulation.Gliders;

/// <summary>What a glider hit.</summary>
public enum ImpactKind
{
    /// <summary>The air cushion above the track, after a flight. Nothing touches.</summary>
    Landing,

    /// <summary>A rail along the edge.</summary>
    Rail,

    /// <summary>An obstacle on the track.</summary>
    Obstacle,

    /// <summary>The front of the track behind a gap.</summary>
    Edge,

    /// <summary>A blade that swings across the track.</summary>
    Blade,

    /// <summary>The lightning of an electric field.</summary>
    Shock,
}

/// <summary>A collision.</summary>
/// <param name="Kind">What was hit.</param>
/// <param name="Speed">Speed towards it, in m/s.</param>
/// <param name="Position">Where they touched.</param>
/// <param name="Away">Direction from there to the glider.</param>
public readonly record struct Impact(ImpactKind Kind, float Speed, Vector3 Position, Vector3 Away);
