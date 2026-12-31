using System.Numerics;
using GBlitz.CrossCutting.Models;

namespace GBlitz.Features.Tracks.Ascent;

/// <summary>Standing stones with glowing runes, in a circle around a hole in the ground.</summary>
/// <param name="field">The land.</param>
internal sealed class StoneCircle(LandField field)
{
    /// <summary>From the middle of the hole.</summary>
    public const float Radius = 56;

    private const int Stones = 14;
    private const float StoneTile = 9; // metres

    private readonly MeshBuilder _stones = new(StoneTile);
    private readonly MeshBuilder _runes = new();

    /// <summary>Puts them up around both holes.</summary>
    /// <returns>The stones, and their runes.</returns>
    public IEnumerable<MeshData> Build()
    {
        var random = new Random(9);
        foreach (var hole in (ReadOnlySpan<Vector2>)[field.Entry, field.Exit])
        {
            AddRim(hole);
            for (var i = 0; i < Stones; i++)
            {
                AddStone(random, hole, (i + 0.5f) * MathF.Tau / Stones);
            }
        }

        return
        [
            .. Blocks.Split(
                _stones.Build(
                    "Stones",
                    MaterialData.Load("rock") with
                    {
                        BaseColor = new Vector4(1.25f, 1.15f, 1.05f, 1),
                        Metallic = 0,
                    }
                )
            ),
            .. Blocks.Split(
                _runes.Build(
                    "Runes",
                    new MaterialData
                    {
                        BaseColor = new Vector4(0.02f, 0.02f, 0.02f, 1),
                        Emissive = new Vector3(6.5f, 3.6f, 0.9f),
                        Metallic = 0,
                    }
                )
            ),
        ];
    }

    /// <summary>A paved ring around the hole, with a line of light in it.</summary>
    private void AddRim(Vector2 hole)
    {
        var middle = new Vector3(hole.X, field.HeightAt(hole), hole.Y);
        const float inner = LandMesh.HoleRadius;
        Ring(_stones, middle, inner, inner + 7, 0.7f, 48);
        Ring(_runes, middle, inner + 2.6f, inner + 3.3f, 0.85f, 48);
    }

    private static void Ring(
        MeshBuilder mesh,
        Vector3 middle,
        float inner,
        float outer,
        float height,
        int steps
    )
    {
        for (var i = 0; i < steps; i++)
        {
            var (from, to) = (Way(i), Way(i + 1));
            var up = Vector3.UnitY * height;
            mesh.Quad(
                middle + from * inner + up,
                middle + to * inner + up,
                middle + to * outer + up,
                middle + from * outer + up,
                Vector3.UnitY
            );
            mesh.Quad(
                middle + from * outer + up,
                middle + to * outer + up,
                middle + to * (outer + 1.5f) - up,
                middle + from * (outer + 1.5f) - up,
                from + to
            );
        }

        Vector3 Way(int i)
        {
            var (sin, cos) = MathF.SinCos(i * MathF.Tau / steps);
            return new Vector3(sin, 0, cos);
        }
    }

    /// <summary>A tall slab that narrows towards a slanted top, and faces the hole.</summary>
    private void AddStone(Random random, Vector2 hole, float angle)
    {
        var (sin, cos) = MathF.SinCos(angle);
        var outward = new Vector3(sin, 0, cos);
        var across = new Vector3(cos, 0, -sin);
        var place = hole + new Vector2(sin, cos) * Radius;
        var foot = new Vector3(place.X, field.HeightAt(place) - 1, place.Y);
        var height = 12 + 5 * random.NextSingle();
        var (width, depth) = (2.3f + 0.8f * random.NextSingle(), 1.2f);
        var lean = outward * (0.05f * height * (random.NextSingle() - 0.3f));
        var slant = 1.8f * (random.NextSingle() - 0.5f);

        Vector3 At(float x, float z, float share)
        {
            var narrow = 1 - 0.35f * share * share;
            var top = share * height + (share >= 1 ? x * slant : 0);
            return foot
                + across * (x * width * narrow)
                + outward * (z * depth * narrow)
                + lean * share
                + Vector3.UnitY * top;
        }

        const int levels = 4;
        for (var level = 0; level < levels; level++)
        {
            var (low, high) = ((float)level / levels, (float)(level + 1) / levels);
            Face(-1, -1, 1, -1, -outward);
            Face(1, 1, -1, 1, outward);
            Face(1, -1, 1, 1, across);
            Face(-1, 1, -1, -1, -across);

            void Face(float x0, float z0, float x1, float z1, Vector3 facing) =>
                _stones.Quad(
                    At(x0, z0, low),
                    At(x1, z1, low),
                    At(x1, z1, high),
                    At(x0, z0, high),
                    facing
                );
        }

        _stones.Quad(At(-1, -1, 1), At(1, -1, 1), At(1, 1, 1), At(-1, 1, 1), Vector3.UnitY);

        // runes are staves with one or two twigs, one below the other on the side towards the hole
        for (var rune = 0; rune < 4; rune++)
        {
            var share = 0.30f + 0.15f * rune;
            const float half = 0.055f;
            Stroke(0, share - half, 0, share + half);
            for (var twig = random.Next(2); twig < 2; twig++)
            {
                var side = random.Next(2) * 2 - 1;
                var root = share + half * (1 - 0.9f * random.NextSingle());
                Stroke(0, root, side * 0.36f, root - half * 0.8f);
            }
        }

        void Stroke(float x0, float share0, float x1, float share1)
        {
            const float thick = 0.13f;
            var (a, b) = (At(x0, -1.03f, share0), At(x1, -1.03f, share1));
            var normal = Vector3.Normalize(Vector3.Cross(b - a, outward)) * thick;
            _runes.Quad(a - normal, a + normal, b + normal, b - normal, -outward);
        }
    }
}
