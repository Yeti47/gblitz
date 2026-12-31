using System.Numerics;
using GBlitz.Features.Tracks.Rocks;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Reach;

/// <summary>
/// The shape of the land: rolling plains, which are level below the road, a ridge of rock that carries it where it is high,
/// the basin of the lake, and mesas all around, which close off the view.
/// </summary>
internal sealed class ReachField
{
    /// <summary>The middle of the lap, seen from above.</summary>
    public static readonly Vector2 LapMiddle = new(-1050, -1800);

    /// <summary>The middle of the lake.</summary>
    public static readonly Vector2 LakeMiddle = new(0, -1500);

    /// <summary>How far the lake reaches from there. Its shore is not quite as regular.</summary>
    public static readonly Vector2 LakeSize = new(950, 1330);

    /// <summary>The deepest part of it.</summary>
    public const float LakeBed = -6;

    private const float Step = 6; // metres along the road
    private const float Rail = 1.5f; // beside the surface
    private const float Beside = 10; // how far level ground reaches beyond the road: more than the finest faces
    private const float Clearance = StormglassReach.RoadAltitude - Track.Thickness;
    private const float Spare = 1.25f; // hollows below banked bends are deeper than necessary, by this factor
    private const float HighestHeld = 24; // the road up to the coil has a ramp of earth until here, and then takes off
    private const float Cell = 60; // of the grid that finds the road
    private const float Reach = 170; // no slope beside the road is wider
    private const float MouthMargin = 14; // level around a tunnel mouth
    private const float MouthReach = 80;
    private const float RimStart = 3500;
    private const float RimEnd = 5400;

    private readonly List<RoadPlace> _road = [];
    private readonly Dictionary<(int, int), List<int>> _cells = [];
    private readonly Vector2 _mouthLow;
    private readonly Vector2 _mouthHigh;

    /// <summary>Finds out where the road needs the ground.</summary>
    /// <param name="track">The track.</param>
    /// <param name="mouth">Where the tunnel goes into the ground, which is level there.</param>
    public ReachField(Track track, TunnelMouth mouth)
    {
        (_mouthLow, _mouthHigh) = (mouth.Low, mouth.High);
        AddRoad(track, 0, StormglassReach.TunnelStart + 2 * StormglassReach.TunnelCurl, road: 0);
        AddRoad(track, StormglassReach.ForkStart, StormglassReach.ForkEnd, road: 1);
        // the first metres again, coming from the lake
        AddRoad(track, track.Length - 260, track.Length, road: 0);
        for (var i = 0; i < _road.Count; i++)
        {
            var key = CellOf(_road[i].Middle);
            if (!_cells.TryGetValue(key, out var places))
            {
                _cells[key] = places = [];
            }

            places.Add(i);
        }
    }

    /// <summary>The ground at a place.</summary>
    /// <param name="place">The place, as X and Z.</param>
    /// <returns>Its altitude. In the lake, that is its bed.</returns>
    public float HeightAt(Vector2 place)
    {
        var at = new Vector3(place.X, 5, place.Y);
        var height = MathF.Max(-0.05f, 5 + 24 * Noise.Layers(at / 480, 4)) + RimAt(place, at);
        if (TryFindRoad(place, out var away, out var target))
        {
            var isHigh = Math.Clamp(target / 20, 0, 1);
            var width = float.Lerp(70, 42 + 0.75f * target, isHigh);
            width *= 1 + 0.45f * isHigh * Noise.Layers(at / 90, 3);
            var share = 1 - Smooth(0, width, away);
            // buttresses and gullies in the ridge's flanks
            var flank = 4 * share * (1 - share) * isHigh;
            var folds = 1 - 3.4f * MathF.Abs(Noise.Layers(at / 75, 4));
            height = float.Lerp(height, target, share) + flank * folds * (3 + 0.14f * target);
        }

        height *= Smooth(MouthMargin, MouthReach, DistanceToMouth(place));
        return float.Lerp(LakeBed, height, Smooth(-60, 25, ShoreAt(place, at)));
    }

    /// <summary>Whether the lake covers a place. There may be islands and reeds, but no hollows.</summary>
    /// <param name="place">The place, as X and Z.</param>
    /// <param name="spare">How far beyond the shore still counts, in metres.</param>
    public static bool IsLake(Vector2 place, float spare = 0) =>
        ShoreAt(place, new Vector3(place.X, 5, place.Y)) < spare;

    /// <summary>Whether a place is so close to the tunnel's entry that the ground is not quite its own there.</summary>
    /// <param name="place">The place, as X and Z.</param>
    public bool IsAtMouth(Vector2 place) => DistanceToMouth(place) < MouthReach;

    /// <summary>How far away the road is, at least if it is on the ground.</summary>
    /// <param name="place">The place, as X and Z.</param>
    /// <returns>Metres from its middle.</returns>
    public float DistanceToRoad(Vector2 place)
    {
        var nearest = float.MaxValue;
        foreach (var road in _road)
        {
            nearest = MathF.Min(nearest, Vector2.DistanceSquared(place, road.Middle));
        }

        return MathF.Sqrt(nearest);
    }

    private void AddRoad(Track track, float start, float end, int road)
    {
        for (var at = start; at < end; at += Step)
        {
            var frame = track.FrameAt(at, road);
            var isHeld = frame.GravityUp != Vector3.UnitY;
            if (
                isHeld && (frame.Position.Y > HighestHeld || frame.Up.Y < 0.7f)
                || frame.Position.Y < Track.Thickness // in the tunnel
            )
            {
                continue;
            }

            var edge = frame.IsCurled ? 0 : frame.HalfWidth + Rail;
            var lowest = frame.Position.Y - MathF.Abs(frame.Right.Y) * edge - Track.Thickness;
            // the ground follows the nearest of these places, which may be the next one uphill
            var above = lowest - Clearance - Step * MathF.Abs(frame.Forward.Y);
            var middle = new Vector2(frame.Position.X, frame.Position.Z);
            var width = MathF.Min(frame.HalfWidth, 22); // a tube is wider than it looks
            _road.Add(new(middle, width + Beside, above < 0 ? above * Spare : above));
        }
    }

    private bool TryFindRoad(Vector2 place, out float away, out float target)
    {
        (away, target) = (float.MaxValue, 0);
        const int cells = (int)(Reach / Cell) + 1;
        var (x, z) = CellOf(place);
        var (first, second) = (
            (Away: float.MaxValue, Target: 0f),
            (Away: float.MaxValue, Target: 0f)
        );
        for (var i = x - cells; i <= x + cells; i++)
        {
            for (var j = z - cells; j <= z + cells; j++)
            {
                if (!_cells.TryGetValue((i, j), out var places))
                {
                    continue;
                }

                foreach (var index in places)
                {
                    var road = _road[index];
                    var distance = Vector2.Distance(place, road.Middle) - road.Width;
                    if (distance < first.Away)
                    {
                        (second, first) = (first, (distance, road.Target));
                    }
                    else if (distance < second.Away)
                    {
                        second = (distance, road.Target);
                    }
                }
            }
        }

        if (first.Away > Reach)
        {
            return false;
        }

        away = MathF.Max(0, first.Away);
        // between the two nearest ones, or slopes would have steps
        var gap = second.Away - first.Away;
        target = float.Lerp(first.Target, second.Target, 0.5f * MathF.Max(0, 1 - gap / Step));
        return true;
    }

    private float DistanceToMouth(Vector2 place) =>
        Vector2.Distance(place, Vector2.Clamp(place, _mouthLow, _mouthHigh));

    private static float RimAt(Vector2 place, Vector3 at)
    {
        var rim = Smooth(RimStart, RimEnd, Vector2.Distance(place, LapMiddle));
        if (rim == 0)
        {
            return 0;
        }

        // flat tops, with steep steps in between
        const float terrace = 85;
        var height = rim * (90 + 620 * MathF.Abs(Noise.Layers(at / 1300, 4)));
        var step = MathF.Floor(height / terrace);
        return terrace * (step + Smooth(0.55f, 0.95f, height / terrace - step));
    }

    /// <summary>Metres to the shore, negative in the lake.</summary>
    private static float ShoreAt(Vector2 place, Vector3 at)
    {
        var share = ((place - LakeMiddle) / LakeSize).Length() - 1;
        return share * LakeSize.X + 110 * Noise.Layers(at / 300, 3);
    }

    private static (int X, int Z) CellOf(Vector2 place) =>
        ((int)MathF.Floor(place.X / Cell), (int)MathF.Floor(place.Y / Cell));

    private static float Smooth(float from, float to, float value)
    {
        var share = Math.Clamp((value - from) / (to - from), 0, 1);
        return share * share * (3 - 2 * share);
    }

    /// <summary>A piece of road that is on the ground.</summary>
    private readonly record struct RoadPlace(Vector2 Middle, float Width, float Target);
}
