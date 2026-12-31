using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Reach;

/// <summary>
/// The surroundings of Stormglass Reach. So far, only what it takes to race there: plains, a calm lake, and the prongs
/// of the electric fields.
/// </summary>
internal sealed class ReachWorld : IScenery
{
    /// <summary>Altitude of the plains, except for their hollows.</summary>
    public const float PlainsLevel = 0;

    /// <summary>Altitude of the endless plane that the plains hide. The tunnel has to fit in between.</summary>
    public const float BelowEverything = -90;

    private const float LakeBed = -8; // where the pillars of the road end
    private const float Extent = 7000; // of the plains, from the middle of the lap
    private const float Row = 25; // how finely the shore is drawn
    private const float PlainsTile = 45; // metres

    // The road hovers less than two metres above the water. Gliders that miss it may dip into it while they dissolve;
    // otherwise, even a landing on the road would count as a crash into the ground.
    private const float Dip = 3;

    private static readonly Vector2 LakeMiddle = new(0, -1500);
    private static readonly Vector2 LakeSize = new(950, 1330);
    private static readonly float LakeStart = LakeMiddle.Y - LakeSize.Y;
    private static readonly float LakeEnd = LakeMiddle.Y + LakeSize.Y;
    private static readonly Vector2 LapMiddle = new(-1000, -1700);

    // West of this line, and north of the lake, the plains are made of equal columns. Only they can have hollows: beside the
    // shore, every row is divided differently, which would leave gaps between them.
    private const float ColumnsEnd = -1000;

    private readonly Track _track;
    private readonly TunnelMouth _entry;
    private readonly TunnelMouth _exit;
    private readonly Hollows _hollows;

    /// <summary>Finds out where the tunnel begins and ends.</summary>
    /// <param name="track">The track.</param>
    public ReachWorld(Track track)
    {
        const float search = 700; // more than it takes the tunnel to disappear
        _track = track;
        var (start, end) = (StormglassReach.TunnelStart, StormglassReach.TunnelEnd);
        _entry = new TunnelMouth(track, PlainsLevel, start, start + search);
        _exit = new TunnelMouth(track, StormglassReach.LakeLevel, end - search, end);
        _hollows = new Hollows(track);
        Ground = new Surface(track, _hollows);
    }

    /// <inheritdoc />
    public IGround Ground { get; }

    /// <inheritdoc />
    public IEnumerable<MeshData> Build()
    {
        var (plains, lake) = (new MeshBuilder(PlainsTile), new MeshBuilder(60));
        _entry.AddTo(plains);
        _exit.AddTo(lake);
        var (low, high) = (LapMiddle - new Vector2(Extent), LapMiddle + new Vector2(Extent));
        foreach (var (z, next) in Rows(low.Y, high.Y))
        {
            var (near, far) = (ShoreAt(z), ShoreAt(next));
            var middle = (ColumnsEnd, ColumnsEnd);
            AddRow(plains, PlainsLevel, (low.X, low.X), middle, z, next, _entry, _hollows);
            AddRow(plains, PlainsLevel, middle, (-near, -far), z, next, _entry, _hollows);
            AddRow(plains, PlainsLevel, (near, far), (high.X, high.X), z, next, _entry, _hollows);
        }

        foreach (var (z, next) in Rows(LakeStart, LakeEnd))
        {
            var (near, far) = (ShoreAt(z), ShoreAt(next));
            AddRow(lake, StormglassReach.LakeLevel, (-near, -far), (near, far), z, next, _exit);
        }

        var grass = MaterialData.Load("meadow") with
        {
            Surface = SurfaceKind.Terrain,
            BaseColor = new Vector4(0.62f, 0.68f, 0.52f, 1),
        };
        var water = new MaterialData
        {
            BaseColor = new Vector4(0.006f, 0.010f, 0.016f, 1),
            Metallic = 0,
            Roughness = 0.04f, // calm: a mirror
        };
        return
        [
            .. Blocks.Split(plains.Build("Plains", grass)),
            .. Blocks.Split(lake.Build("Lake", water)),
            .. new Prongs(_track).Build(),
        ];
    }

    /// <inheritdoc />
    public float GroundBelow(Vector3 place) =>
        IsLake(place) ? LakeBed : PlainsLevel - _hollows.DepthAt(new Vector2(place.X, place.Z));

    /// <summary>How far the lake reaches to either side, which is 0 where there is none.</summary>
    private static float ShoreAt(float z)
    {
        var away = (z - LakeMiddle.Y) / LakeSize.Y;
        return LakeSize.X * MathF.Sqrt(MathF.Max(0, 1 - away * away));
    }

    private static bool IsLake(Vector3 place) =>
        MathF.Abs(place.X - LakeMiddle.X) < ShoreAt(place.Z);

    /// <summary>
    /// Rows with a border exactly at both ends of the lake and of the tunnel mouths. They are the same for the plains and the
    /// lake, or there would be gaps along the shore.
    /// </summary>
    private IEnumerable<(float Start, float End)> Rows(float from, float to)
    {
        float[] ends = [LakeStart, LakeEnd, _entry.Low.Y, _entry.High.Y, _exit.Low.Y, _exit.High.Y];
        float[] borders = [from, .. ends.Where(end => end > from && end < to).Order(), to];
        for (var part = 0; part < borders.Length - 1; part++)
        {
            var (start, end) = (borders[part], borders[part + 1]);
            var count = Math.Max(1, (int)MathF.Ceiling((end - start) / Row));
            for (var i = 0; i < count; i++)
            {
                yield return (
                    float.Lerp(start, end, (float)i / count),
                    float.Lerp(start, end, (float)(i + 1) / count)
                );
            }
        }
    }

    /// <summary>
    /// Adds a face that is level, apart from hollows, if there are any, and leaves out the rectangle around a tunnel mouth.
    /// </summary>
    private static void AddRow(
        MeshBuilder mesh,
        float altitude,
        (float Near, float Far) left,
        (float Near, float Far) right,
        float z,
        float next,
        TunnelMouth mouth,
        Hollows? hollows = null
    )
    {
        const float tolerance = 0.01f;
        var isBeside = z > mouth.Low.Y - tolerance && next < mouth.High.Y + tolerance;
        if (isBeside && left.Near < mouth.Low.X && right.Near > mouth.High.X)
        {
            Add(left, (mouth.Low.X, mouth.Low.X));
            Add((mouth.High.X, mouth.High.X), right);
            return;
        }

        Add(left, right);

        void Add((float Near, float Far) a, (float Near, float Far) b)
        {
            // several, because a texture that repeats too often within one face loses its precision
            const float widest = 500;
            var count = Math.Max(1, (int)MathF.Ceiling((b.Near - a.Near) / widest));
            for (var i = 0; i < count; i++)
            {
                var (from, to) = ((float)i / count, (float)(i + 1) / count);
                var (start, end) = (
                    float.Lerp(a.Near, b.Near, from),
                    float.Lerp(a.Near, b.Near, to)
                );
                if (hollows is not null && hollows.Reach(new(start, z), new(end, next)))
                {
                    AddHollow(mesh, altitude, hollows, new(start, z), new(end, next));
                    continue;
                }

                mesh.Quad(
                    new Vector3(float.Lerp(a.Near, b.Near, from), altitude, z),
                    new Vector3(float.Lerp(a.Near, b.Near, to), altitude, z),
                    new Vector3(float.Lerp(a.Far, b.Far, to), altitude, next),
                    new Vector3(float.Lerp(a.Far, b.Far, from), altitude, next),
                    Vector3.UnitY
                );
            }
        }
    }

    /// <summary>Adds a rectangle that isn't level, in faces as fine as it takes.</summary>
    private static void AddHollow(
        MeshBuilder mesh,
        float altitude,
        Hollows hollows,
        Vector2 low,
        Vector2 high
    )
    {
        const float face = 6.5f; // metres
        const float block = 25; // the parts of the rectangle that are level after all stay whole
        var size = high - low;
        var blocks = Math.Max(1, (int)MathF.Round(size.X / block));
        var steps = (int)MathF.Ceiling(block / face);
        for (var i = 0; i < blocks; i++)
        {
            var from = low + new Vector2(size.X * i / blocks, 0);
            var to = new Vector2(low.X + size.X * (i + 1) / blocks, high.Y);
            var count = hollows.Reach(from, to) ? steps : 1;
            var corners = new uint[count + 1, count + 1];
            for (var x = 0; x <= count; x++)
            {
                for (var z = 0; z <= count; z++)
                {
                    var share = new Vector2(x, z) / count;
                    corners[x, z] = mesh.Add(VertexAt(from + (to - from) * share));
                }
            }

            for (var x = 0; x < count; x++)
            {
                for (var z = 0; z < count; z++)
                {
                    mesh.Triangle(corners[x, z], corners[x, z + 1], corners[x + 1, z + 1]);
                    mesh.Triangle(corners[x, z], corners[x + 1, z + 1], corners[x + 1, z]);
                }
            }
        }

        Vertex VertexAt(Vector2 place)
        {
            const float near = 1;
            var alongX = DepthAt(near, 0) - DepthAt(-near, 0);
            var alongZ = DepthAt(0, near) - DepthAt(0, -near);
            var normal = Vector3.Normalize(new Vector3(alongX, 2 * near, alongZ));
            var tangent = Vector3.Normalize(new Vector3(normal.Y, -normal.X, 0));
            return new Vertex(
                new Vector3(place.X, altitude - DepthAt(0, 0), place.Y),
                normal,
                new Vector4(tangent, 1),
                place / PlainsTile // continues on the level faces around it
            );

            float DepthAt(float x, float z) => hollows.DepthAt(place + new Vector2(x, z));
        }
    }

    /// <summary>The plains and the lake, except where the tunnel leads through them.</summary>
    private sealed class Surface : IGround
    {
        private const float Margin = 60; // around the road: the tunnel's walls keep gliders in
        private const float NoGround = 1000;

        private readonly Hollows _hollows;
        private readonly Vector3 _low;
        private readonly Vector3 _high;

        public Surface(Track track, Hollows hollows)
        {
            _hollows = hollows;
            const int step = 20;
            var (from, to) = (StormglassReach.TunnelStart, StormglassReach.TunnelEnd);
            var places = Enumerable
                .Range(0, (int)((to - from) / step) + 1)
                .Select(i => track.FrameAt(from + i * step).Position)
                .ToArray();
            _low = places.Aggregate(Vector3.Min) - new Vector3(Margin);
            _high = places.Aggregate(Vector3.Max) + new Vector3(Margin);
        }

        public float ClearanceAt(Vector3 place)
        {
            var isInside =
                place.X > _low.X
                && place.X < _high.X
                && place.Z > _low.Z
                && place.Z < _high.Z
                && place.Y > _low.Y;
            return isInside
                ? NoGround
                : place.Y - PlainsLevel + Dip + _hollows.DepthAt(new Vector2(place.X, place.Z));
        }
    }
}
