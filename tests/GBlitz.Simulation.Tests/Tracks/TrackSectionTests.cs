using System.Numerics;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Simulation.Tests.Tracks;

public sealed class TrackSectionTests
{
    [Fact]
    public void Turn_LeadsToTheRight()
    {
        var end = EndOf(new TrackSection(300) { Turn = 90 });

        // right is -X when facing +Z
        Assert.True(end.X < -100, $"{end}");
        Assert.Equal(0, end.Y, tolerance: 0.1f);
    }

    [Fact]
    public void Loop_LeadsBackToTheGround_MovedAsideByItsDrift()
    {
        var end = EndOf(
            new TrackSection(480)
            {
                Climb = 360,
                Drift = 36,
                IsHeld = true,
            }
        );

        Assert.Equal(-36, end.X, tolerance: 1);
        Assert.Equal(0, end.Y, tolerance: 2);
        Assert.InRange(end.Z, 100, 170); // its bend builds up and ends gently
    }

    [Fact]
    public void OnlyHeldSections_DecideWhichWayIsUp()
    {
        var points = TrackSection
            .Plot(
                Vector3.Zero,
                [
                    new(200) { Turn = 40 },
                    new(200) { Roll = 180, IsHeld = true },
                    new(100) { IsHeld = true },
                    new(100),
                ]
            )
            .ToArray();

        Assert.Null(points[0].Up);
        Assert.Null(points[^1].Up);
        Assert.Contains(points, point => point.Up is { Y: < -0.99f });
    }

    /// <summary>Where a section ends that starts at the origin.</summary>
    private static Vector3 EndOf(TrackSection section) =>
        TrackSection.Plot(Vector3.Zero, [section, new(10)]).Last().Position;

    [Fact]
    public void TurnOnASlope_KeepsTheSlope()
    {
        TrackSection[] sections = [new(100) { Climb = -5 }, new(1000) { Turn = 180 }, new(100)];

        var points = TrackSection.Plot(Vector3.Zero, sections).ToArray();
        var (before, last) = (points[^2].Position, points[^1].Position);

        Assert.InRange((last.Y - before.Y) / Vector3.Distance(before, last), -0.09f, -0.08f);
    }

    [Fact]
    public void Twist_RollsTheSurface_WithoutChangingTheWay()
    {
        TrackSection[] level = [new(900) { Turn = -270 }, new(100)];
        TrackSection[] twisted =
        [
            new(900)
            {
                Turn = -270,
                Twist = -360,
                IsHeld = true,
            },
            new(100),
        ];

        var expected = TrackSection.Plot(Vector3.Zero, level).ToArray();
        var points = TrackSection.Plot(Vector3.Zero, twisted).ToArray();

        Assert.True(Vector3.Distance(expected[^1].Position, points[^1].Position) < 0.5f);
        Assert.Contains(points, point => point.Up is { Y: < -0.99f });
    }
}
