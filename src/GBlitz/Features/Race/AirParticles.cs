using System.Numerics;
using GBlitz.CrossCutting.Models;

namespace GBlitz.Features.Race;

/// <summary>
/// Ice crystals, ash, or cherry blossoms in the air. Crystals and ash stand still, so the faster the glider, the faster they rush past. There are only as
/// many as needed around the camera: whatever leaves the area on one side comes back in on the other.
/// </summary>
internal sealed class AirParticles
{
    /// <summary>Number of particles.</summary>
    public const int Count = 280;

    private static readonly Vector3 Area = new(110, 34, 110);
    private const float Lead = 42; // most of the area is ahead of the camera
    private const float MinDistance = 3; // from the camera: closer ones would flash across the whole picture
    private const float MinSpeed = 25;
    private const float FullSpeed = 160;
    private const float Width = 0.035f;
    private const float LengthPerSpeed = 0.016f; // as long as they move within about a frame
    private const float PetalSize = 0.09f; // half its length
    private const float PetalStretch = 0.004f; // of its length per m/s: at full speed they blur into short strokes

    private static readonly Vector3 Breeze = new(1.6f, -1.1f, 0.7f); // m/s

    private readonly Vector3[] _places = new Vector3[Count];
    private readonly bool _arePetals;

    /// <summary>Scatters the particles.</summary>
    /// <param name="arePetals">They are petals, which drift and tumble, and are seen at any speed.</param>
    public AirParticles(bool arePetals)
    {
        _arePetals = arePetals;
        var random = new Random(5);
        for (var i = 0; i < Count; i++)
        {
            _places[i] =
                new Vector3(random.NextSingle(), random.NextSingle(), random.NextSingle()) * Area;
        }
    }

    /// <summary>Places the particles around the camera.</summary>
    /// <param name="camera">Where the camera is.</param>
    /// <param name="travel">Direction the glider moves in.</param>
    /// <param name="speed">Its speed in m/s.</param>
    /// <param name="time">Seconds that have passed, for what drifts.</param>
    /// <param name="transforms">Room for all of them.</param>
    public void Write(
        Vector3 camera,
        Vector3 travel,
        float speed,
        float time,
        Span<Matrix4x4> transforms
    )
    {
        var strength = _arePetals
            ? 1
            : Math.Clamp((speed - MinSpeed) / (FullSpeed - MinSpeed), 0, 1);
        if (strength == 0)
        {
            transforms[..Count].Clear(); // scaled to nothing
            return;
        }

        var corner = camera + travel * Lead - Area / 2;
        for (var i = 0; i < Count; i++)
        {
            var drift = _arePetals ? Breeze * time : Vector3.Zero;
            var offset = _places[i] + drift - corner;
            var place = corner + offset - Floor(offset / Area) * Area;
            var isVisible = Vector3.DistanceSquared(place, camera) > MinDistance * MinDistance;
            transforms[i] =
                !isVisible ? default
                : _arePetals ? Tumble(place, i, speed, time)
                : LightShapes.PlaceStreak(place, travel, speed * LengthPerSpeed, Width * strength);
        }
    }

    private static Matrix4x4 Tumble(Vector3 place, int petal, float speed, float time)
    {
        // every one turns in its own way
        var turn = Matrix4x4.CreateFromYawPitchRoll(
            petal * 2.4f + time * (0.7f + petal % 7 * 0.2f),
            petal * 1.3f + time * (1.1f + petal % 5 * 0.3f),
            petal * 0.7f
        );
        return Matrix4x4.CreateScale(PetalSize, PetalSize, PetalSize * (1 + speed * PetalStretch))
            * turn
            * Matrix4x4.CreateTranslation(place);
    }

    private static Vector3 Floor(Vector3 value) =>
        new(MathF.Floor(value.X), MathF.Floor(value.Y), MathF.Floor(value.Z));
}
