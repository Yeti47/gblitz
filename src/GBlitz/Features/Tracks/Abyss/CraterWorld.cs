using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Features.Tracks.Rocks;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Abyss;

/// <summary>
/// A crater field below a black sun, with a rift through it, towers whose windows light it, and rocks that float above a huge,
/// glowing crater.
/// </summary>
internal sealed class CraterWorld : IScenery
{
    private const float MetalTile = 14; // towers are large
    private const float SkyReach = 4500; // beyond the last ridge that is still visible, and before the end of the view
    private const int DistantRocks = 34;
    private const float LampRange = 60;
    private const float CeilingLampRange = 170; // where the ground is above the track, and out of reach otherwise
    private const float LampSpacing = 80;

    private static readonly Vector3 EmberColor = new(3.6f, 0.75f, 0.12f);
    private static readonly Vector3 LampColor = new(1.0f, 0.62f, 1.7f);

    private readonly Track _track;
    private readonly Rift _rift;
    private readonly CraterField _field;
    private readonly BakedLight _light = new();
    private readonly MeshBuilder _structure = new(MetalTile);
    private readonly MeshBuilder _windows = new();
    private readonly MeshBuilder _riftLamps = new();
    private readonly MeshBuilder _sky = new();

    /// <summary>Decides where everything goes.</summary>
    /// <param name="track">The track.</param>
    public CraterWorld(Track track)
    {
        _track = track;
        _rift = new Rift(track);
        _field = new CraterField(track, _rift);
        Ground = new CraterGround(_field, _rift);
    }

    /// <inheritdoc />
    public IGround Ground { get; }

    /// <inheritdoc />
    public IEnumerable<MeshData> Build()
    {
        // first everything that gives light, then everything that is lit
        new Towers(_structure, _windows, _light).Build(_track, _field, _rift);
        _rift.AddLamps(_light, _riftLamps, _structure);
        AddTrackLight();
        _field.AddGlow(_light, EmberColor);

        var rock = new RockMesh(_light);
        _field.AddTo(rock);
        _rift.AddTo(rock);
        AddRocks(rock);
        AddSky();
        return
        [
            rock.Build("regolith", new Vector3(1.35f, 1.3f, 1.4f), new Vector3(4.2f, 0.72f, 0.07f)),
            _structure.Build(
                "Towers",
                MaterialData.Load("metal") with
                {
                    BaseColor = new Vector4(0.42f, 0.38f, 0.48f, 1),
                }
            ),
            _windows.Build("Windows", Glowing(Towers.Glow)),
            _riftLamps.Build("Rift lamps", Glowing(new Vector3(4.6f, 0.42f, 0.28f))),
            _sky.Build("Sky", MaterialData.LoadSky("abyss")),
        ];
    }

    /// <inheritdoc />
    public float GroundBelow(Vector3 place)
    {
        var flat = new Vector2(place.X, place.Z);
        return _rift.DistanceTo(flat) < 0 ? _rift.FloorAt(flat) : _field.HeightAt(flat) - 1;
    }

    /// <summary>What the lamps along the track shed on the rock around it.</summary>
    private void AddTrackLight()
    {
        for (var distance = 0f; distance < _track.Length; distance += LampSpacing)
        {
            var frame = _track.FrameAt(distance);
            var isUpsideDown = frame.GravityUp.Y < -0.5f;
            _light.Add(
                frame.Position + frame.Up * 3,
                LampColor,
                isUpsideDown ? CeilingLampRange : LampRange
            );
        }
    }

    /// <summary>The rocks in the way, and more of them far enough away to never be reached.</summary>
    private void AddRocks(RockMesh mesh)
    {
        var gap = _track.Layout.Gaps.MaxBy(gap => gap.Length);
        var ramp = _track.FrameAt(gap.Start);
        // somebody has put a floodlight on the ramp: the only light from in front
        _light.Add(
            ramp.Position - ramp.Forward * 40 + ramp.Up * 30,
            new Vector3(2.6f, 2.0f, 3.2f),
            620
        );

        var seed = 1;
        foreach (var rock in _track.Rocks)
        {
            mesh.AddBoulder(rock.Center, rock.Radius, seed++);
        }

        var random = new Random(5);
        for (var i = 0; i < DistantRocks; i++)
        {
            var along = _track.FrameAt(
                gap.Start + gap.Length * (random.NextSingle() * 1.6f - 0.3f)
            );
            var side = i % 2 == 0 ? 1 : -1;
            var place =
                along.Position
                + along.Right * (side * (95 + 210 * random.NextSingle()))
                + Vector3.UnitY * (150 * random.NextSingle() - 25);
            mesh.AddBoulder(place, 5 + 20 * MathF.Pow(random.NextSingle(), 2), seed++);
        }
    }

    private void AddSky()
    {
        var (low, high) = _field.Area;
        var middle = (low + high) / 2;
        var reach = new Vector3(SkyReach);
        _sky.Box(-reach, reach, Matrix4x4.CreateTranslation(middle.X, 0, middle.Y));
    }

    private static MaterialData Glowing(Vector3 light) =>
        new()
        {
            BaseColor = new Vector4(0.02f, 0.02f, 0.02f, 1),
            Emissive = light,
            Metallic = 0,
        };
}
