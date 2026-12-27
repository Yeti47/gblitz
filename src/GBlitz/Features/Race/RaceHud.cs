using System.Numerics;
using GBlitz.CrossCutting.Rendering.Hud;
using GBlitz.Simulation.Gliders;
using GBlitz.Simulation.Races;

namespace GBlitz.Features.Race;

/// <summary>Health, speed, times, and the state of the boost pads.</summary>
/// <param name="canvas">Where it is drawn.</param>
internal sealed class RaceHud(HudCanvas canvas)
{
    private const float Margin = 56;
    private const float GaugeWidth = 380;
    private const float HalfHealth = 0.5f;
    private const float KilometresPerHour = 3.6f;
    private const double GoSeconds = 1;
    private const double HintSeconds = 9;
    private const double UnlockSeconds = 4;

    private static readonly Vector4 White = new(0.96f, 0.98f, 1, 1);
    private static readonly Vector4 Muted = new(0.72f, 0.84f, 0.95f, 1);
    private static readonly Vector4 Ice = new(0.35f, 0.85f, 1, 1);
    private static readonly Vector4 Amber = new(1, 0.62f, 0.15f, 1);
    private static readonly Vector4 Red = new(1, 0.22f, 0.16f, 1);
    private static readonly Vector4 Green = new(0.25f, 1, 0.5f, 1);
    private static readonly Vector4 Violet = new(0.88f, 0.5f, 1, 1);
    private static readonly Vector4 Shade = new(0.02f, 0.05f, 0.09f, 0.55f);

    /// <summary>Puts everything on the canvas.</summary>
    /// <param name="session">The race.</param>
    /// <param name="health">The glider's health.</param>
    /// <param name="width">Width of the frame in pixels.</param>
    /// <param name="height">Height of the frame in pixels.</param>
    /// <param name="hasGamepad">Explain the gamepad's controls instead of the keyboard's.</param>
    public void Draw(
        RaceSession session,
        HealthGauge health,
        uint width,
        uint height,
        bool hasGamepad
    )
    {
        canvas.Clear(width, height);
        DrawTimes(session.Race);
        DrawSpeed(session.Pose.Speed, session.Race.Glider.Turbo.IsActive);
        DrawTurbo(session.Race);
        DrawHealth(session.Race.Glider.Hull, health);
        DrawPads(session.Race);
        DrawMessage(session.Race, hasGamepad);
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
        canvas.Text(text, canvas.Width / 2, canvas.Height - 60, 34, White, HudAlign.Center);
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

    private void DrawSpeed(float speed, bool isTurbo)
    {
        Span<char> text = stackalloc char[8];
        text.TryWrite($"{MathF.Max(0, speed) * KilometresPerHour:F0}", out var length);
        canvas.Text(
            text[..length],
            canvas.Width - Margin - 92,
            canvas.Height - 60,
            124,
            isTurbo ? Violet : White,
            HudAlign.Right
        );
        canvas.Text("KM/H", canvas.Width - Margin, canvas.Height - 60, 30, Muted, HudAlign.Right);
    }

    private void DrawTurbo(TimeTrial race)
    {
        var turbo = race.Glider.Turbo;
        if (race.Laps == 1)
        {
            return; // over before it would be unlocked
        }

        var (text, color) =
            !turbo.IsUnlocked ? ("TURBO: FROM LAP 2", Muted)
            : turbo.IsActive ? ("TURBO!", White)
            : turbo.IsAffordable(race.Glider.Hull) ? ("TURBO READY", Violet)
            : ("TURBO: LOW HEALTH", Red);
        canvas.Text(text, Margin + 10, canvas.Height - 228, 30, color);
    }

    private void DrawHealth(Hull hull, HealthGauge health)
    {
        const float x = Margin;
        var top = canvas.Height - 174;
        const float height = 26;
        var color =
            hull.IsRecharging ? Green
            : hull.IsCritical || hull.IsDestroyed ? Red
            : health.Health < HalfHealth ? Amber
            : Ice;
        canvas.Text(
            hull.IsRecharging ? "RECHARGING" : "HEALTH",
            x + 4,
            top - 10,
            24,
            color == Ice ? Muted : color
        );
        canvas.Bar(x, top, GaugeWidth, height, Shade);
        canvas.Bar(x, top, GaugeWidth * health.Recent, height, White);
        canvas.Bar(x, top, GaugeWidth * health.Health, height, color);
    }

    private void DrawPads(TimeTrial race)
    {
        const float width = GaugeWidth;
        var top = canvas.Height - 96;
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
        var middle = canvas.Height / 2;
        switch (race.Phase)
        {
            case RacePhase.Countdown:
                text.TryWrite($"{race.Countdown}", out var length);
                canvas.Text(text[..length], center, middle - 80, 260, White, HudAlign.Center);
                break;
            case RacePhase.Racing when race.Time.TotalSeconds < GoSeconds:
                canvas.Text("GO!", center, middle - 80, 260, Ice, HudAlign.Center);
                break;
            case RacePhase.Finished:
                canvas.Text("FINISH", center, middle - 140, 170, White, HudAlign.Center);
                canvas.Text(Format(race.Time, text), center, middle - 40, 90, Ice, HudAlign.Center);
                DrawRestartHint(middle + 30, hasGamepad);
                break;
            case RacePhase.Destroyed:
                canvas.Text("DESTROYED", center, middle - 140, 170, Red, HudAlign.Center);
                DrawRestartHint(middle - 60, hasGamepad);
                break;
            case RacePhase.Racing
                when race.LapTimes.Count == 1 && race.LapTime.TotalSeconds < UnlockSeconds:
                canvas.Text("TURBO UNLOCKED", center, 250, 84, Violet, HudAlign.Center);
                canvas.Text(
                    hasGamepad ? "X OR Y: BOOST FOR HEALTH" : "F: BOOST FOR HEALTH",
                    center,
                    304,
                    34,
                    White,
                    HudAlign.Center
                );
                break;
        }

        if (
            race.Phase is RacePhase.Countdown or RacePhase.Racing
            && race.Time.TotalSeconds < HintSeconds
        )
        {
            var (jump, fly, dash) = hasGamepad
                ? (
                    "HOLD BOTH TRIGGERS TO CHARGE, RELEASE TO JUMP",
                    "IN THE AIR: BOTH TRIGGERS HOVER, STICK MOVES THE NOSE",
                    "TAP ONE TRIGGER TWICE: SIDE THRUST"
                )
                : (
                    "HOLD SPACE TO CHARGE, RELEASE TO JUMP",
                    "IN THE AIR: SPACE HOVERS, SHIFT NOSE DOWN, S NOSE UP",
                    "TAP Q OR E TWICE: SIDE THRUST"
                );
            canvas.Text(jump, center, 170, 30, White, HudAlign.Center);
            canvas.Text(fly, center, 212, 30, White, HudAlign.Center);
            canvas.Text(dash, center, 254, 30, White, HudAlign.Center);
        }
    }

    private void DrawRestartHint(float baseline, bool hasGamepad) =>
        canvas.Text(
            hasGamepad
                ? "BACK: RACE AGAIN     START: CHANGE GLIDER"
                : "R: RACE AGAIN     ESC: CHANGE GLIDER",
            canvas.Width / 2,
            baseline,
            34,
            White,
            HudAlign.Center
        );

    private static ReadOnlySpan<char> Format(TimeSpan time, Span<char> buffer)
    {
        buffer.TryWrite(
            $"{(int)time.TotalMinutes}:{time.Seconds:00}.{time.Milliseconds:000}",
            out var length
        );
        return buffer[..length];
    }
}
