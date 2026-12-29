using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Features.Tracks.Rocks;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Abyss;

/// <summary>
/// The rift that the track dives into: a narrow canyon that follows the track along its bottom, and ends where it comes back
/// up to the ground.
/// </summary>
internal sealed class Rift
{
    private const float Rim = CraterField.Level;
    private const float FloorDepth = 10; // below the track
    private const float HalfWidth = 38; // at the rim
    private const float FloorShare = 0.60f; // of that, at the bottom
    private const float MinRoom = 19; // from the middle to the walls: the track with its poles needs 14
    private const float LipWidth = 20; // covers the jagged edge of the hole in the ground

    // the lip's profile, from the inside: shares of its width, and altitudes above the rim
    private const float Crest = 0.2f;
    private const float CrestHeight = 2.6f;
    private const float Shoulder = 0.55f;
    private const float ShoulderHeight = 1.2f;
    private const float EndHeight = -4;

    private const float StartLead = 46; // from the edge to the track's vertical part
    private const float EndLag = 40;
    private const float Spacing = 7;
    private const int WallRows = 16;
    private const float LightSpacing = 48;
    private const float BeamSpacing = 96;
    private const float BeamHeight = 26; // above the track: higher than any jump

    private const float FloorHeat = 0.5f; // glows through cracks at the bottom

    private static readonly Vector3 LightColor = new(3.2f, 0.62f, 0.34f);

    private readonly List<Slice> _slices = [];

    /// <summary>Finds out where it is.</summary>
    /// <param name="track">The track.</param>
    public Rift(Track track)
    {
        const float step = 2;
        var frames = Enumerable
            .Range(0, (int)(track.Length / step))
            .Select(i => track.FrameAt(i * step))
            .ToArray();
        var bottom = frames.Min(frame => frame.Position.Y);
        var deepest = Array.FindIndex(frames, frame => frame.Position.Y < bottom + 0.5f);
        var end = Array.FindIndex(frames, deepest, frame =>
            frame.Position.Y - FloorDepth > Rim - 3
        );

        // From above, the vertical part is a single place. The rift begins shortly before, and is as deep there already.
        var first = Flat(frames[deepest].Position);
        var fall = Array.FindLastIndex(frames, deepest, frame => frame.Forward.Y < -0.99f);
        var ahead = Vector2.Normalize(first - Flat(frames[fall].Position));
        var start = Flat(frames[fall].Position) - ahead * StartLead;
        var points = new List<(Vector2 Place, float Track)>();
        var lead = Vector2.Distance(start, first);
        for (var way = 0f; way < lead; way += Spacing)
        {
            // closer together at the rounded end
            var place = lead * MathF.Pow(way / lead, 1.5f);
            points.Add((start + ahead * place, bottom));
        }

        for (var i = deepest; i <= end; i++)
        {
            AddIfFar(Flat(frames[i].Position), frames[i].Position.Y);
        }

        var away = Vector2.Normalize(Flat(frames[end].Forward));
        for (var way = Spacing; way <= EndLag; way += Spacing)
        {
            AddIfFar(Flat(frames[end].Position) + away * way, frames[end].Position.Y);
        }

        var total = 0f;
        for (var i = 0; i < points.Count; i++)
        {
            var (before, after) = (
                points[Math.Max(i - 1, 0)],
                points[Math.Min(i + 1, points.Count - 1)]
            );
            var forward = Vector2.Normalize(after.Place - before.Place);
            total += i == 0 ? 0 : Vector2.Distance(points[i - 1].Place, points[i].Place);
            var last = Vector2.Distance(points[i].Place, points[^1].Place);
            _slices.Add(
                new Slice(
                    points[i].Place,
                    new Vector2(-forward.Y, forward.X), // to the right, seen from above
                    MathF.Min(points[i].Track - FloorDepth, Rim - 3),
                    points[i].Track,
                    HalfWidth * Rounded(total / 42) * Rounded(last / 30),
                    total
                )
            );
        }

        void AddIfFar(Vector2 place, float altitude)
        {
            if (Vector2.Distance(points[^1].Place, place) >= Spacing)
            {
                points.Add((place, altitude));
            }
        }
    }

    /// <summary>How far a place is from its rim.</summary>
    /// <param name="place">The place, seen from above.</param>
    /// <returns>In metres; negative inside.</returns>
    public float DistanceTo(Vector2 place)
    {
        var nearest = float.MaxValue;
        foreach (var slice in _slices)
        {
            nearest = MathF.Min(nearest, Vector2.Distance(slice.Center, place) - slice.HalfWidth);
        }

        return nearest;
    }

    /// <summary>Its floor, for places inside.</summary>
    /// <param name="place">The place, seen from above.</param>
    /// <returns>The altitude.</returns>
    public float FloorAt(Vector2 place) =>
        _slices.MinBy(slice => Vector2.DistanceSquared(slice.Center, place)).Floor;

    /// <summary>How much room there is at a place inside.</summary>
    /// <param name="place">The place.</param>
    /// <returns>Metres to the floor or to the closer wall; negative inside the rock.</returns>
    public float ClearanceAt(Vector3 place)
    {
        var flat = Flat(place);
        var nearest = 0;
        for (var i = 1; i < _slices.Count; i++)
        {
            if (
                Vector2.DistanceSquared(_slices[i].Center, flat)
                < Vector2.DistanceSquared(_slices[nearest].Center, flat)
            )
            {
                nearest = i;
            }
        }

        // between two slices, the rock leads straight from one to the other
        var slice = _slices[nearest];
        var offset = flat - slice.Center;
        var forward = new Vector2(slice.Right.Y, -slice.Right.X);
        var along = Vector2.Dot(offset, forward);
        var next = _slices[Math.Clamp(nearest + (along < 0 ? -1 : 1), 0, _slices.Count - 1)];
        var share = Math.Clamp(MathF.Abs(along) / Spacing, 0, 1);
        var floor = float.Lerp(slice.Floor, next.Floor, share);
        var above = place.Y - floor - Roughness(new Vector3(place.X, floor, place.Z));
        if (place.Y > Rim)
        {
            return above;
        }

        var wall = float.Lerp(WallAt(slice, place.Y), WallAt(next, place.Y), share);
        return MathF.Min(above, wall - MathF.Abs(Vector2.Dot(offset, slice.Right)));
    }

    /// <summary>The raised edge around it, which covers the ground there.</summary>
    /// <param name="distance">How far a place is from the rim, from outside.</param>
    /// <returns>The altitude; far below everything where the edge has ended.</returns>
    public static float LipAt(float distance)
    {
        var share = distance / LipWidth;
        return share switch
        {
            < Crest => Rim + float.Lerp(1, CrestHeight, share / Crest),
            < Shoulder => Rim
                + float.Lerp(CrestHeight, ShoulderHeight, (share - Crest) / (Shoulder - Crest)),
            < 1 => Rim + float.Lerp(ShoulderHeight, EndHeight, (share - Shoulder) / (1 - Shoulder)),
            _ => float.MinValue,
        };
    }

    /// <summary>Adds its lamps to the light on the rock. Has to happen before the walls are built.</summary>
    /// <param name="light">The light.</param>
    /// <param name="glow">The lamps themselves.</param>
    /// <param name="structure">The beams between the walls.</param>
    public void AddLamps(BakedLight light, MeshBuilder glow, MeshBuilder structure)
    {
        var (nextLamp, nextBeam, side) = (LightSpacing, BeamSpacing, 1);
        foreach (var slice in _slices)
        {
            if (slice.HalfWidth < HalfWidth * 0.95f || slice.Track + BeamHeight > Rim)
            {
                continue;
            }

            if (slice.Way >= nextLamp)
            {
                nextLamp = slice.Way + LightSpacing;
                side = -side;
                var across = WallAt(slice, slice.Track + 9) - 1.2f;
                var place = slice.Center + slice.Right * (side * across);
                var transform = Facing(slice, new Vector3(place.X, slice.Track + 9, place.Y));
                glow.Box(new Vector3(-0.35f, -7, -0.35f), new Vector3(0.35f, 7, 0.35f), transform);
                structure.Box(
                    new Vector3(side < 0 ? -4 : 0.4f, -8, -1),
                    new Vector3(side < 0 ? -0.4f : 4, 8, 1),
                    transform
                );
                light.Add(transform.Translation, LightColor * 1.7f, 100);
            }

            if (slice.Way >= nextBeam)
            {
                nextBeam = slice.Way + BeamSpacing;
                var transform = Facing(
                    slice,
                    new Vector3(slice.Center.X, slice.Track + BeamHeight, slice.Center.Y)
                );
                structure.Box(new Vector3(-50, 0, -2.2f), new Vector3(50, 4.5f, 2.2f), transform);
                glow.Box(new Vector3(-20, -0.3f, -0.5f), new Vector3(20, 0, 0.5f), transform);
                light.Add(transform.Translation - Vector3.UnitY * 2, LightColor * 0.8f, 80);
            }
        }
    }

    /// <summary>Adds the walls and the floor.</summary>
    /// <param name="rock">The mesh.</param>
    public void AddTo(RockMesh rock)
    {
        // across, from the left: lip, wall, floor, wall, lip
        const int lip = 3;
        const int floor = 3;
        const int columns = 2 * (lip + WallRows) + floor;
        var places = new Vector3[_slices.Count, columns];
        var openness = new float[_slices.Count, columns];
        for (var row = 0; row < _slices.Count; row++)
        {
            var slice = _slices[row];
            for (var column = 0; column < columns; column++)
            {
                var mirrored = Math.Min(column, columns - 1 - column);
                var side = column < columns / 2 ? -1 : 1;
                var (across, altitude, open) = mirrored switch
                {
                    0 => (slice.HalfWidth + LipWidth, Rim + EndHeight, 1),
                    1 => (slice.HalfWidth + LipWidth * Shoulder, Rim + ShoulderHeight, 1),
                    2 => (slice.HalfWidth + LipWidth * Crest, Rim + CrestHeight, 0.9f),
                    < lip + WallRows => Wall(slice, (mirrored - lip) / (WallRows - 1f)),
                    _ => (
                        slice.HalfWidth * FloorShare * (columns / 2 - mirrored) / (floor / 2 + 1f),
                        slice.Floor,
                        0.1f
                    ),
                };
                var place = slice.Center + slice.Right * (side * across);
                if (mirrored > 0)
                {
                    altitude += Roughness(new Vector3(place.X, altitude, place.Y));
                }

                places[row, column] = new Vector3(place.X, altitude, place.Y);
                openness[row, column] = open;
            }
        }

        rock.AddGrid(places, (row, column) =>
            new Exposure(
                openness[row, column],
                Heat: FloorHeat * (1 - MathF.Min(1, openness[row, column] / 0.2f))
            )
        );
    }

    /// <summary>A place on a wall, from the rim (0) to the floor (1).</summary>
    private static (float Across, float Altitude, float Openness) Wall(in Slice slice, float share)
    {
        var altitude = float.Lerp(Rim + 1, slice.Floor, share);
        return (WallAt(slice, altitude), altitude, float.Lerp(0.75f, 0.08f, MathF.Sqrt(share)));
    }

    private static float Roughness(Vector3 place) => Noise.Layers(place / 22, 4) * 3;

    private static float WallAt(in Slice slice, float altitude)
    {
        var share = Math.Clamp((Rim - altitude) / MathF.Max(1, Rim - slice.Floor), 0, 1);
        var across = slice.HalfWidth * float.Lerp(1, FloorShare, MathF.Pow(share, 0.6f));
        // ledges run along the walls, and buttresses stick out of them
        var middle = new Vector3(slice.Center.X, altitude * 2.4f, slice.Center.Y);
        across += (Noise.Layers(middle / 46, 4) * 11 - 1) * slice.HalfWidth / HalfWidth;
        var isNarrowEnd = slice.HalfWidth < HalfWidth * 0.95f;
        return isNarrowEnd ? MathF.Max(0, across) : MathF.Max(MinRoom, across);
    }

    private static Matrix4x4 Facing(in Slice slice, Vector3 place)
    {
        var right = new Vector3(slice.Right.X, 0, slice.Right.Y);
        // +X of the result is the right-hand side
        return new Matrix4x4(
            right.X,
            0,
            right.Z,
            0,
            0,
            1,
            0,
            0,
            -right.Z,
            0,
            right.X,
            0,
            place.X,
            place.Y,
            place.Z,
            1
        );
    }

    private static float Rounded(float share)
    {
        var rest = 1 - Math.Clamp(share, 0, 1);
        return MathF.Sqrt(1 - rest * rest);
    }

    private static Vector2 Flat(Vector3 place) => new(place.X, place.Z);

    /// <summary>A cut across the rift.</summary>
    private readonly record struct Slice(
        Vector2 Center,
        Vector2 Right,
        float Floor,
        float Track,
        float HalfWidth,
        float Way
    );
}
