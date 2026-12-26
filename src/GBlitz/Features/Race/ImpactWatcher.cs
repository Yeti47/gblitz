using GBlitz.Simulation.Gliders;

namespace GBlitz.Features.Race;

/// <summary>Notices a glider's collisions, for something that only looks at it once per frame.</summary>
internal struct ImpactWatcher
{
    private int _seen;

    /// <summary>Checks for a collision since the last call.</summary>
    /// <param name="glider">The glider.</param>
    /// <param name="impact">The latest one.</param>
    /// <returns>False if there was none.</returns>
    public bool TryGetNew(Glider glider, out Impact impact)
    {
        impact = glider.LastImpact;
        // a lower number means a new race
        var isNew = glider.ImpactCount > _seen;
        _seen = glider.ImpactCount;
        return isNew;
    }
}
