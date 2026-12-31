using System.Numerics;
using GBlitz.CrossCutting.Rendering;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Reach;

/// <summary>
/// Lays patches of grass around the camera. Each covers exactly one face of the ground, so the heights of its four corners
/// are enough for every blade to stand on it. They stay where they are: only new ones come into view.
/// </summary>
/// <param name="field">The ground.</param>
/// <param name="mouth">Where the tunnel begins: nothing grows in the hole.</param>
internal sealed class Grass(ReachField field, TunnelMouth mouth)
{
    private const float Size = PlainsMesh.FinestFace;
    private const float WidestView = 1.7f; // metres to the side per metre ahead, for screens of up to 21:9
    private const float Spare = 12; // metres behind and beside the camera
    private const int Rings = (int)(GrassDesign.Reach / Size) + 1;
    private const int Slots = 2 * Rings + 2; // corners along each side of what can be seen
    private const float ShoreMargin = 70; // the water's faces reach that far beyond the shore
    private const float Nowhere = float.NaN; // instead of a height, where no grass can stand

    private static readonly (int X, int Z)[] NearestFirst =
    [
        .. from x in Enumerable.Range(-Rings, 2 * Rings + 1)
        from z in Enumerable.Range(-Rings, 2 * Rings + 1)
        let squared = x * x + z * z
        where squared <= Rings * Rings
        orderby squared
        select (x, z),
    ];

    private readonly PlainsMesh _plains = new(field, mouth);

    // The ground's height at the corners around the camera. A new corner takes the place of the one that is just as far
    // behind, so the glider's way only costs a few of them per frame.
    private readonly (int X, int Z, float Height)[] _corners = Enumerable
        .Repeat((int.MinValue, int.MinValue, Nowhere), Slots * Slots)
        .ToArray();

    private Camera _camera;

    /// <summary>Tells where it is seen from.</summary>
    /// <param name="camera">The viewpoint.</param>
    public void ShowTo(in Camera camera) => _camera = camera;

    /// <summary>Lays the patches that may be seen, as grass.vert expects them.</summary>
    /// <param name="patches">Room for <see cref="GrassDesign.Copies"/>. What isn't needed is cleared.</param>
    public void Write(Span<Matrix4x4> patches)
    {
        patches.Clear();
        var (sparse, dense) = (0, GrassDesign.SparseCopies);
        var eye = new Vector2(_camera.Position.X, _camera.Position.Z);
        var way = new Vector2(_camera.Target.X, _camera.Target.Z) - eye;
        var ahead = way.LengthSquared() > 1e-6f ? Vector2.Normalize(way) : Vector2.UnitY;
        var middle = (eye - PlainsMesh.Origin) / Size;
        var (column, row) = ((int)MathF.Floor(middle.X), (int)MathF.Floor(middle.Y));
        foreach (var (x, z) in NearestFirst)
        {
            var low = PlainsMesh.Origin + new Vector2(column + x, row + z) * Size;
            var from = low + new Vector2(Size / 2) - eye;
            var (along, beside) = (
                Vector2.Dot(from, ahead),
                MathF.Abs(from.X * ahead.Y - from.Y * ahead.X)
            );
            if (along < -Spare || beside > Spare + WidestView * MathF.Max(0, along))
            {
                continue;
            }

            if (!TryLay(column + x, row + z, low, out var patch))
            {
                continue;
            }

            patches[sparse++] = patch;
            if (from.Length() < GrassDesign.DenseReach + Size && dense < GrassDesign.Copies)
            {
                patches[dense++] = patch;
            }

            if (sparse == GrassDesign.SparseCopies)
            {
                return; // only the farthest ones are missing
            }
        }
    }

    private bool TryLay(int x, int z, Vector2 low, out Matrix4x4 patch)
    {
        var heights = new Vector4(
            HeightAt(x, z),
            HeightAt(x + 1, z),
            HeightAt(x, z + 1),
            HeightAt(x + 1, z + 1)
        );
        var lowest = MathF.Min(MathF.Min(heights.X, heights.Y), MathF.Min(heights.Z, heights.W));
        var isHole =
            low.X + Size > mouth.Low.X
            && low.X < mouth.High.X
            && low.Y + Size > mouth.Low.Y
            && low.Y < mouth.High.Y;
        // the lowest is also not a number if any of them isn't
        if (isHole || float.IsNaN(lowest))
        {
            patch = default;
            return false;
        }

        patch = new Matrix4x4
        {
            M11 = low.X,
            M12 = low.Y,
            M13 = Size,
            M44 = 1,
        };
        (patch.M21, patch.M22, patch.M23, patch.M24) = (heights.X, heights.Y, heights.Z, heights.W);
        return true;
    }

    private float HeightAt(int x, int z)
    {
        ref var corner = ref _corners[Wrap(x) * Slots + Wrap(z)];
        if (corner.X != x || corner.Z != z)
        {
            var place = PlainsMesh.Origin + new Vector2(x, z) * Size;
            var height = field.HeightAt(place);
            // hollows below banked bends are as deep, but dry
            var isWet =
                height <= StormglassReach.LakeLevel && ReachField.IsLake(place, ShoreMargin);
            // on coarser faces, it would float or be buried
            var canStand = !isWet && _plains.IsFinestAt(place);
            corner = (x, z, canStand ? height : Nowhere);
        }

        return corner.Height;

        static int Wrap(int value) => (value % Slots + Slots) % Slots;
    }
}
