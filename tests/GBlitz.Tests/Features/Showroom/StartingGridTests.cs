using System.Numerics;
using GBlitz.Features.Showroom;

namespace GBlitz.Tests.Features.Showroom;

public sealed class StartingGridTests
{
    // wingspan and length of glider 01
    private const float GliderWidth = 4.7f;
    private const float GliderLength = 7.1f;

    [Fact]
    public void SingleGlider_IsCentered()
    {
        var grid = new StartingGrid(1);

        var position = Assert.Single(grid.Transforms.ToArray()).Translation;
        Assert.Equal(0, position.X);
        Assert.Equal(0, position.Z);
        Assert.Equal(0, grid.Radius);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(7)]
    [InlineData(30)]
    public void Gliders_NeverOverlap(int count)
    {
        var positions = new StartingGrid(count)
            .Transforms.ToArray()
            .Select(t => t.Translation)
            .ToArray();

        Assert.Equal(count, positions.Length);
        for (var i = 0; i < count; i++)
        {
            for (var j = i + 1; j < count; j++)
            {
                var gap = Vector3.Abs(positions[i] - positions[j]);
                Assert.True(
                    gap.X > GliderWidth || gap.Z > GliderLength,
                    $"gliders {i} and {j} overlap"
                );
            }
        }
    }

    [Fact]
    public void Update_DoesNotAllocate()
    {
        var grid = new StartingGrid(30);
        grid.Update(0);

        var before = GC.GetAllocatedBytesForCurrentThread();
        grid.Update(1);

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }
}
