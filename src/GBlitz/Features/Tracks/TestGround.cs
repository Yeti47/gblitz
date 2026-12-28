using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks;

/// <summary>Bare ground, for tracks that only try something out.</summary>
internal sealed class TestGround : IScenery
{
    /// <summary>Altitude of the ground, a little below the track.</summary>
    public const float GroundHeight = -20;

    /// <inheritdoc />
    public IGround Ground { get; } = new Plane();

    /// <inheritdoc />
    public IEnumerable<MeshData> Build() => [];

    /// <inheritdoc />
    public float GroundBelow(Vector3 place) => GroundHeight;

    private sealed class Plane : IGround
    {
        public float ClearanceAt(Vector3 place) => place.Y - GroundHeight;
    }
}
