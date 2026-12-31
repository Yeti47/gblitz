using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Reach;

/// <summary>
/// The lightning of Stormglass Reach: a jagged bolt, of which every electric field gets several, and one that comes down from
/// the clouds, with branches.
/// </summary>
internal sealed class LightningDesign : ICreatureDesign
{
    private const int Joints = 12;
    private const float Thickness = 0.22f; // of how far it strays from a straight line
    private static readonly Vector3 Light = new(5.5f, 6.5f, 11);

    /// <inheritdoc />
    public IReadOnlyList<CreaturePart> LoadParts() =>
        [
            new(
                Alone(BuildBolt()),
                StormglassReach
                    .Layout.ElectricFields.Where(field => !Lightning.IsStrike(field))
                    .Sum(Lightning.BoltsOf)
            ),
            new(
                Alone(BuildStrike()),
                StormglassReach
                    .Layout.ElectricFields.Where(Lightning.IsStrike)
                    .Sum(Lightning.BoltsOf)
            ),
        ];

    /// <inheritdoc />
    public ICreature Create(Track track) => new Lightning(track);

    private static ModelData Alone(MeshData mesh) =>
        new([mesh], new Dictionary<string, Matrix4x4>());

    /// <summary>
    /// A bolt along +Y, from 0 at the ground to 1 in the clouds, in metres to the sides. Down there, it stays within one metre,
    /// so that it can be placed where it hits; farther up, it goes its own way.
    /// </summary>
    private static MeshData BuildStrike()
    {
        const int joints = 34;
        const int branches = 5;
        var random = new Random(5);
        var mesh = new MeshBuilder();
        var trunk = Walk(Vector3.Zero, 0, joints, 1);
        AddTube(mesh, trunk, 0.42f, stands: true);
        for (var i = 0; i < branches; i++)
        {
            var from = 10 + i * 4 + random.Next(3);
            var branch = Walk(trunk[from], from, joints, -1);
            AddTube(mesh, branch, 0.20f, stands: true);
        }

        return mesh.Build("Strike", Glowing());

        // up along the trunk, or down from it for a branch
        Vector3[] Walk(Vector3 start, int joint, int count, int way)
        {
            var places = new List<Vector3> { start };
            var turn = random.NextSingle() * MathF.Tau;
            var lean = way < 0 ? new Vector2(MathF.Sin(turn), MathF.Cos(turn)) * 5 : Vector2.Zero;
            var steps = way > 0 ? count - joint : 4 + random.Next(4);
            for (var i = 1; i <= steps; i++)
            {
                var up = (joint + i * way) / (float)count;
                var stray = way < 0 ? 3 : 0.7f + 9 * up;
                var last = places[^1];
                places.Add(
                    new Vector3(
                        last.X + (random.NextSingle() * 2 - 1) * stray + lean.X,
                        MathF.Max(up, 0.02f),
                        last.Z + (random.NextSingle() * 2 - 1) * stray + lean.Y
                    )
                );
            }

            return [.. places];
        }
    }

    /// <summary>A bolt along X, from -0.5 to 0.5. It strays from there by up to 1 to every side.</summary>
    private static MeshData BuildBolt()
    {
        var random = new Random(11);
        var places = new Vector3[Joints + 1];
        for (var i = 0; i <= Joints; i++)
        {
            var isEnd = i is 0 or Joints;
            places[i] = new Vector3(
                (float)i / Joints - 0.5f,
                isEnd ? 0 : random.NextSingle() * 2 - 1,
                isEnd ? 0 : random.NextSingle() * 2 - 1
            );
        }

        var mesh = new MeshBuilder();
        AddTube(mesh, places, Thickness, stands: false);
        return mesh.Build("Lightning", Glowing());
    }

    /// <summary>Adds three faces around a line. Its first and last place are as thick as all others.</summary>
    private static void AddTube(MeshBuilder mesh, Vector3[] places, float thickness, bool stands)
    {
        Vector2[] corners = [new(0, 1), new(0.87f, -0.5f), new(-0.87f, -0.5f)];
        for (var i = 0; i + 1 < places.Length; i++)
        {
            for (var side = 0; side < corners.Length; side++)
            {
                var (a, b) = (Beside(corners[side]), Beside(corners[(side + 1) % corners.Length]));
                mesh.Quad(
                    places[i] + a,
                    places[i] + b,
                    places[i + 1] + b,
                    places[i + 1] + a,
                    a + b
                );
            }
        }

        Vector3 Beside(Vector2 corner) =>
            (stands ? new Vector3(corner.X, 0, corner.Y) : new Vector3(0, corner.X, corner.Y))
            * thickness;
    }

    private static MaterialData Glowing() =>
        new()
        {
            BaseColor = new Vector4(0.02f, 0.02f, 0.02f, 1),
            Emissive = Light,
            Metallic = 0,
        };
}
