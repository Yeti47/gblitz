using System.Numerics;
using GBlitz.CrossCutting.Rendering;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks;

/// <summary>The lamps on the poles beside a track, of which only the ones close by shine on anything.</summary>
internal sealed class TrackLamps
{
    /// <summary>How many shine at once.</summary>
    public const int Count = 12;

    private const float Height = 4;
    private const float Range = 52;
    private const float Behind = 90; // still visible in the back of the glider, and beside the camera
    private const float FadeDistance = 80; // at both ends, so that none of them turns on or off suddenly

    private readonly Track _track;
    private readonly Vector3[] _places;
    private readonly Vector3[] _colors; // black in gaps, where there are no poles, and outside of caves, if there are any

    /// <summary>Places the lamps.</summary>
    /// <param name="track">The track.</param>
    /// <param name="design">Their light, and where they shine.</param>
    public TrackLamps(Track track, TrackDesign design)
    {
        var color = design.LampLight;
        _track = track;
        var count = color == Vector3.Zero ? 0 : (int)(track.Length / TrackModel.PoleSpacing);
        _places = new Vector3[count];
        _colors = new Vector3[count];
        for (var i = 0; i < count; i++)
        {
            var frame = track.FrameAt(i * TrackModel.PoleSpacing);
            // alternating between both sides
            var lateral = (i % 2 == 0 ? 1 : -1) * frame.HalfWidth;
            // in a tube, they hang along its axis, where no glider gets
            _places[i] = frame.IsCurled
                ? frame.Position + frame.Up / frame.Curl
                : frame.Position + frame.Right * lateral + frame.Up * Height;
            var isLit =
                design.Caves.Count == 0
                || design.Caves.Any(cave =>
                    i * TrackModel.PoleSpacing > cave.Start && i * TrackModel.PoleSpacing < cave.End
                );
            _colors[i] = frame.HasSurface && isLit ? color : Vector3.Zero;
        }
    }

    /// <summary>Finds the lamps around a glider.</summary>
    /// <param name="distance">Where it is along the track.</param>
    /// <param name="lamps">Room for <see cref="Count"/> lamps.</param>
    /// <returns>How many there are.</returns>
    public int Select(float distance, Span<Lamp> lamps)
    {
        if (_places.Length < Count)
        {
            return 0;
        }

        const float spacing = TrackModel.PoleSpacing;
        var start = _track.Wrap(distance) - Behind;
        var first = (int)MathF.Ceiling(start / spacing);
        var reach = (Count - 1) * spacing;
        var isDark = true;
        for (var i = 0; i < Count; i++)
        {
            var ahead = (first + i) * spacing - start;
            var fade = Math.Clamp(MathF.Min(ahead, reach - ahead) / FadeDistance, 0, 1);
            var index = (first + i + _places.Length) % _places.Length;
            isDark &= _colors[index] == Vector3.Zero;
            lamps[i] = new Lamp(_places[index], Range, _colors[index] * fade);
        }

        return isDark ? 0 : Count;
    }
}
