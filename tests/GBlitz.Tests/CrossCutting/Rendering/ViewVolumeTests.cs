using System.Numerics;
using GBlitz.CrossCutting.Rendering;

namespace GBlitz.Tests.CrossCutting.Rendering;

public sealed class ViewVolumeTests
{
    // from the origin along +Z, a right angle wide and high, up to 100 m
    private static readonly ViewVolume View = new(
        Matrix4x4.CreateLookAt(Vector3.Zero, Vector3.UnitZ, Vector3.UnitY)
            * Matrix4x4.CreatePerspectiveFieldOfView(MathF.PI / 2, 1, 1, 100)
    );

    [Theory]
    [InlineData(0, 0, 50, true)]
    [InlineData(45, 0, 50, true)]
    [InlineData(70, 0, 50, false)]
    [InlineData(-70, 0, 50, false)]
    [InlineData(0, 70, 50, false)]
    [InlineData(0, 0, -20, false)]
    [InlineData(0, 0, 140, false)]
    public void Sees_WhatLiesInside(float x, float y, float z, bool isSeen) =>
        Assert.Equal(
            isSeen,
            View.Sees(new Vector3(x - 1, y - 1, z - 1), new Vector3(x + 1, y + 1, z + 1))
        );

    [Fact]
    public void Sees_ABoxThatOnlyReachesIn() =>
        Assert.True(View.Sees(new Vector3(-500, -1, 20), new Vector3(-15, 1, 22)));
}
