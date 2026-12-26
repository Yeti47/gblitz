using System.Numerics;
using GBlitz.Features.Showroom;

namespace GBlitz.Tests.Features.Showroom;

public sealed class OrbitCameraTests
{
    [Fact]
    public void Update_WithoutInput_TurnsByItself()
    {
        var orbit = new OrbitCamera(10);
        var before = orbit.Camera.Position;

        orbit.Update(Vector2.Zero, 0, 1);

        Assert.NotEqual(before, orbit.Camera.Position);
        Assert.Equal(10, orbit.Camera.Position.Length(), tolerance: 0.001f);
    }

    [Fact]
    public void Update_AfterDragging_StaysWhereTheUserLeftIt()
    {
        var orbit = new OrbitCamera(10);
        orbit.Update(new Vector2(50, 0), 0, 0.016f);
        var chosen = orbit.Camera.Position;

        orbit.Update(Vector2.Zero, 0, 1);

        Assert.Equal(chosen, orbit.Camera.Position);
    }

    [Theory]
    [InlineData(100_000)]
    [InlineData(-100_000)]
    public void Update_WithExtremeInput_StaysInRange(float extreme)
    {
        var orbit = new OrbitCamera(10);

        orbit.Update(new Vector2(0, extreme), extreme, 0.016f);

        var position = orbit.Camera.Position;
        Assert.InRange(position.Length(), 1.99f, 150.1f);
        Assert.True(
            position.Y > -0.9f || position.Length() > 10,
            "close up, the camera must stay above the ground"
        );
    }
}
