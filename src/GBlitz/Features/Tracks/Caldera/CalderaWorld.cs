using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Features.Tracks.Rocks;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Caldera;

/// <summary>
/// The inside of a volcano's caldera under a sky full of ash: a lake of lava, walls that streams of it run down, and in the
/// middle another volcano, whose crater the track leaps across.
/// </summary>
internal sealed class CalderaWorld : IScenery
{
    private const float CellSize = 10;
    private const float OuterGrowth = 1.2f; // farther out, the cells get larger and larger
    private const float Margin = 900; // beyond the track
    private const float Reach = 3500;
    private const float SkyReach = 4500;

    private static readonly Vector3 LavaLight = new(0.55f, 0.11f, 0.016f);
    private static readonly Vector3 StreamLight = new(2.6f, 0.7f, 0.08f);

    private readonly Track _track;
    private readonly CalderaField _field;

    /// <summary>Shapes the ground.</summary>
    /// <param name="track">The track.</param>
    public CalderaWorld(Track track)
    {
        _track = track;
        _field = new CalderaField(track);
        Ground = new CalderaGround(_field);
    }

    /// <inheritdoc />
    public IGround Ground { get; }

    /// <inheritdoc />
    public IEnumerable<MeshData> Build()
    {
        var light = new BakedLight();
        var lava = new LavaMesh();
        var (low, high) = _field.Area;
        lava.AddLake(low - new Vector2(Reach), high + new Vector2(Reach));
        AddStreams(lava, light);

        var rock = new RockMesh(light);
        AddGround(rock);
        var spires = new Spires(_track, _field);
        spires.AddTo(rock);

        var smoke = new SmokeMesh();
        AddSmoke(smoke);

        var sky = new MeshBuilder();
        var middle = (low + high) / 2;
        var reach = new Vector3(SkyReach);
        sky.Box(-reach, reach, Matrix4x4.CreateTranslation(middle.X, 0, middle.Y));

        return
        [
            rock.Build("basalt", new Vector3(0.62f, 0.52f, 0.5f), new Vector3(5.5f, 1.25f, 0.12f)),
            lava.Build(),
            smoke.Build(
                new Vector4(0.016f, 0.008f, 0.007f, 0.94f),
                fire: new Vector3(1.2f, 0.18f, 0.015f)
            ),
            sky.Build("Sky", MaterialData.LoadSky("ember")),
            .. Portals.Build(_track),
            BuildBeacons(),
        ];
    }

    /// <inheritdoc />
    public float GroundBelow(Vector3 place) =>
        MathF.Max(_field.HeightAt(new Vector2(place.X, place.Z)), CalderaField.LavaLevel) - 2;

    /// <summary>Columns of blue light beside the far side of the leap, the only cold colour here: aim between them.</summary>
    private MeshData BuildBeacons()
    {
        var beacons = new MeshBuilder();
        var leap = _track.Layout.Gaps.MaxBy(gap => gap.Length);
        for (var i = 0; i < 4; i++)
        {
            var frame = _track.FrameAt(leap.End + 2 + i * 70);
            foreach (var side in (ReadOnlySpan<float>)[-1, 1])
            {
                var foot = frame.Position + frame.Right * (side * (_track.Layout.HalfWidth + 2));
                AddBeam(beacons, foot, i == 0 ? 90 : 34, i == 0 ? 1.4f : 0.8f);
            }
        }

        return beacons.Build(
            "Beacons",
            new MaterialData
            {
                Surface = SurfaceKind.Glow,
                BaseColor = new Vector4(0.15f, 2.6f, 4.2f, 0),
                Metallic = 0,
            }
        );
    }

    private static void AddBeam(MeshBuilder mesh, Vector3 foot, float height, float radius)
    {
        const int sides = 8;
        for (var i = 0; i < sides; i++)
        {
            var (a, b) = (Around(i), Around(i + 1));
            var low = Corner(a, 0);
            var next = Corner(b, 0);
            var top = Corner(a, 1);
            var far = Corner(b, 1);
            mesh.Triangle(low, next, far);
            mesh.Triangle(low, far, top);
        }

        Vector3 Around(int i)
        {
            var (sin, cos) = MathF.SinCos(i * MathF.Tau / sides);
            return new Vector3(sin, 0, cos);
        }

        uint Corner(Vector3 out3, float up) =>
            mesh.Add(
                new Vertex(
                    foot + out3 * radius + Vector3.UnitY * (up * height),
                    out3,
                    Vector4.UnitX,
                    new Vector2(1, up) // as bright all around, and fading upwards
                )
            );
    }

    /// <summary>Lava that overflows the crater, and more of it running down the walls.</summary>
    private void AddStreams(LavaMesh lava, BakedLight light)
    {
        var (low, high) = _field.Area;
        var crater = new Vector2(_field.Crater.X, _field.Crater.Z);
        var random = new Random(11);
        var streams = new List<(Vector2 Start, float Width)>();
        for (var i = 0; i < 18; i++)
        {
            var (sin, cos) = MathF.SinCos((i + random.NextSingle() * 0.7f) * MathF.Tau / 18);
            var from = CalderaField.CraterRadius + 4 + 30 * random.NextSingle();
            streams.Add((crater + new Vector2(sin, cos) * from, 8 + 16 * random.NextSingle()));
        }

        var middle = (low + high) / 2;
        var half = (high - low) / 2;
        for (var i = 0; i < 26; i++)
        {
            // from high up on the walls, all around
            var (sin, cos) = MathF.SinCos((i + random.NextSingle() * 0.6f) * MathF.Tau / 26);
            var out2 = new Vector2(sin, cos);
            var edge = MathF.Min(
                half.X / MathF.Max(MathF.Abs(sin), 1e-3f),
                half.Y / MathF.Max(MathF.Abs(cos), 1e-3f)
            );
            var from = edge + 520 + 160 * random.NextSingle();
            streams.Add((middle + out2 * from, 14 + 26 * random.NextSingle()));
        }

        foreach (var (start, width) in streams)
        {
            var course = lava.AddStream(start, width, _field.HeightAt);
            for (var i = 4; i < course.Count; i += 6)
            {
                light.Add(course[i] + Vector3.UnitY * 9, StreamLight, 30 + width * 2.5f);
            }
        }
    }

    private void AddGround(RockMesh rock)
    {
        var (low, high) = _field.Area;
        var (xs, zs) = (
            Lines(low.X - Margin, high.X + Margin),
            Lines(low.Y - Margin, high.Y + Margin)
        );
        var places = new Vector3[xs.Length, zs.Length];
        Parallel.For(0, xs.Length, row =>
        {
            for (var column = 0; column < zs.Length; column++)
            {
                var place = new Vector2(xs[row], zs[column]);
                places[row, column] = new Vector3(place.X, _field.HeightAt(place), place.Y);
            }
        });

        // rows lead to +X and columns to +Z, so that the front is above
        rock.AddGrid(
            places,
            (row, column) => ExposureAt(places, row, column),
            (row, column) =>
                places[row, column].Y < -3
                && places[row + 1, column].Y < -3
                && places[row, column + 1].Y < -3
                && places[row + 1, column + 1].Y < -3
        );
    }

    /// <summary>Rock glows where the lava licks at it, and is lit red by everything molten below.</summary>
    private Exposure ExposureAt(Vector3[,] places, int row, int column)
    {
        const int reach = 3;
        var (rows, columns) = (places.GetLength(0), places.GetLength(1));
        var place = places[row, column];
        var around =
            places[Math.Max(row - reach, 0), column].Y
            + places[Math.Min(row + reach, rows - 1), column].Y
            + places[row, Math.Max(column - reach, 0)].Y
            + places[row, Math.Min(column + reach, columns - 1)].Y;
        var openness = Math.Clamp(1 - (around / 4 - place.Y) / 16, 0.3f, 1);

        var shore = Math.Clamp(1 - (place.Y - CalderaField.LavaLevel) / 7, 0, 1);
        var heat = 0.9f * shore;
        var glow = LavaLight * MathF.Exp(-MathF.Max(0, place.Y) / 38);

        // layers of harder and softer rock, and fissures that glow from inside
        var at = new Vector3(place.X, place.Y, place.Z);
        var layer = MathF.Sin(place.Y / 4.3f + 5 * Noise.Layers(at / 120, 3));
        openness *= 0.72f + 0.28f * Math.Clamp(layer * 2.5f, -1, 1);
        var vein = 1 - MathF.Abs(Noise.Layers(at / new Vector3(34, 90, 34), 3)) * 14;
        var where = Math.Clamp(Noise.Layers(at / 260, 2) * 6, 0, 1);
        heat = MathF.Max(heat, 0.8f * Math.Clamp(vein, 0, 1) * where);
        var fromCrater = _field.FromCrater(new Vector2(place.X, place.Z));
        if (fromCrater < CalderaField.CraterRadius)
        {
            var depth = Math.Clamp(1 - place.Y / 150, 0, 1);
            heat = MathF.Max(heat, 0.85f * depth * depth);
            glow += LavaLight * (2.2f * depth);
        }

        return new Exposure(openness, heat, glow);
    }

    private void AddSmoke(SmokeMesh smoke)
    {
        var (low, high) = _field.Area;
        var wind = new Vector3(-190, 0, -90);
        // from the far side of the crater, well away from the leap
        smoke.Add(_field.Crater + new Vector3(30, -5, -235), 900, 30, 420, wind);
        smoke.Add(_field.Crater + new Vector3(-130, -5, 235), 620, 18, 260, wind);

        // and from vents behind the walls, all around
        var middle = (low + high) / 2;
        var random = new Random(4);
        for (var i = 0; i < 7; i++)
        {
            var (sin, cos) = MathF.SinCos((i + 0.5f * random.NextSingle()) * MathF.Tau / 7);
            var distance = 2000 + 500 * random.NextSingle();
            smoke.Add(
                new Vector3(middle.X + sin * distance, 120, middle.Y + cos * distance),
                900 + 500 * random.NextSingle(),
                70,
                520,
                wind * 2
            );
        }
    }

    private static float[] Lines(float low, float high)
    {
        var inner = Margin - 260; // as fine as this up to here, seen from the edge
        (low, high) = (low + inner * 0.3f, high - inner * 0.3f);
        var count = (int)MathF.Ceiling((high - low) / CellSize);
        var lines = Enumerable.Range(0, count + 1).Select(i => low + i * CellSize).ToList();
        for (var (step, way) = (CellSize * OuterGrowth, 0f); way < Reach; step *= OuterGrowth)
        {
            way += step;
            lines.Insert(0, low - way);
            lines.Add(low + count * CellSize + way);
        }

        return [.. lines];
    }
}
