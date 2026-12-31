using GBlitz.Simulation.Gliders;
using GBlitz.Simulation.Races;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Simulation.Tests.Tracks;

public sealed class ElectricFieldTests
{
    private const float Place = 400;

    private static readonly ElectricField Low = new()
    {
        Distance = Place,
        Width = 26,
        Bottom = 0.7f,
        Top = 2.4f,
    };

    private static readonly ElectricField Pulsing = Low with { Period = 3, Lit = 1, First = 0.5f };

    [Fact]
    public void Field_CostsHealthAndALittleSpeed_Once()
    {
        var glider = Pass(Low);

        Assert.Equal((1, ImpactKind.Shock), (glider.ImpactCount, glider.LastImpact.Kind));
        Assert.Equal(0.9f, glider.Hull.Health, tolerance: 0.001f);
        Assert.InRange(glider.Speed, 100, 155);
    }

    [Fact]
    public void Field_IsHarmless_BesideAndBelowIt()
    {
        Assert.Equal(0, Pass(Low with { Lateral = 8, Width = 10 }).ImpactCount);
        Assert.Equal(0, Pass(Low with { Bottom = 3, Top = 7 }).ImpactCount);
    }

    [Fact]
    public void Field_CanBeJumpedOver()
    {
        var glider = Pass(Low, charges: true);

        Assert.DoesNotContain(ImpactKind.Shock, Kinds(glider));
        Assert.True(Low.IsJumpable);
    }

    [Theory]
    [InlineData(0.4f, false)]
    [InlineData(0.6f, true)]
    [InlineData(1.4f, true)]
    [InlineData(1.6f, false)]
    [InlineData(3.6f, true)]
    public void PulsingField_KeepsItsRhythm(float time, bool isLit)
    {
        Assert.Equal(isLit, Pulsing.IsLitAt(time));
        Assert.Equal(isLit, Pulsing.ThreatAt(time) >= 1);
    }

    [Fact]
    public void PulsingField_GivesItselfAway_BeforeItComesOn()
    {
        Assert.Equal(0, Pulsing.ThreatAt(2));
        Assert.InRange(Pulsing.ThreatAt(3.1f), 0.4f, 0.6f);
        Assert.Equal(0.5f, Pulsing.SecondsUntilDark(1), tolerance: 0.001f);
        Assert.Equal(0, Pulsing.SecondsUntilDark(2));
        Assert.Equal(float.PositiveInfinity, Low.SecondsUntilDark(2));
    }

    [Fact]
    public void Autopilot_WaitsForAPulsingField()
    {
        // whenever it begins: never on when the glider gets there
        for (var first = 0f; first < 2.8f; first += 0.2f)
        {
            var field = Low with { Bottom = 0, Top = 9, Period = 2.8f, Lit = 1.1f, First = first };
            Assert.Equal(0, Pass(field).ImpactCount);
        }
    }

    private static ImpactKind[] Kinds(Glider glider) =>
        glider.ImpactCount == 0 ? [] : [glider.LastImpact.Kind];

    private static Glider Pass(ElectricField field, bool charges = false)
    {
        var tuning = new GliderTuning();
        var layout = TestTube.Layout with { Tubes = [], ElectricFields = [field] };
        var track = new Track(layout);
        var pilot = new Autopilot(track, tuning);
        var glider = new Glider(track, tuning);
        while (track.Difference(glider.Distance, Place + 60) > 0 || glider.IsAirborne)
        {
            var input = pilot.Decide(glider);
            // the autopilot jumps by itself, unless told not to
            glider.Step(
                field.IsJumpable && !charges
                    ? input with
                    {
                        LeftTrigger = false,
                        RightTrigger = false,
                    }
                    : input,
                TimeTrial.StepSeconds
            );
        }

        return glider;
    }
}
