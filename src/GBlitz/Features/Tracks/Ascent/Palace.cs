using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Ascent;

/// <summary>
/// The golden palace around the start line: a gatehouse with a keep above the final straight, a colonnade behind it, the
/// gate of the start, and towers that rise from the clouds on all sides.
/// </summary>
internal sealed class Palace
{
    private const float Floor = GlorysAscent.SkyAltitude;
    private const float Foundation = 1215; // inside of the clouds
    private const float GateZ = 2; // the start line
    private const float HouseFront = -238; // of the gatehouse, where the final straight leads into it
    private const float HouseBack = -196;
    private const float HouseHalfWidth = 48;
    private const float HouseHeight = 88;
    private const float TerraceStart = -262;
    private const float TerraceEnd = 96;
    private const float TerraceInner = 14.4f; // next to the rails
    private const float TerraceOuter = 52;
    private const float ColumnX = 18.5f;
    private const float RoadMargin = 34; // from the middle of the road to the wall of a tower
    private const float Storey = AscentMaterials.FacadeTile / 2;

    private static readonly PointedArch Portal = new(HalfSpan: 18, Spring: 22, Bow: 27);
    private static readonly PointedArch Rib = new(HalfSpan: ColumnX, Spring: 24, Bow: 26);
    private static readonly PointedArch StartArch = new(HalfSpan: 18, Spring: 15, Bow: 24);

    private readonly Track _track;
    private readonly MeshBuilder _walls = new(AscentMaterials.FacadeTile);
    private readonly MeshBuilder _gold = new(AscentMaterials.GoldTile);
    private readonly MeshBuilder _trim = new();
    private readonly MeshBuilder _ivory = new();
    private readonly MeshBuilder _glow = new();
    private readonly MeshBuilder _crystal = new();
    private readonly List<(Vector2 Place, float Radius)> _towers = [];

    /// <summary>Plans it.</summary>
    /// <param name="track">The road through it.</param>
    public Palace(Track track) => _track = track;

    /// <summary>Builds it.</summary>
    /// <returns>Its parts, in world space.</returns>
    public IEnumerable<MeshData> Build()
    {
        AddGatehouse();
        AddTerraces();
        AddColonnade();
        AddStartGate();
        AddTowers();
        return
        [
            .. Blocks.Split(_walls.Build("Palace walls", AscentMaterials.Facade)),
            .. Blocks.Split(_gold.Build("Palace gold", AscentMaterials.Gold)),
            .. Blocks.Split(_trim.Build("Palace trim", AscentMaterials.PlainGold)),
            .. Blocks.Split(_ivory.Build("Palace stone", AscentMaterials.Ivory)),
            .. Blocks.Split(_glow.Build("Palace lights", AscentMaterials.Glow)),
            _crystal.Build("Crystal", AscentMaterials.Crystal),
            .. AscentMaterials.PlaceStatues("valkyrie", AscentMaterials.Valkyrie, [.. Guards()]),
            .. AscentMaterials.PlaceStatues("swan", AscentMaterials.Swan, [.. GateSwans()]),
        ];
    }

    /// <summary>The Valkyries, two at each gate. They look at whoever comes.</summary>
    private static IEnumerable<Matrix4x4> Guards()
    {
        foreach (var side in (float[])[-1, 1])
        {
            yield return Statue(side * 36, TerraceStart + 9, 1.15f, side * 0.25f);
            yield return Statue(side * 33, 62, 1, side * 0.35f);
        }
    }

    /// <summary>Two large swans on the pillars of the start gate, turned towards each other.</summary>
    private static IEnumerable<Matrix4x4> GateSwans()
    {
        foreach (var side in (float[])[-1, 1])
        {
            yield return Matrix4x4.CreateScale(1.9f)
                * Matrix4x4.CreateRotationY(MathF.PI - side * 0.9f)
                * Matrix4x4.CreateTranslation(side * 22.5f, Floor + 21, GateZ);
        }
    }

    private static Matrix4x4 Statue(float x, float z, float size, float turn) =>
        Matrix4x4.CreateScale(size)
        * Matrix4x4.CreateRotationY(MathF.PI + turn)
        * Matrix4x4.CreateTranslation(x, Floor, z);

    private void AddGatehouse()
    {
        const int slices = 40;
        foreach (var (z, facing) in ((float, float)[])[(HouseFront, -1), (HouseBack, 1)])
        {
            var outward = Vector3.UnitZ * facing;
            for (var i = 0; i < slices; i++)
            {
                var left = -HouseHalfWidth + 2 * HouseHalfWidth * i / slices;
                var right = -HouseHalfWidth + 2 * HouseHalfWidth * (i + 1) / slices;
                _walls.Quad(
                    new(left, Bottom(left, right), z),
                    new(right, Bottom(right, left), z),
                    new(right, Floor + HouseHeight, z),
                    new(left, Floor + HouseHeight, z),
                    outward
                );
            }

            var place = Matrix4x4.CreateTranslation(0, Floor, z + facing * 0.6f);
            Portal.AddBar(_gold, place, width: 3.2f, depth: 1.4f);
            Portal.AddLight(_glow, place, depth: 1.4f, width: 0.4f);
            (Portal with { HalfSpan = Portal.HalfSpan + 4.6f, Bow = Portal.Bow + 4.6f }).AddBar(
                _trim,
                place,
                width: 0.8f,
                depth: 1.0f
            );
            AddGable(z + facing * 0.8f, facing);
        }

        // the way through, which is as wide as the portals
        var middle = Matrix4x4.CreateTranslation(0, Floor, (HouseFront + HouseBack) / 2);
        Portal.AddBar(_gold, middle, width: 0.5f, depth: (HouseBack - HouseFront) / 2);
        for (var z = HouseFront + 7; z < HouseBack; z += 7)
        {
            (Portal with { HalfSpan = Portal.HalfSpan - 0.4f }).AddBar(
                _glow,
                Matrix4x4.CreateTranslation(0, Floor, z),
                width: 0.3f,
                depth: 0.25f
            );
        }

        foreach (var side in (ReadOnlySpan<float>)[-1, 1])
        {
            var x = side * HouseHalfWidth;
            _walls.Quad(
                new(x, Foundation, HouseFront),
                new(x, Foundation, HouseBack),
                new(x, Floor + HouseHeight, HouseBack),
                new(x, Floor + HouseHeight, HouseFront),
                Vector3.UnitX * side
            );
            AddTower(new(side * 56, HouseFront + 4), 17, Floor + 9 * Storey, 74);
            AddTower(new(side * 56, HouseBack - 4), 14, Floor + 11 * Storey, 66);
            AddTower(
                new(side * 26, (HouseFront + HouseBack) / 2),
                9,
                Floor + 12 * Storey,
                54,
                Floor + HouseHeight
            );
        }

        _gold.Box(
            new(-HouseHalfWidth - 2, Floor + HouseHeight, HouseFront - 2),
            new(HouseHalfWidth + 2, Floor + HouseHeight + 5, HouseBack + 2),
            Matrix4x4.Identity
        );

        // the keep, with rings that float around it
        var keep = new Vector2(0, (HouseFront + HouseBack) / 2);
        AddTower(keep, 19, Floor + 16 * Storey, 150, Floor + HouseHeight);
        foreach (var (radius, height) in ((float, float)[])[(38, 262), (54, 318), (34, 372)])
        {
            AddRing(new Vector3(keep.X, Floor + height, keep.Y), radius);
        }

        static float Bottom(float at, float other) =>
            MathF.Abs(at) <= Portal.HalfSpan && MathF.Abs(other) <= Portal.HalfSpan
                ? Floor + Portal.HeightAt(at)
            : MathF.Abs(at + other) / 2 < Portal.HalfSpan ? Floor + Portal.HeightAt(at)
            : Foundation;
    }

    /// <summary>A steep gable above a portal, with a round window.</summary>
    private void AddGable(float z, float facing)
    {
        const float half = 30;
        const float foot = 56;
        const float tip = 112;
        var outward = Vector3.UnitZ * facing;
        var front = z + facing * 1.2f;
        _gold.Quad(
            new(-half, Floor + foot, front),
            new(half, Floor + foot, front),
            new(0, Floor + tip, front),
            new(0, Floor + tip, front),
            outward
        );
        foreach (var side in (ReadOnlySpan<float>)[-1, 1])
        {
            var (low, high) = (new Vector2(side * (half + 1), foot - 1), new Vector2(0, tip + 3));
            var turn = MathF.Atan2(high.Y - low.Y, high.X - low.X);
            _trim.Box(
                new(0, -1.2f, -1.6f),
                new(Vector2.Distance(low, high), 1.2f, 1.6f),
                Matrix4x4.CreateRotationZ(turn)
                    * Matrix4x4.CreateTranslation(low.X, Floor + low.Y, front)
            );
        }

        const int steps = 24;
        var middle = new Vector3(0, Floor + foot + 17, front + facing * 0.3f);
        for (var i = 0; i < steps; i++)
        {
            var (a, b) = (Around(i), Around(i + 1));
            _glow.Quad(
                middle + a * 5.6f,
                middle + b * 5.6f,
                middle + b * 6.4f,
                middle + a * 6.4f,
                outward
            );
            _trim.Quad(
                middle + a * 6.4f,
                middle + b * 6.4f,
                middle + b * 8,
                middle + a * 8,
                outward
            );
            if (i % 3 != 0)
            {
                _glow.Quad(
                    middle + a * 1.6f,
                    middle + b * 1.6f,
                    middle + b * 5,
                    middle + a * 5,
                    outward
                );
            }
        }

        AddFinial(new Vector3(0, Floor + tip + 2, front), 1.6f);

        static Vector3 Around(int i)
        {
            var (sin, cos) = MathF.SinCos(i * MathF.Tau / steps);
            return new Vector3(sin, cos, 0);
        }
    }

    /// <summary>Floors on both sides of the road, on mighty pillars.</summary>
    private void AddTerraces()
    {
        const float below = 0.4f; // the rails stand out
        foreach (var side in (ReadOnlySpan<float>)[-1, 1])
        {
            var (low, high) =
                side < 0 ? (-TerraceOuter, -TerraceInner) : (TerraceInner, TerraceOuter);
            _ivory.Box(
                new(low, Floor - 5, TerraceStart),
                new(high, Floor - below, TerraceEnd),
                Matrix4x4.Identity
            );
            _gold.Box(
                new(low - 1, Floor - 11, TerraceStart - 1),
                new(high + 1, Floor - 5, TerraceEnd + 1),
                Matrix4x4.Identity
            );
            _glow.Box(
                new(low - 1.15f, Floor - 5.3f, TerraceStart - 1.15f),
                new(high + 1.15f, Floor - 4.9f, TerraceEnd + 1.15f),
                Matrix4x4.Identity
            );
            for (var z = TerraceStart + 22; z < TerraceEnd; z += 52)
            {
                _walls.Revolve(
                    new Vector3(side * 33, 0, z),
                    [new(17, Floor - 11), new(11, Floor - 60), new(9, Foundation)],
                    12
                );
            }

            // a balustrade along the outer edge
            for (var z = TerraceStart + 4; z < TerraceEnd; z += 8)
            {
                if (z is > HouseFront - 16 and < HouseBack + 12)
                {
                    continue; // towers stand there
                }

                var place = Matrix4x4.CreateTranslation(
                    side * (TerraceOuter - 1),
                    Floor - below,
                    z
                );
                _gold.Box(new(-0.7f, 0, -0.7f), new(0.7f, 3, 0.7f), place);
                _trim.Box(new(-0.4f, 2.1f, 0.7f), new(0.4f, 2.7f, 7.3f), place);
            }
        }
    }

    private void AddColonnade()
    {
        const float spacing = 22;
        const float wall = 12; // above the capitals
        for (var z = HouseBack + 16; z < GateZ - 12; z += spacing)
        {
            foreach (var side in (ReadOnlySpan<float>)[-1, 1])
            {
                AddColumn(new Vector3(side * (ColumnX + 1.6f), Floor, z), 1.7f, Rib.Spring);
                AddFinial(new Vector3(side * (ColumnX + 1.6f), Floor + Rib.Spring + wall, z), 1.3f);
                if (z + spacing >= GateZ - 12)
                {
                    continue;
                }

                // an arch to the next one, below a frieze
                var turned =
                    Matrix4x4.CreateRotationY(MathF.PI / 2)
                    * Matrix4x4.CreateTranslation(
                        side * (ColumnX + 1.6f),
                        Floor + 12,
                        z + spacing / 2
                    );
                new PointedArch(spacing / 2 - 1.6f, 6, 12).AddBar(_gold, turned, 1, 0.7f, foot: 5);
                _gold.Box(
                    new(-0.9f, Rib.Spring + 6, 0),
                    new(0.9f, Rib.Spring + wall - 1, spacing),
                    Matrix4x4.CreateTranslation(side * (ColumnX + 1.6f), Floor, z)
                );
            }

            var place = Matrix4x4.CreateTranslation(0, Floor, z);
            Rib.AddBar(_gold, place, width: 1.5f, depth: 0.9f, foot: Rib.Spring);
            Rib.AddBar(_glow, place, width: 0.25f, depth: 0.3f, foot: Rib.Spring);
            AddFinial(new Vector3(0, Floor + Rib.Top + 1.5f, z), 1.2f);
        }
    }

    private void AddStartGate()
    {
        var place = Matrix4x4.CreateTranslation(0, Floor, GateZ);
        StartArch.AddBar(_gold, place, width: 2.6f, depth: 1.8f);
        StartArch.AddLight(_glow, place, depth: 1.8f, width: 0.4f);
        (StartArch with { HalfSpan = 15.5f, Spring = 13, Bow = 21 }).AddBar(
            _trim,
            place,
            width: 0.5f,
            depth: 0.6f,
            foot: 13
        );
        foreach (var side in (ReadOnlySpan<float>)[-1, 1])
        {
            AddColumn(new Vector3(side * 22.5f, Floor, GateZ), 2.9f, 20.6f);
        }

        // a crystal in its tip
        var middle = new Vector3(0, Floor + StartArch.Top + 5.5f, GateZ);
        const int sides = 6;
        for (var i = 0; i < sides; i++)
        {
            var (a, b) = (Corner(i), Corner(i + 1));
            foreach (var end in (ReadOnlySpan<float>)[7.5f, -6])
            {
                var tip = middle + Vector3.UnitY * end;
                _crystal.Quad(
                    middle + a,
                    middle + b,
                    tip,
                    tip,
                    a + b + Vector3.UnitY * MathF.Sign(end)
                );
            }
        }

        AddRing(middle, 5.2f);

        static Vector3 Corner(int i)
        {
            var (sin, cos) = MathF.SinCos(i * MathF.Tau / sides);
            return new Vector3(sin, 0, cos) * 2.4f;
        }
    }

    /// <summary>The towers around it, the higher the closer. None gets near the road.</summary>
    private void AddTowers()
    {
        const int attempts = 90;
        const float reach = 470;
        var random = new Random(23);
        for (var i = 0; i < attempts; i++)
        {
            var side = random.Next(2) * 2 - 1;
            var place = new Vector2(
                side * (70 + (reach - 70) * random.NextSingle()),
                -430 + 620 * random.NextSingle()
            );
            var away = Vector2.Distance(place, new Vector2(0, -170)) / reach;
            var radius = 7 + 13 * random.NextSingle() * (1.2f - 0.7f * away);
            var storeys = (int)(
                2 + 15 * MathF.Max(1 - away, 0) * (0.55f + 0.6f * random.NextSingle())
            );
            var isFree =
                away < 1.05f
                && DistanceToRoad(place) > radius + RoadMargin
                && _towers.TrueForAll(tower =>
                    Vector2.Distance(tower.Place, place) > tower.Radius + radius + 26
                );
            if (isFree)
            {
                AddTower(
                    place,
                    radius,
                    Floor + storeys * Storey,
                    radius * (3.4f + 2.2f * random.NextSingle())
                );
            }
        }
    }

    private float DistanceToRoad(Vector2 place)
    {
        const float step = 12;
        var nearest = float.MaxValue;
        for (var road = 0; road < _track.RoadCount; road++)
        {
            for (var at = 0f; at < _track.Length; at += step)
            {
                var position = _track.FrameAt(at, road).Position;
                nearest = MathF.Min(
                    nearest,
                    Vector2.Distance(place, new Vector2(position.X, position.Z))
                );
            }
        }

        return nearest;
    }

    /// <summary>A round tower with ribs, a crown of pinnacles, and a tall spire.</summary>
    private void AddTower(
        Vector2 place,
        float radius,
        float top,
        float spire,
        float bottom = Foundation
    )
    {
        _towers.Add((place, radius));
        var sides = radius > 15 ? 20 : 14;
        var center = new Vector3(place.X, 0, place.Y);
        // windows only at the top, on a slender shaft: it is a palace, and not a city
        var middle = MathF.Max(top - (radius > 15 ? 4 : 2) * Storey, bottom);
        var shaft = 0.84f * radius;
        _walls.Revolve(center, [new(radius, top), new(radius, middle)], sides);
        if (middle > bottom)
        {
            _gold.Revolve(
                center,
                [
                    new(radius, middle + 1),
                    new(1.07f * radius, middle + 0.4f),
                    new(1.07f * radius, middle - 0.1f * radius),
                    new(shaft, middle - 0.55f * radius),
                ],
                sides
            );
            _ivory.Revolve(center, [new(shaft, middle), new(1.05f * shaft, bottom)], sides);
        }

        for (var band = middle - 3 * Storey; band > bottom + Storey; band -= 3 * Storey)
        {
            _gold.Revolve(
                center,
                [
                    new(shaft, band + 2.5f),
                    new(shaft + 1.3f, band + 1.6f),
                    new(shaft + 1.3f, band - 1.2f),
                    new(shaft, band - 2.4f),
                ],
                sides
            );
        }

        // the crown reaches out over the wall
        var crown = top + 0.3f * radius;
        _gold.Revolve(
            center,
            [
                new(0.8f * radius, crown + 1),
                new(1.18f * radius, crown + 1),
                new(1.2f * radius, crown - 0.12f * radius),
                new(radius, top - 0.1f * radius),
            ],
            sides
        );
        _glow.Revolve(
            center,
            [new(1.21f * radius, crown), new(1.21f * radius, crown - 0.5f)],
            sides
        );
        // bent inward, as if it was pulled up
        _gold.Revolve(
            center,
            [
                new(0.1f, crown + spire),
                new(0.14f * radius, crown + 0.62f * spire),
                new(0.38f * radius, crown + 0.28f * spire),
                new(0.72f * radius, crown + 0.07f * spire),
                new(0.92f * radius, crown + 1),
            ],
            sides
        );
        AddFinial(new Vector3(place.X, crown + spire - 1, place.Y), 0.09f * radius + 0.4f);
        var count = radius > 12 ? 8 : 6;
        for (var i = 0; i < count; i++)
        {
            var (sin, cos) = MathF.SinCos(i * MathF.Tau / count);
            var foot = center + new Vector3(sin, 0, cos) * 1.06f * radius;
            var size = 0.09f * radius;
            _trim.Revolve(
                foot,
                [
                    new(0.02f, crown + 0.75f * radius),
                    new(size, crown + 0.25f * radius),
                    new(size, crown),
                ],
                6
            );
            // ribs along the shaft
            var rib = center + new Vector3(sin, 0, cos) * shaft;
            _trim.Box(
                new(-0.05f * radius, bottom, -0.02f * radius),
                new(0.05f * radius, middle, 0.09f * radius),
                Matrix4x4.CreateRotationY(MathF.Atan2(sin, cos)) * Matrix4x4.CreateTranslation(rib)
            );
        }
    }

    private void AddColumn(Vector3 foot, float radius, float height)
    {
        _gold.Revolve(
            foot,
            [
                new(0.8f * radius, 0.16f * height),
                new(1.25f * radius, 0.14f * height),
                new(1.5f * radius, 0),
            ],
            12
        );
        _ivory.Revolve(foot, [new(0.86f * radius, 0.88f * height), new(radius, 0.1f * height)], 12);
        _gold.Revolve(
            foot,
            [
                new(0, height),
                new(1.6f * radius, height),
                new(1.6f * radius, 0.96f * height),
                new(0.86f * radius, 0.86f * height),
            ],
            12
        );
        _glow.Revolve(
            foot,
            [new(0.93f * radius, 0.855f * height), new(0.93f * radius, 0.84f * height)],
            12
        );
    }

    /// <summary>A golden point with a ball.</summary>
    private void AddFinial(Vector3 foot, float size) =>
        _trim.Revolve(
            foot,
            [
                new(0.02f, 5 * size),
                new(0.22f * size, 2.4f * size),
                new(0.7f * size, 1.9f * size),
                new(0.95f * size, 1.3f * size),
                new(0.7f * size, 0.7f * size),
                new(0.3f * size, 0.3f * size),
                new(0.4f * size, 0),
            ],
            8
        );

    /// <summary>A level ring of gold and light that floats in the air.</summary>
    private void AddRing(Vector3 middle, float radius)
    {
        var size = 0.02f * radius + 0.25f;
        _gold.Revolve(
            middle,
            [
                new(radius - size, -size),
                new(radius - size, size),
                new(radius + size, size),
                new(radius + size, -size),
                new(radius - size, -size),
            ],
            40
        );
        _glow.Revolve(
            middle,
            [new(radius + 1.05f * size, 0.3f * size), new(radius + 1.05f * size, -0.3f * size)],
            40
        );
    }
}
