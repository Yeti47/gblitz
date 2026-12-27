using System.Numerics;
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
    public void Crest_StaysWithinItsSquare() =>
        Assert.All(
            Factions
                .SelectMany(faction => faction.Crest.Strokes)
                .SelectMany(stroke => stroke.Points),
            point =>
            {
                Assert.InRange(point.X, -1, 1);
                Assert.InRange(point.Y, -1, 1);
            }
        );

    [Fact]
    public void Scenery_LeavesRoomForTheCarousel()
    {
        var middle = -Vector3.UnitZ * Backdrop.CarouselRadius;
        foreach (var faction in Factions)
        {
            var obstacles = faction
                .Backdrop.Scenery.Meshes.SelectMany(mesh => mesh.Vertices)
                .Select(vertex => vertex.Position - middle)
                .Where(place => place.Y is > Backdrop.FloorHeight + 0.1f and < GliderHeight)
                .Select(place => new Vector2(place.X, place.Z).Length());

            Assert.True(obstacles.Min() > Backdrop.CarouselRadius + GliderReach);
        }
    }
}
