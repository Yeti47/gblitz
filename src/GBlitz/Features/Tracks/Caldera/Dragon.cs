using System.Numerics;

namespace GBlitz.Features.Tracks.Caldera;

/// <summary>
/// The dragon of Ember Caldera. Its body follows its head along a path around the track, winding as it goes. It waits for
/// a slow player, and hurries after a fast one, so that they keep meeting.
/// </summary>
internal sealed class Dragon : ICreature
{
    /// <summary>Segments of its trunk without legs.</summary>
    public const int BodyCount = 40;

    /// <summary>Segments with a pair of legs.</summary>
    public const int LegsCount = 2;

    /// <summary>Copies of all pieces together: head, trunk, legs, and tail.</summary>
    public const int Count = 1 + BodyCount + LegsCount + 1;

    /// <summary>How far its body sways to either side of its path at most.</summary>
    public const float Sway = 9;

    private const float HeadScale = 3.2f;
    private const float NeckScale = 2.4f;
    private const float TailScale = 0.85f;
    private const float SegmentLength = 3.5f; // of a segment at full size: they overlap a little
    private const float FirstSegment = 15; // behind the head's middle
    private const int FrontLegs = 5; // the segments that have them
    private const int HindLegs = 29;
    private const float Lead = 130; // metres on the lap: it keeps ahead, where the player can see it
    private const float Slowest = 24; // m/s
    private const float Fastest = 270;
    private const float Eagerness = 0.8f; // how much faster per metre that it is late, per second
    private const float Response = 2; // per second, how quickly it takes up the player's pace

    private readonly FlightPath _path;
    private float _way;
    private float _target;
    private float _pace; // at which its appointments move along the path
    private float _time;

    /// <summary>Puts it where it belongs at the start.</summary>
    /// <param name="path">Its way around the track.</param>
    public Dragon(FlightPath path)
    {
        _path = path;
        _way = _target = path.WayFor(Lead);
    }

    /// <inheritdoc />
    public void Advance(float distance, float seconds, float clock)
    {
        if (seconds <= 0)
        {
            return;
        }

        _time += seconds;
        var target = _path.WayFor(distance + Lead);
        var moved = Nearest(target - _target) / seconds;
        _target = target;
        // a player put back after a fall moves all at once, which is no pace
        _pace = float.Lerp(
            _pace,
            Math.Clamp(moved, 0, Fastest),
            1 - MathF.Exp(-Response * seconds)
        );

        var speed = Math.Clamp(_pace + Nearest(target - _way) * Eagerness, Slowest, Fastest);
        _way = _path.Wrap(_way + speed * seconds);
    }

    /// <inheritdoc />
    public void Write(Span<Matrix4x4> transforms)
    {
        const int firstLegs = 1 + BodyCount;
        transforms[0] = Place(0, HeadScale);
        var (behind, body, legs) = (FirstSegment, 1, firstLegs);
        for (var i = 0; i < BodyCount + LegsCount; i++)
        {
            var share = (float)i / (BodyCount + LegsCount - 1);
            var scale = float.Lerp(NeckScale, TailScale, share * share);
            var place = Place(behind, scale);
            if (i is FrontLegs or HindLegs)
            {
                transforms[legs++] = place;
            }
            else
            {
                transforms[body++] = place;
            }

            behind += SegmentLength * scale;
        }

        transforms[Count - 1] = Place(behind + 1, TailScale * 1.1f);
    }

    /// <summary>The shortest way around the path, forwards or back.</summary>
    private float Nearest(float way)
    {
        way = _path.Wrap(way);
        return way > _path.Length / 2 ? way - _path.Length : way;
    }

    private Matrix4x4 Place(float behind, float scale)
    {
        var place = Spine(behind);
        var forward = Vector3.Normalize(Spine(behind - 2) - Spine(behind + 2));
        // upright, as far as that goes when it climbs steeply
        var up = MathF.Abs(forward.Y) > 0.97f ? Vector3.UnitX : Vector3.UnitY;
        return Matrix4x4.CreateScale(scale) * Matrix4x4.CreateWorld(place, -forward, up);
    }

    /// <summary>A place on its spine: on the path, with waves running down it that are small at the head.</summary>
    private Vector3 Spine(float behind)
    {
        var way = _way - behind;
        var place = _path.At(way);
        var ahead = _path.At(way + 3) - _path.At(way - 3);
        var right = Vector3.Normalize(Vector3.Cross(ahead, Vector3.UnitY));
        var size = Math.Clamp(behind / 45, 0.12f, 1);
        var phase = behind * 0.058f - _time * 2.4f;
        return place
            + right * (MathF.Sin(phase) * Sway * size)
            + Vector3.UnitY * (MathF.Sin(phase * 0.71f + 1.7f) * Sway * 0.6f * size);
    }
}
