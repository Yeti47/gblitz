using System.Numerics;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Veil;

/// <summary>Where the tower stands: the upright line that the road spirals around.</summary>
internal readonly record struct TowerAxis
{
    public TowerAxis(Track track)
    {
        // well up the spiral: its first metres may still be rolling onto the wall
        var start = track.FrameAt(BlacklightVeil.SpiralStart + 200);
        var centre = start.Position - start.Up * BlacklightVeil.SpiralRadius;
        Base = new Vector2(centre.X, centre.Z);
        RoadFoot = track.FrameAt(BlacklightVeil.SpiralStart + 1).Position.Y;
        RoadHead = track.FrameAt(BlacklightVeil.SpiralEnd - 1).Position.Y;
    }

    /// <summary>Its middle on the map.</summary>
    public Vector2 Base { get; }

    /// <summary>The altitude at which the road reaches the tower.</summary>
    public float RoadFoot { get; }

    /// <summary>The altitude at which it leaves again.</summary>
    public float RoadHead { get; }

    public Vector3 At(float altitude) => new(Base.X, altitude, Base.Y);
}
