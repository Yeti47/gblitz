using System.Numerics;
using GBlitz.CrossCutting.Rendering.Hud;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Race.Hud;

/// <summary>The instruments in front of the race. The middle stays free: that is where the player looks.</summary>
/// <param name="canvas">Where they are drawn.</param>
/// <param name="track">The track, for the map.</param>
internal sealed class RaceHud(HudCanvas canvas, Track track)
{
    /// <summary>Space between the instruments and the edges of the canvas.</summary>
    public const float Margin = 48;

    private readonly RaceTimes _times = new(canvas);
    private readonly GliderStatus _status = new(canvas);
    private readonly SpeedGauge _speed = new(canvas);
    private readonly CourseMap _map = new(canvas, track);
    private readonly RaceMessages _messages = new(canvas);

    /// <summary>Puts everything on the canvas.</summary>
    /// <param name="session">The race.</param>
    /// <param name="health">The glider's health.</param>
    /// <param name="width">Width of the frame in pixels.</param>
    /// <param name="height">Height of the frame in pixels.</param>
    /// <param name="hasGamepad">Name the gamepad's buttons instead of the keyboard's.</param>
    public void Draw(
        RaceSession session,
        HealthGauge health,
        uint width,
        uint height,
        bool hasGamepad
    )
    {
        canvas.Clear(width, height);
        _times.Draw(session.Race);
        _status.Draw(session.Race, health);
        _speed.Draw(session.Pose.Speed, session.Race.Glider.Turbo.IsActive);
        _map.Draw(session.Pose);
        _messages.Draw(session.Race, hasGamepad);
    }

    /// <summary>Adds the name of the camera setting, for when it has just been changed.</summary>
    /// <param name="setting">The setting.</param>
    public void DrawCameraSetting(CameraSetting setting)
    {
        var text = setting switch
        {
            CameraSetting.Close => "CAMERA: CLOSE",
            CameraSetting.Far => "CAMERA: FAR",
            _ => "CAMERA: NORMAL",
        };
        canvas.Text(
            text,
            canvas.Width / 2,
            canvas.Height - 60,
            34,
            RaceColors.White,
            HudAlign.Center
        );
    }
}

/// <summary>What the instruments' colours are, as shown on screen (sRGB).</summary>
internal static class RaceColors
{
    public static readonly Vector4 White = new(0.96f, 0.98f, 1, 1);
    public static readonly Vector4 Muted = new(0.66f, 0.80f, 0.90f, 1);
    public static readonly Vector4 Ice = new(0.36f, 0.88f, 1, 1);
    public static readonly Vector4 Amber = new(1, 0.62f, 0.15f, 1);
    public static readonly Vector4 Red = new(1, 0.22f, 0.20f, 1);
    public static readonly Vector4 Green = new(0.25f, 1, 0.5f, 1);
    public static readonly Vector4 Violet = new(0.88f, 0.5f, 1, 1);
    public static readonly Vector4 Panel = new(0.015f, 0.045f, 0.085f, 0.62f);
    public static readonly Vector4 Edge = new(0.60f, 0.85f, 1, 0.42f);
    public static readonly Vector4 Locked = new(0.30f, 0.42f, 0.52f, 1);
    public static readonly Vector4 Empty = new(0.55f, 0.75f, 0.90f, 0.17f);
}
