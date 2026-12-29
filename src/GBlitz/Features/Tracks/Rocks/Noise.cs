using System.Numerics;

namespace GBlitz.Features.Tracks.Rocks;

/// <summary>Smooth, irregular values that are the same every time. For shapes that nobody has built.</summary>
internal static class Noise
{
    /// <summary>One layer of it.</summary>
    /// <param name="place">Where. Changes completely over a distance of 1.</param>
    /// <returns>From -1 to 1.</returns>
    public static float At(Vector3 place)
    {
        var (x, y, z) = (MathF.Floor(place.X), MathF.Floor(place.Y), MathF.Floor(place.Z));
        var t = place - new Vector3(x, y, z);
        t = t * t * (new Vector3(3) - 2 * t);
        var (i, j, k) = ((int)x, (int)y, (int)z);
        return float.Lerp(
            float.Lerp(Row(i, j, k, t.X), Row(i, j + 1, k, t.X), t.Y),
            float.Lerp(Row(i, j, k + 1, t.X), Row(i, j + 1, k + 1, t.X), t.Y),
            t.Z
        );
    }

    /// <summary>Several layers, each finer and weaker than the one before.</summary>
    /// <param name="place">Where. The coarsest layer changes completely over a distance of 1.</param>
    /// <param name="layers">How many.</param>
    /// <returns>From -1 to 1, but rarely close to either.</returns>
    public static float Layers(Vector3 place, int layers)
    {
        var (sum, weight) = (0f, 0.5f);
        for (var i = 0; i < layers; i++)
        {
            sum += At(place) * weight;
            // moved, so that the layers' grids don't meet
            place = place * 2.03f + new Vector3(17.1f, 5.7f, 9.3f);
            weight /= 2;
        }

        return sum;
    }

    private static float Row(int x, int y, int z, float t) =>
        float.Lerp(Corner(x, y, z), Corner(x + 1, y, z), t);

    private static float Corner(int x, int y, int z)
    {
        unchecked
        {
            var hash = (uint)(x * 374761393 + y * 668265263 + z * 1440662683);
            hash = (hash ^ (hash >> 13)) * 1274126177;
            hash ^= hash >> 16;
            return (hash & 0xFFFF) / 32767.5f - 1;
        }
    }
}
