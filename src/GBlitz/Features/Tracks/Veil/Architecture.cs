using System.Numerics;
using GBlitz.CrossCutting.Models;

namespace GBlitz.Features.Tracks.Veil;

/// <summary>
/// The city's buildings. Each stands around the origin of its place with its front towards +Z, reaches up from the
/// ground, and knows at which altitude the road passes, where its shops and signs belong.
/// </summary>
internal static class Architecture
{
    private const float ShopHeight = 9; // two storeys, as each strip of the shops' image shows them
    private const float ShopStrip = 36; // metres of street that one strip of the image covers
    private const int ShopStrips = 4;
    private const int ShopsPerStrip = 6;
    private const float Tier = 7; // a floor of a pagoda with its roof

    /// <summary>A row of shops below a floor or two with tiled, upturned roofs.</summary>
    public static void ShopHouse(
        VeilMeshes meshes,
        in Matrix4x4 place,
        Vector2 half,
        float road,
        Random random
    )
    {
        var floor = road - 1;
        meshes.Highrise.Box(new(-half.X, 0, -half.Y), new(half.X, floor, half.Y), place);
        meshes.Wood.Box(
            new(-half.X, floor, -half.Y),
            new(half.X, floor + ShopHeight, half.Y),
            place
        );
        Shopfronts(meshes, place, half, floor, random);
        var eaves = floor + ShopHeight;
        PagodaRoof(meshes, place, half, eaves, 3, Neon(meshes, random));
        if (random.NextSingle() < 0.6f)
        {
            var upper = half * 0.72f;
            var top = eaves + 7;
            meshes.Lacquer.Box(new(-upper.X, eaves, -upper.Y), new(upper.X, top, upper.Y), place);
            WindowRow(meshes, place, upper, eaves + 3);
            PagodaRoof(meshes, place, upper, top, 3.5f, Neon(meshes, random));
        }

        for (var x = -half.X + 1.5f; x < half.X - 1; x += 4)
        {
            var top = Vector3.Transform(new Vector3(x, eaves - 0.4f, half.Y + 1.6f), place);
            Props.PaperLantern(meshes, top, 0.9f);
        }

        ProtrudingSign(meshes, place, half, road + 2 + 5 * random.NextSingle(), 9);
    }

    /// <summary>Floors under upturned roofs, one smaller than the other, outlined in neon.</summary>
    public static void Pagoda(
        VeilMeshes meshes,
        in Matrix4x4 place,
        Vector2 half,
        float road,
        int tiers,
        Random random
    )
    {
        var floor = road - 1;
        meshes.Highrise.Box(new(-half.X, 0, -half.Y), new(half.X, floor, half.Y), place);
        meshes.Wood.Box(
            new(-half.X, floor, -half.Y),
            new(half.X, floor + ShopHeight, half.Y),
            place
        );
        Shopfronts(meshes, place, half, floor, random);
        var light = Neon(meshes, random);
        var size = half;
        var y = floor + ShopHeight;
        PagodaRoof(meshes, place, size, y, 3, light);
        for (var tier = 0; tier < tiers; tier++)
        {
            size *= 0.86f;
            meshes.Lacquer.Box(new(-size.X, y, -size.Y), new(size.X, y + Tier, size.Y), place);
            WindowRow(meshes, place, size, y + 2.8f);
            y += Tier;
            PagodaRoof(meshes, place, size, y, 2.8f, light);
        }

        var tip = Vector3.Transform(new Vector3(0, y + 2, 0), place);
        Tower.Beam(meshes.Stone, tip, tip + Vector3.UnitY * 9, 0.5f, 0.08f, 6);
        for (var ring = 0; ring < 4; ring++)
        {
            var at = tip + Vector3.UnitY * (2 + ring * 1.4f);
            Tower.Beam(light, at, at + Vector3.UnitY * 0.35f, 1.1f - ring * 0.18f, 1, 8);
        }
    }

    /// <summary>A high-rise with neon running up its corners, signs, and at times a pagoda on its roof.</summary>
    public static void NeonTower(
        VeilMeshes meshes,
        in Matrix4x4 place,
        Vector2 half,
        float height,
        float road,
        Random random
    )
    {
        var fronts = random.Next(4) switch
        {
            0 => meshes.WarmFronts,
            1 => meshes.CoolFronts,
            _ => meshes.Highrise,
        };
        fronts.Box(new(-half.X, 0, -half.Y), new(half.X, height, half.Y), place);
        var light = Neon(meshes, random);
        foreach (var side in (ReadOnlySpan<float>)[-1, 1])
        {
            var x = side * half.X;
            light.Box(
                new(x - 0.25f, road - 8, half.Y - 0.25f),
                new(x + 0.25f, height, half.Y + 0.25f),
                place
            );
        }

        if (random.NextSingle() < 0.5f)
        {
            meshes.Lacquer.Box(
                new(-half.X * 0.7f, height, -half.Y * 0.7f),
                new(half.X * 0.7f, height + 6, half.Y * 0.7f),
                place
            );
            PagodaRoof(meshes, place, half, height, 2.5f, light);
            PagodaRoof(meshes, place, half * 0.7f, height + 6, 5, light);
        }
        else
        {
            light.Box(
                new(-half.X - 0.3f, height - 1, -half.Y - 0.3f),
                new(half.X + 0.3f, height - 0.3f, half.Y + 0.3f),
                place
            );
        }

        // an awning of light above the pavement
        light.Box(new(-half.X, road + 5, half.Y), new(half.X, road + 5.35f, half.Y + 1.2f), place);
        Shopfronts(meshes, place, half, road - 4, random);
        ProtrudingSign(meshes, place, half, road + 10 + 6 * random.NextSingle(), 13);
    }

    /// <summary>
    /// A roof that sweeps down from its ridge in a curve, and turns up at its corners, with a line of neon along the
    /// eaves.
    /// </summary>
    public static void PagodaRoof(
        VeilMeshes meshes,
        in Matrix4x4 place,
        Vector2 half,
        float eaves,
        float height,
        MeshBuilder trim,
        bool isFar = false
    )
    {
        // roofs far behind the streets need little shape
        var columns = isFar ? 2 : 6;
        var rows = isFar ? 1 : 3;
        const float overhang = 2;
        var outer = half + new Vector2(overhang);
        var inner = new Vector2(MathF.Max(half.X - half.Y, 0.3f), 0.3f);
        for (var side = 0; side < 4; side++)
        {
            for (var column = 0; column < columns; column++)
            {
                var (u0, u1) = (column * 2f / columns - 1, (column + 1) * 2f / columns - 1);
                for (var row = 0; row < rows; row++)
                {
                    var (v0, v1) = ((float)row / rows, (row + 1f) / rows);
                    meshes.RoofTiles.Quad(
                        At(side, u0, v0, place),
                        At(side, u1, v0, place),
                        At(side, u1, v1, place),
                        At(side, u0, v1, place),
                        Vector3.UnitY
                    );
                }

                // the underside, seen from the road below, and the light along the edge
                var (a, b) = (At(side, u0, 1, place), At(side, u1, 1, place));
                if (!isFar)
                {
                    meshes.Wood.Quad(
                        a,
                        b,
                        At(side, u1, 0, place),
                        At(side, u0, 0, place),
                        -Vector3.UnitY
                    );
                }
                var drop = Vector3.UnitY * 0.28f;
                var out2 = a + b - 2 * Vector3.Transform(new Vector3(0, a.Y, 0), place);
                trim.Quad(a, b, b - drop, a - drop, out2 with { Y = 0 });
            }
        }

        meshes.Lacquer.Box(
            new(-inner.X - 0.4f, eaves + height - 0.1f, -0.35f),
            new(inner.X + 0.4f, eaves + height + 0.45f, 0.35f),
            place
        );

        // a place on one of the four faces: u from corner to corner, v from the ridge to the eaves
        Vector3 At(int side, float u, float v, in Matrix4x4 place)
        {
            var isLong = side % 2 == 0;
            var sign = side < 2 ? 1f : -1f;
            var along = u * float.Lerp(isLong ? inner.X : inner.Y, isLong ? outer.X : outer.Y, v);
            var away = float.Lerp(isLong ? inner.Y : inner.X, isLong ? outer.Y : outer.X, v);
            var curve = (1 - v) * (1 - v);
            var lift = 1.5f * v * v * MathF.Abs(u * u * u);
            var y = eaves + height * curve + lift;
            var local = isLong
                ? new Vector3(along * sign, y, away * sign)
                : new Vector3(away * sign, y, -along * sign);
            return Vector3.Transform(local, place);
        }
    }

    /// <summary>A sign that sticks out from the front, to be read by whoever comes along the street.</summary>
    private static void ProtrudingSign(
        VeilMeshes meshes,
        in Matrix4x4 place,
        Vector2 half,
        float altitude,
        float height
    )
    {
        var along = Vector3.TransformNormal(Vector3.UnitX, place);
        foreach (var side in (ReadOnlySpan<float>)[-1, 1])
        {
            var at = Vector3.Transform(
                new Vector3(side * (half.X - 0.6f), altitude, half.Y + height / 8 + 0.3f),
                place
            );
            // it faces to the side it is on, so that one of the two faces either way of travel
            meshes.Boards.AddSign(at, along * side, height);
            meshes.Boards.AddSign(at - along * side * 0.05f, -along * side, height);
        }
    }

    private static MeshBuilder Neon(VeilMeshes meshes, Random random) =>
        random.Next(3) switch
        {
            0 => meshes.Pink,
            1 => meshes.Cyan,
            _ => meshes.Violet,
        };

    private static void WindowRow(VeilMeshes meshes, in Matrix4x4 place, Vector2 half, float y)
    {
        for (var x = -half.X + 0.8f; x < half.X - 2; x += 2.8f)
        {
            meshes.Windows.Box(new(x, y, half.Y), new(x + 1.8f, y + 2.4f, half.Y + 0.08f), place);
        }

        for (var z = -half.Y + 0.8f; z < half.Y - 2; z += 2.8f)
        {
            foreach (var side in (ReadOnlySpan<float>)[-1, 1])
            {
                var x = side * (half.X + 0.04f);
                meshes.Windows.Box(new(x - 0.04f, y, z), new(x + 0.04f, y + 2.4f, z + 1.8f), place);
            }
        }
    }

    /// <summary>The painted shops, on the front and both sides.</summary>
    private static void Shopfronts(
        VeilMeshes meshes,
        in Matrix4x4 place,
        Vector2 half,
        float floor,
        Random random
    )
    {
        const float out2 = 0.06f;
        Front(new(-half.X, half.Y + out2), new(half.X, half.Y + out2), Vector3.UnitZ, place);
        Front(new(half.X + out2, half.Y), new(half.X + out2, -half.Y), Vector3.UnitX, place);
        Front(new(-half.X - out2, -half.Y), new(-half.X - out2, half.Y), -Vector3.UnitX, place);

        // from left to right, as seen from outside
        void Front(Vector2 left, Vector2 right, Vector3 facing, in Matrix4x4 place)
        {
            var u = (float)random.Next(ShopsPerStrip) / ShopsPerStrip;
            var v = (float)random.Next(ShopStrips) / ShopStrips;
            var width = Vector2.Distance(left, right) / ShopStrip;
            var normal = Vector3.TransformNormal(facing, place);
            var (a, b) = (
                Vector3.Transform(new Vector3(left.X, floor, left.Y), place),
                Vector3.Transform(new Vector3(right.X, floor, right.Y), place)
            );
            var up = Vector3.UnitY * ShopHeight;
            var tangent = new Vector4(Vector3.Normalize(b - a), 1);
            var bottom = v + 1f / ShopStrips - 0.004f;
            var first = meshes.Shops.Add(new Vertex(a + up, normal, tangent, new(u, v + 0.004f)));
            meshes.Shops.Add(new Vertex(a, normal, tangent, new(u, bottom)));
            meshes.Shops.Add(new Vertex(b, normal, tangent, new(u + width, bottom)));
            meshes.Shops.Add(new Vertex(b + up, normal, tangent, new(u + width, v + 0.004f)));
            meshes.Shops.Triangle(first, first + 1, first + 2);
            meshes.Shops.Triangle(first, first + 2, first + 3);
        }
    }
}
