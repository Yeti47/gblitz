using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Peak;

/// <summary>A vast frozen lake with giant ice crystals, below a sky at dawn.</summary>
/// <param name="track">The track, which the crystals stay away from.</param>
internal sealed class IceField(Track track) : IScenery
{
    /// <summary>Altitude of the ice. The track's lowest point is at 0.</summary>
    public const float GroundHeight = -12;

    private const int Crystals = 260;
    private const int CrystalSides = 6;
    private const float CrystalMargin = 80; // keeps the hairpin's infield open for shortcuts
    private const float LandscapeMargin = 700;
    private const float IceReach = 6000; // the haze has swallowed the ice well before its edge
    private const float SkyReach = 2500; // anything between the track and the farthest that cameras see
    private const float CrystalTile = 16;

    private readonly MeshBuilder _crystals = new(CrystalTile);
    private readonly MeshBuilder _ice = new();
    private readonly MeshBuilder _sky = new();

    /// <inheritdoc />
    public IGround Ground { get; } = new Ice();

    /// <inheritdoc />
    public IEnumerable<MeshData> Build()
    {
        AddCrystals();
        AddSurroundings();
        return
        [
            _crystals.Build(
                "Crystals",
                MaterialData.Load("crystal") with
                {
                    BaseColor = new Vector4(0.62f, 0.82f, 1.05f, 1),
                    Emissive = new Vector3(0.010f, 0.045f, 0.075f), // light that gets lost inside
                }
            ),
            _ice.Build(
                "Ice",
                MaterialData.Load("lake") with
                {
                    Surface = SurfaceKind.Terrain,
                    BaseColor = new Vector4(0.62f, 0.86f, 1, 1),
                }
            ),
            _sky.Build("Sky", MaterialData.LoadSky("frostline")),
        ];
    }

    /// <inheritdoc />
    public float GroundBelow(Vector3 place) => GroundHeight;

    /// <summary>Ice crystals all around, always in the same places.</summary>
    private void AddCrystals()
    {
        var line = Enumerable
            .Range(0, (int)(track.Length / 20))
            .Select(i => track.FrameAt(i * 20).Position)
            .Select(position => new Vector2(position.X, position.Z))
            .ToArray();
        var low = line.Aggregate(Vector2.Min) - new Vector2(LandscapeMargin);
        var high = line.Aggregate(Vector2.Max) + new Vector2(LandscapeMargin);
        var random = new Random(3);
        for (var i = 0; i < Crystals; i++)
        {
            var spot = low + (high - low) * new Vector2(random.NextSingle(), random.NextSingle());
            var scale = random.NextSingle();
            var room = line.Min(point => Vector2.Distance(point, spot)) - CrystalMargin;
            var radius = 5 + 14 * scale * scale;
            if (room > radius)
            {
                var tilt = Quaternion.CreateFromYawPitchRoll(
                    random.NextSingle() * MathF.Tau,
                    0.25f * scale,
                    0
                );
                AddCrystal(
                    new Vector3(spot.X, GroundHeight - 4, spot.Y),
                    radius,
                    radius * (3 + 3 * scale),
                    tilt
                );
            }
        }
    }

    /// <summary>The ice below, and the sky all around.</summary>
    private void AddSurroundings()
    {
        var ice = Vector3.UnitY * GroundHeight;
        AddLevel(_ice, ice, IceReach);

        var (x, y, z) = (
            Vector3.UnitX * SkyReach,
            Vector3.UnitY * SkyReach,
            Vector3.UnitZ * SkyReach
        );
        _sky.Box(-x - y - z, x + y + z, Matrix4x4.Identity);

        static void AddLevel(MeshBuilder mesh, Vector3 center, float reach)
        {
            var (right, front) = (Vector3.UnitX * reach, Vector3.UnitZ * reach);
            mesh.Quad(
                center - right - front,
                center + right - front,
                center + right + front,
                center - right + front,
                Vector3.UnitY
            );
        }
    }

    private void AddCrystal(Vector3 foot, float radius, float height, Quaternion rotation)
    {
        var axis = Vector3.Transform(Vector3.UnitY, rotation);
        for (var i = 0; i < CrystalSides; i++)
        {
            var a = Side(i);
            var b = Side(i + 1);
            var shoulder = axis * height * 0.72f;
            _crystals.Quad(
                foot + a * 0.8f,
                foot + b * 0.8f,
                foot + b + shoulder,
                foot + a + shoulder,
                a + b
            );
            // the tip: a triangle, so two corners share a place
            var tip = foot + axis * height;
            var edge = (a - b) * 0.001f;
            _crystals.Quad(foot + a + shoulder, foot + b + shoulder, tip, tip + edge, a + b);
        }

        Vector3 Side(int index)
        {
            var (sin, cos) = MathF.SinCos(index * MathF.Tau / CrystalSides);
            return Vector3.Transform(new Vector3(sin, 0, cos), rotation) * radius;
        }
    }

    private sealed class Ice : IGround
    {
        public float ClearanceAt(Vector3 place) => place.Y - GroundHeight;
    }
}
