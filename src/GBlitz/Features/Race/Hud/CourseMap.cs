using System.Numerics;
using GBlitz.CrossCutting.Rendering.Hud;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Race.Hud;

/// <summary>The track from above, with the glider on it. The start straight points upwards.</summary>
internal sealed class CourseMap
{
    private const float Spacing = 45; // metres between the points of the line
    private const float Size = 262; // of the longer side
    private const float Bottom = 330; // from the lower edge of the canvas, above the speed

    private readonly HudCanvas _canvas;
    private readonly Vector2[] _line;
    private readonly bool[] _isRoad; // without one, there is a gap to jump over
    private readonly Vector2 _right;
    private readonly Vector2 _forward;
    private readonly Vector2 _low;
    private readonly Vector2 _extent;
    private readonly float _scale;

    /// <summary>Measures the track.</summary>
    /// <param name="canvas">Where the map is drawn.</param>
    /// <param name="track">The track.</param>
    public CourseMap(HudCanvas canvas, Track track)
    {
        _canvas = canvas;
        var start = track.FrameAt(0);
        _right = Vector2.Normalize(Flat(start.Right));
        _forward = Vector2.Normalize(Flat(start.Forward));
        var frames = Enumerable
            .Range(0, (int)(track.Length / Spacing))
            .Select(i => track.FrameAt(i * Spacing))
            .ToArray();
        _line = [.. frames.Select(frame => Turn(frame.Position))];
        _isRoad = [.. frames.Select(frame => frame.HasSurface)];
        _low = _line.Aggregate(Vector2.Min);
        _extent = _line.Aggregate(Vector2.Max) - _low;
        _scale = Size / MathF.Max(_extent.X, _extent.Y);
    }

    /// <summary>Draws it.</summary>
    /// <param name="pose">The glider.</param>
    public void Draw(in GliderPose pose)
    {
        for (var layer = 0; layer < 2; layer++)
        {
            for (var i = 0; i < _line.Length; i++)
            {
                var next = (i + 1) % _line.Length;
                if (!_isRoad[i] || !_isRoad[next])
                {
                    continue;
                }

                var (from, to) = (Place(_line[i]), Place(_line[next]));
                if (layer == 0)
                {
                    // a little longer, to cover the corners
                    var more = Vector2.Normalize(to - from) * 2;
                    _canvas.Line(from - more, to + more, 13, RaceColors.Panel with { W = 0.8f });
                }
                else
                {
                    var more = Vector2.Normalize(to - from);
                    _canvas.Line(from - more, to + more, 5, RaceColors.White);
                }
            }
        }

        var start = Place(_line[0]);
        _canvas.Line(start - new Vector2(11, 0), start + new Vector2(11, 0), 5, RaceColors.Ice);
        DrawGlider(pose);
    }

    private void DrawGlider(in GliderPose pose)
    {
        var center = Place(Turn(pose.Position));
        var heading = Turn(pose.Forward);
        heading = heading == Vector2.Zero ? -Vector2.UnitY : Vector2.Normalize(heading);
        var side = new Vector2(-heading.Y, heading.X);
        Arrow(19, RaceColors.Panel with { W = 1 });
        Arrow(13, RaceColors.Amber);

        void Arrow(float size, Vector4 color)
        {
            var (tip, back) = (center + heading * size * 1.2f, center - heading * size * 0.9f);
            _canvas.Triangle(tip, back + side * size * 0.85f, back - side * size * 0.85f, color);
        }
    }

    private Vector2 Place(Vector2 point) =>
        new Vector2(
            _canvas.Width - RaceHud.Margin - _extent.X * _scale - 12,
            _canvas.Height - Bottom - _extent.Y * _scale
        )
        + (point - _low) * _scale;

    private Vector2 Turn(Vector3 point) =>
        new(Vector2.Dot(Flat(point), _right), -Vector2.Dot(Flat(point), _forward));

    private static Vector2 Flat(Vector3 point) => new(point.X, point.Z);
}
