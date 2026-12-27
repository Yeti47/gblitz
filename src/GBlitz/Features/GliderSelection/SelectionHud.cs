using System.Numerics;
using GBlitz.CrossCutting.Rendering.Hud;
using GBlitz.Features.Factions;
using GBlitz.Features.Gliders;
using GBlitz.Simulation.Gliders;

namespace GBlitz.Features.GliderSelection;

/// <summary>The glider's name, its faction, and its stats.</summary>
/// <param name="canvas">Where it is drawn.</param>
internal sealed class SelectionHud(HudCanvas canvas)
{
    /// <summary>Width of the part that covers the right side of the picture.</summary>
    public const float PanelWidth = 700;

    private const float Margin = 56;
    private const float Padding = 44;
    private const float PanelHeight = 816; // ends where the text on the left does
    private const float HexagonY = 178; // from the top of the panel, like the list
    private const float HexagonRadius = 112;
    private const float ListTop = 388;
    private const float RowHeight = 58;
    private const float BarHeight = 12;
    private const int StatCount = 6;
    private const float LimitTolerance = 0.001f; // for rounding errors
    private const float CrestHeight = 132;

    private static readonly Vector4 White = new(0.96f, 0.98f, 1, 1);
    private static readonly Vector4 Muted = new(0.72f, 0.80f, 0.88f, 1);
    private static readonly Vector4 Amber = new(1, 0.62f, 0.15f, 1);
    private static readonly Vector4 Red = new(1, 0.30f, 0.24f, 1);
    private static readonly Vector4 Ink = new(0.02f, 0.04f, 0.07f, 0.9f);
    private static readonly Vector4 Shade = new(0.02f, 0.04f, 0.07f, 0.72f);
    private static readonly Vector4 Edge = new(0.60f, 0.85f, 1, 0.42f);
    private static readonly Vector4 Slot = new(1, 1, 1, 0.65f);
    private static readonly Vector4 EmptySlot = new(0.02f, 0.04f, 0.07f, 0.3f);
    private static readonly Vector4 Groove = new(1, 1, 1, 0.13f);
    private static readonly Vector4 Grid = new(1, 1, 1, 0.22f);

    // in the order of GliderStat
    private static readonly string[] Names =
    [
        "DURABILITY",
        "MAX SPEED",
        "TURBO",
        "AERODYNAMICS",
        "ACCELERATION",
        "GRIP",
    ];
    private static readonly string[] Effects =
    [
        "HOW MUCH DAMAGE YOU CAN TAKE",
        "HOW FAST YOU CAN GET",
        "STRONGER BOOSTS FOR LESS HEALTH",
        "CONTROL IN THE AIR",
        "HOW QUICKLY YOU GAIN SPEED",
        "CONTROL ON THE GROUND",
    ];

    // the panel and the arrows are next to the glider, which is always halfway up
    private float PanelBottom => (canvas.Height + HudCanvas.MinHeight) / 2 - Margin;

    private float PanelTop => PanelBottom - PanelHeight;

    // written out once, because a frame must not allocate
    private readonly Dictionary<string, string> _upper = [];

    /// <summary>Puts everything on the canvas.</summary>
    /// <param name="selection">What is selected.</param>
    /// <param name="refusal">1 when a change has just been refused, fading to 0.</param>
    /// <param name="width">Width of the frame in pixels.</param>
    /// <param name="height">Height of the frame in pixels.</param>
    /// <param name="opacity">Fades everything in, from 0 to 1.</param>
    public void Draw(
        GliderSelection selection,
        float refusal,
        uint width,
        uint height,
        float opacity = 1
    )
    {
        canvas.Clear(width, height);
        canvas.Opacity = opacity;
        var accent = new Vector4(selection.Current.Design.Accent, 1);
        DrawTitle(selection, accent);
        DrawPanel(selection, accent, refusal);
    }

    private void DrawTitle(GliderSelection selection, Vector4 accent)
    {
        var design = selection.Current.Design;
        canvas.Text(
            selection.IsTuning ? "TUNE YOUR GLIDER" : "CHOOSE YOUR GLIDER",
            Margin,
            104,
            52,
            White
        );
        for (var i = 0; i < GliderRoster.FactionSize; i++)
        {
            var color =
                i == selection.Index ? accent
                : i < selection.Count ? Slot
                : EmptySlot; // still to come
            canvas.Bar(Margin + i * 74, 132, 60, 9, color);
        }

        DrawFaction(design.Faction);
        canvas.Text(Upper(design.Character), Margin, canvas.Height - 188, 36, accent);
        canvas.Text(Upper(design.Name), Margin - 4, canvas.Height - 102, 96, White);
        canvas.Text(Upper(design.Description), Margin, canvas.Height - Margin, 24, Muted);
        if (!selection.IsTuning)
        {
            var end = canvas.Width - PanelWidth - Margin;
            canvas.Text("<", Margin, canvas.Height / 2 + 20, 84, accent);
            canvas.Text(">", end, canvas.Height / 2 + 20, 84, accent, HudAlign.Right);
            DrawFactionArrow(-1, design.Faction);
            DrawFactionArrow(1, design.Faction);
        }
    }

    /// <summary>The faction's crest, name, and motto, in the upper right corner.</summary>
    private void DrawFaction(Faction faction)
    {
        var right = canvas.Width - Margin;
        var textRight = right - CrestHeight - 22; // the crest is about as wide as it is high
        var accent = new Vector4(faction.Accent, 1);
        canvas.Crest(
            faction.Crest.Name,
            new Vector2(right - CrestHeight / 2, Margin + CrestHeight / 2),
            CrestHeight,
            [Ink, new Vector4(faction.Crest.Shade, 1), accent]
        );
        canvas.Text(Upper(faction.Name), textRight, 118, 44, accent, HudAlign.Right);
        canvas.Text(Upper(faction.Motto), textRight, 156, 25, White, HudAlign.Right);
    }

    /// <summary>A hint next to the crest that up and down lead to another faction.</summary>
    /// <param name="direction">-1 for up, 1 for down.</param>
    /// <param name="faction">The current faction.</param>
    private void DrawFactionArrow(int direction, Faction faction)
    {
        const float halfWidth = 13;
        const float height = 13;
        var color = new Vector4(faction.Accent, 1);
        var tip = new Vector2(
            canvas.Width - Margin / 2,
            Margin + CrestHeight / 2 + direction * CrestHeight * 0.3f
        );
        foreach (var side in (ReadOnlySpan<float>)[-1, 1])
        {
            var end = tip + new Vector2(side * halfWidth, -direction * height);
            canvas.Line(tip, end, 10, Ink);
            canvas.Line(tip, end, 5, color);
        }
    }

    private void DrawPanel(GliderSelection selection, Vector4 accent, float refusal)
    {
        var left = canvas.Width - PanelWidth;
        var right = canvas.Width - Margin;
        canvas.Panel(
            left,
            PanelTop,
            right - left,
            PanelBottom - PanelTop,
            Shade,
            Edge,
            accent,
            isUpright: true
        );

        var stats = selection.Current.Stats;
        var original = selection.Current.Design.Stats;
        DrawHexagon(new Vector2((left + right) / 2, PanelTop + HexagonY), stats, original, accent);
        for (var i = 0; i < StatCount; i++)
        {
            DrawStat(selection, (GliderStat)i, left + Padding, right - Padding, accent, refusal);
        }

        if (selection.IsTuning)
        {
            var isRefused = refusal > 0;
            var isAtLimit =
                MathF.Abs(stats[selection.Stat] - original[selection.Stat])
                > GliderStats.MaxTuning - LimitTolerance;
            canvas.Text(
                !isRefused ? Effects[(int)selection.Stat]
                    : isAtLimit ? "NO STAT CAN CHANGE BY MORE THAN 2"
                    : "NOTHING LEFT TO TRADE FOR THIS",
                left + Padding,
                PanelBottom - 26,
                25,
                isRefused ? Red : Muted
            );
        }
        else
        {
            const float lineHeight = 29;
            var lore = selection.Current.Design.Faction.Lore;
            for (var i = 0; i < lore.Count; i++)
            {
                canvas.Text(
                    lore[i],
                    left + Padding,
                    PanelBottom - 22 - (lore.Count - 1 - i) * lineHeight,
                    23,
                    Muted
                );
            }
        }
    }

    /// <summary>The stats as a shape, arranged like in docs/stats.md: opposites face each other.</summary>
    private void DrawHexagon(
        Vector2 center,
        in GliderStats stats,
        in GliderStats original,
        Vector4 accent
    )
    {
        for (var i = 0; i < StatCount; i++)
        {
            var (stat, next) = ((GliderStat)i, (GliderStat)((i + 1) % StatCount));
            var (a, b) = (Corner(i), Corner(i + 1));
            canvas.Line(center, center + a, 2, Grid);
            canvas.Line(center + a, center + b, 2.5f, Grid);
            canvas.Line(center + a / 2, center + b / 2, 2, Grid);

            var (from, to) = (Reach(a, stats[stat]), Reach(b, stats[next]));
            canvas.Quad(center, from, to, to, accent with { W = 0.38f });
            if (stats != original)
            {
                canvas.Line(Reach(a, original[stat]), Reach(b, original[next]), 2.5f, Muted);
            }

            canvas.Line(from, to, 5, accent);
            var label = center + a * 1.13f;
            canvas.Text(
                Names[i],
                label.X,
                label.Y
                    + (
                        MathF.Abs(a.Y) < 1 ? 7
                        : a.Y < 0 ? 0
                        : 18
                    ),
                21,
                Muted,
                a.X < 0 ? HudAlign.Right : HudAlign.Left
            );
        }

        Vector2 Reach(Vector2 corner, float value) => center + corner * (value / GliderStats.Max);

        // durability is at the upper left, the others follow clockwise
        static Vector2 Corner(int index)
        {
            var (sin, cos) = MathF.SinCos((index - 2) * MathF.Tau / StatCount);
            return new Vector2(cos, sin) * HexagonRadius;
        }
    }

    private void DrawStat(
        GliderSelection selection,
        GliderStat stat,
        float left,
        float right,
        Vector4 accent,
        float refusal
    )
    {
        var value = selection.Current.Stats[stat];
        var original = selection.Current.Design.Stats[stat];
        var isSelected = selection.IsTuning && selection.Stat == stat;
        var baseline = PanelTop + ListTop + (int)stat * RowHeight;
        if (isSelected)
        {
            canvas.Quad(
                new Vector2(left - 20, baseline - 31),
                new Vector2(right + 20, baseline - 31),
                new Vector2(left - 20, baseline + 26),
                new Vector2(right + 20, baseline + 26),
                Vector4.Lerp(accent with { W = 0.2f }, Red with { W = 0.45f }, refusal)
            );
        }

        canvas.Text(Names[(int)stat], left, baseline, 28, isSelected ? White : Muted);
        var change = value - original;
        Span<char> text = stackalloc char[16];
        text.TryWrite($"{value:0.##}", out var length);
        canvas.Text(text[..length], right, baseline, 32, White, HudAlign.Right);
        if (change != 0)
        {
            text.TryWrite($"{change:+0.##;-0.##}", out length);
            canvas.Text(
                text[..length],
                right - 104,
                baseline,
                26,
                change > 0 ? accent : Amber,
                HudAlign.Right
            );
        }

        var width = right - left;
        var top = baseline + 9;
        DrawPoints(GliderStats.Max, Groove);
        if (change > 0)
        {
            DrawPoints(value, White);
        }
        else if (change < 0)
        {
            DrawPoints(original, Amber with { W = 0.55f });
        }

        DrawPoints(MathF.Min(value, original), accent);

        // one segment for each point
        void DrawPoints(float points, Vector4 color) =>
            canvas.Segments(
                left,
                top,
                width,
                BarHeight,
                (int)GliderStats.Max,
                points / GliderStats.Max,
                color
            );
    }

    private string Upper(string text)
    {
        if (!_upper.TryGetValue(text, out var upper))
        {
            upper = text.ToUpperInvariant();
            _upper.Add(text, upper);
        }

        return upper;
    }
}
