using GBlitz.CrossCutting.Rendering.Hud;
using GBlitz.Simulation.Races;

namespace GBlitz.Features.Race.Hud;

/// <summary>The lap in the upper left corner, and the times in the upper right one.</summary>
/// <param name="canvas">Where it is drawn.</param>
internal sealed class RaceTimes(HudCanvas canvas)
{
    private const float Top = 40;
    private const float Height = 74;
    private const float TimeWidth = 372;
    private const float LapHeight = 42;
    private const float LapWidth = 262;
    private const float LapGap = 6;
    private const float MarkerWidth = 26;

    /// <summary>Draws both.</summary>
    /// <param name="race">The race.</param>
    public void Draw(TimeTrial race)
    {
        DrawLap(race);
        DrawTimes(race);
    }

    private void DrawLap(TimeTrial race)
    {
        const float left = RaceHud.Margin;
        const float numberLeft = left + 108;
        const float markersLeft = numberLeft + 138;
        Span<char> text = stackalloc char[16];
        text.TryWrite($"{race.CurrentLap}/{race.Laps}", out var length);
        var width = markersLeft - left + race.Laps * (MarkerWidth + 7) + 18;
        canvas.Panel(left, Top, width, Height, RaceColors.Panel, RaceColors.Edge, RaceColors.Ice);
        canvas.Text("LAP", left + 30, Top + 50, 32, RaceColors.Muted);
        canvas.Text(text[..length], numberLeft, Top + 58, 60, RaceColors.White);
        for (var i = 0; i < race.Laps; i++)
        {
            var x = markersLeft + i * (MarkerWidth + 7);
            var isDone = i < race.LapTimes.Count;
            var isCurrent = i == race.CurrentLap - 1;
            canvas.Bar(
                x,
                Top + 28,
                MarkerWidth,
                19,
                isDone ? RaceColors.Ice
                    : isCurrent ? RaceColors.White
                    : RaceColors.Empty
            );
        }
    }

    private void DrawTimes(TimeTrial race)
    {
        Span<char> text = stackalloc char[16];
        var right = canvas.Width - RaceHud.Margin;
        canvas.Panel(
            right - TimeWidth,
            Top,
            TimeWidth,
            Height,
            RaceColors.Panel,
            RaceColors.Edge,
            RaceColors.Ice
        );
        canvas.Text(
            RaceTime.Format(race.Time, text),
            right - 22,
            Top + 58,
            60,
            RaceColors.White,
            HudAlign.Right
        );
        for (var i = 0; i < race.LapTimes.Count; i++)
        {
            var lap = race.LapTimes[i];
            var top = Top + Height + LapGap + i * (LapHeight + LapGap);
            var isBest = lap == race.BestLap;
            var color = isBest ? RaceColors.Ice : RaceColors.Muted;
            canvas.Panel(
                right - LapWidth,
                top,
                LapWidth,
                LapHeight,
                RaceColors.Panel,
                RaceColors.Edge,
                color
            );
            text.TryWrite($"L{i + 1}", out var length);
            canvas.Text(text[..length], right - LapWidth + 26, top + 31, 26, RaceColors.Muted);
            canvas.Text(
                RaceTime.Format(lap, text),
                right - 20,
                top + 32,
                31,
                color,
                HudAlign.Right
            );
        }
    }
}

/// <summary>Writes times without allocating.</summary>
internal static class RaceTime
{
    /// <summary>Writes a time as minutes, seconds, and milliseconds.</summary>
    /// <param name="time">The time.</param>
    /// <param name="buffer">Room for the text: 16 characters are plenty.</param>
    /// <returns>The text, at the start of the buffer.</returns>
    public static ReadOnlySpan<char> Format(TimeSpan time, Span<char> buffer)
    {
        buffer.TryWrite(
            $"{(int)time.TotalMinutes}:{time.Seconds:00}.{time.Milliseconds:000}",
            out var length
        );
        return buffer[..length];
    }
}
