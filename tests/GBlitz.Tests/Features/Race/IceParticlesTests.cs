using System.Numerics;
using GBlitz.Features.Race;

namespace GBlitz.Tests.Features.Race;

public sealed class IceParticlesTests
{
    [Fact]
    public void Particles_StandStill_WhileTheCameraMoves()
    {
        var ice = new IceParticles();
        var before = new Matrix4x4[IceParticles.Count];
        var after = new Matrix4x4[IceParticles.Count];

        ice.Write(new Vector3(500, 20, 900), Vector3.UnitZ, 160, before);
        ice.Write(new Vector3(500, 20, 902), Vector3.UnitZ, 160, after);

        var still = before
            .Zip(after)
            .Count(pair =>
                Vector3.Distance(pair.First.Translation, pair.Second.Translation) < 0.01f
            );
        Assert.True(still > IceParticles.Count * 0.9f, $"only {still}");
    }

    [Fact]
    public void Particles_AreAroundTheCamera_AndMostlyAhead()
    {
        var transforms = new Matrix4x4[IceParticles.Count];
        var camera = new Vector3(-300, 40, 700);

        new IceParticles().Write(camera, Vector3.UnitZ, 160, transforms);

        var places = transforms
            .Where(transform => transform.M44 != 0)
            .Select(transform => transform.Translation - camera);
        Assert.All(places, place => Assert.True(place.Length() < 130));
        Assert.True(places.Count(place => place.Z > 0) > places.Count() * 0.7f);
    }

    [Fact]
    public void Standstill_ShowsNone()
    {
        var transforms = new Matrix4x4[IceParticles.Count];

        new IceParticles().Write(Vector3.Zero, Vector3.UnitZ, 0, transforms);

        Assert.All(transforms, transform => Assert.Equal(default, transform));
    }
}
