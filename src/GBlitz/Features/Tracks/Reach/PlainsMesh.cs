using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Reach;

/// <summary>
/// The land's surface, in square blocks: fine beside the road, and coarser the farther away it is. It has a hole where the
/// tunnel begins, and none of it is deep below the lake, where nobody could see it.
/// </summary>
/// <param name="field">Its shape.</param>
/// <param name="mouth">Where the tunnel begins.</param>
internal sealed class PlainsMesh(ReachField field, TunnelMouth mouth)
{
    /// <summary>Size of the faces close to the road. The grass there relies on it.</summary>
    public const float FinestFace = BlockSize / FinestSteps;

    private const float BlockSize = 100;
    private const int FinestSteps = 16;
    private const int BlocksPerSide = 130; // far enough for the haze to swallow its end
    private const int BlocksPerMesh = 5; // to either side: large enough to be few, and small enough to leave out
    private const float Deep = StormglassReach.LakeLevel - 1.5f;

    private static readonly Vector2 Low =
        ReachField.LapMiddle - new Vector2(BlockSize * BlocksPerSide / 2);

    /// <summary>Builds it.</summary>
    /// <param name="material">Its surface.</param>
    /// <returns>Its parts.</returns>
    public IEnumerable<MeshData> Build(MaterialData material)
    {
        var steps = new int[BlocksPerSide, BlocksPerSide];
        var blocks = new Vertex[BlocksPerSide, BlocksPerSide][,];
        Parallel.For(0, BlocksPerSide, x =>
        {
            for (var z = 0; z < BlocksPerSide; z++)
            {
                steps[x, z] = StepsAt(x, z);
            }
        });
        Parallel.For(0, BlocksPerSide, x =>
        {
            for (var z = 0; z < BlocksPerSide; z++)
            {
                blocks[x, z] = VerticesOf(x, z, steps[x, z]);
            }
        });

        for (var x = 0; x < BlocksPerSide; x++)
        {
            for (var z = 0; z < BlocksPerSide; z++)
            {
                CloseGaps(blocks[x, z], steps, x, z);
            }
        }

        for (var x = 0; x < BlocksPerSide; x += BlocksPerMesh)
        {
            for (var z = 0; z < BlocksPerSide; z += BlocksPerMesh)
            {
                var mesh = new MeshBuilder();
                for (var i = 0; i < BlocksPerMesh * BlocksPerMesh; i++)
                {
                    AddBlock(mesh, blocks[x + i / BlocksPerMesh, z + i % BlocksPerMesh]);
                }

                var part = mesh.Build("Plains", material);
                if (part.Indices.Length > 0)
                {
                    yield return part;
                }
            }
        }

        var border = new MeshBuilder();
        mouth.AddTo(border, Vector2.Zero);
        yield return border.Build("Plains", material);
    }

    /// <summary>Whether the faces around a place are of the finest size.</summary>
    /// <param name="place">The place, as X and Z.</param>
    public bool IsFinestAt(Vector2 place)
    {
        var (x, z) = ((place.X - Low.X) / BlockSize, (place.Y - Low.Y) / BlockSize);
        return StepsAt((int)MathF.Floor(x), (int)MathF.Floor(z)) == FinestSteps;
    }

    /// <summary>The corner that all faces are counted from.</summary>
    public static Vector2 Origin => Low;

    /// <summary>How many faces a block has along each side. Always a power of two, so that neighbours can meet.</summary>
    private int StepsAt(int x, int z)
    {
        var middle = Low + new Vector2(x + 0.5f, z + 0.5f) * BlockSize;
        return field.DistanceToRoad(middle) switch
        {
            < 210 => FinestSteps,
            < 420 => 8,
            < 1000 => 4,
            _ => 2, // the mesas' steps
        };
    }

    private Vertex[,] VerticesOf(int x, int z, int steps)
    {
        var low = Low + new Vector2(x, z) * BlockSize;
        var size = BlockSize / steps;
        // one more on every side, for the slope at the border
        var heights = new float[steps + 3, steps + 3];
        for (var i = 0; i < steps + 3; i++)
        {
            for (var j = 0; j < steps + 3; j++)
            {
                heights[i, j] = field.HeightAt(low + new Vector2(i - 1, j - 1) * size);
            }
        }

        var vertices = new Vertex[steps + 1, steps + 1];
        for (var i = 0; i <= steps; i++)
        {
            for (var j = 0; j <= steps; j++)
            {
                var slope = new Vector2(
                    heights[i + 2, j + 1] - heights[i, j + 1],
                    heights[i + 1, j + 2] - heights[i + 1, j]
                );
                var around =
                    heights[i + 2, j + 1]
                    + heights[i, j + 1]
                    + heights[i + 1, j + 2]
                    + heights[i + 1, j];
                var height = heights[i + 1, j + 1];
                var open = Math.Clamp(1 - (around / 4 - height) / size * 0.9f, 0.5f, 1);
                vertices[i, j] = new Vertex(
                    new Vector3(low.X + i * size, height, low.Y + j * size),
                    Vector3.Normalize(new Vector3(-slope.X, 2 * size, -slope.Y)),
                    new Vector4(1, 0, 0, open),
                    Vector2.Zero
                );
            }
        }

        return vertices;
    }

    /// <summary>Moves what lies on the border to a coarser block onto that one's edge.</summary>
    private static void CloseGaps(Vertex[,] block, int[,] steps, int x, int z)
    {
        var count = block.GetLength(0) - 1;
        foreach (var (dx, dz) in ((int, int)[])[(-1, 0), (1, 0), (0, -1), (0, 1)])
        {
            var (i, j) = (x + dx, z + dz);
            if (i < 0 || j < 0 || i >= BlocksPerSide || j >= BlocksPerSide || steps[i, j] >= count)
            {
                continue;
            }

            var ratio = count / steps[i, j];
            for (var k = 0; k <= count; k++)
            {
                var from = k / ratio * ratio;
                if (from == k)
                {
                    continue;
                }

                var share = (float)(k - from) / ratio;
                ref var vertex = ref At(k);
                var height = float.Lerp(At(from).Position.Y, At(from + ratio).Position.Y, share);
                vertex = vertex with { Position = vertex.Position with { Y = height } };
            }

            ref Vertex At(int k) =>
                ref dx != 0 ? ref block[dx < 0 ? 0 : count, k] : ref block[k, dz < 0 ? 0 : count];
        }
    }

    private void AddBlock(MeshBuilder mesh, Vertex[,] block)
    {
        var count = block.GetLength(0) - 1;
        var indices = new uint[count + 1, count + 1];
        for (var i = 0; i <= count; i++)
        {
            for (var j = 0; j <= count; j++)
            {
                indices[i, j] = mesh.Add(block[i, j]);
            }
        }

        for (var i = 0; i < count; i++)
        {
            for (var j = 0; j < count; j++)
            {
                var (a, b) = (block[i, j].Position, block[i + 1, j + 1].Position);
                var (c, d) = (block[i + 1, j].Position, block[i, j + 1].Position);
                var highest = MathF.Max(MathF.Max(a.Y, b.Y), MathF.Max(c.Y, d.Y));
                if (highest < Deep && ReachField.IsLake(new Vector2(a.X, a.Z)))
                {
                    continue;
                }

                var (low, high) = (new Vector2(a.X, a.Z), new Vector2(b.X, b.Z));
                if (IsOutside(low, high))
                {
                    mesh.Triangle(indices[i, j], indices[i, j + 1], indices[i + 1, j + 1]);
                    mesh.Triangle(indices[i, j], indices[i + 1, j + 1], indices[i + 1, j]);
                }
                else
                {
                    LevelFaces.AddAround(mesh, low, high, mouth, altitude: 0, Vector2.Zero);
                }
            }
        }
    }

    private bool IsOutside(Vector2 low, Vector2 high) =>
        high.X <= mouth.Low.X
        || low.X >= mouth.High.X
        || high.Y <= mouth.Low.Y
        || low.Y >= mouth.High.Y;
}
