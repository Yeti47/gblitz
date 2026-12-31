using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Reach;

/// <summary>
/// The surroundings of Stormglass Reach: windswept plains below a thunderstorm, a ridge of iron rock, and a lake so calm that
/// it mirrors all of it.
/// </summary>
internal sealed class ReachWorld : IScenery
{
    /// <summary>
    /// Altitude of the endless plane below every track. Here it is out of sight, or it would cover what the lake mirrors.
    /// </summary>
    public const float BelowEverything = -100_000;

    private const float WaterCell = 40;

    // The road hovers about two metres above the water and the plains. Gliders that miss it may dip into them while they
    // dissolve; otherwise, even a landing on the road would count as a crash into the ground.
    private const float Dip = 3;

    private readonly Track _track;
    private readonly TunnelMouth _entry;
    private readonly TunnelMouth _exit;
    private readonly ReachField _field;

    /// <summary>Finds out where the tunnel begins and ends, and shapes the land around the road.</summary>
    /// <param name="track">The track.</param>
    public ReachWorld(Track track)
    {
        const float search = 700; // more than it takes the tunnel to disappear
        _track = track;
        var (start, end) = (StormglassReach.TunnelStart, StormglassReach.TunnelEnd);
        _entry = new TunnelMouth(track, altitude: 0, start, start + search);
        _exit = new TunnelMouth(track, StormglassReach.LakeLevel, end - search, end);
        _field = new ReachField(track, _entry);
        Ground = new Surface(track, _field);
        // only what is ahead on the way across the lake, and what is beside it
        const float beside = 3200;
        const float ahead = 5200;
        Mirror = new Mirror(
            StormglassReach.LakeLevel,
            new Vector2(-beside, _exit.High.Y),
            new Vector2(beside, ahead)
        );
    }

    /// <inheritdoc />
    public IGround Ground { get; }

    /// <inheritdoc />
    public Mirror? Mirror { get; }

    /// <inheritdoc />
    public IEnumerable<MeshData> Build()
    {
        var meadow = MaterialData.Load("meadow");
        var plains = meadow with
        {
            Surface = SurfaceKind.Prairie,
            BaseColor = GrassDesign.Tint,
            OrmImage = default,
            EmissiveImage = MaterialData.Load("rock").BaseColorImage,
            Emissive = new Vector3(0.95f, 0.80f, 0.74f),
        };
        // around everything, but the shader draws it infinitely far away
        var reach = new Vector3(2900);
        var sky = new MeshBuilder();
        sky.Box(
            -reach,
            reach,
            Matrix4x4.CreateTranslation(ReachField.LapMiddle.X, 0, ReachField.LapMiddle.Y)
        );
        var materials = new ReachMaterials();
        var coil = new Coil(_track);
        return
        [
            .. new PlainsMesh(_field, _entry).Build(plains),
            .. BuildLake(),
            .. new Prongs(_track).Build(materials),
            .. new Tunnel(_track).Build(materials),
            .. coil.Build(_field, materials),
            .. new Roadside(_field, MiddleOfTheFork(), coil).Build(plains, materials),
            Tornado.Build(),
            sky.Build("Storm", new MaterialData { Surface = SurfaceKind.Storm }),
        ];
    }

    /// <summary>Lets grass grow on the plains.</summary>
    /// <returns>The grass, for one race.</returns>
    public Grass CreateGrass() => new(_field, _entry);

    /// <inheritdoc />
    public float GroundBelow(Vector3 place) => _field.HeightAt(new Vector2(place.X, place.Z));

    private Vector2 MiddleOfTheFork()
    {
        const float middle = (StormglassReach.ForkStart + StormglassReach.ForkEnd) / 2;
        var both = _track.FrameAt(middle).Position + _track.FrameAt(middle, road: 1).Position;
        return new Vector2(both.X, both.Z) / 2;
    }

    /// <summary>The water: wherever the land lies below it. The tunnel stays dry.</summary>
    private IEnumerable<MeshData> BuildLake()
    {
        const float spare = 90; // the shore is that irregular
        var water = new MaterialData
        {
            Surface = SurfaceKind.Water,
            BaseColor = new Vector4(0.010f, 0.020f, 0.026f, 1),
        };
        var mesh = new MeshBuilder();
        var low = ReachField.LakeMiddle - ReachField.LakeSize - new Vector2(spare);
        var high = ReachField.LakeMiddle + ReachField.LakeSize + new Vector2(spare);
        // behind the tunnel's exit, nothing is mirrored but the sky, and the tunnel itself has to stay hidden
        foreach (
            var (from, to, mirrorsItself) in ((float, float, float)[])
                [(low.Y, _exit.High.Y, 1), (_exit.High.Y, high.Y, 0)]
        )
        {
            var rows = (int)MathF.Ceiling((to - from) / WaterCell);
            for (var i = 0; i < rows; i++)
            {
                var (z, next) = (from + i * WaterCell, MathF.Min(to, from + (i + 1) * WaterCell));
                for (var x = low.X; x < high.X; x += WaterCell)
                {
                    var middle = new Vector2(x + WaterCell / 2, (z + next) / 2);
                    if (ReachField.IsLake(middle, WaterCell))
                    {
                        LevelFaces.AddAround(
                            mesh,
                            new Vector2(x, z),
                            new Vector2(x + WaterCell, next),
                            _exit,
                            StormglassReach.LakeLevel,
                            new Vector2(mirrorsItself, 0)
                        );
                    }
                }
            }
        }

        _exit.AddTo(mesh, new Vector2(1, 0));
        return Blocks.Split(mesh.Build("Lake", water));
    }

    /// <summary>The plains and the lake, except where the tunnel leads through them.</summary>
    private sealed class Surface : IGround
    {
        private const float Margin = 60; // around the road: the tunnel's walls keep gliders in
        private const float NoGround = 1000;

        private readonly ReachField _field;
        private readonly Vector3 _low;
        private readonly Vector3 _high;

        public Surface(Track track, ReachField field)
        {
            const int step = 20;
            _field = field;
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
            if (isInside)
            {
                return NoGround;
            }

            var height = _field.HeightAt(new Vector2(place.X, place.Z));
            return place.Y - MathF.Max(height, StormglassReach.LakeLevel) + Dip;
        }
    }
}
