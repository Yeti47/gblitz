using System.Numerics;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Caldera;

/// <summary>What gliders can't fall through: the rock, and the crust on the lava.</summary>
/// <param name="field">The ground.</param>
internal sealed class CalderaGround(CalderaField field) : IGround
{
    /// <inheritdoc />
    public float ClearanceAt(Vector3 place) =>
        place.Y
        - MathF.Max(field.SolidHeightAt(new Vector2(place.X, place.Z)), CalderaField.LavaLevel);
}
