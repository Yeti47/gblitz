using System.Numerics;
using GBlitz.CrossCutting.Rendering.Hud;
using GBlitz.Simulation.Gliders;
using GBlitz.Simulation.Races;

namespace GBlitz.Features.Race.Hud;

/// <summary>Health, boost pads, and turbo, in the lower left corner. Icons say what is what.</summary>
/// <param name="canvas">Where it is drawn.</param>
internal sealed class GliderStatus(HudCanvas canvas)
{
    private const float Width = 476;
    private const float Height = 156;
    private const float HealthHeight = 68;
    private const float IconX = 62;
    private const float BarX = 98;
    private const float HalfHealth = 0.5f;
    private const float BadgeRadius = 62;

    // Arrays instead of spans in the loops: in debug builds, creating a span of constants allocates every time.
    private static readonly float[] Sides = [-1, 1];
    private static readonly float[] ArrowHeights = [-4, 7];

    /// <summary>Draws everything.</summary>
    /// <param name="race">The race.</param>
    /// <param name="health">The glider's health.</param>
    public void Draw(TimeTrial race, HealthGauge health)
    {
        const float left = RaceHud.Margin;
        var top = canvas.Height - RaceHud.Margin - Height;
        DrawHealth(race.Glider.Hull, health, left, top);
        DrawPads(race.Glider, left, top + HealthHeight + 6);
        if (race.Laps > 1) // it would be unlocked after the first
        {
            DrawTurbo(race.Glider, new Vector2(left + Width + 34, top + Height / 2));
        }
    }

    private void DrawHealth(Hull hull, HealthGauge health, float left, float top)
    {
        const int segments = 14;
        var color =
            hull.IsRecharging ? RaceColors.Green
            : hull.IsCritical || hull.IsDestroyed ? RaceColors.Red
            : health.Health < HalfHealth ? RaceColors.Amber
            : RaceColors.Ice;
        canvas.Panel(left, top, Width, HealthHeight, RaceColors.Panel, RaceColors.Edge, color);
        DrawShield(new Vector2(left + IconX, top + HealthHeight / 2), color);
        var (x, y, width, height) = (left + BarX, top + 18, Width - BarX - 36, 32f);
        canvas.Segments(x, y, width, height, segments, 1, RaceColors.Empty);
        canvas.Segments(x, y, width, height, segments, health.Recent, RaceColors.White);
        canvas.Segments(x, y, width, height, segments, health.Health, color);
    }

    private void DrawPads(Glider glider, float left, float top)
    {
        const int segments = 10;
        const float height = Height - HealthHeight - 6;
        const float width = Width - BarX - 60;
        var isFull = glider.PadCharge >= 1;
        var isHovering = glider.IsHovering || (glider.IsAirborne && MathF.Abs(glider.Slide) > 0.2f);
        var jump = isFull ? RaceColors.Amber : RaceColors.Ice;
        var hover = isHovering ? RaceColors.White : RaceColors.Ice;
        canvas.Panel(
            left - 16,
            top,
            Width - 8,
            height,
            RaceColors.Panel,
            RaceColors.Edge,
            RaceColors.Edge
        );
        DrawJump(new Vector2(left + IconX - 14, top + 24), jump);
        canvas.Segments(left + BarX - 14, top + 17, width, 14, segments, 1, RaceColors.Empty);
        canvas.Segments(left + BarX - 14, top + 17, width, 14, segments, glider.PadCharge, jump);
        DrawHover(new Vector2(left + IconX - 22, top + 56), hover);
        canvas.Segments(left + BarX - 22, top + 50, width, 14, segments, 1, RaceColors.Empty);
        canvas.Segments(left + BarX - 22, top + 50, width, 14, segments, glider.HoverEnergy, hover);
    }

    /// <summary>A hexagon with a lightning bolt: hollow while it is locked, and filled while it is running.</summary>
    private void DrawTurbo(Glider glider, Vector2 center)
    {
        var turbo = glider.Turbo;
        var color =
            !turbo.IsUnlocked ? RaceColors.Edge
            : turbo.IsActive || turbo.IsAffordable(glider.Hull) ? RaceColors.Violet
            : RaceColors.Red;
        FillHexagon(center, BadgeRadius, RaceColors.Panel);
        if (turbo.IsActive)
        {
            FillHexagon(center, BadgeRadius - 9, RaceColors.Violet);
        }

        for (var i = 0; i < 6; i++)
        {
            canvas.Line(Corner(i, BadgeRadius), Corner(i + 1, BadgeRadius), 2, RaceColors.Edge);
            canvas.Line(Corner(i, BadgeRadius - 9), Corner(i + 1, BadgeRadius - 9), 5, color);
        }

        // opaque, because its two halves overlap
        var bolt =
            !turbo.IsUnlocked ? RaceColors.Locked
            : color == RaceColors.Red ? RaceColors.Red
            : RaceColors.White;
        foreach (var side in Sides)
        {
            canvas.Triangle(
                center + new Vector2(-12, 36) * side,
                center + new Vector2(20, -6) * side,
                center + new Vector2(-5, -6) * side,
                bolt
            );
        }

        Vector2 Corner(int index, float radius)
        {
            var (sin, cos) = MathF.SinCos(index * MathF.Tau / 6);
            return center + new Vector2(cos, sin) * radius;
        }
    }

    private void FillHexagon(Vector2 center, float radius, Vector4 color)
    {
        var (x, y) = (radius / 2, radius * 0.866f);
        canvas.Quad(
            center + new Vector2(-x, -y),
            center + new Vector2(x, -y),
            center + new Vector2(-radius, 0),
            center + new Vector2(radius, 0),
            color
        );
        canvas.Quad(
            center + new Vector2(-radius, 0),
            center + new Vector2(radius, 0),
            center + new Vector2(-x, y),
            center + new Vector2(x, y),
            color
        );
    }

    private void DrawShield(Vector2 center, Vector4 color)
    {
        ReadOnlySpan<Vector2> half = [new(0, -20), new(17, -14), new(16, 4), new(0, 21)];
        foreach (var side in Sides)
        {
            var flip = new Vector2(side, 1);
            for (var i = 0; i < half.Length - 1; i++)
            {
                canvas.Line(center + half[i] * flip, center + half[i + 1] * flip, 3.5f, color);
                canvas.Triangle(
                    center,
                    center + half[i] * flip * 0.62f,
                    center + half[i + 1] * flip * 0.62f,
                    color
                );
            }
        }
    }

    /// <summary>Two arrows that point upwards.</summary>
    private void DrawJump(Vector2 center, Vector4 color)
    {
        foreach (var y in ArrowHeights)
        {
            var tip = center + new Vector2(0, y - 8);
            canvas.Line(tip + new Vector2(-13, 10), tip, 4.5f, color);
            canvas.Line(tip, tip + new Vector2(13, 10), 4.5f, color);
        }
    }

    /// <summary>A pad with air below it.</summary>
    private void DrawHover(Vector2 center, Vector4 color)
    {
        canvas.Line(center + new Vector2(-17, -7), center + new Vector2(17, -7), 5, color);
        canvas.Line(center + new Vector2(-11, 1), center + new Vector2(11, 1), 3, color);
        canvas.Line(center + new Vector2(-6, 8), center + new Vector2(6, 8), 3, color);
    }
}
