using System.Numerics;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Veil;

/// <summary>
/// What lines the road closely: the boulevard of screens at the start, with the great screen at its end, walls of shops
/// and towers along the streets, and the bridges between them.
/// </summary>
/// <param name="track">The track.</param>
/// <param name="lots">Where there is room.</param>
/// <param name="meshes">Where it goes.</param>
internal sealed class Streetscape(Track track, Lots lots, VeilMeshes meshes)
{
    private const float BoulevardEnd = 1200; // where the start straight nears its bend
    private const float CornerEnd = 1640;
    private const float Spacing = 25; // between two buildings along a street
    private const float Highest = 45; // altitude of the road, above which there is no street any more
    private const float GiantDistance = 390; // of the great screen beyond the bend's beginning
    private const float GiantWidth = 330;
    private const float GiantLift = 26; // over the gantries of the boulevard, seen from the start line
    private const float BridgeSpacing = 310;

    private readonly Random _random = new(21); // the same streets every time
    private readonly float _half = track.Layout.HalfWidth;

    public void Build()
    {
        AddGiantScreen();
        AddBoulevard();
        AddBridges();
        AddStreetWalls();
    }

    private float Next(float from, float to) => float.Lerp(from, to, _random.NextSingle());

    /// <summary>Straight ahead for the whole start straight, until the road turns away below it.</summary>
    private void AddGiantScreen()
    {
        var frame = track.FrameAt(BoulevardEnd);
        var forward = Vector3.Normalize(frame.Forward with { Y = 0 });
        var across = Vector3.Cross(forward, Vector3.UnitY);
        var foot = frame.Position + forward * GiantDistance;
        var size = new Vector2(GiantWidth, GiantWidth * 9 / 16);
        var middle = foot + Vector3.UnitY * (GiantLift + size.Y / 2);

        meshes.Boards.AddLiveScreen(middle, -forward, size);
        var place = Matrix4x4.CreateWorld(foot with { Y = 0 }, -forward, Vector3.UnitY);
        var top = middle.Y + size.Y / 2;
        meshes.Highrise.Box(
            new(-GiantWidth / 2 - 14, 0, 1),
            new(GiantWidth / 2 + 14, top + 26, 40),
            place
        );
        foreach (var y in (ReadOnlySpan<float>)[middle.Y - size.Y / 2 - 2, top + 1])
        {
            meshes.Pink.Box(
                new(-GiantWidth / 2 - 2, y, -0.6f),
                new(GiantWidth / 2 + 2, y + 1, 1),
                place
            );
        }

        Architecture.PagodaRoof(
            meshes,
            Matrix4x4.CreateTranslation(0, 0, 20) * place,
            new Vector2(GiantWidth / 2 + 14, 20),
            top + 26,
            16,
            meshes.Cyan
        );

        // nothing may stand in the way of the view, or in the building
        for (var ahead = 0f; ahead <= GiantDistance + 40; ahead += 45)
        {
            foreach (var side in (ReadOnlySpan<float>)[-1, 0, 1])
            {
                var at = frame.Position + forward * ahead + across * (side * 75);
                lots.Reserve(new Vector2(at.X, at.Z), 40);
            }
        }
    }

    /// <summary>Screen upon screen on both sides of the start straight, turned towards whoever comes.</summary>
    private void AddBoulevard()
    {
        var index = 0;
        for (var distance = 60f; distance < BoulevardEnd - 20; distance += 30, index++)
        {
            var frame = track.FrameAt(distance);
            foreach (var side in (ReadOnlySpan<float>)[-1, 1])
            {
                var out2 = frame.Right * side;
                var front = Vector3.Normalize(-frame.Forward - out2 * 0.85f);
                var at = frame.Position + out2 * (_half + 11);
                var low = new Vector2(19, 10.7f);
                Screen(
                    at + Vector3.UnitY * (3 + low.Y / 2),
                    front,
                    low,
                    (index + (int)side) % 4 == 0
                );
                if ((index + (side > 0 ? 1 : 0)) % 2 == 0)
                {
                    var high = new Vector2(27, 15.2f);
                    var above = frame.Position + out2 * (_half + 17);
                    Screen(above + Vector3.UnitY * (17 + high.Y / 2), front, high, false);
                }

                meshes.Stone.Box(
                    new(-0.8f, -at.Y, -0.8f),
                    new(0.8f, 3, 0.8f),
                    Matrix4x4.CreateTranslation(at - front * 1.5f)
                );
            }

            // overhead, every so often
            if (index % 7 == 3)
            {
                Gantry(frame);
            }
        }

        // the towers behind the screens, shoulder to shoulder
        for (var distance = 30f; distance < BoulevardEnd - 40; distance += 34)
        {
            var frame = track.FrameAt(distance);
            foreach (var side in (ReadOnlySpan<float>)[-1, 1])
            {
                var half = new Vector2(15, Next(8, 12));
                var place = Facing(frame, side, _half + 24 + half.Y);
                var height = frame.Position.Y + Next(45, 110);
                if (lots.TryTakeBlock(place, half, height, 20))
                {
                    Architecture.NeonTower(meshes, place, half, height, frame.Position.Y, _random);
                    var face = Vector3.Transform(
                        new Vector3(0, frame.Position.Y + 38, half.Y + 0.5f),
                        place
                    );
                    var front = Vector3.TransformNormal(Vector3.UnitZ, place);
                    Screen(face, front, new Vector2(27, 15.2f), false);
                }
            }
        }
    }

    /// <summary>A place beside the road on level ground, with its front towards the road.</summary>
    private static Matrix4x4 Facing(in TrackFrame frame, float side, float out2)
    {
        var right = Vector3.Normalize(frame.Right with { Y = 0 });
        var at = frame.Position + right * (side * out2);
        return Matrix4x4.CreateRotationY(MathF.Atan2(-right.X * side, -right.Z * side))
            * Matrix4x4.CreateTranslation(at.X, 0, at.Z);
    }

    private void Screen(Vector3 center, Vector3 front, Vector2 size, bool isLive)
    {
        if (isLive)
        {
            meshes.Boards.AddLiveScreen(center, front, size);
        }
        else
        {
            meshes.Boards.AddScreen(center, front, size);
        }

        // a frame of light, just behind
        var right = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, front));
        var (x, y) = (right * (size.X / 2), Vector3.UnitY * (size.Y / 2));
        var back = center - front * 0.15f;
        var light = isLive ? meshes.Pink : meshes.Violet;
        foreach (
            var (from, to) in (ReadOnlySpan<(Vector3, Vector3)>)
                [(-x - y, x - y), (x - y, x + y), (x + y, -x + y), (-x + y, -x - y)]
        )
        {
            Tower.Strut(light, back + from, back + to, 0.3f);
        }
    }

    private void Gantry(in TrackFrame frame)
    {
        var right = frame.Right;
        foreach (var side in (ReadOnlySpan<float>)[-1, 1])
        {
            var post = frame.Position + right * (side * (_half + 2.5f));
            Tower.Strut(meshes.Concrete, post with { Y = 0 }, post + Vector3.UnitY * 23, 0.6f);
        }

        // open in the middle: the great screen must stay in sight
        var top = frame.Position + Vector3.UnitY * 15;
        Tower.Strut(meshes.Pink, top - right * (_half + 2.5f), top + right * (_half + 2.5f), 0.35f);
        for (var i = -2; i <= 2; i++)
        {
            Props.PaperLantern(meshes, top + right * (i * 4.5f), 1.3f);
        }

        foreach (var side in (ReadOnlySpan<float>)[-1, 1])
        {
            var at = top + right * (side * (_half + 2.5f)) + Vector3.UnitY * 7;
            Screen(at, -frame.Forward, new Vector2(7, 14), true);
        }
    }

    /// <summary>Glazed bridges between the houses, with a screen for whoever drives below.</summary>
    private void AddBridges()
    {
        for (
            var distance = CornerEnd + 130;
            distance < track.Length - 200;
            distance += BridgeSpacing
        )
        {
            if (IsInTheHall(distance))
            {
                continue;
            }

            var frame = track.FrameAt(distance);
            var span = _half + 16;
            var right = Vector3.Normalize(frame.Right with { Y = 0 });
            var (left, far) = (frame.Position - right * span, frame.Position + right * span);
            var deck = frame.Position.Y + 17;
            if (
                frame.Position.Y > Highest
                || !lots.IsFree(left, 3)
                || !lots.IsFree(far, 3)
                || !lots.IsFreeAbove(frame.Position, frame.Position.Y + 4)
            )
            {
                continue;
            }

            var forward = Vector3.Normalize(frame.Forward with { Y = 0 });
            var place = Matrix4x4.CreateWorld(
                frame.Position with
                {
                    Y = 0,
                },
                forward,
                Vector3.UnitY
            );
            meshes.Highrise.Box(new(-span, deck, -4), new(span, deck + 8, 4), place);
            meshes.Cyan.Box(new(-span, deck - 0.3f, -4.2f), new(span, deck, -3.8f), place);
            meshes.Pink.Box(new(-span, deck - 0.3f, 3.8f), new(span, deck, 4.2f), place);
            Architecture.PagodaRoof(meshes, place, new Vector2(span, 4), deck + 8, 3, meshes.Pink);
            foreach (var side in (ReadOnlySpan<float>)[-1, 1])
            {
                var x = side * span;
                meshes.Highrise.Box(new(x - 3, 0, -5), new(x + 3, deck + 10, 5), place);
            }

            var at = frame.Position with { Y = deck + 4 } - forward * 4.5f;
            Screen(at, -forward, new Vector2(22, 8), true);
        }
    }

    private static bool IsInTheHall(float distance) =>
        distance > BlacklightVeil.DojoStart - 300 && distance < BlacklightVeil.DojoEnd + 80;

    private void AddStreetWalls()
    {
        for (var distance = CornerEnd; distance < track.Length - 40; distance += Spacing)
        {
            if (IsInTheHall(distance))
            {
                continue;
            }

            var frame = track.FrameAt(distance);
            var road = frame.Position.Y;
            if (road > Highest)
            {
                continue;
            }

            var isQuarter =
                distance > BlacklightVeil.QuarterStart && distance < BlacklightVeil.QuarterEnd;
            foreach (var side in (ReadOnlySpan<float>)[-1, 1])
            {
                AddBuilding(frame, side, isQuarter);
            }
        }
    }

    private void AddBuilding(in TrackFrame frame, float side, bool isQuarter)
    {
        var road = frame.Position.Y;
        var half = new Vector2(Next(9, 11.5f), Next(6, 9));
        var place = Facing(frame, side, _half + 9 + half.Y + Next(0, 4));
        var kind = _random.NextSingle();
        var isHouse = kind < (isQuarter ? 0.75f : 0.3f);
        var isPagoda = !isHouse && (isQuarter || kind < 0.5f);
        var tiers = _random.Next(2, 5);
        var height =
            isHouse ? road + 22
            : isPagoda ? road + 16 + tiers * 8
            : road + Next(30, 75);
        // banked bends lift an edge of the road, and leaves the other low
        var margin = 6 + MathF.Abs(frame.Right.Y) * 20;
        if (!lots.TryTakeBlock(place, half, height, margin))
        {
            return;
        }

        if (isHouse)
        {
            Architecture.ShopHouse(meshes, place, half, road, _random);
        }
        else if (isPagoda)
        {
            Architecture.Pagoda(meshes, place, half, road, tiers, _random);
        }
        else
        {
            Architecture.NeonTower(meshes, place, half, height, road, _random);
            if (_random.NextSingle() < 0.3f)
            {
                var face = Vector3.Transform(new Vector3(0, road + 19, half.Y + 0.5f), place);
                var front = Vector3.TransformNormal(Vector3.UnitZ, place);
                Screen(face, front, new Vector2(half.X * 1.7f, half.X * 0.95f), false);
            }
        }
    }
}
