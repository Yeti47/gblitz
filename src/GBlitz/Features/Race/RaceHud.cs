using System.Numerics;
using GBlitz.CrossCutting.Rendering.Hud;
using GBlitz.Simulation.Races;

namespace GBlitz.Features.Race;

/// <summary>Speed, times, and the state of the boost pads.</summary>
/// <param name="canvas">Where it is drawn.</param>
internal sealed class RaceHud(HudCanvas canvas)
{
    private const float Margin = 56;
    private const float KilometresPerHour = 3.6f;
    private const double GoSeconds = 1;
    private const double HintSeconds = 9;

    private static readonly Vector4 White = new(0.96f, 0.98f, 1, 1);
    private static readonly Vector4 Muted = new(0.72f, 0.84f, 0.95f, 1);
    private static readonly Vector4 Ice = new(0.35f, 0.85f, 1, 1);
    private static readonly Vector4 Amber = new(1, 0.62f, 0.15f, 1);
    private static readonly Vector4 Shade = new(0.02f, 0.05f, 0.09f, 0.55f);

    /// <summary>Puts everything on the canvas.</summary>
    /// <param name="session">The race.</param>
    /// <param name="width">Width of the frame in pixels.</param>
    /// <param name="height">Height of the frame in pixels.</param>
    /// <param name="hasGamepad">Explain the gamepad's controls instead of the keyboard's.</param>
    public void Draw(RaceSession session, uint width, uint height, bool hasGamepad)
    {
        canvas.Clear(width, height);
        DrawTimes(session.Race);
        DrawSpeed(session.Pose.Speed);
        DrawPads(session.Race);
        DrawMessage(session.Race, hasGamepad);
    }

    private void DrawTimes(TimeTrial race)
    {
        Span<char> text = stackalloc char[32];
        text.TryWrite($"{race.CurrentLap}/{race.Laps}", out var length);
        canvas.Text("LAP", Margin, 92, 30, Muted);
        canvas.Text(text[..length], Margin + 74, 92, 60, White);

        canvas.Text(Format(race.Time, text), canvas.Width - Margin, 92, 60, White, HudAlign.Right);
        for (var i = 0; i < race.LapTimes.Count; i++)
        {
            var lap = race.LapTimes[i];
            var color = lap == race.BestLap ? Ice : Muted;
            canvas.Text(
                Format(lap, text),
                canvas.Width - Margin,
                140 + i * 40,
                32,
                color,
                HudAlign.Right
            );
        }
    }

    private void DrawSpeed(float speed)
    {
        Span<char> text = stackalloc char[8];
        text.TryWrite($"{MathF.Max(0, speed) * KilometresPerHour:F0}", out var length);
        canvas.Text(text[..length], canvas.Width - Margin - 92, 1020, 124, White, HudAlign.Right);
        canvas.Text("KM/H", canvas.Width - Margin, 1020, 30, Muted, HudAlign.Right);
    }

    private void DrawPads(TimeTrial race)
    {
        const float width = 380;
        const float top = 984;
        var glider = race.Glider;
        const float x = Margin;
        var isBoosting = glider.IsHovering || (glider.IsAirborne && MathF.Abs(glider.Slide) > 0.2f);
        var isFull = glider.PadCharge >= 1;
        canvas.Text(isFull ? "RELEASE!" : "JUMP", x, top - 10, 24, isFull ? Amber : Muted);
        canvas.Bar(x, top, width, 16, Shade);
        canvas.Bar(x, top, width * glider.PadCharge, 16, isFull ? Amber : Ice);
        canvas.Text("HOVER", x - 6, top + 50, 24, isBoosting ? White : Muted);
        canvas.Bar(x + 92, top + 34, width - 92, 12, Shade);
        canvas.Bar(
            x + 92,
            top + 34,
            (width - 92) * glider.HoverEnergy,
            12,
            isBoosting ? White : Ice
        );
    }

    private void DrawMessage(TimeTrial race, bool hasGamepad)
    {
        Span<char> text = stackalloc char[32];
        var center = canvas.Width / 2;
        switch (race.Phase)
        {
            case RacePhase.Countdown:
                text.TryWrite($"{race.Countdown}", out var length);
                canvas.Text(text[..length], center, 460, 260, White, HudAlign.Center);
                break;
            case RacePhase.Racing when race.Time.TotalSeconds < GoSeconds:
                canvas.Text("GO!", center, 460, 260, Ice, HudAlign.Center);
                break;
            case RacePhase.Finished:
                canvas.Text("FINISH", center, 400, 170, White, HudAlign.Center);
                canvas.Text(Format(race.Time, text), center, 500, 90, Ice, HudAlign.Center);
                canvas.Text(
                    hasGamepad ? "BACK: RACE AGAIN" : "R: RACE AGAIN",
                    center,
                    570,
                    34,
                    Muted,
                    HudAlign.Center
                );
                break;
        }

        if (race.Phase != RacePhase.Finished && race.Time.TotalSeconds < HintSeconds)
        {
            var (jump, fly) = hasGamepad
                ? (
                    "HOLD BOTH TRIGGERS TO CHARGE, RELEASE TO JUMP",
                    "IN THE AIR: BOTH TRIGGERS HOVER, STICK MOVES THE NOSE"
                )
                : (
                    "HOLD SPACE TO CHARGE, RELEASE TO JUMP",
                    "IN THE AIR: SPACE HOVERS, SHIFT NOSE DOWN, S NOSE UP"
                );
            canvas.Text(jump, center, 170, 30, White, HudAlign.Center);
            canvas.Text(fly, center, 212, 30, White, HudAlign.Center);
        }
    }

    private static ReadOnlySpan<char> Format(TimeSpan time, Span<char> buffer)
    {
        buffer.TryWrite(
            $"{(int)time.TotalMinutes}:{time.Seconds:00}.{time.Milliseconds:000}",
            out var length
        );
        return buffer[..length];
    }
}
