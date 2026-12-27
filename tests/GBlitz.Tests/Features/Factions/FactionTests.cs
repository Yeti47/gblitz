using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.CrossCutting.Rendering.Hud;
using GBlitz.Features.Factions;
using GBlitz.Features.Gliders;

namespace GBlitz.Tests.Features.Factions;

public sealed class FactionTests
{
    // the panel in the selection, without its padding on the left
    private const float LoreWidth = 600;
    private const float LoreSize = 23;

    // the beak of the Phantom Crane is 4.62 m from its centre
    private const float GliderReach = 4.7f;
    private const float GliderHeight = 2;

    private static readonly HudFont Font = HudFont.Load(
        Path.Combine(AppContext.BaseDirectory, "Assets", "fonts")
    );

    private static IEnumerable<Faction> Factions =>
        GliderRoster.All.Select(glider => glider.Faction).Distinct();

    [Fact]
    public void Lore_FitsIntoThePanel() =>
        Assert.All(Factions.SelectMany(faction => faction.Lore), line =>
            Assert.InRange(Font.Measure(line) * LoreSize, 1, LoreWidth)
        );

    [Fact]
    public void Crest_IsInTheAtlas() =>
        // an outline, a dark tone, and a light one
        Assert.All(Factions, faction =>
            Assert.Equal(3, Font.Crest(faction.Crest.Name).Layers.Length)
        );

    [Fact]
    public void Scenery_LeavesRoomForTheCarousel()
    {
        var middle = -Vector3.UnitZ * Backdrop.CarouselRadius;
        foreach (var faction in Factions)
        {
            var obstacles = faction
                .Backdrop.Scenery.Meshes.Where(mesh => mesh.Material.Surface != SurfaceKind.Glow)
                .SelectMany(mesh => mesh.Vertices)
                .Select(vertex => vertex.Position - middle)
                .Where(place => place.Y is > Backdrop.FloorHeight + 0.1f and < GliderHeight)
                .Select(place => new Vector2(place.X, place.Z).Length());

            Assert.True(obstacles.Min() > Backdrop.CarouselRadius + GliderReach);
        }
    }

    [Fact]
    public void Relief_IsCarvedIntoTheStone_AndFacesUp()
    {
        foreach (var faction in Factions)
        {
            var mesh = Assert.Single(faction.Crest.LoadRelief().Meshes);

            // nothing sticks out, and the shapes are deep enough to be seen from low above the floor
            Assert.InRange(mesh.Vertices.Max(vertex => vertex.Position.Y), -0.01f, 0.01f);
            Assert.InRange(mesh.Vertices.Min(vertex => vertex.Position.Y), -0.3f, -0.1f);
            AssertFacesUp(mesh);
        }
    }

    [Fact]
    public void Mountains_FaceUp_AndLeaveTheSkyVisible()
    {
        var mountains = Factions
            .SelectMany(faction => faction.Backdrop.Scenery.Meshes)
            .Where(mesh => mesh.Material.Surface == SurfaceKind.Mountain)
            .ToArray();

        Assert.NotEmpty(mountains);
        foreach (var mesh in mountains)
        {
            AssertFacesUp(mesh);
            Assert.All(mesh.Vertices, vertex =>
            {
                var place = vertex.Position;
                var distance = new Vector2(place.X, place.Z).Length();
                Assert.True(place.Y < distance * 0.25f, $"{place} is too high");
            });
        }
    }

    [Fact]
    public void Scenery_IsWoundTheWayItsNormalsPoint()
    {
        foreach (var backdrop in Factions.Select(faction => faction.Backdrop))
        {
            var meshes = backdrop
                .Scenery.Meshes.Concat(backdrop.Flyer.Meshes)
                // light has no front, and mountain.frag takes its normals from an image, not from the mesh
                .Where(mesh =>
                    mesh.Material.Surface is not (SurfaceKind.Glow or SurfaceKind.Mountain)
                );
            foreach (var mesh in meshes)
            {
                for (var i = 0; i < mesh.Indices.Length; i += 3)
                {
                    var a = mesh.Vertices[mesh.Indices[i]];
                    var b = mesh.Vertices[mesh.Indices[i + 1]];
                    var c = mesh.Vertices[mesh.Indices[i + 2]];
                    var facing = Vector3.Cross(b.Position - a.Position, c.Position - a.Position);
                    Assert.True(
                        Vector3.Dot(facing, a.Normal + b.Normal + c.Normal) >= -1e-4f,
                        $"{mesh.Name}, triangle {i / 3}"
                    );
                }
            }
        }
    }

    private static void AssertFacesUp(MeshData mesh)
    {
        for (var i = 0; i < mesh.Indices.Length; i += 3)
        {
            var a = mesh.Vertices[mesh.Indices[i]].Position;
            var b = mesh.Vertices[mesh.Indices[i + 1]].Position;
            var c = mesh.Vertices[mesh.Indices[i + 2]].Position;
            Assert.True(Vector3.Cross(b - a, c - a).Y >= 0, $"{mesh.Name}, triangle {i / 3}");
        }
    }
}
