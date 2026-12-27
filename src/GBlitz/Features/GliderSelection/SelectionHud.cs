using System.Numerics;
using GBlitz.CrossCutting.Rendering.Hud;
using GBlitz.Features.Factions;
using GBlitz.Simulation.Gliders;

namespace GBlitz.Features.GliderSelection;

/// <summary>The glider's name, its stats, and what the buttons do.</summary>
/// <param name="canvas">Where it is drawn.</param>
internal sealed class SelectionHud(HudCanvas canvas)
{
    /// <summary>Width of the part that covers the right side of the picture.</summary>
    public const float PanelWidth = 700;

    private const float Margin = 56;
    private const float Padding = 44;
    private const float PanelHeight = 912;
    private const float HexagonY = 206; // from the top of the panel, like the list
    private const float HexagonRadius = 128;
    private const float ListTop = 452;
    private const float RowHeight = 66;
    private const float BarHeight = 12;
    private const int StatCount = 6;
    private const float CrestSize = 46; // half of its width

    private static readonly Vector4 White = new(0.96f, 0.98f, 1, 1);
    private static readonly Vector4 Muted = new(0.72f, 0.80f, 0.88f, 1);
    private static readonly Vector4 Amber = new(1, 0.62f, 0.15f, 1);
    private static readonly Vector4 Red = new(1, 0.30f, 0.24f, 1);
    private static readonly Vector4 Ink = new(0.02f, 0.04f, 0.07f, 0.9f);
    private static readonly Vector4 Shade = new(0.02f, 0.04f, 0.07f, 0.72f);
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
    private float PanelTop => (canvas.Height - HudCanvas.MinHeight) / 2 + Margin;

    private float PanelBottom => PanelTop + PanelHeight;

    // written out once, because a frame must not allocate
    private readonly Dictionary<string, string> _upper = [];

    /// <summary>Puts everything on the canvas.</summary>
    /// <param name="selection">What is selected.</param>
    /// <param name="refusal">1 when a change has just been refused, fading to 0.</param>
    /// <param name="width">Width of the frame in pixels.</param>
    /// <param name="height">Height of the frame in pixels.</param>
    /// <param name="hasGamepad">Explain the gamepad's controls instead of the keyboard's.</param>
    public void Draw(
        GliderSelection selection,
        float refusal,
        uint width,
        uint height,
        bool hasGamepad
    )
    {
        canvas.Clear(width, height);
        var accent = new Vector4(selection.Current.Design.Accent, 1);
        DrawTitle(selection, accent);
        DrawPanel(selection, accent, refusal);
        DrawHints(selection.IsTuning, hasGamepad);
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
        for (var i = 0; i < selection.Setups.Count; i++)
        {
            canvas.Bar(Margin + i * 74, 132, 60, 9, i == selection.Index ? accent : Groove);
        }

        DrawFaction(design.Faction);
        canvas.Text(Upper(design.Character), Margin, canvas.Height - 248, 36, accent);
        canvas.Text(Upper(design.Name), Margin - 4, canvas.Height - 162, 96, White);
        canvas.Text(Upper(design.Description), Margin, canvas.Height - 116, 24, Muted);
        if (!selection.IsTuning)
        {
            var end = canvas.Width - PanelWidth - Margin;
            canvas.Text("<", Margin, canvas.Height / 2 + 20, 84, accent);
            canvas.Text(">", end, canvas.Height / 2 + 20, 84, accent, HudAlign.Right);
        }
    }

    /// <summary>The faction's crest, name, and motto.</summary>
    private void DrawFaction(Faction faction)
    {
        const float textLeft = Margin + 2 * CrestSize + 26;
        var accent = new Vector4(faction.Accent, 1);
        DrawCrest(faction.Crest, new Vector2(Margin + CrestSize, 218), Ink, 0.07f);
        DrawCrest(faction.Crest, new Vector2(Margin + CrestSize, 218), accent, 0);
        canvas.Text(Upper(faction.Name), textLeft, 212, 44, accent);
        canvas.Text(Upper(faction.Motto), textLeft, 250, 25, White);
    }

    private void DrawCrest(Crest crest, Vector2 center, Vector4 color, float border)
    {
        for (var i = 0; i < crest.Strokes.Count; i++)
        {
            var stroke = crest.Strokes[i];
            for (var j = 0; j < stroke.Points.Count - 1; j++)
            {
                var (left, right) = stroke.EdgesAt(j, border);
                var (nextLeft, nextRight) = stroke.EdgesAt(j + 1, border);
                var (a, b) = (center + left * CrestSize, center + right * CrestSize);
                var (c, d) = (center + nextLeft * CrestSize, center + nextRight * CrestSize);
                canvas.Quad(a, b, c, d, color);
                // the lines are only there for their smooth edges
                canvas.Line(a, c, 2, color);
                canvas.Line(b, d, 2, color);
            }
        }
    }

    private void DrawPanel(GliderSelection selection, Vector4 accent, float refusal)
    {
        var left = canvas.Width - PanelWidth;
        var right = canvas.Width - Margin;
        canvas.Quad(
            new Vector2(left, PanelTop),
            new Vector2(right, PanelTop),
            new Vector2(left, PanelBottom),
            new Vector2(right, PanelBottom),
            Shade
        );
        canvas.Line(new Vector2(left, PanelTop), new Vector2(right, PanelTop), 5, accent);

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
            canvas.Text(
                isRefused ? "NO STAT CAN CHANGE BY MORE THAN 2" : Effects[(int)selection.Stat],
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
                new Vector2(left - 20, baseline - 33),
                new Vector2(right + 20, baseline - 33),
                new Vector2(left - 20, baseline + 28),
                new Vector2(right + 20, baseline + 28),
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
        var scale = width / GliderStats.Max;
        canvas.Bar(left, top, width, BarHeight, Groove);
        canvas.Bar(left, top, value * scale, BarHeight, accent);
        if (change != 0)
        {
            var from = MathF.Min(value, original);
            canvas.Bar(
                left + from * scale,
                top,
                MathF.Abs(change) * scale,
                BarHeight,
                change > 0 ? White : Amber with { W = 0.55f }
            );
        }
    }

    private void DrawHints(bool isTuning, bool hasGamepad)
    {
        var text = (isTuning, hasGamepad) switch
        {
            (false, false) => "LEFT, RIGHT: CHOOSE     ENTER: NEXT     ESC: QUIT",
            (false, true) => "LEFT, RIGHT: CHOOSE     A: NEXT",
            (true, false) =>
                "UP, DOWN: STAT     LEFT, RIGHT: CHANGE     R: RESET     ESC: BACK     ENTER: RACE",
            (true, true) =>
                "UP, DOWN: STAT     LEFT, RIGHT: CHANGE     Y: RESET     B: BACK     A: RACE",
        };
        canvas.Text(text, Margin, canvas.Height - 46, 28, White);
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
