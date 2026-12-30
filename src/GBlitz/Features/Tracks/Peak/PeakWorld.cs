using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Features.Tracks.Rocks;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Peak;

/// <summary>
/// A frozen lake at dawn between snowy shores: a glacier beside the start straight, a mountain with a cave of ice, and firs
/// along the slope that leads down from it.
/// </summary>
internal sealed class PeakWorld : IScenery
{
    private const float CellSize = 8;
    private const float OuterGrowth = 1.18f; // farther out, the cells get larger and larger
    private const float Margin = 260; // beyond the track, as fine as around it
    private const float Reach = 3300;
    private const float LakeReach = 6000; // the haze has swallowed the ice well before its edge
    private const float LakeTile = 120; // in one piece, the ice is so large that its depth is off by decimetres far away
    private const float SkyReach = 4500; // around everything, and still within what cameras see

    private readonly Track _track;
    private readonly PeakField _field;

    /// <summary>Shapes the ground.</summary>
    /// <param name="track">The track.</param>
    public PeakWorld(Track track)
    {
        _track = track;
        _field = new PeakField(track);
        Ground = new PeakGround(_field);
    }

    /// <inheritdoc />
    public IGround Ground { get; }

    /// <inheritdoc />
    public IEnumerable<MeshData> Build()
    {
        var materials = new PeakMaterials();
        var line = new TrackLine(_track);
        var daylight = new BakedLight(); // no lamps out here

        var ground = new RockMesh(daylight);
        AddGround(ground);
        var glacier = new RockMesh(daylight);
        new Glacier(_field.Glacier).AddTo(glacier);
        var boulders = new Boulders(_track, _field);
        var obstacles = new RockMesh(daylight);
        boulders.AddObstacles(obstacles);
        var rocks = new RockMesh(daylight);
        boulders.Scatter(rocks, line);

        return
        [
            .. Blocks.Split(ground.Build("Ground", materials.Snow)),
            glacier.Build("Glacier", materials.Snow),
            obstacles.Build("Obstacles", materials.Snow),
            .. Blocks.Split(rocks.Build("Rocks", materials.Snow)),
            .. new Cave(_field.Cave).Build(materials.Snow),
            new Crystals(_field, line).Build(materials.Crystal),
            .. new Forest(_field, line).Build(materials),
            BuildLake(materials.Lake),
            BuildSky(),
            BuildMist(),
        ];
    }

    /// <inheritdoc />
    public float GroundBelow(Vector3 place) =>
        MathF.Max(_field.HeightAt(new Vector2(place.X, place.Z)), PeakField.LakeLevel) - 1;

    private void AddGround(RockMesh mesh)
    {
        var (low, high) = _field.Area;
        var (xs, zs) = (Lines(low.X, high.X), Lines(low.Y, high.Y));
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
        mesh.AddGrid(places, (row, column) => ExposureAt(places, row, column), IsHole);

        bool IsHole(int row, int column)
        {
            const float hidden = PeakField.LakeLevel - 2;
            ReadOnlySpan<Vector3> corners =
            [
                places[row, column],
                places[row + 1, column],
                places[row, column + 1],
                places[row + 1, column + 1],
            ];
            Span<Vector2> flat = stackalloc Vector2[4];
            var isHidden = true;
            for (var i = 0; i < corners.Length; i++)
            {
                flat[i] = new Vector2(corners[i].X, corners[i].Z);
                isHidden &= corners[i].Y < hidden;
            }

            return isHidden || _field.IsMouth(flat);
        }
    }

    /// <summary>Hollows are darker, and keep their snow; ridges are blown bare.</summary>
    private static Exposure ExposureAt(Vector3[,] places, int row, int column)
    {
        const int reach = 2;
        var (rows, columns) = (places.GetLength(0), places.GetLength(1));
        var place = places[row, column];
        var around =
            places[Math.Max(row - reach, 0), column].Y
            + places[Math.Min(row + reach, rows - 1), column].Y
            + places[row, Math.Max(column - reach, 0)].Y
            + places[row, Math.Min(column + reach, columns - 1)].Y;
        var hollow = around / 4 - place.Y;
        return new Exposure(Math.Clamp(1 - hollow / 20, 0.45f, 1))
        {
            Snow = Math.Clamp(0.5f + hollow / 30, 0.38f, 0.68f),
        };
    }

    private MeshData BuildLake(MaterialData material)
    {
        var lake = new MeshBuilder();
        var corner = Middle(PeakField.LakeLevel) - new Vector3(LakeReach, 0, LakeReach);
        var (right, front) = (Vector3.UnitX * LakeTile, Vector3.UnitZ * LakeTile);
        const int tiles = (int)(2 * LakeReach / LakeTile);
        for (var x = 0; x < tiles; x++)
        {
            for (var z = 0; z < tiles; z++)
            {
                var place = corner + right * x + front * z;
                lake.Quad(
                    place,
                    place + right,
                    place + right + front,
                    place + front,
                    Vector3.UnitY
                );
            }
        }

        return lake.Build("Ice", material);
    }

    private MeshData BuildSky()
    {
        var sky = new MeshBuilder();
        var reach = new Vector3(SkyReach);
        sky.Box(-reach, reach, Matrix4x4.CreateTranslation(Middle(0)));
        return sky.Build("Sky", MaterialData.LoadSky("frostline"));
    }

    /// <summary>Snow that the wind blows off the summit, and mist around the spirit.</summary>
    private MeshData BuildMist()
    {
        var mist = new SmokeMesh();
        var summit = PeakField.Summit;
        var top = _field.HeightAt(summit);
        var wind = new Vector3(-330, -40, -190);
        mist.Add(new Vector3(summit.X, top - 25, summit.Y), 170, 26, 110, wind);
        mist.Add(new Vector3(summit.X + 70, top - 70, summit.Y - 60), 150, 20, 90, wind);

        const int columns = 9;
        for (var i = 0; i < columns; i++)
        {
            var (sin, cos) = MathF.SinCos(i * MathF.Tau / columns);
            var place = PeakField.Throne + new Vector2(sin, cos) * (290 + 80 * (i % 2));
            var foot = new Vector3(place.X, _field.HeightAt(place) - 25, place.Y);
            var drift = new Vector3(cos, 0, -sin) * 220; // around the throne
            mist.Add(foot, 150 + 70 * (i % 3), 150, 210, drift);
        }

        return mist.Build(new Vector4(0.42f, 0.56f, 0.68f, 0.34f), fire: Vector3.Zero);
    }

    private Vector3 Middle(float altitude)
    {
        var middle = (_field.Area.Low + _field.Area.High) / 2;
        return new Vector3(middle.X, altitude, middle.Y);
    }

    private static float[] Lines(float low, float high)
    {
        (low, high) = (low - Margin, high + Margin);
        var count = (int)MathF.Ceiling((high - low) / CellSize);
        var lines = Enumerable.Range(0, count + 1).Select(i => low + i * CellSize).ToList();
        for (var (step, way) = (CellSize * OuterGrowth, 0f); way < Reach; step *= OuterGrowth)
        {
            // never so large that mountains lose their shape
            step = MathF.Min(step, 60);
            way += step;
            lines.Insert(0, low - way);
            lines.Add(low + count * CellSize + way);
        }

        return [.. lines];
    }
}
