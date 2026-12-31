using GBlitz.Simulation.Gliders;
using GBlitz.Simulation.Races;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Simulation.Tests.Tracks;

public sealed class MagneticStripTests
{
    private const float Start = 600;
    private const float Length = 250;

    private static readonly TrackLayout Plain = TestTube.Layout with { Tubes = [] };

    private static readonly Track Magnetic = new(
        Plain with
        {
            MagneticStrips = [new(Start, Length, Lateral: 0, Width: 26)],
        }
    );

    private static readonly Track Free = new(Plain);

    [Fact]
    public void Strip_CostsLessTime_TheBetterAGliderAccelerates()
    {
        var (weak, strong) = (Loss(acceleration: 2.5f), Loss(acceleration: 7));

        Assert.InRange(strong, 0.8f, 1.6f);
        Assert.True(weak > strong + 0.4f, $"{weak} s and {strong} s");
    }

    [Fact]
    public void Strip_CutsJumpsShort_AndHoveringHelps()
    {
        var free = Jump(Free, hover: false);
        var pulled = Jump(Magnetic, hover: false);
        var hovering = Jump(Magnetic, hover: true);
        var freeHovering = Jump(Free, hover: true);

        Assert.True(pulled.Length < free.Length * 0.7f, $"{pulled} instead of {free}");
        Assert.True(hovering.Length > pulled.Length * 1.3f, $"{hovering} instead of {pulled}");
        Assert.True(
            hovering.Length < freeHovering.Length * 0.7f,
            $"{hovering} instead of {freeHovering}"
        );
        // the field is weaker up there, so it also takes less of the speed and the time
        Assert.True(hovering.Speed > pulled.Speed + 5, $"{hovering} and {pulled}");
        Assert.True(hovering.Seconds < pulled.Seconds - 0.15f, $"{hovering} and {pulled}");
    }

    [Fact]
    public void Magnetism_FadesWithTheHeight_AndEndsWithTheStrip()
    {
        var glider = new Glider(Magnetic, new GliderTuning(), Start + 20);
        glider.Step(new GliderInput(Throttle: 1), TimeTrial.StepSeconds);
        Assert.Equal(1, glider.Magnetism);

        var beyond = new Glider(Magnetic, new GliderTuning(), Start + Length + 20);
        beyond.Step(new GliderInput(Throttle: 1), TimeTrial.StepSeconds);
        Assert.Equal(0, beyond.Magnetism);
    }

    [Fact]
    public void Strip_OnAMissingShortcut_IsRejected()
    {
        var layout = Plain with { MagneticStrips = [new(100, 50, 0, 10, Road: 1)] };

        Assert.Throws<ArgumentException>(() => new Track(layout));
    }

    /// <summary>Seconds that the strip costs, until the glider is back at full speed.</summary>
    private static float Loss(float acceleration)
    {
        var tuning = (GliderStats.Balanced with { Acceleration = acceleration }).ToTuning();
        return Drive(Magnetic) - Drive(Free);

        float Drive(Track track)
        {
            var glider = new Glider(track, tuning, lateral: 0);
            var seconds = 0f;
            while (glider.Distance < 1190)
            {
                glider.Step(new GliderInput(Throttle: 1), TimeTrial.StepSeconds);
                seconds += TimeTrial.StepSeconds;
            }

            return seconds;
        }
    }

    /// <summary>
    /// A full jump right at the beginning of the strip: how far it leads, and how fast and how late the glider reaches the
    /// strip's end. Speeds at the landing would say nothing, because everyone lands somewhere else.
    /// </summary>
    private static (float Length, float Speed, float Seconds) Jump(Track track, bool hover)
    {
        var glider = new Glider(track, new GliderTuning());
        var (from, length, speed, seconds) = (0f, 0f, 0f, 0f);
        var hasJumped = false;
        while (length == 0 || speed == 0)
        {
            var isCharging = !hasJumped && glider.Distance > Start - 170 && glider.Distance < Start;
            var usesBoosters = isCharging || (hover && glider.IsAirborne);
            glider.Step(
                new GliderInput(Throttle: 1, LeftTrigger: usesBoosters, RightTrigger: usesBoosters),
                TimeTrial.StepSeconds
            );
            seconds += speed == 0 ? TimeTrial.StepSeconds : 0;
            if (glider.IsAirborne && !hasJumped)
            {
                (hasJumped, from) = (true, glider.Position.Z);
            }
            else if (hasJumped && !glider.IsAirborne && length == 0)
            {
                length = glider.Position.Z - from;
            }

            if (speed == 0 && glider.Position.Z >= Start + Length)
            {
                speed = glider.Speed;
            }
        }

        return (length, speed, seconds);
    }
}
