using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Features.Tracks.Peak;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Ascent;

/// <summary>
/// The surroundings of Glory's Ascent: a sea of clouds with one mountain in it, and below that a land of firs, where the road
/// goes through the ground.
/// </summary>
internal sealed class AscentWorld : IScenery
{
    /// <summary>Altitude of the endless plane that the land hides. The tube has to fit in between.</summary>
    public const float BelowEverything = -400;

    private const float WaterCell = 60;
    private const float WaterReach = 6900;

    /// <summary>Towards the sun, which is low: long shadows give the clouds their shape.</summary>
    public static Vector3 SunDirection { get; } = new(0.62f, 0.30f, 0.70f);

    private readonly LandField _field;
    private readonly CloudSea _clouds;
    private readonly Track _track;

    /// <summary>Shapes the land.</summary>
    /// <param name="track">The track.</param>
    public AscentWorld(Track track)
    {
        _track = track;
        _field = new LandField(track);
        _clouds = new CloudSea(track, _field);
        Ground = new Land(_field);
    }

    /// <inheritdoc />
    public IGround Ground { get; }

    /// <inheritdoc />
    public IEnumerable<MeshData> Build()
    {
        var crowns = MaterialData.Load("canopy");
        var land = crowns with
        {
            Surface = SurfaceKind.Land,
            BaseColor = new Vector4(1.9f, 2.2f, 1.5f, 1),
            OrmImage = MaterialData.Load("rock").BaseColorImage,
            EmissiveImage = MaterialData.Load("meadow").BaseColorImage,
            Emissive = new Vector3(1.15f, 1.35f, 0.85f),
        };
        var boughs = MaterialData.Load("fir") with
        {
            Surface = SurfaceKind.Foliage,
            BaseColor = new Vector4(1.35f, 1.35f, 0.9f, 1),
            Metallic = 0, // no snow
        };
        // around everything, but the shader draws it infinitely far away
        const float skyReach = 3500; // still inside of the camera's range from everywhere on the lap
        var reach = new Vector3(skyReach);
        var sky = new MeshBuilder();
        sky.Box(
            -reach,
            reach,
            Matrix4x4.CreateTranslation(LandField.Peak.X, 800, LandField.Peak.Y)
        );
        return
        [
            .. new LandMesh(_field).Build(land),
            .. new Summit().Build(),
            .. new Woods(_field).Build(
                boughs,
                PeakMaterials.Plain(new Vector3(0.026f, 0.024f, 0.016f))
            ),
            .. new StoneCircle(_field).Build(),
            .. BuildWater(),
            .. new Palace(_track).Build(),
            .. new Viaduct(_track).Build(),
            .. new Roadside(_track).Build(),
            .. new Roots(_track, _field).Build(),
            .. new Bifrost(_track).Build(),
            .. new SacredFire(_track).Build(),
            .. _clouds.Build(SunDirection),
            sky.Build(
                "Sky",
                MaterialData.LoadSky("glory") with
                {
                    BaseColor = new Vector4(1.55f, 1.5f, 1.45f, 1),
                }
            ),
        ];
    }

    /// <inheritdoc />
    public float GroundBelow(Vector3 place) => _field.HeightAt(new Vector2(place.X, place.Z));

    /// <summary>The river and the lake: level, and only where the land lies below them. The tube stays dry.</summary>
    private IEnumerable<MeshData> BuildWater()
    {
        var mesh = new MeshBuilder(tileSize: 55);
        for (var x = -WaterReach; x < WaterReach; x += WaterCell)
        {
            for (var z = -WaterReach; z < WaterReach; z += WaterCell)
            {
                var low = LandField.Peak + new Vector2(x, z);
                var lowest = float.MaxValue;
                for (var i = 0; i <= 3; i++)
                {
                    for (var j = 0; j <= 3; j++)
                    {
                        var place = low + new Vector2(i, j) * (WaterCell / 3);
                        lowest = MathF.Min(lowest, _field.HeightAt(place));
                    }
                }

                if (lowest < LandField.WaterLevel)
                {
                    mesh.Quad(
                        Place(low),
                        Place(low + new Vector2(WaterCell, 0)),
                        Place(low + new Vector2(WaterCell)),
                        Place(low + new Vector2(0, WaterCell)),
                        Vector3.UnitY
                    );
                }
            }
        }

        var material = new MaterialData
        {
            BaseColor = new Vector4(0.010f, 0.060f, 0.056f, 1),
            NormalImage = MaterialData.Load("snow").NormalImage, // ripples
            Emissive = new Vector3(0.003f, 0.027f, 0.027f), // light that comes back from below its surface
            Metallic = 0,
            Roughness = 0.10f,
        };
        return Blocks.Split(mesh.Build("Water", material));

        static Vector3 Place(Vector2 place) => new(place.X, LandField.WaterLevel, place.Y);
    }

    /// <summary>The land, except where the road leads through it.</summary>
    private sealed class Land(LandField field) : IGround
    {
        private const float Margin = 60; // around the road: the tube's walls keep gliders in
        private const float NoGround = 1000;

        public float ClearanceAt(Vector3 place)
        {
            var flat = new Vector2(place.X, place.Z);
            var low = Vector2.Min(field.Entry, field.Exit) - new Vector2(Margin);
            var high = Vector2.Max(field.Entry, field.Exit) + new Vector2(Margin);
            var isBetween = flat.X > low.X && flat.X < high.X && flat.Y > low.Y && flat.Y < high.Y;
            var isAtHole =
                Vector2.Distance(flat, field.Entry) < Margin
                || Vector2.Distance(flat, field.Exit) < Margin;
            return isAtHole || (isBetween && place.Y < 0)
                ? NoGround
                : place.Y - field.HeightAt(flat);
        }
    }
}
