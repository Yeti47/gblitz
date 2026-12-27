using System.Numerics;

namespace GBlitz.Simulation.Tracks;

/// <summary>A track that can be driven on: a closed ribbon in space, banked in its curves.</summary>
public sealed class Track
{
    /// <summary>Height of the rails along both edges, above the surface.</summary>
    public const float RailHeight = 1.2f;

    /// <summary>How thick the track is, below the surface.</summary>
    public const float Thickness = 1;

    // Dense enough that straight lines between samples look and feel like a curve.
    private const float TargetSpacing = 2;
    private const int CurveSteps = 200;

    // Banking: 200 m of radius leans the track by about 13 degrees.
    private const float BankPerCurvature = 45;
    private const float MaxBank = 24 * MathF.PI / 180;

    // Curvature and banking are averaged over this many metres, so they build up like a real corner entry.
    private const float SmoothingDistance = 60;

    private readonly TrackFrame[] _frames;
    private readonly Obstacle[] _obstacles;
    private readonly TrackGap[] _gaps;
    private readonly RechargeStrip[] _rechargeStrips;
    private readonly float _spacing;

    /// <summary>Builds the track.</summary>
    /// <param name="layout">Its layout.</param>
    public Track(TrackLayout layout)
    {
        if (layout.Points.Count < 4)
        {
            throw new ArgumentException(
                $"Track '{layout.Name}' needs at least 4 points.",
                nameof(layout)
            );
        }

        Layout = layout;
        _obstacles = [.. layout.Obstacles];
        _gaps = [.. layout.Gaps];
        _rechargeStrips = [.. layout.RechargeStrips];
        var points = Resample(layout.Points, out var length);
        Length = length;
        _spacing = length / points.Length;
        _frames = BuildFrames(points);
        // banking lowers one of the edges
        LowestAltitude = _frames.Min(frame =>
            frame.Position.Y - MathF.Abs(frame.Right.Y) * layout.HalfWidth
        );
    }

    /// <summary>The layout it was built from.</summary>
    public TrackLayout Layout { get; }

    /// <summary>The layout's obstacles, in a form that can be looped over in every step without allocating.</summary>
    public ReadOnlySpan<Obstacle> Obstacles => _obstacles;

    /// <summary>The layout's gaps, likewise.</summary>
    public ReadOnlySpan<TrackGap> Gaps => _gaps;

    /// <summary>One lap along the centre line, in metres.</summary>
    public float Length { get; }

    /// <summary>Altitude of its lowest point. Whatever is below can't land on it any more.</summary>
    public float LowestAltitude { get; }

    /// <summary>The track at a distance from the start line.</summary>
    /// <param name="distance">In metres; wraps around after a lap.</param>
    /// <returns>The frame there.</returns>
    public TrackFrame FrameAt(float distance)
    {
        var position = Wrap(distance) / _spacing;
        var index = (int)position;
        return Between(index % _frames.Length, position - index);
    }

    /// <summary>Whether a place is on one of the layout's recharge strips.</summary>
    /// <param name="place">The place; its height doesn't matter.</param>
    /// <returns>True if it is.</returns>
    public bool IsOnRechargeStrip(in TrackLocation place)
    {
        foreach (var strip in _rechargeStrips)
        {
            if (
                Wrap(place.Distance - strip.Start) <= strip.Length
                && MathF.Abs(place.Lateral - strip.Lateral) <= strip.Width / 2
            )
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Brings a distance into the range of one lap.</summary>
    /// <param name="distance">Any distance.</param>
    /// <returns>The same place, from 0 up to <see cref="Length"/>.</returns>
    public float Wrap(float distance)
    {
        var wrapped = distance % Length;
        return wrapped < 0 ? wrapped + Length : wrapped;
    }

    /// <summary>The way from one place on the track to another, whichever direction is shorter.</summary>
    /// <param name="from">Start.</param>
    /// <param name="to">Destination.</param>
    /// <returns>The distance; negative when it leads backwards.</returns>
    public float Difference(float from, float to)
    {
        var ahead = Wrap(to - from);
        return ahead > Length / 2 ? ahead - Length : ahead;
    }

    /// <summary>Finds a point relative to the track, near a known distance. For anything that follows the track.</summary>
    /// <param name="point">The point.</param>
    /// <param name="near">Where it was a moment ago.</param>
    /// <returns>Its location.</returns>
    public TrackLocation Locate(Vector3 point, float near)
    {
        const int range = 6; // samples in both directions; far more than anything moves in one step
        var center = (int)(Wrap(near) / _spacing);
        var best = 0;
        var bestSquared = float.MaxValue;
        for (var i = center - range; i <= center + range; i++)
        {
            var index = WrapIndex(i);
            var squared = Vector3.DistanceSquared(_frames[index].Position, point);
            if (squared < bestSquared)
            {
                (best, bestSquared) = (index, squared);
            }
        }

        return LocateAt(point, best);
    }

    /// <summary>
    /// Finds the surface a flying glider is above, anywhere on the track. This is what makes shortcuts work:
    /// it doesn't matter where the flight began.
    /// </summary>
    /// <param name="point">The glider. Once it is below a surface, that one can't catch it any more.</param>
    /// <param name="location">Its location relative to the closest surface below.</param>
    /// <returns>False when there is nothing to land on.</returns>
    public bool TryFindBelow(Vector3 point, out TrackLocation location)
    {
        location = default;
        var found = false;
        for (var i = 0; i < _frames.Length; i++)
        {
            // cheap test first: most of the track is far away
            var offset = point - _frames[i].Position;
            if (
                MathF.Abs(Vector3.Dot(offset, _frames[i].Forward)) > _spacing
                || !_frames[i].HasSurface
            )
            {
                continue;
            }

            var candidate = LocateAt(point, i);
            if (
                candidate.Frame.HasSurface
                && MathF.Abs(candidate.Lateral) <= Layout.HalfWidth
                && candidate.Height >= 0
                && (!found || candidate.Height < location.Height)
            )
            {
                location = candidate;
                found = true;
            }
        }

        return found;
    }

    private TrackLocation LocateAt(Vector3 point, int nearest)
    {
        // the point lies between the nearest sample and one of its neighbours
        var along = Vector3.Dot(point - _frames[nearest].Position, _frames[nearest].Forward);
        var index = along >= 0 ? nearest : WrapIndex(nearest - 1);
        var start = _frames[index].Position;
        var segment = _frames[WrapIndex(index + 1)].Position - start;
        var fraction = Math.Clamp(
            Vector3.Dot(point - start, segment) / segment.LengthSquared(),
            0,
            1
        );
        var frame = Between(index, fraction);
        var offset = point - frame.Position;
        return new TrackLocation(
            Wrap((index + fraction) * _spacing),
            Vector3.Dot(offset, frame.Right),
            Vector3.Dot(offset, frame.Up),
            frame
        );
    }

    private TrackFrame Between(int index, float fraction)
    {
        var a = _frames[index];
        var b = _frames[WrapIndex(index + 1)];
        return new TrackFrame(
            Vector3.Lerp(a.Position, b.Position, fraction),
            Vector3.Normalize(Vector3.Lerp(a.Forward, b.Forward, fraction)),
            Vector3.Normalize(Vector3.Lerp(a.Up, b.Up, fraction)),
            float.Lerp(a.Curvature, b.Curvature, fraction),
            fraction < 0.5f ? a.HasSurface : b.HasSurface
        );
    }

    private int WrapIndex(int index) => (index % _frames.Length + _frames.Length) % _frames.Length;

    private TrackFrame[] BuildFrames(Vector3[] points)
    {
        var count = points.Length;
        var forward = new Vector3[count];
        for (var i = 0; i < count; i++)
        {
            forward[i] = Vector3.Normalize(
                points[(i + 1) % count] - points[(i + count - 1) % count]
            );
        }

        var curvature = new float[count];
        for (var i = 0; i < count; i++)
        {
            var turn = Vector3.Cross(forward[i], forward[(i + 1) % count]).Y;
            curvature[i] = -turn / _spacing; // turning about +Y leads to the left
        }

        curvature = Smooth(curvature);
        var frames = new TrackFrame[count];
        for (var i = 0; i < count; i++)
        {
            var bank = Math.Clamp(curvature[i] * BankPerCurvature, -MaxBank, MaxBank);
            var level = Vector3.Normalize(Vector3.UnitY - forward[i] * forward[i].Y);
            var up = Vector3.Transform(level, Quaternion.CreateFromAxisAngle(forward[i], bank));
            frames[i] = new TrackFrame(
                points[i],
                forward[i],
                up,
                curvature[i],
                !IsInGap(i * _spacing)
            );
        }

        return frames;
    }

    private bool IsInGap(float distance) =>
        Layout.Gaps.Any(gap => distance >= gap.Start && distance < gap.End);

    private float[] Smooth(float[] values)
    {
        var reach = (int)(SmoothingDistance / _spacing / 2);
        var result = values;
        // averaging twice removes the kinks a single pass leaves behind
        for (var pass = 0; pass < 2; pass++)
        {
            var source = result;
            result = new float[source.Length];
            for (var i = 0; i < source.Length; i++)
            {
                for (var j = -reach; j <= reach; j++)
                {
                    result[i] += source[(i + j + source.Length) % source.Length] / (2 * reach + 1);
                }
            }
        }

        return result;
    }

    /// <summary>Points at equal distances along the curve through the layout's points.</summary>
    private static Vector3[] Resample(IReadOnlyList<Vector3> points, out float length)
    {
        var curve = new Vector3[points.Count * CurveSteps + 1];
        var travelled = new float[curve.Length];
        for (var i = 0; i < curve.Length; i++)
        {
            curve[i] = CatmullRom(points, i / CurveSteps, (float)(i % CurveSteps) / CurveSteps);
            travelled[i] = i == 0 ? 0 : travelled[i - 1] + Vector3.Distance(curve[i - 1], curve[i]);
        }

        length = travelled[^1];
        var samples = new Vector3[(int)MathF.Round(length / TargetSpacing)];
        var step = 0;
        for (var i = 0; i < samples.Length; i++)
        {
            var distance = i * length / samples.Length;
            while (travelled[step + 1] < distance)
            {
                step++;
            }

            var fraction = (distance - travelled[step]) / (travelled[step + 1] - travelled[step]);
            samples[i] = Vector3.Lerp(curve[step], curve[step + 1], fraction);
        }

        return samples;
    }

    /// <summary>Centripetal Catmull-Rom: passes through every point, without loops or overshooting.</summary>
    private static Vector3 CatmullRom(IReadOnlyList<Vector3> points, int segment, float fraction)
    {
        var count = points.Count;
        var p0 = points[(segment + count - 1) % count];
        var p1 = points[segment % count];
        var p2 = points[(segment + 1) % count];
        var p3 = points[(segment + 2) % count];
        var t1 = MathF.Sqrt(Vector3.Distance(p0, p1));
        var t2 = t1 + MathF.Sqrt(Vector3.Distance(p1, p2));
        var t3 = t2 + MathF.Sqrt(Vector3.Distance(p2, p3));
        var t = float.Lerp(t1, t2, fraction);
        var a1 = Vector3.Lerp(p0, p1, t / t1);
        var a2 = Vector3.Lerp(p1, p2, (t - t1) / (t2 - t1));
        var a3 = Vector3.Lerp(p2, p3, (t - t2) / (t3 - t2));
        var b1 = Vector3.Lerp(a1, a2, t / t2);
        var b2 = Vector3.Lerp(a2, a3, (t - t1) / (t3 - t1));
        return Vector3.Lerp(b1, b2, (t - t1) / (t2 - t1));
    }
}
