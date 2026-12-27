using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.CrossCutting.Rendering;
using GBlitz.Features.Race;

namespace GBlitz.Tests.Features.Race;

public sealed class TeleportParticlesTests
{
    private static readonly Camera Camera = new(new Vector3(0, 4, -10), Vector3.Zero, 1);

    // stands in for a glider: a square, 4 m wide
    private readonly TeleportParticles _particles = new(LightShapes.Square(Vector3.One));
    private readonly Matrix4x4[] _transforms = new Matrix4x4[TeleportParticles.Count];

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Complete_OrGone_ShowsNoParticles(float absence)
    {
        Array.Fill(_transforms, Matrix4x4.Identity);

        Write(absence);

        Assert.All(_transforms, transform => Assert.Equal(default, transform));
    }

    [Fact]
    public void Dissolving_ScattersParticlesFromTheGlider()
    {
        Write(0.35f);
        var (early, near) = Visible();
        Write(0.55f);
        var (many, far) = Visible();

        Assert.InRange(early, 1, TeleportParticles.Count / 2);
        Assert.True(many > early);
        Assert.True(far > near);
        Assert.InRange(far, 1, 8);
    }

    [Fact]
    public void Surface_IsGoneBeforeTheLastParticles()
    {
        Assert.Equal(0, TeleportParticles.Dissolved(0));
        Assert.Equal(1, TeleportParticles.Dissolved(0.7f));

        Write(0.7f);

        Assert.True(Visible().Count > 0);
    }

    private void Write(float absence) =>
        _particles.Write(Matrix4x4.Identity, absence, Camera, _transforms);

    private (int Count, float Farthest) Visible()
    {
        var visible = _transforms.Where(transform => transform != default).ToArray();
        return (visible.Length, visible.Max(transform => transform.Translation.Length()));
    }
}
