using System.Numerics;
using GBlitz.Features.Race;

namespace GBlitz.Tests.Features.Race;

public sealed class AirParticlesTests
{
    [Fact]
    public void Particles_StandStill_WhileTheCameraMoves()
    {
        var particles = new AirParticles(arePetals: false);
        var before = new Matrix4x4[AirParticles.Count];
        var after = new Matrix4x4[AirParticles.Count];

        particles.Write(new Vector3(500, 20, 900), Vector3.UnitZ, 160, 0, before);
        particles.Write(new Vector3(500, 20, 902), Vector3.UnitZ, 160, 0, after);

        var still = before
            .Zip(after)
            .Count(pair =>
                Vector3.Distance(pair.First.Translation, pair.Second.Translation) < 0.01f
            );
        Assert.True(still > AirParticles.Count * 0.9f, $"only {still}");
    }

    [Fact]
    public void Particles_AreAroundTheCamera_AndMostlyAhead()
    {
        var transforms = new Matrix4x4[AirParticles.Count];
        var camera = new Vector3(-300, 40, 700);

        new AirParticles(arePetals: false).Write(camera, Vector3.UnitZ, 160, 0, transforms);

        var places = transforms
            .Where(transform => transform.M44 != 0)
            .Select(transform => transform.Translation - camera);
        Assert.All(places, place => Assert.True(place.Length() < 130));
        Assert.True(places.Count(place => place.Z > 0) > places.Count() * 0.7f);
    }

    [Fact]
    public void Standstill_ShowsNone()
    {
        var transforms = new Matrix4x4[AirParticles.Count];

        new AirParticles(arePetals: false).Write(Vector3.Zero, Vector3.UnitZ, 0, 0, transforms);

        Assert.All(transforms, transform => Assert.Equal(default, transform));
    }
}
