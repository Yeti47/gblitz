using System.Numerics;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Reach;

/// <summary>
/// Fills the electric fields with lightning, wherever <see cref="ElectricField"/> says they are at the race's time. The bolts
/// change their shape many times a second, but not their brightness: large areas that flash can be harmful.
/// </summary>
/// <param name="track">The track.</param>
internal sealed class Lightning(Track track) : ICreature
{
    private const float BoltSpacing = 0.8f; // metres, for the low ones; higher fields get fewer
    private const int MaxBolts = 5;
    private const int StrikeBolts = 2;
    private const float ShapesPerSecond = 14;
    private const float Stray = 0.32f; // metres
    private const float SkyHeight = 50; // higher than this, they come from there
    private const float FaintShare = 0.3f; // how thick the bolts get that give a field away before it comes on

    private float _clock;

    /// <summary>How many bolts a field has.</summary>
    /// <param name="field">The field.</param>
    /// <returns>The number.</returns>
    public static int BoltsOf(ElectricField field)
    {
        if (IsStrike(field))
        {
            return StrikeBolts;
        }

        var across = MathF.Min(field.Width, field.Top - field.Bottom);
        return Math.Clamp((int)MathF.Round(across / BoltSpacing), 2, MaxBolts);
    }

    /// <summary>Whether a field is lightning from the clouds.</summary>
    /// <param name="field">The field.</param>
    public static bool IsStrike(ElectricField field) => field.Top > SkyHeight;

    /// <inheritdoc />
    public void Advance(float distance, float seconds, float clock) => _clock = clock;

    /// <inheritdoc />
    public void Write(Span<Matrix4x4> transforms)
    {
        var shape = (uint)(MathF.Max(0, _clock) * ShapesPerSecond);
        var next = Write(transforms, 0, shape, strikes: false);
        Write(transforms, next, shape, strikes: true);
    }

    /// <summary>Places the bolts of one kind, because each kind has its own model.</summary>
    private int Write(Span<Matrix4x4> transforms, int next, uint shape, bool strikes)
    {
        foreach (var field in track.ElectricFields)
        {
            if (IsStrike(field) != strikes)
            {
                continue;
            }

            var bolts = BoltsOf(field);
            var threat = field.ThreatAt(_clock);
            var thickness = threat >= 1 ? 1 : threat * FaintShare;
            for (var i = 0; i < bolts; i++)
            {
                var (share, chance) = ((i + 0.5f) / bolts, Mix(shape, next));
                transforms[next] =
                    thickness == 0 ? default
                    : strikes ? PlaceStrike(field, share, thickness, chance)
                    : Place(field, share, thickness, chance);
                next++;
            }
        }

        return next;
    }

    private Matrix4x4 PlaceStrike(in ElectricField field, float share, float thickness, uint chance)
    {
        var frame = track.FrameAt(field.Distance);
        var foot = frame.At(field.LateralAt(_clock) + (share - 0.5f) * field.Width).Position;
        // turned around at random, the same bolt looks like another one
        var turn = Matrix4x4.CreateRotationY(chance % 8 * MathF.Tau / 8);
        var size = Matrix4x4.CreateScale(thickness, field.Top - field.Bottom, thickness);
        return size * turn * Matrix4x4.CreateTranslation(foot);
    }

    private Matrix4x4 Place(in ElectricField field, float share, float thickness, uint chance)
    {
        var frame = track.FrameAt(field.Distance);
        var lateral = field.LateralAt(_clock);
        var (width, bottom, height) = (field.Width, field.Bottom, field.Top - field.Bottom);
        var isUpright = height > width;
        var (from, to) = isUpright
            ? (Across(share, 0), Across(share, 1))
            : (Across(0, share), Across(1, share));
        var stray = Stray * thickness;
        // other sides of the same bolt, turned around at random, look like another one
        var (flipY, flipZ) = ((chance & 1) == 0 ? 1 : -1, (chance & 2) == 0 ? 1 : -1);
        var along = to - from;
        var direction = Vector3.Normalize(along);
        if ((chance & 4) != 0)
        {
            along = -along;
        }

        var up = frame.Forward;
        var beside = Vector3.Cross(direction, up);
        return new Matrix4x4(
            along.X,
            along.Y,
            along.Z,
            0,
            beside.X * stray * flipY,
            beside.Y * stray * flipY,
            beside.Z * stray * flipY,
            0,
            up.X * stray * flipZ,
            up.Y * stray * flipZ,
            up.Z * stray * flipZ,
            0,
            (from.X + to.X) / 2,
            (from.Y + to.Y) / 2,
            (from.Z + to.Z) / 2,
            1
        );

        Vector3 Across(float x, float y)
        {
            var place = frame.At(lateral + (x - 0.5f) * width);
            return place.Position + place.Up * (bottom + y * height);
        }
    }

    /// <summary>Numbers that look random, but are the same for the same moment.</summary>
    private static uint Mix(uint shape, int bolt)
    {
        var value = shape * 2654435761 ^ (uint)bolt * 2246822519;
        value ^= value >> 15;
        value *= 3266489917;
        return value ^ (value >> 16);
    }
}
