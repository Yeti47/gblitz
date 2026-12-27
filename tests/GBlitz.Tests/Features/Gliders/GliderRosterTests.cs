using GBlitz.CrossCutting.Models;
using GBlitz.Features.Gliders;
using GBlitz.Features.Race;
using GBlitz.Simulation.Gliders;

namespace GBlitz.Tests.Features.Gliders;

public sealed class GliderRosterTests
{
    public static TheoryData<string> Names => [.. GliderRoster.All.Select(glider => glider.Name)];

    [Theory]
    [MemberData(nameof(Names))]
    public void EveryGlider_HasTheSameSumOfStats(string name)
    {
        var stats = GliderRoster.Find(name).Stats;

        Assert.Equal(GliderStats.Balanced.Total, stats.Total);
        Assert.NotNull(stats.ToTuning());
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void EveryModel_HasItsJetsAndPads(string name)
    {
        var glider = GliderRoster.Find(name);
        var effects = new GliderEffects(new GlbModelLoader().Load(glider.Model).Sockets);

        var jets = glider.Name switch
        {
            "Sparking Kestrel" => 4,
            "Phantom Crane" or "LD-900" => 2,
            "Pump & Dump" => 1,
            _ => 3,
        };
        Assert.Equal((jets, 6), (effects.Jets, effects.Pads));
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void EveryName_IsRecorded(string name) =>
        Assert.True(
            File.Exists(
                Path.Combine(AppContext.BaseDirectory, "Assets", GliderRoster.Find(name).Callout)
            )
        );

    [Fact]
    public void Factions_ListOnlyTheirOwnGliders_AndNotTooMany()
    {
        Assert.All(GliderRoster.Factions, gliders =>
        {
            Assert.Single(gliders.Select(glider => glider.Faction.Name).Distinct());
            Assert.InRange(gliders.Count, 1, GliderRoster.FactionSize);
        });
        Assert.Distinct(GliderRoster.Factions.Select(gliders => gliders[0].Faction.Name));
    }

    [Fact]
    public void Find_AcceptsPartOfAName() =>
        Assert.Same(GliderRoster.NightRaven, GliderRoster.Find("raven"));

    [Fact]
    public void Find_PrefersTheFullName_OverALongerOneThatContainsIt()
    {
        Assert.Same(GliderRoster.Ld900, GliderRoster.Find("ld-900"));
        Assert.Same(GliderRoster.Ld900PremiumPro, GliderRoster.Find("premium"));
    }

    [Theory]
    [InlineData("penguin")]
    [InlineData("900")]
    [InlineData("")]
    public void Find_WithoutAnUnambiguousMatch_ListsTheGliders(string name)
    {
        var error = Assert.Throws<ArgumentException>(() => GliderRoster.Find(name));

        Assert.Contains(
            "Arctic Eagle, Night Raven, Raging Phoenix, Sparking Kestrel, Phantom Crane, Valkyrie Swan, Money Maker, The Mecha Rig, LD-900, LD-900 Premium Pro, Union Buster, Pump & Dump",
            error.Message
        );
    }
}
