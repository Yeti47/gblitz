using System.Numerics;
using GBlitz.CrossCutting.Rendering.Hud;
using GBlitz.Features.Race;
using GBlitz.Features.Race.Hud;
using GBlitz.Simulation.Gliders;
using GBlitz.Simulation.Races;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Tests.Features.Race.Hud;

/// <summary>
/// For tests that need .NET to have optimized their code. It does so in the background, and only once no new code has
/// started for a moment, so nothing else may run at the same time.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class QuietCollection
{
    public const string Name = "Quiet";
}

[Collection(QuietCollection.Name)]
public sealed class RaceHudTests
{
    private static readonly Track Track = new(BlizzardPeak.Layout);
    private static readonly HudFont Font = HudFont.Load(
        Path.Combine(AppContext.BaseDirectory, "Assets", "fonts")
    );

    [Theory]
    [InlineData(1920, 1080)]
    [InlineData(1000, 1000)]
    [InlineData(3440, 1440)]
    public void WholeRace_StaysInsideThePicture(uint width, uint height)
    {
        const double seconds = 0.25;
        const float tolerance = 1; // pixels
        var session = new RaceSession(Track, new GliderTuning(), laps: 2, isDemo: true);
        var canvas = new HudCanvas(Font);
        var hud = new RaceHud(canvas, Track);
        var health = new HealthGauge();

        for (
            var time = 0.0;
            time < 180 && session.Race.Phase != RacePhase.Finished;
            time += seconds
        )
        {
            for (var i = 0; i < 5; i++) // in short frames, because long ones count as a pause
            {
                session.Advance(default, seconds / 5);
            }

            hud.Draw(session, health, width, height, hasGamepad: false);

            Assert.InRange(canvas.Quads.Length, 1, HudCanvas.MaxQuads - 1);
            foreach (var quad in canvas.Quads)
            {
                var low = Vector4.Min(quad.Top, quad.Bottom);
                var high = Vector4.Max(quad.Top, quad.Bottom);
                Assert.True(
                    MathF.Min(low.X, low.Z) >= -tolerance
                        && MathF.Min(low.Y, low.W) >= -tolerance
                        && MathF.Max(high.X, high.Z) <= width + tolerance
                        && MathF.Max(high.Y, high.W) <= height + tolerance,
                    $"{quad.Top}, {quad.Bottom} after {session.Race.Time}"
                );
            }
        }

        Assert.Equal(RacePhase.Finished, session.Race.Phase);
    }

    [Theory]
    [InlineData(1)] // countdown
    [InlineData(50)] // second lap
    [InlineData(120)] // finished
    public void Drawing_DoesNotAllocate(double seconds)
    {
        var session = new RaceSession(Track, new GliderTuning(), laps: 2, isDemo: true);
        var hud = new RaceHud(new HudCanvas(Font), Track);
        var health = new HealthGauge();
        for (var time = 0.0; time < seconds; time += 0.05)
        {
            session.Advance(default, 0.05);
        }

        // .NET optimizes code that runs often, in the background. Until then, writing numbers allocates.
        var isFree = SpinWait.SpinUntil(() => Measure() == 0, TimeSpan.FromSeconds(10));
        Assert.True(isFree, "still allocates after 10 seconds");

        long Measure()
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 20; i++)
            {
                hud.Draw(session, health, 1920, 1080, hasGamepad: false);
            }

            return GC.GetAllocatedBytesForCurrentThread() - before;
        }
    }
}
