using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Ascent;

/// <summary>What stands along the road: swans, banners, shields, and arches above it.</summary>
/// <param name="track">The road.</param>
internal sealed class Roadside(Track track)
{
    private const float Spacing = 40;
    private const float ArchSpacing = 320;
    private const float HeldArchSpacing = 120; // straight up or down, there is little else to see the speed against
    private const float PalaceStart = 270; // before the start line; the palace has its own decoration
    private const float PalaceEnd = 110;
    private const float FlightStart = 330; // around the gap, nothing hangs above the road
    private const float FlightEnd = 700;
    private const float BannerHeight = 6.4f;
    private const float BannerWidth = 3.2f;
    private const float PoleHeight = 12.4f;
    private const float ShieldRadius = 1.6f;

    private readonly ShortcutSurface _shortcut = new(track);
    private readonly MeshBuilder _gold = new(AscentMaterials.GoldTile / 3);
    private readonly MeshBuilder _trim = new();
    private readonly MeshBuilder _glow = new();
    private readonly List<Matrix4x4> _swans = [];
    private readonly List<Matrix4x4>[] _banners =
    [
        [],
        [],
    ];
    private readonly List<Matrix4x4> _shields = [];

    /// <summary>Builds it.</summary>
    /// <returns>Its parts, in blocks.</returns>
    public IEnumerable<MeshData> Build()
    {
        AddSides();
        AddArches();
        return
        [
            .. Blocks.Split(_gold.Build("Roadside gold", AscentMaterials.Gold)),
            .. Blocks.Split(_trim.Build("Roadside trim", AscentMaterials.PlainGold)),
            .. Blocks.Split(_glow.Build("Roadside lights", AscentMaterials.Glow)),
            .. Blocks.Split(Banner(0).At(_banners[0])),
            .. Blocks.Split(Banner(1).At(_banners[1])),
            .. Blocks.Split(Shield().At(_shields)),
            .. AscentMaterials.PlaceStatues("swan", AscentMaterials.Swan, _swans),
        ];
    }

    private void AddSides()
    {
        var count = (int)(track.Length / Spacing);
        for (var i = 0; i < count; i++)
        {
            var distance = i * Spacing;
            var frame = track.FrameAt(distance);
            if (!frame.HasSurface || frame.IsCurled || IsAtPalace(distance))
            {
                continue;
            }

            foreach (var side in (ReadOnlySpan<float>)[-1, 1])
            {
                var edge = frame.At(side * frame.HalfWidth).Position;
                if (_shortcut.IsOnOtherRoad(edge, distance, road: 0) || IsBetweenRoads(distance))
                {
                    continue;
                }

                // the loop winds around itself, and has no room for anything large
                var isTight = distance is > GlorysAscent.LoopStart and < GlorysAscent.DiveStart;
                switch (i % 4)
                {
                    case 0 when !isTight:
                        AddSwan(distance, side);
                        break;
                    case 2 when !isTight:
                        AddBanner(distance, side, i / 4 % 2);
                        break;
                    default:
                        AddShield(distance, side);
                        break;
                }
            }
        }
    }

    private void AddSwan(float distance, float side)
    {
        const float turn = 0.5f; // towards the road
        const float away = 5.6f; // its wings don't reach over the rail
        var place = PlaceAt(distance, side, away);
        _swans.Add(Matrix4x4.CreateRotationY(MathF.PI - side * turn) * place);
        // a bracket that carries it
        _gold.Box(new(-1.7f, -1.6f, -1.7f), new(1.7f, 0, 1.7f), place);
        _gold.Box(new(-1.1f, -5, -1.1f), new(1.1f, -1.6f, 1.1f), place);
        var toRoad = side * (away - 0.5f);
        _gold.Box(
            new(MathF.Min(toRoad, 0), -1.7f, -0.8f),
            new(MathF.Max(toRoad, 0), -0.5f, 0.8f),
            place
        );
        _glow.Box(new(-1.75f, -0.5f, -1.75f), new(1.75f, -0.3f, 1.75f), place);
    }

    private void AddBanner(float distance, float side, int kind)
    {
        var place = PlaceAt(distance, side, 2.9f);
        _gold.Box(new(-0.7f, -3, -0.7f), new(0.7f, 1.4f, 0.7f), place);
        _trim.Box(new(-0.16f, 1.4f, -0.16f), new(0.16f, PoleHeight + 0.8f, 0.16f), place);
        _trim.Box(
            new(-BannerWidth / 2 - 0.3f, PoleHeight - 0.1f, -0.42f),
            new(BannerWidth / 2 + 0.3f, PoleHeight + 0.12f, -0.2f),
            place
        );
        _glow.Box(new(-0.3f, PoleHeight + 0.8f, -0.3f), new(0.3f, PoleHeight + 1.4f, 0.3f), place);
        _banners[kind].Add(place);
    }

    private void AddShield(float distance, float side)
    {
        const float turn = 0.45f;
        var place = PlaceAt(distance, side, 2.7f);
        _gold.Box(new(-0.45f, -2, -0.45f), new(0.45f, 1.6f, 0.45f), place);
        _trim.Box(new(-0.3f, 1.6f, -0.2f), new(0.3f, 4.6f, 0.2f), place);
        _glow.Box(new(-0.34f, 4.6f, -0.34f), new(0.34f, 5.2f, 0.34f), place);
        _shields.Add(
            Matrix4x4.CreateRotationY(MathF.PI - side * turn)
                * Matrix4x4.CreateTranslation(0, 2.9f, -0.45f)
                * place
        );
    }

    private void AddArches()
    {
        var last = 0f;
        for (var distance = PalaceEnd; distance < track.Length; distance += 5)
        {
            var frame = track.FrameAt(distance);
            var isHeld = frame.GravityUp != Vector3.UnitY;
            var fromGap = distance - GlorysAscent.RampEdge;
            if (
                distance - last < (isHeld ? HeldArchSpacing : ArchSpacing)
                || !frame.HasSurface
                || frame.IsCurled
                || IsAtPalace(distance)
                || IsBetweenRoads(distance)
                || fromGap is > -FlightStart and < FlightEnd
            )
            {
                continue;
            }

            last = distance;
            var half = frame.HalfWidth + 1.4f;
            var place = PlaceAt(distance, 0, 0);
            var arch = new PointedArch(half, 6.5f, half * 1.12f);
            arch.AddBar(_gold, place, width: 1.1f, depth: 0.8f, foot: -Track.Thickness);
            arch.AddLight(_glow, place, depth: 0.8f, width: 0.4f);
        }
    }

    private bool IsAtPalace(float distance) =>
        track.Difference(distance, 0) is > -PalaceStart and < PalaceEnd;

    /// <summary>Where the shortcut lies beside the road.</summary>
    private bool IsBetweenRoads(float distance) =>
        track.Layout.Shortcuts.Any(shortcut => shortcut.LevelAt(distance) > 0);

    /// <summary>A place beside the road, with +Z in racing direction.</summary>
    /// <param name="distance">Along the road.</param>
    /// <param name="side">-1 is left, 1 is right, and 0 the middle.</param>
    /// <param name="away">From the road's edge.</param>
    private Matrix4x4 PlaceAt(float distance, float side, float away)
    {
        var frame = track.FrameAt(distance);
        return Matrix4x4.CreateWorld(
            frame.Position + frame.Right * (side * (frame.HalfWidth + away)),
            -frame.Forward,
            frame.Up
        );
    }

    /// <summary>A banner with two tails that hangs from its pole, and moves in the wind that has stopped for a picture.</summary>
    private static MeshData Banner(int kind)
    {
        const float tail = 0.18f;
        var mesh = new MeshBuilder();
        mesh.Sheet(6, 8, (u, v) =>
            new Vector3(
                (0.5f - u) * BannerWidth,
                PoleHeight - v * BannerHeight * (1 - tail + tail * MathF.Abs(2 * u - 1)),
                -0.32f - 0.35f * v * MathF.Sin(4 * v + 2.2f * u)
            )
        );
        var cloth = mesh.Build("Banners", AscentMaterials.Banners);
        return cloth with
        {
            Vertices =
            [
                .. cloth.Vertices.Select(vertex =>
                    vertex with
                    {
                        Uv = new Vector2((vertex.Uv.X + kind) / 2, vertex.Uv.Y),
                    }
                ),
            ],
        };
    }

    /// <summary>A round, slightly domed shield that faces +Z.</summary>
    private static MeshData Shield()
    {
        const int sides = 20;
        const float dome = 0.35f;
        var mesh = new MeshBuilder();
        var middle = mesh.Add(
            new Vertex(new(0, 0, dome), Vector3.UnitZ, new(1, 0, 0, 1), new Vector2(0.5f))
        );
        for (var i = 0; i <= sides; i++)
        {
            var (sin, cos) = MathF.SinCos(i * MathF.Tau / sides);
            mesh.Add(
                new Vertex(
                    new Vector3(sin * ShieldRadius, cos * ShieldRadius, 0),
                    Vector3.Normalize(new Vector3(0.4f * sin, 0.4f * cos, 1)),
                    new(1, 0, 0, 1),
                    new Vector2(0.5f + 0.49f * sin, 0.5f - 0.49f * cos)
                )
            );
            if (i > 0)
            {
                mesh.Triangle(middle, middle + (uint)i + 1, middle + (uint)i);
            }
        }

        return mesh.Build("Shields", AscentMaterials.Shield);
    }
}
