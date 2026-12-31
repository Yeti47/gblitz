using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Reach;

/// <summary>The lightning of Stormglass Reach: one jagged bolt, of which every electric field gets several.</summary>
internal sealed class LightningDesign : ICreatureDesign
{
    private const int Joints = 12;
    private const float Thickness = 0.22f; // of how far it strays from a straight line
    private static readonly Vector3 Light = new(5.5f, 6.5f, 11);

    /// <inheritdoc />
    public IReadOnlyList<CreaturePart> LoadParts() =>
        [
            new(
                new ModelData([BuildBolt()], new Dictionary<string, Matrix4x4>()),
                StormglassReach.Layout.ElectricFields.Sum(Lightning.BoltsOf)
            ),
        ];

    /// <inheritdoc />
    public ICreature Create(Track track) => new Lightning(track);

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
        Vector2[] corners = [new(0, 1), new(0.87f, -0.5f), new(-0.87f, -0.5f)];
        for (var i = 0; i < Joints; i++)
        {
            for (var side = 0; side < corners.Length; side++)
            {
                var (a, b) = (corners[side], corners[(side + 1) % corners.Length]);
                mesh.Quad(
                    Beside(places[i], a),
                    Beside(places[i], b),
                    Beside(places[i + 1], b),
                    Beside(places[i + 1], a),
                    new Vector3(0, a.X + b.X, a.Y + b.Y)
                );
            }
        }

        return mesh.Build(
            "Lightning",
            new MaterialData
            {
                BaseColor = new Vector4(0.02f, 0.02f, 0.02f, 1),
                Emissive = Light,
                Metallic = 0,
            }
        );

        static Vector3 Beside(Vector3 place, Vector2 corner) =>
            place + new Vector3(0, corner.X, corner.Y) * Thickness;
    }
}
