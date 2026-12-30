using System.Numerics;

namespace GBlitz.Features.Tracks.Veil;

/// <summary>The skyline behind the streets: high-rises full of neon, signs, and screens, as far as the haze lets see.</summary>
/// <param name="lots">Where there is room.</param>
/// <param name="meshes">Where it goes.</param>
internal sealed class City(Lots lots, VeilMeshes meshes)
{
    private const float Margin = 450; // beyond the track
    private const float Cell = 46; // one lot to try in each
    private const float SignDistance = 95; // farther from the road, nobody can read them
    private const float ScreenDistance = 170;

    private readonly Random _random = new(8); // the same city every time
    private int _screens;

    public void Build()
    {
        var (low, high) = lots.Area;
        low -= new Vector2(Margin);
        high += new Vector2(Margin);
        AddStreets(low, high);
        for (var x = low.X; x < high.X; x += Cell)
        {
            for (var z = low.Y; z < high.Y; z += Cell)
            {
                var center = new Vector2(x + Next(0, Cell * 0.5f), z + Next(0, Cell * 0.5f));
                AddSkyscraper(center, lots.NearestRoad(center));
            }
        }
    }

    private float Next(float from, float to) => float.Lerp(from, to, _random.NextSingle());

    /// <summary>Lines of light where the streets are, far below.</summary>
    private void AddStreets(Vector2 low, Vector2 high)
    {
        const float spacing = Cell * 3;
        const float width = 1.4f;
        for (var x = low.X - Cell / 4; x < high.X; x += spacing)
        {
            meshes.Streets.Box(
                new(x - width / 2, 0, low.Y),
                new(x + width / 2, 0.1f, high.Y),
                Matrix4x4.Identity
            );
        }

        for (var z = low.Y - Cell / 4; z < high.Y; z += spacing)
        {
            meshes.Streets.Box(
                new(low.X, 0, z - width / 2),
                new(high.X, 0.12f, z + width / 2),
                Matrix4x4.Identity
            );
        }
    }

    private void AddSkyscraper(Vector2 center, (Vector3 Place, float Distance, float Away) road)
    {
        var half = new Vector2(Next(9, 17), Next(9, 17));
        // lower close to the road, so that the sky and the tower stay in sight
        var height =
            road.Away < 110 ? Next(50, 125)
            : _random.NextSingle() < 0.14f ? Next(170, 300)
            : Next(45, 150);
        if (!lots.TryTake(center, half.Length(), height))
        {
            return;
        }

        // close to the road they face it, farther out they stand along the streets
        var toRoad = new Vector2(road.Place.X, road.Place.Z) - center;
        var yaw = road.Away < ScreenDistance ? MathF.Atan2(toRoad.X, toRoad.Y) : 0;
        var turn = Matrix4x4.CreateRotationY(yaw);
        var place = turn * Matrix4x4.CreateTranslation(center.X, 0, center.Y);
        var fronts = _random.Next(3) switch
        {
            0 => meshes.WarmFronts,
            1 => meshes.CoolFronts,
            _ => meshes.Highrise,
        };
        fronts.Box(new(-half.X, 0, -half.Y), new(half.X, height, half.Y), place);
        AddTop(place, half, height, road.Away >= SignDistance);
        if (road.Away >= ScreenDistance)
        {
            return;
        }

        var front = Vector3.TransformNormal(Vector3.UnitZ, turn);
        var side = Vector3.TransformNormal(Vector3.UnitX, turn);
        var face = new Vector3(center.X, 0, center.Y) + front * (half.Y + 0.5f);
        var screenTop = MathF.Min(height - 4, 90 + 30 * _random.NextSingle());
        var hasScreen = half.X > 11 && _random.NextSingle() < 0.45f;
        if (hasScreen)
        {
            var size = new Vector2(half.X * 1.8f, half.X * 1.8f * 9 / 16);
            var at = face + Vector3.UnitY * (screenTop - size.Y / 2);
            // every fourth one shows the race
            if (_screens++ % 4 == 0)
            {
                meshes.Boards.AddLiveScreen(at, front, size);
            }
            else
            {
                meshes.Boards.AddScreen(at, front, size);
            }
        }

        if (road.Away < SignDistance)
        {
            foreach (var edge in (ReadOnlySpan<float>)[-1, 1])
            {
                if (_random.NextSingle() < (hasScreen ? 0.35f : 0.75f))
                {
                    var tall = Next(14, 24);
                    var at = face + side * (edge * (half.X - tall / 8 - 0.5f)) + front * 0.6f;
                    var y = MathF.Min(road.Place.Y + Next(8, 30), height - tall / 2);
                    meshes.Boards.AddSign(at with { Y = y }, front, tall);
                }
            }
        }
    }

    /// <summary>A pagoda roof on some, a band of light around the top of others.</summary>
    private void AddTop(in Matrix4x4 place, Vector2 half, float height, bool isFar)
    {
        var chance = _random.NextSingle();
        var light = _random.Next(3) switch
        {
            0 => meshes.Pink,
            1 => meshes.Cyan,
            _ => meshes.Violet,
        };
        if (chance < 0.22f)
        {
            Architecture.PagodaRoof(meshes, place, half, height, 6, light, isFar);
            meshes.Lacquer.Box(
                new(-half.X * 0.5f, height + 3, -half.Y * 0.5f),
                new(half.X * 0.5f, height + 11, half.Y * 0.5f),
                place
            );
            Architecture.PagodaRoof(meshes, place, half * 0.5f, height + 11, 6, light, isFar);
            return;
        }

        meshes.Concrete.Box(
            new(-half.X * 0.6f, height, -half.Y * 0.6f),
            new(half.X * 0.6f, height + 5, half.Y * 0.6f),
            place
        );
        if (chance < 0.6f)
        {
            light.Box(
                new(-half.X - 0.3f, height - 1.2f, -half.Y - 0.3f),
                new(half.X + 0.3f, height - 0.5f, half.Y + 0.3f),
                place
            );
        }

        if (chance > 0.7f)
        {
            // an upright line of light on the front
            var x = Next(-0.6f, 0.6f) * half.X;
            light.Box(
                new(x - 0.4f, height * 0.3f, half.Y),
                new(x + 0.4f, height, half.Y + 0.2f),
                place
            );
        }
    }
}
