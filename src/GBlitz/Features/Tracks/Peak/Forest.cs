using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Features.Tracks.Rocks;

namespace GBlitz.Features.Tracks.Peak;

/// <summary>
/// Firs under fresh snow, in groves on the shores and up the slopes. Nobody leaves the track, so the farther from it they
/// stand, the simpler they are.
/// </summary>
/// <param name="field">The ground.</param>
/// <param name="line">The track, which they keep clear of.</param>
internal sealed class Forest(PeakField field, TrackLine line)
{
    private const int Tries = 9000;
    private const float Clearance = 7; // beside the rail
    private const float Reach = 420; // beyond the track, there is only haze to see them through
    private const float TreeLine = 330; // no trees grow higher up
    private const float MaxSlope = 0.75f;
    private const float CloseUp = 45; // from the track; every needle shows
    private const float NotFar = 140;

    private readonly MeshBuilder _boughs = new();
    private readonly MeshBuilder _shade = new();

    /// <summary>Plants it.</summary>
    /// <param name="materials">The surfaces.</param>
    /// <returns>Its parts, in world space.</returns>
    public IEnumerable<MeshData> Build(PeakMaterials materials)
    {
        var random = new Random(12);
        var (low, high) = (
            field.Area.Low - new Vector2(Reach),
            field.Area.High + new Vector2(Reach)
        );
        for (var i = 0; i < Tries; i++)
        {
            var spot = low + (high - low) * new Vector2(random.NextSingle(), random.NextSingle());
            var size = 0.6f + 0.9f * random.NextSingle();
            var turn = random.NextSingle() * MathF.Tau;
            var luck = random.NextSingle();
            var seed = random.Next();
            // in groves, with clearings between them
            var density =
                0.35f + 2.2f * Noise.Layers(new Vector3(spot.X / 190, 5, spot.Y / 190), 3);
            var ground = field.HeightAt(spot);
            if (luck > density || ground is < PeakField.LakeLevel + 2.5f or > TreeLine)
            {
                continue;
            }

            var slope = new Vector2(
                field.HeightAt(spot + Vector2.UnitX * 5) - ground,
                field.HeightAt(spot + Vector2.UnitY * 5) - ground
            );
            var room = line.RoomAt(spot);
            if (
                slope.Length() / 5 > MaxSlope
                || room < Clearance + 3 * size
                || line.IsInCave(spot)
                || field.Glacier.HeightAt(spot) > ground - 5
            )
            {
                continue;
            }

            var detail = room switch
            {
                < CloseUp => new Detail(Whorls: 14, Boughs: 7, Bends: 3),
                < NotFar => new Detail(Whorls: 10, Boughs: 6, Bends: 2),
                _ => new Detail(Whorls: 8, Boughs: 5, Bends: 1),
            };
            // a source of its own: where trees stand must not depend on how many boughs others have
            AddTree(
                new Vector3(spot.X, ground - 0.6f, spot.Y),
                size,
                turn,
                detail,
                new Random(seed)
            );
        }

        return
        [
            .. Blocks.Split(_shade.Build("Fir trunks", materials.Shade)),
            .. Blocks.Split(_boughs.Build("Firs", materials.Boughs)),
        ];
    }

    private void AddTree(Vector3 foot, float size, float turn, Detail detail, Random random)
    {
        const float lowest = 0.09f; // boughs start at this share of the height
        const float goldenAngle = 2.4f; // spreads the boughs of successive whorls evenly
        var height = 15 * size;
        var reach = height * (0.26f + 0.07f * random.NextSingle());
        var lean = new Vector3(random.NextSingle() - 0.5f, 0, random.NextSingle() - 0.5f) * 0.06f;
        var up = Vector3.Normalize(Vector3.UnitY + lean);
        AddCone(foot, foot + up * (0.9f * height), 0.018f * height + 0.08f);
        AddCone(foot + up * (0.13f * height), foot + up * (0.97f * height), 0.20f * reach);

        for (var whorl = 0; whorl < detail.Whorls; whorl++)
        {
            // closer together towards the top, like the years of a tree that grows more slowly
            var share = MathF.Pow((whorl + 0.5f) / detail.Whorls, 0.68f);
            var count = Math.Max(5, detail.Boughs - (int)(3 * share));
            for (var i = 0; i < count; i++)
            {
                var angle =
                    turn
                    + whorl * goldenAngle
                    + (i + 0.45f * (random.NextSingle() - 0.5f)) * MathF.Tau / count;
                var place = share + 0.6f * (random.NextSingle() - 0.5f) / detail.Whorls;
                var length =
                    (reach * MathF.Pow(1 - place, 0.8f) + 0.035f * height)
                    * (0.80f + 0.35f * random.NextSingle());
                AddBough(
                    foot + up * (height * float.Lerp(lowest, 0.96f, place)),
                    angle,
                    length,
                    width: length * (count > 5 ? 0.78f : 0.95f),
                    // they hang under their load and cover each other like shingles, the old ones most of all
                    rise: float.Lerp(-0.62f, -0.15f, place) + 0.24f * random.NextSingle(),
                    open: float.Lerp(0.72f, 1, place),
                    detail.Bends,
                    random.Next(4)
                );
            }
        }

        // the leader: two upright twigs through each other
        for (var i = 0; i < 2; i++)
        {
            AddTwig(
                foot + up * (0.90f * height),
                up * (0.13f * height),
                turn + i * MathF.PI / 2,
                0.035f * height
            );
        }
    }

    /// <summary>A bough that bends down, with twigs that hang to both sides of it.</summary>
    private void AddBough(
        Vector3 root,
        float angle,
        float length,
        float width,
        float rise,
        float open,
        int bends,
        int look
    )
    {
        var (sin, cos) = MathF.SinCos(angle);
        var (outward, across) = (new Vector3(sin, 0, cos), new Vector3(cos, 0, -sin));
        var (left, right) = LookOf(look);
        Span<uint> last = stackalloc uint[3];
        Span<uint> next = stackalloc uint[3];
        for (var step = 0; step <= bends; step++)
        {
            var share = (float)step / bends;
            var middle =
                root
                + (outward * share + Vector3.UnitY * (rise * share - 0.34f * share * share))
                    * length;
            var steepness = rise - 0.68f * share;
            var top = Vector3.Normalize(Vector3.UnitY - outward * steepness);
            for (var side = 0; side < 3; side++)
            {
                var off = side - 1; // left, middle, right
                var place =
                    middle + across * (off * width / 2) - top * (MathF.Abs(off) * 0.17f * width);
                // rounded, as if the whole tree were one soft shape: single faces would stand out
                var normal = Vector3.Normalize(
                    top + across * (0.4f * off) + outward * (0.5f * share)
                );
                next[side] = _boughs.Add(
                    new Vertex(
                        place,
                        normal,
                        new Vector4(
                            right > left ? across : -across,
                            open * float.Lerp(0.45f, 1, share)
                        ),
                        new Vector2(float.Lerp(left, right, side / 2f), share)
                    )
                );
            }

            for (var side = 0; step > 0 && side < 2; side++)
            {
                _boughs.Triangle(last[side], next[side], next[side + 1]);
                _boughs.Triangle(last[side], next[side + 1], last[side + 1]);
            }

            next.CopyTo(last);
        }
    }

    private void AddTwig(Vector3 root, Vector3 way, float angle, float width)
    {
        var (sin, cos) = MathF.SinCos(angle);
        var across = new Vector3(sin, 0, cos);
        var tangent = new Vector4(across, 1);
        // lit from above, like the boughs around it, but still on the side where its front is
        var front = Vector3.Normalize(Vector3.Cross(across, way));
        var normal = Vector3.Normalize(Vector3.UnitY + 0.5f * front);
        var (left, right) = LookOf(0);
        var a = _boughs.Add(new(root - across * width, normal, tangent, new(left, 0.35f)));
        var b = _boughs.Add(new(root + across * width, normal, tangent, new(right, 0.35f)));
        var c = _boughs.Add(new(root + way + across * width, normal, tangent, new(right, 1)));
        var d = _boughs.Add(new(root + way - across * width, normal, tangent, new(left, 1)));
        _boughs.Triangle(a, b, c);
        _boughs.Triangle(a, c, d);
    }

    private void AddCone(Vector3 bottom, Vector3 tip, float radius)
    {
        const int sides = 6;
        for (var i = 0; i < sides; i++)
        {
            var (a, b) = (Edge(i), Edge(i + 1));
            var normal = Vector3.Normalize(Vector3.Cross(b - a, tip - a));
            var tangent = new Vector4(Vector3.Normalize(b - a), 1);
            _shade.Triangle(
                _shade.Add(new Vertex(a, normal, tangent, Vector2.Zero)),
                _shade.Add(new Vertex(b, normal, tangent, Vector2.UnitX)),
                _shade.Add(new Vertex(tip, normal, tangent, Vector2.One))
            );
        }

        Vector3 Edge(int i)
        {
            var (sin, cos) = MathF.SinCos(i * MathF.Tau / sides);
            return bottom + new Vector3(sin, 0, cos) * radius;
        }
    }

    /// <summary>Where one of the two boughs in the image starts and ends. Each can also be mirrored.</summary>
    private static (float Left, float Right) LookOf(int look)
    {
        var left = look % 2 * 0.5f;
        return look < 2 ? (left, left + 0.5f) : (left + 0.5f, left);
    }

    /// <summary>How finely a fir is made.</summary>
    /// <param name="Whorls">Rings of boughs, one above the other.</param>
    /// <param name="Boughs">In the lowest ring.</param>
    /// <param name="Bends">Pieces of a bough.</param>
    private readonly record struct Detail(int Whorls, int Boughs, int Bends);
}
