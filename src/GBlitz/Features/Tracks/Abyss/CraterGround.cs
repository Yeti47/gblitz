using System.Numerics;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Abyss;

/// <summary>What gliders can't fall through: the craters, and the floor and the walls of the rift.</summary>
/// <param name="field">The craters.</param>
/// <param name="rift">The rift.</param>
internal sealed class CraterGround(CraterField field, Rift rift) : IGround
{
    /// <inheritdoc />
    public float ClearanceAt(Vector3 place)
    {
        var flat = new Vector2(place.X, place.Z);
        var toRift = rift.DistanceTo(flat);
        return toRift < 0
            ? rift.ClearanceAt(place)
            : place.Y - MathF.Max(field.HeightAt(flat), Rift.LipAt(toRift));
    }
}
