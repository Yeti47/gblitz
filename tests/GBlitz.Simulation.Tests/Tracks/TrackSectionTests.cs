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
}
