using System.Numerics;

namespace GBlitz.Features.Tracks.Veil;

/// <summary>The small things of the old city: lanterns, gates, cherry trees, and tiled roofs.</summary>
internal static class Props
{
    /// <summary>A red paper lantern, hanging from its top.</summary>
    public static void PaperLantern(VeilMeshes meshes, Vector3 top, float size)
    {
        var bottom = top - Vector3.UnitY * size * 1.5f;
        meshes.Paper.Revolve(
            bottom,
            [
                new(size * 0.3f, 0),
                new(size * 0.55f, size * 0.35f),
                new(size * 0.55f, size * 0.95f),
                new(size * 0.3f, size * 1.3f),
            ],
            8
        );
        meshes.Lacquer.Revolve(
            top - Vector3.UnitY * size * 0.2f,
            [new(size * 0.34f, 0), new(0, size * 0.1f)],
            8
        );
    }

    /// <summary>A stone lantern on the ground, with violet light inside.</summary>
    public static void StoneLantern(VeilMeshes meshes, Vector3 foot)
    {
        meshes.Stone.Revolve(
            foot,
            [new(0.9f, 0), new(0.55f, 0.35f), new(0.4f, 1.9f), new(0.85f, 2.2f)],
            6
        );
        meshes.Violet.Revolve(foot, [new(0.55f, 2.2f), new(0.55f, 3.1f)], 6);
        meshes.Stone.Revolve(foot, [new(1.2f, 3.1f), new(0.35f, 3.7f), new(0, 4.1f)], 6);
    }

    /// <summary>A shrine gate across the road.</summary>
    /// <param name="meshes">Where it goes.</param>
    /// <param name="place">Turns and moves a gate that stands at the origin and faces Z.</param>
    /// <param name="half">From the middle to a post.</param>
    public static void ShrineGate(VeilMeshes meshes, in Matrix4x4 place, float half)
    {
        foreach (var side in (ReadOnlySpan<float>)[-1, 1])
        {
            var x = side * half;
            meshes.Lacquer.Box(new(x - 0.7f, -1, -0.7f), new(x + 0.7f, 12.5f, 0.7f), place);
            meshes.Violet.Box(new(x - 0.75f, 2, -0.75f), new(x + 0.75f, 2.25f, 0.75f), place);
        }

        meshes.Lacquer.Box(new(-half - 1.5f, 10, -0.45f), new(half + 1.5f, 10.9f, 0.45f), place);
        meshes.Lacquer.Box(new(-half - 3, 12.5f, -0.8f), new(half + 3, 13.6f, 0.8f), place);
        meshes.RoofTiles.Box(new(-half - 3.4f, 13.6f, -1.1f), new(half + 3.4f, 14.1f, 1.1f), place);
        meshes.Violet.Box(new(-half - 3, 12.3f, -0.85f), new(half + 3, 12.45f, 0.85f), place);
    }

    /// <summary>A cherry tree in bloom.</summary>
    public static void Tree(VeilMeshes meshes, Vector3 foot, Random random)
    {
        var height = 4 + 3 * random.NextSingle();
        meshes.Wood.Revolve(foot, [new(0.55f, 0), new(0.3f, height)], 6);
        // many small clusters of flowers, each a star of thin sheets, so that the crown looks ragged and airy
        for (var i = 0; i < 34; i++)
        {
            var (sin, cos) = MathF.SinCos(random.NextSingle() * MathF.Tau);
            var out2 = 3.6f * MathF.Sqrt(random.NextSingle());
            var lift = (1 - out2 / 3.6f) * 2.2f * random.NextSingle() - 0.4f;
            var center = foot + new Vector3(sin * out2, height + lift, cos * out2);
            Cluster(meshes, center, 0.5f + 0.45f * random.NextSingle(), random);
        }

        for (var i = 0; i < 5; i++)
        {
            var (sin, cos) = MathF.SinCos(i * MathF.Tau / 5 + random.NextSingle());
            Tower.Strut(
                meshes.Wood,
                foot + Vector3.UnitY * (height * 0.7f),
                foot + new Vector3(sin * 2.4f, height + 0.3f, cos * 2.4f),
                0.12f
            );
        }
    }

    private static void Cluster(VeilMeshes meshes, Vector3 center, float size, Random random)
    {
        for (var i = 0; i < 4; i++)
        {
            var turn =
                Matrix4x4.CreateFromYawPitchRoll(
                    random.NextSingle() * MathF.Tau,
                    random.NextSingle() * MathF.Tau,
                    random.NextSingle() * MathF.Tau
                ) * Matrix4x4.CreateTranslation(center);
            var a = Vector3.Transform(new Vector3(-size, 0, 0), turn);
            var b = Vector3.Transform(new Vector3(0, 0, size * 0.55f), turn);
            var c = Vector3.Transform(new Vector3(size, 0, 0), turn);
            var d = Vector3.Transform(new Vector3(0, 0, -size * 0.55f), turn);
            var up = Vector3.TransformNormal(Vector3.UnitY, turn);
            meshes.Blossoms.Quad(a, b, c, d, up);
            meshes.Blossoms.Quad(a, b, c, d, -up);
        }
    }

    /// <summary>
    /// A tiled roof with a ridge and eaves that reach out, on walls that stand around the origin and end at a height.
    /// </summary>
    public static void HipRoof(
        VeilMeshes meshes,
        in Matrix4x4 place,
        Vector2 half,
        float eaves,
        float height
    )
    {
        const float overhang = 1.6f;
        var (x, z) = (half.X + overhang, half.Y + overhang);
        var ridge = MathF.Max(x - z, 0.5f);
        var a = At(-x, eaves, -z, place);
        var b = At(x, eaves, -z, place);
        var c = At(x, eaves, z, place);
        var d = At(-x, eaves, z, place);
        var left = At(-ridge, eaves + height, 0, place);
        var right = At(ridge, eaves + height, 0, place);
        var up = Vector3.UnitY;
        meshes.RoofTiles.Quad(a, b, right, left, up);
        meshes.RoofTiles.Quad(c, d, left, right, up);
        meshes.RoofTiles.Quad(d, a, left, left, up);
        meshes.RoofTiles.Quad(b, c, right, right, up);
        meshes.Wood.Quad(a, b, c, d, -up);
        meshes.Lacquer.Box(
            new(-ridge - 0.4f, eaves + height - 0.1f, -0.3f),
            new(ridge + 0.4f, eaves + height + 0.45f, 0.3f),
            place
        );

        static Vector3 At(float x, float y, float z, in Matrix4x4 place) =>
            Vector3.Transform(new Vector3(x, y, z), place);
    }
}
