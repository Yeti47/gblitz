using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Veil;

/// <summary>
/// A metropolis under a low moon: skyscrapers full of neon, the tiled roofs of an old quarter, a hall of mechanical
/// swordsmen, and a great tower that the road spirals up.
/// </summary>
/// <param name="track">The track.</param>
internal sealed class VeilWorld(Track track) : IScenery
{
    private const float SkyReach = 4500;

    /// <inheritdoc />
    public IGround Ground { get; } = new Streets();

    /// <inheritdoc />
    public IEnumerable<MeshData> Build()
    {
        var meshes = new VeilMeshes();
        var tower = new TowerAxis(track);
        var lots = new Lots(track, tower);
        lots.Reserve(tower.Base, Tower.Footprint);
        Tower.Build(tower, meshes);
        AddArms(tower, meshes);
        Dojo.Build(track, meshes);
        new Streetscape(track, lots, meshes).Build();
        Roadside.Build(track, lots, meshes);
        Landmarks.Build(lots, meshes);
        new City(lots, meshes).Build();

        var (low, high) = lots.Area;
        var middle = (low + high) / 2;
        var sky = new MeshBuilder();
        var reach = new Vector3(SkyReach);
        sky.Box(-reach, reach, Matrix4x4.CreateTranslation(middle.X, 0, middle.Y));
        return
        [
            .. meshes.Build().SelectMany(Blocks.Split),
            sky.Build("Sky", MaterialData.LoadSky("veil")),
        ];
    }

    /// <inheritdoc />
    public float GroundBelow(Vector3 place) => 0;

    /// <summary>What the obstacles on the tower are: the ends of antenna masts that reach out from its wall.</summary>
    private void AddArms(TowerAxis tower, VeilMeshes meshes)
    {
        foreach (var obstacle in track.Layout.Obstacles)
        {
            var frame = track.FrameAt(obstacle.Distance);
            var foot = frame.At(obstacle.Lateral).Position;
            var end = foot + frame.Up * (obstacle.Height + 0.2f);
            var thick = obstacle.Width / 2 - 0.4f;
            Tower.Beam(meshes.Concrete, tower.At(foot.Y), end, thick, thick * 0.6f, 10);
            // rings of light, so that it is seen over the wall's horizon
            foreach (var share in (ReadOnlySpan<float>)[0.25f, 0.55f, 0.85f])
            {
                var at = Vector3.Lerp(foot, end, share);
                Tower.Beam(meshes.Pink, at, at + frame.Up * 1.2f, thick * 0.95f, thick * 0.95f, 10);
            }
        }
    }

    /// <summary>The city's ground, far below the road.</summary>
    private sealed class Streets : IGround
    {
        public float ClearanceAt(Vector3 place) => place.Y;
    }
}
