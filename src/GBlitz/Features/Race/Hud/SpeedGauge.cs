using System.Numerics;
using GBlitz.CrossCutting.Rendering.Hud;

namespace GBlitz.Features.Race.Hud;

/// <summary>The speed in the lower right corner, as a number below an arc.</summary>
/// <param name="canvas">Where it is drawn.</param>
internal sealed class SpeedGauge(HudCanvas canvas)
{
    private const float KilometresPerHour = 3.6f;
    private const float FullScale = 800; // km/h; what the fastest gliders reach with their turbo
    private const int Segments = 24;
    private const int Pieces = 2; // of a segment, so that it follows the arc
    private const int Ticks = 32;

    // a quarter of an ellipse, from its left end to its highest point
    private const float ArcWidth = 450;
    private const float ArcHeight = 232;
    private const float Thickness = 30;
    private const int Steps = 256; // for measuring the arc

    private static readonly float[] Angles = MeasureArc();

    /// <summary>Draws it.</summary>
    /// <param name="speed">The speed in metres per second.</param>
    /// <param name="isTurbo">Whether the turbo is running.</param>
    public void Draw(float speed, bool isTurbo)
    {
        var kilometres = MathF.Max(0, speed) * KilometresPerHour;
        var center = new Vector2(canvas.Width - RaceHud.Margin, canvas.Height - RaceHud.Margin);
        var share = MathF.Min(1, kilometres / FullScale);
        DrawBack(center);
        for (var i = 0; i < Segments; i++)
        {
            var fill = Math.Clamp(share * Segments - i, 0, 1);
            var color = isTurbo
                ? RaceColors.Violet
                : Vector4.Lerp(RaceColors.Ice, RaceColors.White, (float)i / Segments);
            DrawSegment(center, i, Vector4.Lerp(RaceColors.Empty, color, fill));
        }

        for (var i = 0; i <= Ticks; i++)
        {
            var isLong = i % 4 == 0;
            var angle = AngleAt((float)i / Ticks);
            canvas.Line(
                Arc(center, angle, Thickness + 12),
                Arc(center, angle, Thickness + (isLong ? 28 : 20)),
                isLong ? 3 : 1.5f,
                isLong ? RaceColors.White : RaceColors.Edge
            );
        }

        Span<char> text = stackalloc char[8];
        text.TryWrite($"{kilometres:F0}", out var length);
        canvas.Text(
            text[..length],
            center.X - 112,
            center.Y - 22,
            124,
            isTurbo ? RaceColors.Violet : RaceColors.White,
            HudAlign.Right
        );
        canvas.Text("KM/H", center.X - 16, center.Y - 22, 32, RaceColors.Muted, HudAlign.Right);
    }

    private void DrawBack(Vector2 center)
    {
        const int steps = 18;
        for (var i = 0; i < steps; i++)
        {
            var (from, to) = (AngleAt((float)i / steps), AngleAt((float)(i + 1) / steps));
            var (a, b) = (Arc(center, from, -9), Arc(center, to, -9));
            canvas.Quad(a, b, a with { Y = center.Y }, b with { Y = center.Y }, RaceColors.Panel);
            canvas.Line(a, b, 2, RaceColors.Edge);
        }

        var start = Arc(center, 0, -9);
        var end = Arc(center, MathF.PI / 2, -9);
        canvas.Line(start, center, 2, RaceColors.Edge);
        canvas.Line(end, center, 2, RaceColors.Edge);
        canvas.Line(start, start + new Vector2(120, 0), 5, RaceColors.Ice);
    }

    private void DrawSegment(Vector2 center, int index, Vector4 color)
    {
        const float gap = 0.10f; // of a segment
        for (var i = 0; i < Pieces; i++)
        {
            var from = AngleAt((index + (1 - gap) * i / Pieces) / Segments);
            var to = AngleAt((index + (1 - gap) * (i + 1) / Pieces) / Segments);
            canvas.Quad(
                Arc(center, from, 0),
                Arc(center, to, 0),
                Arc(center, from, Thickness),
                Arc(center, to, Thickness),
                color,
                isSmooth: true
            );
        }
    }

    /// <summary>The angle at a share of the arc's length. Equal angles would be longer where the arc is flat.</summary>
    private static float AngleAt(float share)
    {
        var place = Math.Clamp(share, 0, 1) * Steps;
        var index = Math.Min((int)place, Steps - 1);
        return float.Lerp(Angles[index], Angles[index + 1], place - index);
    }

    private static float[] MeasureArc()
    {
        const int parts = 4096;
        const float part = MathF.PI / 2 / parts;
        var lengths = new float[parts + 1];
        for (var i = 0; i < parts; i++)
        {
            var from = Arc(Vector2.Zero, i * part, Thickness / 2);
            var to = Arc(Vector2.Zero, (i + 1) * part, Thickness / 2);
            lengths[i + 1] = lengths[i] + Vector2.Distance(from, to);
        }

        var angles = new float[Steps + 1];
        for (int i = 0, next = 0; i <= Steps; i++)
        {
            while (next < parts && lengths[next] < lengths[parts] * i / Steps)
            {
                next++;
            }

            angles[i] = next * part;
        }

        return angles;
    }

    private static Vector2 Arc(Vector2 center, float angle, float inset)
    {
        var (sin, cos) = MathF.SinCos(angle);
        return center - new Vector2(cos * (ArcWidth - inset), sin * (ArcHeight - inset));
    }
}
