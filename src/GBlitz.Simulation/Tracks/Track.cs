using System.Numerics;

namespace GBlitz.Simulation.Tracks;

/// <summary>
/// A track that can be driven on: a closed ribbon in space, banked in its curves, and shortcuts that leave it and come back.
/// </summary>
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

    // Where two roads overlap, they are this level with each other.
    private const float MaxRoadStep = 1;
    private const float RoadTolerance = 0.5f; // metres: a shortcut's own ends belong to both

    private readonly Ribbon[] _roads; // the lap, followed by the shortcuts
    private readonly Obstacle[] _obstacles;
    private readonly TrackGap[] _gaps;
    private readonly Blade[] _blades;
    private readonly Fan[] _fans;
    private readonly RechargeStrip[] _rechargeStrips;
    private readonly BoosterPad[] _boosterPads;
    private readonly HazardStrip[] _hazards;
    private readonly ElectricField[] _fields;
    private readonly MagneticStrip[] _magnets;
    private readonly Rock[] _rocks;
    private readonly RingPlace[] _rings;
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
        _fans = [.. layout.Fans];
        _rechargeStrips = [.. layout.RechargeStrips];
        _boosterPads = [.. layout.BoosterPads];
        _hazards = [.. layout.HazardStrips];
        _fields = [.. layout.ElectricFields];
        _magnets = [.. layout.MagneticStrips];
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

        CheckShortcuts(layout, length);
        var frames = BuildFrames(samples);
        var lap = new Ribbon(frames, 0, 0, _spacing, _spacing, isLoop: true);
        _roads = [lap, .. layout.Shortcuts.Select((shortcut, i) => Connect(lap, shortcut, i + 1))];
        // banking lowers one of the edges
        LowestAltitude = frames.Min(frame =>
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
        _rings =
        [
            .. layout.BoosterRings.Select(ring =>
            {
                var frame = FrameAt(ring.Distance);
                // upright, however steep the way is that leads through it
                var facing = Vector3.Normalize(
                    frame.Forward - frame.GravityUp * Vector3.Dot(frame.Forward, frame.GravityUp)
                );
                var right = Vector3.Cross(facing, frame.GravityUp);
                return new RingPlace(
                    frame.Position + right * ring.Lateral + frame.GravityUp * ring.Height,
                    facing,
                    frame.GravityUp,
                    ring.Radius
                );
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

    /// <summary>The layout's fans, likewise.</summary>
    public ReadOnlySpan<Fan> Fans => _fans;

    /// <summary>The layout's electric fields, likewise.</summary>
    public ReadOnlySpan<ElectricField> ElectricFields => _fields;

    /// <summary>The layout's magnetic strips, likewise.</summary>
    public ReadOnlySpan<MagneticStrip> MagneticStrips => _magnets;

    /// <summary>The layout's floating rocks, placed in the world.</summary>
    public ReadOnlySpan<Rock> Rocks => _rocks;

    /// <summary>The layout's booster rings, placed in the world.</summary>
    public ReadOnlySpan<RingPlace> Rings => _rings;

    /// <summary>How many roads there are: the lap is the first one (0), and each shortcut is another.</summary>
    public int RoadCount => _roads.Length;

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
    /// <param name="road">Which road. A shortcut has nothing beyond its ends: there, this is the nearest one.</param>
    /// <returns>The frame there.</returns>
    public TrackFrame FrameAt(float distance, int road = 0) => _roads[road].FrameAt(Wrap(distance));

    /// <summary>How long a road is. For a shortcut, this is less than the stretch of the lap that it skips.</summary>
    /// <param name="road">Which road.</param>
    /// <returns>Metres.</returns>
    public float LengthOf(int road) => _roads[road].Length;

    /// <summary>Whether a place is on one of the layout's recharge strips.</summary>
    /// <param name="place">The place; its height doesn't matter.</param>
    /// <returns>True if it is.</returns>
    public bool IsOnRechargeStrip(in TrackLocation place)
    {
        foreach (var strip in _rechargeStrips)
        {
            if (
                place.Road == 0
                && Wrap(place.Distance - strip.Start) <= strip.Length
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
                place.Road == 0
                && Wrap(place.Distance - pad.Start) <= pad.Length
                && MathF.Abs(place.Frame.Across(pad.Lateral, place.Lateral)) <= pad.Width / 2
            )
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Whether a place is on one of the layout's hazard strips.</summary>
    /// <param name="place">The place; its height doesn't matter.</param>
    /// <returns>True if it is.</returns>
    public bool IsOnHazard(in TrackLocation place)
    {
        foreach (var strip in _hazards)
        {
            if (
                place.Road == strip.Road
                && Wrap(place.Distance - strip.Start) <= strip.Length
                && MathF.Abs(place.Lateral - strip.Lateral) <= strip.Width / 2
            )
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Whether a place is on or above one of the layout's magnetic strips.</summary>
    /// <param name="place">The place; its height doesn't matter.</param>
    /// <returns>True if it is.</returns>
    public bool IsOnMagneticStrip(in TrackLocation place)
    {
        foreach (var strip in _magnets)
        {
            if (
                place.Road == strip.Road
                && Wrap(place.Distance - strip.Start) <= strip.Length
                && MathF.Abs(place.Frame.Across(strip.Lateral, place.Lateral)) <= strip.Width / 2
            )
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Whether something flew through a booster ring.</summary>
    /// <param name="from">Where it was.</param>
    /// <param name="to">Where it is, one step later.</param>
    /// <returns>True if it did, in racing direction.</returns>
    public bool PassesRing(Vector3 from, Vector3 to)
    {
        foreach (var ring in _rings)
        {
            var before = Vector3.Dot(from - ring.Center, ring.Forward);
            var after = Vector3.Dot(to - ring.Center, ring.Forward);
            if (before >= 0 || after < 0)
            {
                continue;
            }

            var place = Vector3.Lerp(from, to, before / (before - after));
            if (Vector3.DistanceSquared(place, ring.Center) < ring.Radius * ring.Radius)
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
    /// <param name="road">Which road it is on.</param>
    /// <returns>Its location.</returns>
    public TrackLocation Locate(Vector3 point, float near, int road = 0) =>
        _roads[road].Locate(point, Wrap(near));

    /// <summary>
    /// Finds another road that a point is on or above, where a shortcut leaves the lap or comes back to it. There, the
    /// surfaces overlap, and gliders change from one to the other by driving on.
    /// </summary>
    /// <param name="point">The point.</param>
    /// <param name="here">Where it is on its own road.</param>
    /// <param name="margin">How far inside the other road's edges it has to be.</param>
    /// <param name="other">Where it is on the other road.</param>
    /// <returns>False if its own road is the only one there.</returns>
    public bool TryFindOtherRoad(
        Vector3 point,
        in TrackLocation here,
        float margin,
        out TrackLocation other
    )
    {
        for (var i = 0; i < Layout.Shortcuts.Count; i++)
        {
            var shortcut = Layout.Shortcuts[i];
            var road = i + 1;
            if (
                here.Road != 0 && here.Road != road
                || here.Distance < shortcut.Start - RoadTolerance
                || here.Distance > shortcut.End + RoadTolerance
            )
            {
                continue;
            }

            var near = OnOtherRoad(here.Distance, shortcut, road, isShortcut: here.Road == road);
            other = Locate(point, near, here.Road == 0 ? road : 0);
            if (
                MathF.Abs(other.Lateral) <= other.Frame.HalfWidth - margin
                && MathF.Abs(other.Height - here.Height) < MaxRoadStep
                && other.Distance >= shortcut.Start - RoadTolerance
                && other.Distance <= shortcut.End + RoadTolerance
            )
            {
                return true;
            }
        }

        other = default;
        return false;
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
        if (before.Road != 0)
        {
            return point; // shortcuts are flat
        }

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
        foreach (var road in _roads)
        {
            road.FindBelow(point, up, ref location, ref found);
        }

        return found;
    }

    /// <summary>
    /// The place on the other road that is as many metres from the junction. That close to it, both lead the same way.
    /// </summary>
    private float OnOtherRoad(float distance, in Shortcut shortcut, int road, bool isShortcut)
    {
        var scale = (shortcut.End - shortcut.Start) / _roads[road].Length; // progress per metre on the shortcut
        if (isShortcut)
        {
            scale = 1 / scale;
        }

        var (fromStart, toEnd) = (distance - shortcut.Start, shortcut.End - distance);
        return fromStart < toEnd
            ? shortcut.Start + fromStart * scale
            : shortcut.End - toEnd * scale;
    }

    private static void CheckTubes(TrackLayout layout)
    {
        foreach (var tube in layout.Tubes)
        {
            if (tube.Length < 2 * tube.CurlLength || tube.Radius * MathF.PI < layout.HalfWidth)
            {
                throw new ArgumentException(
                    $"Track '{layout.Name}' has a tube at {tube.Start} m that is too small. It needs a length of at least "
                        + $"{2 * tube.CurlLength} m, and a radius of at least {layout.HalfWidth / MathF.PI:F1} m.",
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

    private static void CheckShortcuts(TrackLayout layout, float length)
    {
        foreach (var shortcut in layout.Shortcuts)
        {
            if (
                shortcut.Start < 0
                || shortcut.End > length
                || shortcut.End - shortcut.Start < 2 * Shortcut.JunctionLength
            )
            {
                throw new ArgumentException(
                    $"Track '{layout.Name}' has a shortcut at {shortcut.Start} m that is too short, or doesn't end before "
                        + $"the start line. It has to skip at least {2 * Shortcut.JunctionLength} m.",
                    nameof(layout)
                );
            }
        }

        var roads = layout.Shortcuts.Count;
        if (layout.HazardStrips.FirstOrDefault(strip => strip.Road > roads) is { Road: > 0 } lost)
        {
            throw new ArgumentException(
                $"Track '{layout.Name}' has a hazard strip on road {lost.Road}, but only {roads} shortcuts.",
                nameof(layout)
            );
        }

        if (layout.MagneticStrips.FirstOrDefault(strip => strip.Road > roads) is { Road: > 0 } gone)
        {
            throw new ArgumentException(
                $"Track '{layout.Name}' has a magnetic strip on road {gone.Road}, but only {roads} shortcuts.",
                nameof(layout)
            );
        }
    }

    /// <summary>
    /// Builds a shortcut: a smooth curve that leaves the lap in the direction it has there, and meets it again likewise.
    /// </summary>
    private Ribbon Connect(Ribbon lap, in Shortcut shortcut, int road)
    {
        const int steps = 2000;
        const float handle = 0.35f; // of the distance between both ends: about as even as a bend can be
        var (from, to) = (lap.FrameAt(shortcut.Start), lap.FrameAt(shortcut.End));
        var start = from.Position + from.Right * shortcut.Lateral;
        var end = to.Position + to.Right * shortcut.Lateral;
        var reach = Vector3.Distance(start, end) * handle;
        var (leaving, arriving) = (start + from.Forward * reach, end - to.Forward * reach);
        var curve = new Vector3[steps + 1];
        var travelled = new float[steps + 1];
        for (var i = 0; i <= steps; i++)
        {
            var t = (float)i / steps;
            var a = Vector3.Lerp(start, leaving, t);
            var b = Vector3.Lerp(leaving, arriving, t);
            var c = Vector3.Lerp(arriving, end, t);
            curve[i] = Vector3.Lerp(Vector3.Lerp(a, b, t), Vector3.Lerp(b, c, t), t);
            travelled[i] = i == 0 ? 0 : travelled[i - 1] + Vector3.Distance(curve[i - 1], curve[i]);
        }

        var count = (int)MathF.Round(travelled[^1] / TargetSpacing) + 1;
        var spacing = travelled[^1] / (count - 1);
        var places = new Vector3[count];
        var step = 0;
        for (var i = 0; i < count; i++)
        {
            while (step < steps - 1 && travelled[step + 1] < i * spacing)
            {
                step++;
            }

            var share = (i * spacing - travelled[step]) / (travelled[step + 1] - travelled[step]);
            places[i] = Vector3.Lerp(curve[step], curve[step + 1], share);
        }

        var frames = new TrackFrame[count];
        for (var i = 0; i < count; i++)
        {
            var forward =
                i == 0 ? from.Forward
                : i == count - 1 ? to.Forward
                : Vector3.Normalize(places[i + 1] - places[i - 1]);
            var next = i + 2 < count ? Vector3.Normalize(places[i + 2] - places[i]) : to.Forward;
            var turn = Vector3.Dot(Vector3.Cross(forward, next), Vector3.UnitY);
            frames[i] = new TrackFrame(
                places[i],
                forward,
                Vector3.Normalize(Vector3.UnitY - forward * forward.Y),
                -turn / spacing,
                HasSurface: true,
                Vector3.UnitY
            )
            {
                HalfWidth = shortcut.HalfWidth,
            };
        }

        var lapSpacing = (shortcut.End - shortcut.Start) / (count - 1);
        return new Ribbon(frames, road, shortcut.Start, spacing, lapSpacing, isLoop: false);
    }

    /// <summary>How level the lap has to be, from 0 to 1: a shortcut can only join a surface that doesn't lean.</summary>
    private float LevelAt(float distance)
    {
        var level = 0f;
        foreach (var shortcut in Layout.Shortcuts)
        {
            level = MathF.Max(level, shortcut.LevelAt(distance));
        }

        return level;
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
                Math.Clamp(curvature[i] * BankPerCurvature, -MaxBank, MaxBank)
                * (1 - closure)
                * (1 - LevelAt(i * _spacing));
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

/// <summary>A booster ring in the world.</summary>
/// <param name="Center">Its middle.</param>
/// <param name="Forward">The direction it has to be flown through.</param>
/// <param name="Up">Where its top is.</param>
/// <param name="Radius">Of its opening.</param>
public readonly record struct RingPlace(Vector3 Center, Vector3 Forward, Vector3 Up, float Radius);
