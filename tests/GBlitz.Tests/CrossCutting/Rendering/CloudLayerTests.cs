using System.Numerics;
using GBlitz.CrossCutting.Rendering;

namespace GBlitz.Tests.CrossCutting.Rendering;

public sealed class CloudLayerTests
{
    private static readonly CloudLayer Layer = new(100, 200, 0.05f, Vector3.One);

    [Theory]
    [InlineData(250, 0, 90, true)] // from above, what is below
    [InlineData(50, 210, 300, true)] // and the other way around
    [InlineData(250, 0, 110, false)] // its top reaches into the clouds
    [InlineData(250, 210, 300, false)] // on the same side
    [InlineData(150, 0, 90, false)] // from inside, some of it may be close
    public void Hides_OnlyWhatIsEntirelyOnTheOtherSide(float eye, float low, float high, bool hides)
    {
        Assert.Equal(hides, Layer.Hides(eye, low, high));
    }

    [Fact]
    public void ThinLayer_AndNone_HideNothing()
    {
        Assert.False((Layer with { Density = 0.005f }).Hides(250, 0, 90));
        Assert.False(default(CloudLayer).Hides(250, -20, -10));
    }
}
