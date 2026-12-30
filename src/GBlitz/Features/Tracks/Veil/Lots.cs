using System.Numerics;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Veil;

/// <summary>Where there is room to build: clear of the road everywhere, and of the tower.</summary>
internal sealed class Lots
{
    private const float Sampling = 6;
    private const float RoadClearance = 9; // beyond the road's edges
    private const float Headroom = 14; // above the road, for whatever ends below it
    private const float DojoClearance = 30;

    private readonly Vector3[] _road;
    private readonly float _length;
    private readonly float[] _widths;
    private readonly TowerAxis _tower;
    private readonly List<(Vector2 Center, float Radius)> _taken = [];

    public Lots(Track track, TowerAxis tower)
    {
        _tower = tower;
        _length = track.Length;
        var count = (int)(track.Length / Sampling);
        _road = new Vector3[count];
        _widths = new float[count];
        for (var i = 0; i < count; i++)
        {
            var distance = i * track.Length / count;
            _road[i] = track.FrameAt(distance).Position;
            var isDojo =
                distance > BlacklightVeil.DojoStart - 40 && distance < BlacklightVeil.DojoEnd + 40;
            _widths[i] = track.Layout.HalfWidth + (isDojo ? DojoClearance : RoadClearance);
        }
    }

    /// <summary>Takes a round lot, if it is free.</summary>
    /// <param name="center">Its middle on the ground.</param>
    /// <param name="radius">Its size.</param>
    /// <param name="height">How high the building will reach.</param>
    /// <returns>False when something is there already.</returns>
    public bool TryTake(Vector2 center, float radius, float height)
    {
        foreach (var (other, size) in _taken)
        {
            if (Vector2.Distance(center, other) < radius + size)
            {
                return false;
            }
        }

        if (!IsClear(center, radius, height))
        {
            return false;
        }

        _taken.Add((center, radius));
        return true;
    }

    /// <summary>Keeps a round lot free, whatever is near it.</summary>
    public void Reserve(Vector2 center, float radius) => _taken.Add((center, radius));

    /// <summary>The place on the road closest to one on the map.</summary>
    /// <returns>That place, how far along the track it is, and how far away on the map.</returns>
    public (Vector3 Place, float Distance, float Away) NearestRoad(Vector2 place)
    {
        var (best, nearest) = (float.MaxValue, 0);
        for (var i = 0; i < _road.Length; i++)
        {
            var squared = Vector2.DistanceSquared(place, new Vector2(_road[i].X, _road[i].Z));
            if (squared < best)
            {
                (best, nearest) = (squared, i);
            }
        }

        return (_road[nearest], nearest * _length / _road.Length, MathF.Sqrt(best));
    }

    /// <summary>The corners of a box around the whole track, on the map.</summary>
    public (Vector2 Low, Vector2 High) Area =>
        (
            new Vector2(_road.Min(place => place.X), _road.Min(place => place.Z)),
            new Vector2(_road.Max(place => place.X), _road.Max(place => place.Z))
        );

    /// <summary>Whether something this wide and high would stay clear of the road and the tower.</summary>
    public bool IsClear(Vector2 center, float radius, float height)
    {
        for (var i = 0; i < _road.Length; i++)
        {
            var reach = radius + _widths[i];
            if (
                _road[i].Y < height + Headroom
                && Vector2.DistanceSquared(center, new Vector2(_road[i].X, _road[i].Z))
                    < reach * reach
            )
            {
                return false;
            }
        }

        return Vector2.Distance(center, _tower.Base) > radius + Tower.Footprint;
    }

    /// <summary>
    /// Takes a rectangle right beside the road, if it is free. Unlike a round lot, it may come close: only its corners,
    /// its sides, and its middle have to clear the road.
    /// </summary>
    /// <param name="place">Turns and moves a rectangle around the origin to its place.</param>
    /// <param name="half">Half its width and depth.</param>
    /// <param name="height">How high the building will reach.</param>
    /// <param name="margin">How far to stay from the road's edges.</param>
    /// <returns>False when something is there already.</returns>
    public bool TryTakeBlock(in Matrix4x4 place, Vector2 half, float height, float margin)
    {
        var center = new Vector2(place.M41, place.M43);
        var radius = MathF.Min(half.X, half.Y);
        foreach (var (other, size) in _taken)
        {
            if (Vector2.Distance(center, other) < radius + size)
            {
                return false;
            }
        }

        for (var x = -2; x <= 2; x++)
        {
            for (var z = -2; z <= 2; z++)
            {
                var point = Vector3.Transform(
                    new Vector3(half.X * x / 2, 0, half.Y * z / 2),
                    place
                );
                if (!IsClearOfRoad(new Vector2(point.X, point.Z), margin, height))
                {
                    return false;
                }
            }
        }

        if (Vector2.Distance(center, _tower.Base) <= half.Length() + Tower.Footprint)
        {
            return false;
        }

        _taken.Add((center, radius));
        return true;
    }

    /// <summary>Whether something at this place in the air would neither stand on the road nor hang low over it.</summary>
    /// <param name="point">The place; what stands there reaches down to the ground.</param>
    /// <param name="margin">How far to stay from the road's edges.</param>
    public bool IsFree(Vector3 point, float margin)
    {
        for (var i = 0; i < _road.Length; i++)
        {
            var reach = _widths[i] - RoadClearance + margin;
            if (
                point.Y - _road[i].Y is > -2 and < 20
                && Vector2.DistanceSquared(
                    new Vector2(point.X, point.Z),
                    new Vector2(_road[i].X, _road[i].Z)
                )
                    < reach * reach
            )
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Whether no other part of the road passes over a place.</summary>
    public bool IsFreeAbove(Vector3 place, float altitude)
    {
        const float around = 45;
        return !_road.Any(road =>
            road.Y > altitude
            && road.Y < altitude + 40
            && Vector2.Distance(new Vector2(road.X, road.Z), new Vector2(place.X, place.Z)) < around
        );
    }

    private bool IsClearOfRoad(Vector2 point, float margin, float height)
    {
        for (var i = 0; i < _road.Length; i++)
        {
            // the hall of statues keeps its own distance
            var reach = _widths[i] - RoadClearance + margin;
            if (
                _road[i].Y < height + Headroom
                && Vector2.DistanceSquared(point, new Vector2(_road[i].X, _road[i].Z))
                    < reach * reach
            )
            {
                return false;
            }
        }

        return true;
    }
}
