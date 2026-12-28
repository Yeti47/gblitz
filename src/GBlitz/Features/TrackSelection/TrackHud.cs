using System.Numerics;
using GBlitz.CrossCutting.Rendering.Hud;
using GBlitz.Features.Tracks;

namespace GBlitz.Features.TrackSelection;

/// <summary>The track's name, its faction, its map, and what it has to offer.</summary>
/// <param name="canvas">Where it is drawn.</param>
internal sealed class TrackHud(HudCanvas canvas)
{
    // the same layout as in the glider selection, which comes right before
    private const float Margin = 56;
    private const float PanelWidth = 700;
    private const float PanelHeight = 816;
    private const float Padding = 44;
    private const float CrestHeight = 132;
    private const float MapSize = 400;
    private const float MapHeight = 520; // the part of the panel above the numbers
    private const float RowHeight = 58;

    private static readonly Vector4 White = new(0.96f, 0.98f, 1, 1);
    private static readonly Vector4 Muted = new(0.72f, 0.80f, 0.88f, 1);
    private static readonly Vector4 Ink = new(0.02f, 0.04f, 0.07f, 0.9f);
    private static readonly Vector4 Shade = new(0.02f, 0.04f, 0.07f, 0.72f);
    private static readonly Vector4 Edge = new(0.60f, 0.85f, 1, 0.42f);
    private static readonly Vector4 Slot = new(1, 1, 1, 0.65f);
    private static readonly Vector4 Groove = new(1, 1, 1, 0.13f);
    private static readonly Vector4 Amber = new(1, 0.62f, 0.15f, 1);

    // written out once, because a frame must not allocate
    private readonly Dictionary<string, Sheet> _sheets = [];

    /// <summary>Puts everything on the canvas.</summary>
    /// <param name="index">Which track is selected.</param>
    /// <param name="track">The track.</param>
    /// <param name="place">Where on the track the camera is.</param>
    /// <param name="cover">How much of the picture is still hidden, from 0 to 1.</param>
    /// <param name="width">Width of the frame in pixels.</param>
    /// <param name="height">Height of the frame in pixels.</param>
    public void Draw(
        int index,
        LoadedTrack track,
        Vector3 place,
        float cover,
        uint width,
        uint height
    )
    {
        if (!_sheets.TryGetValue(track.Design.Name, out var sheet))
        {
            sheet = new Sheet(track);
            _sheets.Add(track.Design.Name, sheet);
        }

        canvas.Clear(width, height);
        canvas.Opacity = 1;
        if (cover > 0)
        {
            canvas.Quad(
                Vector2.Zero,
                new Vector2(canvas.Width, 0),
                new Vector2(0, canvas.Height),
                new Vector2(canvas.Width, canvas.Height),
                new Vector4(0, 0, 0, cover)
            );
        }

        var accent = new Vector4(track.Design.Faction.Accent, 1);
        DrawTitle(index, sheet, accent);
        DrawFaction(track.Design, sheet, accent);
        DrawPanel(sheet, place, accent);
    }

    private void DrawTitle(int index, Sheet sheet, Vector4 accent)
    {
        canvas.Text("CHOOSE YOUR TRACK", Margin, 104, 52, White);
        for (var i = 0; i < TrackRoster.All.Count; i++)
        {
            canvas.Bar(Margin + i * 74, 132, 60, 9, i == index ? accent : Slot);
        }

        canvas.Text(sheet.Name, Margin - 4, canvas.Height - 102, 96, White);
        canvas.Text(sheet.Description, Margin, canvas.Height - Margin, 26, White);
        var end = canvas.Width - PanelWidth - Margin;
        canvas.Text("<", Margin, canvas.Height / 2 + 20, 84, accent);
        canvas.Text(">", end, canvas.Height / 2 + 20, 84, accent, HudAlign.Right);
    }

    /// <summary>The crest and the name of the faction whose home it is, in the upper right corner.</summary>
    private void DrawFaction(TrackDesign design, Sheet sheet, Vector4 accent)
    {
        var right = canvas.Width - Margin;
        var textRight = right - CrestHeight - 22; // the crest is about as wide as it is high
        canvas.Crest(
            design.Faction.Crest.Name,
            new Vector2(right - CrestHeight / 2, Margin + CrestHeight / 2),
            CrestHeight,
            [Ink, new Vector4(design.Faction.Crest.Shade, 1), accent]
        );
        canvas.Text("HOME OF THE", textRight, 82, 25, White, HudAlign.Right);
        canvas.Text(sheet.Faction, textRight, 132, 44, accent, HudAlign.Right);
    }

    private void DrawPanel(Sheet sheet, Vector3 place, Vector4 accent)
    {
        var (left, right) = (canvas.Width - PanelWidth, canvas.Width - Margin);
        var bottom = (canvas.Height + HudCanvas.MinHeight) / 2 - Margin;
        var top = bottom - PanelHeight;
        canvas.Panel(left, top, right - left, PanelHeight, Shade, Edge, accent, isUpright: true);

        var corner = new Vector2((left + right) / 2, top + MapHeight / 2) - sheet.Plan.Size / 2;
        sheet.Plan.Draw(canvas, corner, White, Ink, accent);
        // what is in the picture right now
        var marker = sheet.Plan.Place(corner, place);
        DrawMarker(marker, 15, Ink);
        DrawMarker(marker, 10, Amber);

        for (var i = 0; i < sheet.Facts.Lines.Count; i++)
        {
            var (name, value) = sheet.Facts.Lines[i];
            var baseline = top + MapHeight + 52 + i * RowHeight;
            canvas.Bar(left + Padding, baseline + 15, right - left - 2 * Padding, 3, Groove);
            canvas.Text(name, left + Padding, baseline, 28, Muted);
            canvas.Text(value, right - Padding, baseline, 32, White, HudAlign.Right);
        }
    }

    private void DrawMarker(Vector2 center, float size, Vector4 color)
    {
        var (x, y) = (new Vector2(size, 0), new Vector2(0, size));
        canvas.Triangle(center - x, center - y, center + x, color);
        canvas.Triangle(center - x, center + y, center + x, color);
    }

    /// <summary>Everything about a track that never changes.</summary>
    private sealed class Sheet(LoadedTrack track)
    {
        public string Name { get; } = track.Design.Name.ToUpperInvariant();
        public string Description { get; } = track.Design.Description.ToUpperInvariant();
        public string Faction { get; } = track.Design.Faction.Name.ToUpperInvariant();
        public CoursePlan Plan { get; } = new(track.Track, MapSize);
        public TrackFacts Facts { get; } = new(track.Track);
    }
}
