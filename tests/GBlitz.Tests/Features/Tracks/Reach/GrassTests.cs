using System.Numerics;
using GBlitz.CrossCutting.Rendering;
using GBlitz.Features.Tracks.Reach;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Tests.Features.Tracks.Reach;

public sealed class GrassTests
{
    private const float EyeHeight = 4;
    private const float Size = PlainsMesh.FinestFace;

    private static readonly Track Track = new(StormglassReach.Layout);
    private static readonly ReachWorld World = new(Track);

    [Theory]
    [InlineData(300)]
    [InlineData(800)] // here and in the next two places, the ground is lower than the lake
    [InlineData(4000)]
    [InlineData(8800)]
    [InlineData(11600)] // on the ridge
    public void Patches_BesideTheRoad_StandOnTheGround(float distance)
    {
        var patches = LayAt(World.CreateGrass(), distance);

        Assert.InRange(patches.Length, 200, GrassDesign.SparseCopies - 1);
        foreach (var patch in patches)
        {
            float[] heights = [patch.M21, patch.M22, patch.M23, patch.M24];
            for (var corner = 0; corner < 4; corner++)
            {
                var x = patch.M11 + corner % 2 * Size;
                var z = patch.M12 + corner / 2 * Size;
                Assert.Equal(World.GroundBelow(new Vector3(x, 0, z)), heights[corner], 0.001f);
            }
        }
    }

    [Fact]
    public void Patches_AllAroundTheLap_FitAndStayOutOfTheWater()
    {
        // one that moves along has to show the same as one that has just been created
        var grass = World.CreateGrass();
        for (var distance = 0f; distance < Track.Length; distance += 130)
        {
            var patches = LayAt(grass, distance);

            Assert.True(patches.Length < GrassDesign.SparseCopies, $"too many at {distance}");
            Assert.All(patches, patch => Assert.False(IsWet(patch)));
            Assert.Equal(LayAt(World.CreateGrass(), distance), patches);
        }
    }

    [Fact]
    public void Blades_FitBelowTheRoad()
    {
        const float room = StormglassReach.RoadAltitude - Track.Thickness;

        var blades = GrassDesign
            .LoadParts()
            .SelectMany(part => part.Model.Meshes)
            .SelectMany(mesh => mesh.Vertices);

        Assert.All(blades, corner => Assert.InRange(corner.Tangent.Y, 0.1f, room));
    }

    [Fact]
    public void Write_DoesNotAllocate()
    {
        var grass = World.CreateGrass();
        var patches = new Matrix4x4[GrassDesign.Copies];
        Lay(grass, 300, patches);

        var before = GC.GetAllocatedBytesForCurrentThread();
        Lay(grass, 340, patches);

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    private static bool IsWet(Matrix4x4 patch) =>
        patch.M21 <= StormglassReach.LakeLevel
        && ReachField.IsLake(new Vector2(patch.M11, patch.M12));

    private static Matrix4x4[] LayAt(Grass grass, float distance)
    {
        var patches = new Matrix4x4[GrassDesign.Copies];
        Lay(grass, distance, patches);
        return [.. patches.Take(GrassDesign.SparseCopies).Where(patch => patch.M44 != 0)];
    }

    private static void Lay(Grass grass, float distance, Matrix4x4[] patches)
    {
        var frame = Track.FrameAt(distance);
        var eye = frame.Position + frame.Up * EyeHeight;
        grass.ShowTo(new Camera(eye, eye + frame.Forward, 1));
        grass.Write(patches);
    }
}
