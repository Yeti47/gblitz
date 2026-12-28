using System.Numerics;
using GBlitz.CrossCutting.Models;

namespace GBlitz.Features.Race;

/// <summary>
/// Ice crystals or ash in the air. They stand still, so the faster the glider, the faster they rush past. There are only as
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

    private readonly Vector3[] _places = new Vector3[Count];

    /// <summary>Scatters the particles.</summary>
    public AirParticles()
    {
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
    /// <param name="transforms">Room for all of them.</param>
    public void Write(Vector3 camera, Vector3 travel, float speed, Span<Matrix4x4> transforms)
    {
        var strength = Math.Clamp((speed - MinSpeed) / (FullSpeed - MinSpeed), 0, 1);
        if (strength == 0)
        {
            transforms[..Count].Clear(); // scaled to nothing
            return;
        }

        var corner = camera + travel * Lead - Area / 2;
        for (var i = 0; i < Count; i++)
        {
            var offset = _places[i] - corner;
            var place = corner + offset - Floor(offset / Area) * Area;
            var isVisible = Vector3.DistanceSquared(place, camera) > MinDistance * MinDistance;
            transforms[i] = isVisible
                ? LightShapes.PlaceStreak(place, travel, speed * LengthPerSpeed, Width * strength)
                : default;
        }
    }

    private static Vector3 Floor(Vector3 value) =>
        new(MathF.Floor(value.X), MathF.Floor(value.Y), MathF.Floor(value.Z));
}
