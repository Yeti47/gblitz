using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Features.Tracks.Firs;

namespace GBlitz.Features.Tracks.Ascent;

/// <summary>
/// The trees that stand up from the land. The road only meets it at two holes, so there are firs with boughs around these,
/// simple ones behind them, and nothing but the picture of a forest everywhere else.
/// </summary>
/// <param name="field">The land.</param>
internal sealed class Woods(LandField field)
{
    private const float CloseUp = 135; // from the dive's hole; every bough shows
    private const float NotFar = 290;
    private const float Reach = 900;
    private const float ExitReach = 190; // gliders leave there with their backs to the ground
    private const float CloseSpacing = 7.5f;
    private const float FarSpacing = 9.5f;
    private const int Points = 7; // of a simple tree's star, as seen from above
    private const int Shades = 3;

    private readonly FirMesh _firs = new();
    private readonly MeshBuilder[] _simple = [new(), new(), new()];

    /// <summary>Plants them.</summary>
    /// <param name="boughs">The surface of the boughs.</param>
    /// <param name="shade">The trunks, and the dark between the boughs.</param>
    /// <returns>The parts, in world space.</returns>
    public IEnumerable<MeshData> Build(MaterialData boughs, MaterialData shade)
    {
        var random = new Random(47);
        Plant(random, field.Entry, 0, NotFar, CloseSpacing);
        Plant(random, field.Entry, NotFar, Reach, FarSpacing);
        Plant(random, field.Exit, 0, ExitReach, FarSpacing);
        // young trees are lighter
        Vector3[] greens =
        [
            new(0.030f, 0.058f, 0.026f),
            new(0.050f, 0.074f, 0.026f),
            new(0.022f, 0.047f, 0.036f),
        ];
        return
        [
            .. _firs.Build(boughs, shade),
            .. _simple.SelectMany(
                (mesh, i) =>
                    Blocks.Split(
                        mesh.Build(
                            "Far firs",
                            new MaterialData
                            {
                                BaseColor = new Vector4(greens[i], 1),
                                Metallic = 0,
                                Roughness = 0.95f,
                            }
                        )
                    )
            ),
        ];
    }

    /// <summary>Fills a ring around a hole: a grid whose places are moved about.</summary>
    private void Plant(Random random, Vector2 middle, float from, float to, float spacing)
    {
        var count = (int)(to / spacing);
        for (var i = -count; i <= count; i++)
        {
            for (var j = -count; j <= count; j++)
            {
                var spot =
                    middle
                    + new Vector2(i + 0.8f * random.NextSingle(), j + 0.8f * random.NextSingle())
                        * spacing;
                var size = 0.75f + 0.75f * random.NextSingle() * random.NextSingle();
                var (turn, luck, seed) = (random.NextSingle(), random.NextSingle(), random.Next());
                var way = Vector2.Distance(spot, middle);
                if (way < from || way >= to)
                {
                    continue;
                }

                var ground = field.HeightAt(spot);
                var slope = new Vector2(
                    field.HeightAt(spot + Vector2.UnitX * 5) - ground,
                    field.HeightAt(spot + Vector2.UnitY * 5) - ground
                );
                var woods = field.WoodsAt(spot, ground, slope.Length() / 5);
                // fewer and fewer towards the end, where the picture takes over
                var fade = to == NotFar ? 1 : Math.Clamp((to - way) / 260, 0, 1);
                if (woods < 0.35f + 0.3f * luck || luck > 0.25f + fade)
                {
                    continue;
                }

                var foot = new Vector3(spot.X, ground - 0.5f, spot.Y);
                if (to == NotFar)
                {
                    var detail =
                        way < CloseUp
                            ? new FirDetail(Whorls: 9, Boughs: 6, Bends: 2)
                            : new FirDetail(Whorls: 7, Boughs: 5, Bends: 1);
                    _firs.Add(foot, size, turn * MathF.Tau, detail, new Random(seed));
                }
                else
                {
                    AddSimple(_simple[seed % Shades], foot, size, turn);
                }
            }
        }
    }

    /// <summary>Two pointed stars above each other, which is what a fir looks like from far above.</summary>
    internal static void AddSimple(MeshBuilder mesh, Vector3 foot, float size, float turn)
    {
        var height = 15 * size;
        AddStar(
            mesh,
            foot + Vector3.UnitY * (0.12f * height),
            0.62f * height,
            0.31f * height,
            turn
        );
        AddStar(
            mesh,
            foot + Vector3.UnitY * (0.48f * height),
            0.52f * height,
            0.19f * height,
            turn + 0.5f / Points
        );
    }

    private static void AddStar(
        MeshBuilder mesh,
        Vector3 foot,
        float height,
        float radius,
        float turn
    )
    {
        const float notch = 0.55f; // how deep the gaps between the points are
        var tip = mesh.Add(
            new Vertex(foot + Vector3.UnitY * height, Vector3.UnitY, Vector4.UnitX, Vector2.Zero)
        );
        Span<uint> edge = stackalloc uint[2 * Points];
        for (var i = 0; i < edge.Length; i++)
        {
            var (sin, cos) = MathF.SinCos((turn + (float)i / edge.Length) * MathF.Tau);
            var outward = new Vector3(sin, 0, cos);
            var isPoint = i % 2 == 0;
            edge[i] = mesh.Add(
                new Vertex(
                    foot
                        + outward * (radius * (isPoint ? 1 : notch))
                        + Vector3.UnitY * (isPoint ? 0 : 0.06f * height),
                    Vector3.Normalize(outward + Vector3.UnitY * (isPoint ? 0.9f : 0.2f)),
                    new Vector4(cos, 0, -sin, 1),
                    Vector2.Zero
                )
            );
        }

        for (var i = 0; i < edge.Length; i++)
        {
            mesh.Triangle(edge[i], edge[(i + 1) % edge.Length], tip);
        }
    }
}
