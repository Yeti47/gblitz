using System.Numerics;
using GBlitz.Features.Tracks.Rocks;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Peak;

/// <summary>The space that the ice has left inside the mountain, around the track that leads through it.</summary>
internal sealed class CaveShape
{
    /// <summary>Metres between two cross-sections.</summary>
    public const float Spacing = 3;

    /// <summary>Altitude of the cave's axis above the track.</summary>
    public const float AxisHeight = 4;

    private const float Width = 23.5f; // from the axis to the walls: room to lean over the edges, also where the track is banked
    private const float Roof = 19;
    private const float Floor = 12.5f;
    private const float Roughness = 3.4f; // at most this far inwards: the walls stay away from the rails

    private readonly Slice[] _slices;
    private readonly Vector2 _low = new(float.MaxValue);
    private readonly Vector2 _high = new(float.MinValue);

    /// <summary>Follows the track through the mountain.</summary>
    /// <param name="track">The track.</param>
    /// <param name="start">Where it goes in, in metres from the start line.</param>
    /// <param name="end">Where it comes out.</param>
    public CaveShape(Track track, float start, float end)
    {
        var count = (int)MathF.Ceiling((end - start) / Spacing) + 1;
        _slices = new Slice[count];
        for (var i = 0; i < count; i++)
        {
            var frame = track.FrameAt(start + (end - start) * i / (count - 1));
            // level across, even where the track is banked
            var right = Vector3.Normalize(Vector3.Cross(frame.Forward, Vector3.UnitY));
            _slices[i] = new Slice(
                frame.Position + Vector3.UnitY * AxisHeight,
                frame.Forward,
                right,
                i * Spacing
            );
            var flat = new Vector2(frame.Position.X, frame.Position.Z);
            (_low, _high) = (Vector2.Min(_low, flat), Vector2.Max(_high, flat));
        }

        (_low, _high) = (_low - new Vector2(Width), _high + new Vector2(Width));
    }

    /// <summary>Its cross-sections, from the entrance to the exit.</summary>
    public IReadOnlyList<Slice> Slices => _slices;

    /// <summary>From the axis to the wall.</summary>
    /// <param name="along">Metres from the entrance.</param>
    /// <param name="angle">Where to: 0 is right, a quarter turn is up.</param>
    /// <returns>The distance.</returns>
    public static float RadiusAt(float along, float angle)
    {
        var (sin, cos) = MathF.SinCos(angle);
        var height = sin > 0 ? Roof : Floor;
        var round = 1 / MathF.Sqrt(cos * cos / (Width * Width) + sin * sin / (height * height));
        var at = new Vector3(cos * 1.7f, sin * 1.7f, along / 24);
        // scoops that meltwater has left, with sharp edges between them
        var scoops = MathF.Abs(Noise.Layers(at, 3)) * 2.2f;
        return round + Roughness * (0.6f - MathF.Min(1.6f, 0.25f + scoops));
    }

    /// <summary>How much room there is around a place inside.</summary>
    /// <param name="place">The place.</param>
    /// <param name="room">Metres to the wall; negative a little way inside of it.</param>
    /// <returns>False if the place isn't in the cave.</returns>
    public bool TryGetRoom(Vector3 place, out float room)
    {
        const float wall = 14; // whatever is deeper in it is above or below the cave, rather than inside
        room = 0;
        if (place.X < _low.X || place.X > _high.X || place.Z < _low.Y || place.Z > _high.Y)
        {
            return false;
        }

        var (nearest, best) = (0, float.MaxValue);
        for (var i = 0; i < _slices.Length; i++)
        {
            var distance = Vector3.DistanceSquared(place, _slices[i].Axis);
            if (distance < best)
            {
                (nearest, best) = (i, distance);
            }
        }

        var slice = _slices[nearest];
        var offset = place - slice.Axis;
        if (MathF.Abs(Vector3.Dot(offset, slice.Forward)) > Spacing)
        {
            return false; // before the entrance, or behind the exit
        }

        var (across, up) = (Vector3.Dot(offset, slice.Right), offset.Y);
        room =
            RadiusAt(slice.Along, MathF.Atan2(up, across)) - MathF.Sqrt(across * across + up * up);
        return room > -wall;
    }

    /// <summary>A cross-section.</summary>
    /// <param name="Axis">Its middle.</param>
    /// <param name="Forward">Racing direction.</param>
    /// <param name="Right">Across.</param>
    /// <param name="Along">Metres from the entrance.</param>
    internal readonly record struct Slice(Vector3 Axis, Vector3 Forward, Vector3 Right, float Along)
    {
        /// <summary>A place on or near the wall.</summary>
        /// <param name="angle">0 is right, a quarter turn is up.</param>
        /// <param name="radius">From the axis.</param>
        public Vector3 At(float angle, float radius)
        {
            var (sin, cos) = MathF.SinCos(angle);
            return Axis + Right * (cos * radius) + Vector3.UnitY * (sin * radius);
        }
    }
}
