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

    // Likewise for the direction of gravity: shorter, because a loop turns it around within a few hundred metres.
    private const float GravitySmoothingDistance = 24;

    // Closer to the direction of gravity than this (18 degrees), there is no telling which way is up.
    private const float MaxSteepness = 0.95f;

    // Between two surfaces that face each other like this, only one can be below a glider.
    private const float MinAgreement = 0.5f;

    private readonly TrackFrame[] _frames;
    private readonly Obstacle[] _obstacles;
    private readonly TrackGap[] _gaps;
    private readonly Blade[] _blades;
    private readonly RechargeStrip[] _rechargeStrips;
    private readonly BoosterPad[] _boosterPads;
    private readonly Rock[] _rocks;
    private readonly float _spacing;
    private readonly Tube[] _tubes;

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
        _blades = [.. layout.Blades];
        _rechargeStrips = [.. layout.RechargeStrips];
        _boosterPads = [.. layout.BoosterPads];
        _tubes = [.. layout.Tubes];
        CheckTubes(layout);
        CheckWideStretches(layout);
        CheckDirections(layout);
        var samples = Resample(layout.Points, out var length);
        Length = length;
        _spacing = length / samples.Length;
        if (_tubes.Any(tube => tube.Start < 0 || tube.End > length))
        {
            throw new ArgumentException(
                $"Track '{layout.Name}' has a tube that doesn't end before the start line. It is {length:F0} m long.",
                nameof(layout)
            );
        }

        _frames = BuildFrames(samples);
        // banking lowers one of the edges
        LowestAltitude = _frames.Min(frame =>
            frame.Position.Y
            - MathF.Abs(frame.Right.Y) * (frame.IsCurled ? layout.HalfWidth : frame.HalfWidth)
        );
        _rocks =
        [
            .. layout.Rocks.Select(rock =>
            {
                var frame = FrameAt(rock.Distance);
                var offset = frame.Right * rock.Lateral + frame.Up * rock.Height;
                return new Rock(frame.Position + offset, rock.Radius);
            }),
        ];
    }

    /// <summary>The layout it was built from.</summary>
    public TrackLayout Layout { get; }

    /// <summary>The layout's obstacles, in a form that can be looped over in every step without allocating.</summary>
    public ReadOnlySpan<Obstacle> Obstacles => _obstacles;

    /// <summary>The layout's gaps, likewise.</summary>
    public ReadOnlySpan<TrackGap> Gaps => _gaps;

    /// <summary>The layout's blades, likewise.</summary>
    public ReadOnlySpan<Blade> Blades => _blades;

    /// <summary>The layout's floating rocks, placed in the world.</summary>
    public ReadOnlySpan<Rock> Rocks => _rocks;

    /// <summary>One lap along the centre line, in metres.</summary>
    public float Length { get; }

    /// <summary>Altitude of its lowest point. Whatever is below can't land on it any more.</summary>
    public float LowestAltitude { get; }

    /// <summary>What is around it, or null when only the track itself is known.</summary>
    public IGround? Ground { get; private set; }

    /// <summary>Puts the track into a world. That comes second, because the ground is usually shaped around the track.</summary>
    /// <param name="ground">What gliders must not fall through.</param>
    /// <returns>The same track with that ground.</returns>
    public Track WithGround(IGround ground)
    {
        var copy = (Track)MemberwiseClone();
        copy.Ground = ground;
        return copy;
    }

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
                && MathF.Abs(place.Frame.Across(strip.Lateral, place.Lateral)) <= strip.Width / 2
            )
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Whether a place is on one of the layout's booster pads.</summary>
    /// <param name="place">The place; its height doesn't matter.</param>
    /// <returns>True if it is.</returns>
    public bool IsOnBoosterPad(in TrackLocation place)
    {
        foreach (var pad in _boosterPads)
        {
            if (
                Wrap(place.Distance - pad.Start) <= pad.Length
                && MathF.Abs(place.Frame.Across(pad.Lateral, place.Lateral)) <= pad.Width / 2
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
    /// Carries a point along with a surface that changes its shape: it keeps its place across the track and its height,
    /// while a tube closes or opens around it. Elsewhere, the point stays where it is.
    /// </summary>
    /// <param name="point">Where the point got to, as if the shape hadn't changed.</param>
    /// <param name="before">Where it came from.</param>
    /// <returns>Where the surface takes it.</returns>
    public Vector3 Reshape(Vector3 point, in TrackLocation before)
    {
        var here = Locate(point, before.Distance);
        if (here.Frame.Curl == before.Frame.Curl)
        {
            return point;
        }

        var middle = FrameAt(here.Distance);
        var (lateral, height) = (middle with { Curl = before.Frame.Curl }).Project(point);
        var surface = middle.At(lateral);
        return surface.Position + surface.Up * height;
    }

    /// <summary>
    /// Finds the surface a flying glider is above, anywhere on the track. This is what makes shortcuts work:
    /// it doesn't matter where the flight began.
    /// </summary>
    /// <param name="point">The glider. Once it is below a surface, that one can't catch it any more.</param>
    /// <param name="up">
    /// The opposite of where it falls. Surfaces that face elsewhere, like ceilings, don't count. In a tube, every wall
    /// does.
    /// </param>
    /// <param name="location">Its location relative to the closest surface below.</param>
    /// <returns>False when there is nothing to land on.</returns>
    public bool TryFindBelow(Vector3 point, Vector3 up, out TrackLocation location)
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
                || !_frames[i].IsCurled && Vector3.Dot(_frames[i].GravityUp, up) < MinAgreement
            )
            {
                continue;
            }

            var candidate = LocateAt(point, i);
            if (
                candidate.Frame.HasSurface
                && MathF.Abs(candidate.Lateral) <= candidate.Frame.HalfWidth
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
        var (lateral, height) = frame.Project(point);
        return new TrackLocation(
            Wrap((index + fraction) * _spacing),
            lateral,
            height,
            frame.At(lateral)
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
            fraction < 0.5f ? a.HasSurface : b.HasSurface,
            // exactly the same on ordinary stretches, where even rounding would be a turn
            a.GravityUp == b.GravityUp
                ? a.GravityUp
                : Vector3.Normalize(Vector3.Lerp(a.GravityUp, b.GravityUp, fraction))
        )
        {
            Curl = float.Lerp(a.Curl, b.Curl, fraction),
            HalfWidth = float.Lerp(a.HalfWidth, b.HalfWidth, fraction),
        };
    }

    private int WrapIndex(int index) => (index % _frames.Length + _frames.Length) % _frames.Length;

    private static void CheckTubes(TrackLayout layout)
    {
        foreach (var tube in layout.Tubes)
        {
            if (tube.Length < 2 * Tube.CurlLength || tube.Radius * MathF.PI < layout.HalfWidth)
            {
                throw new ArgumentException(
                    $"Track '{layout.Name}' has a tube at {tube.Start} m that is too small. It needs a length of at least "
                        + $"{2 * Tube.CurlLength} m, and a radius of at least {layout.HalfWidth / MathF.PI:F1} m.",
                    nameof(layout)
                );
            }

            if (layout.Gaps.Any(gap => gap.Start < tube.End && gap.End > tube.Start))
            {
                throw new ArgumentException(
                    $"Track '{layout.Name}' has a gap in the tube at {tube.Start} m. Move one of them.",
                    nameof(layout)
                );
            }
        }
    }

    private static void CheckWideStretches(TrackLayout layout)
    {
        foreach (var wide in layout.WideStretches)
        {
            if (wide.Length < 2 * WideStretch.EaseLength || wide.HalfWidth < layout.HalfWidth)
            {
                throw new ArgumentException(
                    $"Track '{layout.Name}' has a wide stretch at {wide.Start} m that is too small. It needs a length of at "
                        + $"least {2 * WideStretch.EaseLength} m, and a half width of at least {layout.HalfWidth} m.",
                    nameof(layout)
                );
            }

            if (layout.Tubes.Any(tube => tube.Start < wide.End && tube.End > wide.Start))
            {
                throw new ArgumentException(
                    $"Track '{layout.Name}' has a tube in the wide stretch at {wide.Start} m. Move one of them.",
                    nameof(layout)
                );
            }
        }
    }

    private static void CheckDirections(TrackLayout layout)
    {
        for (var i = 0; i < layout.Points.Count; i++)
        {
            var next = (i + 1) % layout.Points.Count;
            if (Vector3.Dot(UpAt(layout.Points, i), UpAt(layout.Points, next)) <= 0)
            {
                throw new ArgumentException(
                    $"Track '{layout.Name}' turns by 90 degrees or more between points {i} and {next}. Add points in between.",
                    nameof(layout)
                );
            }
        }
    }

    private static Vector3 UpAt(IReadOnlyList<TrackPoint> points, int index) =>
        points[index].Up is { } up ? Vector3.Normalize(up) : Vector3.UnitY;

    private TrackFrame[] BuildFrames(Sample[] samples)
    {
        var count = samples.Length;
        var forward = new Vector3[count];
        for (var i = 0; i < count; i++)
        {
            forward[i] = Vector3.Normalize(
                samples[(i + 1) % count].Position - samples[(i + count - 1) % count].Position
            );
        }

        var gravityUp = SmoothGravity(samples);
        var curvature = new float[count];
        for (var i = 0; i < count; i++)
        {
            var turn = Vector3.Dot(
                Vector3.Cross(forward[i], forward[(i + 1) % count]),
                gravityUp[i]
            );
            curvature[i] = -turn / _spacing; // turning about the up axis leads to the left
        }

        for (var i = 0; i < count; i++)
        {
            // Where there is no surface, bends mean nothing: a jump's far side may lie beside its near side.
            if (IsInGap(i * _spacing))
            {
                curvature[i] = 0;
            }
        }

        curvature = Smooth(curvature);
        var frames = new TrackFrame[count];
        for (var i = 0; i < count; i++)
        {
            var steepness = Vector3.Dot(gravityUp[i], forward[i]);
            if (MathF.Abs(steepness) > MaxSteepness)
            {
                throw new ArgumentException(
                    $"Track '{Layout.Name}' is too steep at {i * _spacing:F0} m. Give the points there an up direction."
                );
            }

            var (curl, halfWidth, closure) = CrossSectionAt(i * _spacing);
            // a tube has no use for banking, which would only move it aside
            var bank =
                Math.Clamp(curvature[i] * BankPerCurvature, -MaxBank, MaxBank) * (1 - closure);
            var level = Vector3.Normalize(gravityUp[i] - forward[i] * steepness);
            var up = Vector3.Transform(level, Quaternion.CreateFromAxisAngle(forward[i], bank));
            frames[i] = new TrackFrame(
                samples[i].Position,
                forward[i],
                up,
                curvature[i],
                !IsInGap(i * _spacing),
                gravityUp[i]
            )
            {
                Curl = curl,
                HalfWidth = halfWidth,
            };
        }

        return frames;
    }

    /// <summary>Rounds off where one stretch hands over to another. Ordinary gravity stays exactly what it is.</summary>
    private Vector3[] SmoothGravity(Sample[] samples)
    {
        var reach = (int)(GravitySmoothingDistance / _spacing / 2);
        var result = new Vector3[samples.Length];
        for (var i = 0; i < samples.Length; i++)
        {
            var sum = Vector3.Zero;
            var isOrdinary = true;
            for (var j = -reach; j <= reach; j++)
            {
                var up = samples[(i + j + samples.Length) % samples.Length].GravityUp;
                isOrdinary &= up == Vector3.UnitY;
                sum += up;
            }

            result[i] = isOrdinary ? Vector3.UnitY : Vector3.Normalize(sum);
        }

        return result;
    }

    /// <summary>How the surface is shaped across the track. Where it curls up, it widens until the edges meet.</summary>
    private (float Curl, float HalfWidth, float Closure) CrossSectionAt(float distance)
    {
        foreach (var tube in _tubes)
        {
            var closure = tube.ClosureAt(distance);
            if (closure > 0)
            {
                var halfWidth = float.Lerp(Layout.HalfWidth, tube.Radius * MathF.PI, closure);
                return (closure / tube.Radius, halfWidth, closure);
            }
        }

        foreach (var wide in Layout.WideStretches)
        {
            var share = wide.ShareAt(distance);
            if (share > 0)
            {
                return (0, float.Lerp(Layout.HalfWidth, wide.HalfWidth, share), 0);
            }
        }

        return (0, Layout.HalfWidth, 0);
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
    private static Sample[] Resample(IReadOnlyList<TrackPoint> points, out float length)
    {
        var curve = new Vector3[points.Count * CurveSteps + 1];
        var travelled = new float[curve.Length];
        for (var i = 0; i < curve.Length; i++)
        {
            curve[i] = CatmullRom(points, i / CurveSteps, (float)(i % CurveSteps) / CurveSteps);
            travelled[i] = i == 0 ? 0 : travelled[i - 1] + Vector3.Distance(curve[i - 1], curve[i]);
        }

        length = travelled[^1];
        var samples = new Sample[(int)MathF.Round(length / TargetSpacing)];
        var step = 0;
        for (var i = 0; i < samples.Length; i++)
        {
            var distance = i * length / samples.Length;
            while (travelled[step + 1] < distance)
            {
                step++;
            }

            var fraction = (distance - travelled[step]) / (travelled[step + 1] - travelled[step]);
            samples[i] = new Sample(
                Vector3.Lerp(curve[step], curve[step + 1], fraction),
                GravityUpAt(points, (step + fraction) / CurveSteps)
            );
        }

        return samples;
    }

    /// <summary>Against gravity, between two points of the layout.</summary>
    private static Vector3 GravityUpAt(IReadOnlyList<TrackPoint> points, float place)
    {
        var index = (int)place % points.Count;
        var next = (index + 1) % points.Count;
        if (points[index].Up is null && points[next].Up is null)
        {
            return Vector3.UnitY;
        }

        var up = Vector3.Lerp(UpAt(points, index), UpAt(points, next), place - MathF.Floor(place));
        return Vector3.Normalize(up);
    }

    /// <summary>Centripetal Catmull-Rom: passes through every point, without loops or overshooting.</summary>
    private static Vector3 CatmullRom(IReadOnlyList<TrackPoint> points, int segment, float fraction)
    {
        var count = points.Count;
        var p0 = points[(segment + count - 1) % count].Position;
        var p1 = points[segment % count].Position;
        var p2 = points[(segment + 1) % count].Position;
        var p3 = points[(segment + 2) % count].Position;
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

    private readonly record struct Sample(Vector3 Position, Vector3 GravityUp);
}

/// <summary>A rock that floats in the world.</summary>
/// <param name="Center">Its middle.</param>
/// <param name="Radius">Its size.</param>
public readonly record struct Rock(Vector3 Center, float Radius);
