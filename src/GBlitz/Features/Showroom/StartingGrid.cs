using System.Numerics;

namespace GBlitz.Features.Showroom;

/// <summary>Gliders lined up in rows, each hovering at its own pace.</summary>
internal sealed class StartingGrid
{
    private const int Columns = 5;
    private const float ColumnSpacing = 7;
    private const float RowSpacing = 10;
    private const float BobHeight = 0.04f;
    private const float BobSpeed = 1.6f;

    private readonly Vector3[] _slots;
    private readonly Matrix4x4[] _transforms;

    /// <summary>Lines up the gliders around the origin.</summary>
    /// <param name="count">Number of gliders.</param>
    public StartingGrid(int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);
        var rows = (count + Columns - 1) / Columns;
        var columns = Math.Min(count, Columns);
        _slots = new Vector3[count];
        _transforms = new Matrix4x4[count];
        for (var i = 0; i < count; i++)
        {
            var column = i % Columns - (columns - 1) / 2f;
            var row = (rows - 1) / 2f - i / Columns;
            _slots[i] = new Vector3(column * ColumnSpacing, 0, row * RowSpacing);
        }

        Radius = _slots.Max(slot => slot.Length());
        Update(0);
    }

    /// <summary>Distance from the origin to the outermost glider's centre.</summary>
    public float Radius { get; }

    /// <summary>One model-to-world matrix per glider.</summary>
    public ReadOnlySpan<Matrix4x4> Transforms => _transforms;

    /// <summary>Moves the gliders to where they are at a point in time.</summary>
    /// <param name="seconds">Time since the start.</param>
    public void Update(float seconds)
    {
        for (var i = 0; i < _slots.Length; i++)
        {
            var phase = seconds * BobSpeed + i * 1.7f; // any offset that doesn't repeat within a row
            var roll = Matrix4x4.CreateRotationZ(MathF.Sin(phase * 0.7f) * 0.012f);
            _transforms[i] =
                roll
                * Matrix4x4.CreateTranslation(
                    _slots[i] + Vector3.UnitY * (MathF.Sin(phase) * BobHeight)
                );
        }
    }
}
