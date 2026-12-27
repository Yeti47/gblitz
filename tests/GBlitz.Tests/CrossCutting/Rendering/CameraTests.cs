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

    /// <summary>Where a point to the side and above appears, from the middle (0) to the edge (1).</summary>
    private static Vector2 Project(float aspectRatio)
    {
        var point = Vector4.Transform(new Vector3(1, 1, 5), Camera.ViewProjection(aspectRatio));
        return Vector2.Abs(new Vector2(point.X, point.Y) / point.W);
    }
}
