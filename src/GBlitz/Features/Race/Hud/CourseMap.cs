using System.Numerics;
using GBlitz.CrossCutting.Rendering.Hud;
using GBlitz.Features.Tracks;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Race.Hud;

/// <summary>The track from above, with the glider on it.</summary>
/// <param name="canvas">Where the map is drawn.</param>
/// <param name="track">The track.</param>
internal sealed class CourseMap(HudCanvas canvas, Track track)
{
    private const float Size = 262; // of the longer side
    private const float Bottom = 330; // from the lower edge of the canvas, above the speed

    private readonly CoursePlan _plan = new(track, Size);

    /// <summary>Draws it.</summary>
    /// <param name="pose">The glider.</param>
    public void Draw(in GliderPose pose)
    {
        var corner = new Vector2(
            canvas.Width - RaceHud.Margin - _plan.Size.X - 12,
            canvas.Height - Bottom - _plan.Size.Y
        );
        _plan.Draw(
            canvas,
            corner,
            RaceColors.White,
            RaceColors.Panel with
            {
                W = 0.8f,
            },
            RaceColors.Ice
        );
        DrawGlider(pose, corner);
    }

    private void DrawGlider(in GliderPose pose, Vector2 corner)
    {
        var center = _plan.Place(corner, pose.Position);
        var heading = _plan.Direction(pose.Forward);
        heading = heading == Vector2.Zero ? -Vector2.UnitY : Vector2.Normalize(heading);
        var side = new Vector2(-heading.Y, heading.X);
        Arrow(19, RaceColors.Panel with { W = 1 });
        Arrow(13, RaceColors.Amber);

        void Arrow(float size, Vector4 color)
        {
            var (tip, back) = (center + heading * size * 1.2f, center - heading * size * 0.9f);
            canvas.Triangle(tip, back + side * size * 0.85f, back - side * size * 0.85f, color);
        }
    }
}
