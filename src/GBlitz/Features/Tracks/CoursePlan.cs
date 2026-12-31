using System.Numerics;
using GBlitz.CrossCutting.Rendering.Hud;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks;

/// <summary>A track from above, as a line. The start straight points upwards.</summary>
internal sealed class CoursePlan
{
    private const float Spacing = 45; // metres between the points of the line

    private readonly Vector2[] _line;
    private readonly Vector2[][] _shortcuts;
    private readonly bool[] _isRoad; // without one, there is a gap to jump over
    private readonly Vector2 _right;
    private readonly Vector2 _forward;
    private readonly Vector2 _low;
    private readonly float _scale;

    /// <summary>Measures the track.</summary>
    /// <param name="track">The track.</param>
    /// <param name="size">Length of the longer side in HUD units.</param>
    public CoursePlan(Track track, float size)
    {
        var start = track.FrameAt(0);
        _right = Vector2.Normalize(Flat(start.Right));
        _forward = Vector2.Normalize(Flat(start.Forward));
        var frames = Enumerable
            .Range(0, (int)(track.Length / Spacing))
            .Select(i => track.FrameAt(i * Spacing))
            .ToArray();
        _line = [.. frames.Select(frame => Direction(frame.Position))];
        _isRoad = [.. frames.Select(frame => frame.HasSurface)];
        _shortcuts =
        [
            .. track.Layout.Shortcuts.Select(
                (shortcut, i) => PointsAlong(track, shortcut, road: i + 1)
            ),
        ];
        _low = _line.Aggregate(Vector2.Min);
        var extent = _line.Aggregate(Vector2.Max) - _low;
        _scale = size / MathF.Max(extent.X, extent.Y);
        Size = extent * _scale;
    }

    /// <summary>Width and height in HUD units.</summary>
    public Vector2 Size { get; }

    /// <summary>Draws the line, and a mark at the start.</summary>
    /// <param name="canvas">Where to.</param>
    /// <param name="corner">The upper left corner.</param>
    /// <param name="line">Colour of the track.</param>
    /// <param name="outline">Colour around it.</param>
    /// <param name="mark">Colour of the start.</param>
    public void Draw(HudCanvas canvas, Vector2 corner, Vector4 line, Vector4 outline, Vector4 mark)
    {
        for (var layer = 0; layer < 2; layer++)
        {
            foreach (var shortcut in _shortcuts)
            {
                for (var i = 0; i < shortcut.Length - 1; i++)
                {
                    var (from, to) = (At(corner, shortcut[i]), At(corner, shortcut[i + 1]));
                    canvas.Line(from, to, layer == 0 ? 11 : 3, layer == 0 ? outline : line);
                }
            }

            for (var i = 0; i < _line.Length; i++)
            {
                var next = (i + 1) % _line.Length;
                var (from, to) = (At(corner, _line[i]), At(corner, _line[next]));
                // where the track goes straight down, there is no line to see from above
                if (!_isRoad[i] || !_isRoad[next] || Vector2.DistanceSquared(from, to) < 0.01f)
                {
                    continue;
                }

                if (layer == 0)
                {
                    // a little longer, to cover the corners
                    var more = Vector2.Normalize(to - from) * 2;
                    canvas.Line(from - more, to + more, 13, outline);
                }
                else
                {
                    var more = Vector2.Normalize(to - from);
                    canvas.Line(from - more, to + more, 5, line);
                }
            }
        }

        var start = At(corner, _line[0]);
        canvas.Line(start - new Vector2(11, 0), start + new Vector2(11, 0), 5, mark);
    }

    /// <summary>Where a place in the world is.</summary>
    /// <param name="corner">The plan's upper left corner.</param>
    /// <param name="place">The place.</param>
    /// <returns>The same place on the canvas.</returns>
    public Vector2 Place(Vector2 corner, Vector3 place) => At(corner, Direction(place));

    /// <summary>Turns a direction in the world.</summary>
    /// <param name="direction">The direction.</param>
    /// <returns>The same direction on the canvas, as long as it is seen from above.</returns>
    public Vector2 Direction(Vector3 direction) =>
        new(Vector2.Dot(Flat(direction), _right), -Vector2.Dot(Flat(direction), _forward));

    private Vector2[] PointsAlong(Track track, Shortcut shortcut, int road)
    {
        var count = Math.Max(1, (int)(track.LengthOf(road) / Spacing));
        var step = (shortcut.End - shortcut.Start) / count;
        return
        [
            .. Enumerable
                .Range(0, count + 1)
                .Select(i => Direction(track.FrameAt(shortcut.Start + i * step, road).Position)),
        ];
    }

    private Vector2 At(Vector2 corner, Vector2 point) => corner + (point - _low) * _scale;

    private static Vector2 Flat(Vector3 point) => new(point.X, point.Z);
}
