using System.Numerics;
using GBlitz.CrossCutting.Rendering;

namespace GBlitz.Tests.CrossCutting.Rendering;

public sealed class CameraTests
{
    private static readonly Camera Camera = new(Vector3.Zero, Vector3.UnitZ, 1);

    [Theory]
    [InlineData(4f / 3)]
    [InlineData(1)]
    [InlineData(0.5f)]
    public void NarrowPicture_ShowsTheFullWidth_AndMoreAboveAndBelow(float aspectRatio)
    {
        var full = Project(Camera.FullAspectRatio);
        var narrow = Project(aspectRatio);

        Assert.Equal(full.X, narrow.X, tolerance: 0.0001f);
        Assert.Equal(full.Y * aspectRatio / Camera.FullAspectRatio, narrow.Y, tolerance: 0.0001f);
    }

    [Fact]
    public void WidePicture_ShowsTheFullHeight_AndMoreAtTheSides()
    {
        var full = Project(Camera.FullAspectRatio);
        var wide = Project(Camera.FullAspectRatio * 1.5f);

        Assert.Equal(full.Y, wide.Y, tolerance: 0.0001f);
        Assert.Equal(full.X / 1.5f, wide.X, tolerance: 0.0001f);
    }

    [Fact]
    public void Depth_IsReversed_AndTellsMillimetresApartFarAway()
    {
        var viewProjection = Camera.ViewProjection(Camera.FullAspectRatio);

        Assert.InRange(DepthAt(0.31f), 0.9f, 1);
        Assert.InRange(DepthAt(7900), 0, 0.0001f);
        // in the steps that a 32 bit depth buffer has
        Assert.NotEqual(DepthAt(1000), DepthAt(1000.005f));

        float DepthAt(float distance)
        {
            var point = Vector4.Transform(new Vector3(0, 0, distance), viewProjection);
            return point.Z / point.W;
        }
    }

    /// <summary>Where a point to the side and above appears, from the middle (0) to the edge (1).</summary>
    private static Vector2 Project(float aspectRatio)
    {
        var point = Vector4.Transform(new Vector3(1, 1, 5), Camera.ViewProjection(aspectRatio));
        return Vector2.Abs(new Vector2(point.X, point.Y) / point.W);
    }
}
